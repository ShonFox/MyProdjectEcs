// Scripts/Animation/PlayerController.cs
using UnityEngine;

/// <summary>
/// Единый контроллер игрока.
/// Движение (шаг/спринт) кодом, анимация — по костям через Animator.
/// Всё в одном месте: гравитация, ступени, расталкивание из стен,
/// стрельба из кисти и смерть с падением.
/// Скорости приходят из GameConfig через PlayerConfigInjector (кнопка R тоже работает).
/// Аниматору говорим булевыми флагами IsMoving / IsRunning — порогов нет,
/// рассинхрон с конфигом невозможен.
/// </summary>
[RequireComponent(typeof(CapsuleCollider))]
public class PlayerController : MonoBehaviour
{
    [Header("Движение")]
    [SerializeField] private float _walkSpeed = 2f;   // обычный шаг (перезапишется конфигом)
    [SerializeField] private float _runSpeed = 5f;    // спринт (перезапишется конфигом)
    [SerializeField] private float _turnSpeed = 12f;  // скорость поворота

    [Header("Стрельба")]
    [SerializeField] private GameObject _bulletPrefab; // префаб пули (Bull)
    [SerializeField] private float _fireInterval = 0.4f;

    [Header("Ступени и гравитация")]
    [SerializeField] private float _maxStepHeight = 0.5f;
    [SerializeField] private float _probeDistance = 0.6f;
    [SerializeField] private float _snapDownDistance = 0.4f;
    [SerializeField] private float _gravity = 25f;
    [SerializeField] private float _maxFallSpeed = 30f;

    private Animator _animator;
    private CapsuleCollider _capsule;
    private Transform _hand;       // кость Right_Hand — точка вылета пуль
    private Vector3 _lastPosition;
    private float _nextShotTime;
    private bool _dead;
    private float _fallSpeed;
    private bool _justLifted;
    private bool _sprintKey;
    private bool _sprintButton;

    // Хэши параметров аниматора — так быстрее, чем строки в каждом кадре
    private static readonly int IsMovingHash = Animator.StringToHash("IsMoving");
    private static readonly int IsRunningHash = Animator.StringToHash("IsRunning");
    private static readonly int ShootHash = Animator.StringToHash("Shoot");
    private static readonly int DieHash = Animator.StringToHash("Die");

    private void Awake()
    {
        _capsule = GetComponent<CapsuleCollider>();
        _animator = GetComponentInChildren<Animator>();

        // Кость кисти берём по Humanoid-маппингу — у твоего скелета
        // она называется Right_Hand, маппинг найдёт её автоматически
        if (_animator != null)
            _hand = _animator.GetBoneTransform(HumanBodyBones.RightHand);
    }

    private void Update()
    {
        if (_dead) return;

        // --- Ввод: WASD/стрелки + спринт на Shift ---
        Vector3 input = new Vector3(Input.GetAxis("Horizontal"), 0f,
                                    Input.GetAxis("Vertical"));
        if (Input.GetKeyDown(KeyCode.LeftShift)) _sprintKey = true;
        if (Input.GetKeyUp(KeyCode.LeftShift)) _sprintKey = false;

        if (Input.GetMouseButtonDown(0)) Shoot();

        bool sprint = _sprintKey || _sprintButton;
        bool moving = input.sqrMagnitude > 0.01f;
        float targetSpeed = moving ? (sprint ? _runSpeed : _walkSpeed) : 0f;

        // --- Поворот туда, куда идём ---
        if (moving)
        {
            // Движение относительно мира: W — вперёд по глобальной оси Z.
            // (Позже добавим камеру — тогда повернём и под камеру)
            Quaternion look = Quaternion.LookRotation(input.normalized);
            transform.rotation = Quaternion.Slerp(transform.rotation, look,
                _turnSpeed * Time.deltaTime);
        }

        // --- Само перемещение ---
        transform.position += input.normalized * (targetSpeed * Time.deltaTime);

        // --- Аниматор: два флажка — идёт / бежит ---
        if (_animator != null)
        {
            _animator.SetBool(IsMovingHash, moving);
            _animator.SetBool(IsRunningHash, sprint && moving);
        }
    }

    /// <summary>
    /// Скорости из GameConfig: PlayerSpeed — шаг,
    /// PlayerSpeed * SprintMultiplier — бег.
    /// Вызывается из PlayerConfigInjector (старт + кнопка R).
    /// </summary>
    public void ApplyConfig(float walkSpeed, float runSpeed)
    {
        _walkSpeed = Mathf.Max(0.1f, walkSpeed);
        _runSpeed = Mathf.Max(_walkSpeed + 0.5f, runSpeed); // бег всегда заметно быстрее шага
        // Порог аниматору не нужен — переключаемся булевыми флагами
    }

    /// <summary>Выстрел: ЛКМ или кнопка Attack в Canvas.</summary>
    public void Shoot()
    {
        if (_dead || Time.time < _nextShotTime) return;
        _nextShotTime = Time.time + _fireInterval;

        if (_animator != null) _animator.SetTrigger(ShootHash);
        SpawnBullet();
    }

    private void SpawnBullet()
    {
        if (_bulletPrefab == null)
        {
            Debug.LogWarning("[Player] _bulletPrefab не назначен — выстрела нет. " +
                             "Перетащи Bull в поле в инспекторе.");
            return;
        }

        // Точка вылета — из правой кисти, чуть впереди ладони
        Vector3 origin = _hand != null
            ? _hand.position + transform.forward * 0.3f
            : transform.position + Vector3.up * 1.4f + transform.forward * 0.5f;

        Quaternion rot = Quaternion.LookRotation(transform.forward);
        var bullet = Instantiate(_bulletPrefab, origin, rot);

        // Владелец: перк отскока и запрет попадания в самого себя
        var reaction = bullet.GetComponent<CollisionReactionComponent>();
        if (reaction != null) reaction.Owner = gameObject;
    }

    /// <summary>Смерть: персонаж падает, но НЕ уничтожается.</summary>
    public void Die()
    {
        if (_dead) return;
        _dead = true;
        if (_animator != null) _animator.SetTrigger(DieHash);
        // Update выходит по _dead — движение и стрельба гаснут сами,
        // гравитация в FixedUpdate продолжает работать: тело ляжет на землю
    }

    // Для проверки без врагов: ПКМ по заголовку компонента → «Тест смерти»
    [ContextMenu("Тест смерти")]
    private void TestDeath() => Die();

    /// <summary>Для кнопки «Spint» в Canvas: EventTrigger → PointerDown/Up.</summary>
    public void SetSprint(bool on) => _sprintButton = on;

    // ============ Вертикаль: ступени + гравитация ============

    private void FixedUpdate()
    {
        Vector3 delta = transform.position - _lastPosition;
        _lastPosition = transform.position;
        Vector3 moveDir = new Vector3(delta.x, 0f, delta.z);

        if (!_dead && moveDir.sqrMagnitude > 0.0001f)
            StepUp(moveDir.normalized);
        else
            _justLifted = false;

        HandleVertical();
    }

    private void StepUp(Vector3 dir)
    {
        Vector3 kneeOrigin = transform.position + Vector3.up * 0.1f;
        if (!Physics.Raycast(kneeOrigin, dir, out RaycastHit kneeHit,
                _probeDistance, ~0, QueryTriggerInteraction.Ignore))
            return;

        Vector3 topProbe = kneeHit.point + Vector3.up * (_maxStepHeight + 0.1f);
        if (!Physics.Raycast(topProbe, Vector3.down, out RaycastHit topHit,
                _maxStepHeight + 0.2f, ~0, QueryTriggerInteraction.Ignore))
            return;

        float lift = topHit.point.y - transform.position.y;
        if (lift <= 0.02f || lift > _maxStepHeight) return;

        Vector3 target = transform.position;
        target.y += lift;
        transform.position = Vector3.MoveTowards(transform.position, target,
            10f * Time.fixedDeltaTime);
        _justLifted = true;
        _fallSpeed = 0f;
    }

    private void HandleVertical()
    {
        if (_justLifted) return;

        float maxGroundDistance = _snapDownDistance + 0.05f;
        Vector3 origin = transform.position + Vector3.up * 0.05f;

        if (Physics.Raycast(origin, Vector3.down, out RaycastHit hit,
                maxGroundDistance + _maxFallSpeed * Time.fixedDeltaTime,
                ~0, QueryTriggerInteraction.Ignore))
        {
            float drop = transform.position.y - hit.point.y;
            if (drop <= maxGroundDistance)
            {
                if (drop > 0.02f)
                {
                    Vector3 target = transform.position;
                    target.y -= drop;
                    transform.position = Vector3.MoveTowards(transform.position,
                        target, 10f * Time.fixedDeltaTime);
                }
                _fallSpeed = 0f;
            }
            else Fall(Time.fixedDeltaTime, hit.point.y);
        }
        else Fall(Time.fixedDeltaTime, float.NegativeInfinity);
    }

    private void Fall(float dt, float floorY)
    {
        _fallSpeed = Mathf.Min(_fallSpeed + _gravity * dt, _maxFallSpeed);
        float fall = _fallSpeed * dt;

        if (!float.IsNegativeInfinity(floorY) &&
            transform.position.y - fall < floorY)
        {
            fall = transform.position.y - floorY;
            _fallSpeed = 0f;
        }

        Vector3 target = transform.position;
        target.y -= fall;
        transform.position = target;
    }

    // ============ Расталкивание из стен ============

    private void LateUpdate()
    {
        Vector3 center = transform.TransformPoint(_capsule.center);
        float half = Mathf.Max(_capsule.height * 0.5f - _capsule.radius, 0f);
        Vector3 p1 = center + Vector3.up * half;
        Vector3 p2 = center - Vector3.up * half;

        var overlaps = Physics.OverlapCapsule(p1, p2, _capsule.radius,
            ~0, QueryTriggerInteraction.Ignore);

        Vector3 totalPush = Vector3.zero;
        for (int i = 0; i < overlaps.Length; i++)
        {
            Collider other = overlaps[i];
            if (other == _capsule) continue;

            if (Physics.ComputePenetration(
                    _capsule, transform.position, transform.rotation,
                    other, other.transform.position, other.transform.rotation,
                    out Vector3 dir, out float dist))
                totalPush += dir * dist;
        }

        if (totalPush.sqrMagnitude > 0.0001f)
        {
            if (totalPush.magnitude > 1.5f) totalPush = totalPush.normalized * 1.5f;
            transform.position += totalPush + totalPush.normalized * 0.01f;
        }
    }
}
