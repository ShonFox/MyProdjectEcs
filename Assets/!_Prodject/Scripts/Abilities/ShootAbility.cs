// Abilities/ShootAbility.cs
using System.Collections;
using UnityEngine;

/// <summary>
/// Способность «Стрельба».
///   - короткое нажатие -> ОДНА пуля сразу;
///   - зажатая кнопка   -> пули с задержкой ShootDelay.
///
/// Выстрел запускает анимацию каста триггером Shoot, пулю спавнит
/// анимационное событие в клипе (метод SpawnBullet) в кадре «выброса».
///
/// Слой Cast в аниматоре включается/выключается ВЕСОМ:
///   каст идёт  -> вес слоя 1 (аниматор владеет руками),
///   каст кончился -> вес слоя 0 (аниматор молчит, руки снова
///   крутит WalkAnimationAuthoring). При весе 0 слой не пишет
///   в кости НИЧЕГО — даже Idle с Write Defaults не перезапишет руку.
/// </summary>
public class ShootAbility : MonoBehaviour, IAbility
{
    [Header("Пуля")]
    [Tooltip("Префаб пули (сфера с Rigidbody и CollisionReactionComponent).")]
    [SerializeField] private GameObject _bullet;

    [Tooltip("Скорость полёта пули, юнитов в секунду.")]
    [SerializeField] private float _bulletSpeed = 10f;

    [Tooltip("Сколько секунд живёт пуля, потом уничтожается.")]
    [SerializeField] private float _bulletLifetime = 5f;

    [Header("Темп стрельбы")]
    [Tooltip("Задержка между пулями при ЗАЖАТОЙ кнопке, секунд.")]
    [SerializeField] private float _shootDelay = 0.5f;

    [Header("Точка вылета")]
    [Tooltip("Пустышка на кости кисти. Если пусто — перед грудью персонажа.")]
    [SerializeField] private Transform _muzzlePoint;

    [Tooltip("Минимальная высота пули над ногами, чтобы при махе рукой " +
             "вниз пуля не летела по земле.")]
    [SerializeField] private float _minSpawnHeight = 1.2f;

    [Tooltip("Запасной вариант: смещение перед персонажем.")]
    [SerializeField] private float _spawnOffset = 0.7f;

    [Tooltip("Запасной вариант: высота над ногами.")]
    [SerializeField] private float _spawnHeight = 1.5f;

    [Header("Анимация")]
    [Tooltip("Аниматор персонажа. Если пуст — возьмётся у детей.")]
    [SerializeField] private Animator _animator;

    [Tooltip("Имя триггера каста в Animator Controller.")]
    [SerializeField] private string _shootTrigger = "Shoot";

    [Tooltip("Имя СЛОЯ каста в Animator Controller — его весом управляем.")]
    [SerializeField] private string _castLayerName = "Cast";

    [Tooltip("Длительность каста в секундах — поставь равной длине клипа Cast.")]
    [SerializeField] private float _castDuration = 1.0f;

    [Tooltip("Подстраховка: если анимационное событие не сработало, " +
             "пуля вылетит через столько секунд после нажатия.")]
    [SerializeField] private float _fallbackSpawnDelay = 1.0f;

    private int _shootTriggerHash;
    private int _castLayerIndex = -1;

    // Есть ли в контроллере триггер Shoot? Проверяем один раз в Awake
    private bool _canTriggerCast;

    // Ожидает ли спавн пули от анимационного события
    private bool _spawnPending;

    // До какого времени каст «занят» — после этого руки снова машут
    private float _castEndTime = float.MinValue;

    private float _lastShotTime = float.MinValue;
    private bool _wasPressedLastFrame;

    /// <summary>
    /// Идёт ли сейчас каст. Скрипт ходьбы читает это свойство:
    /// пока true — не трогает кости рук, отдавая их аниматору.
    /// </summary>
    public bool IsCasting => Time.time < _castEndTime;

    private void Awake()
    {
        _shootTriggerHash = Animator.StringToHash(_shootTrigger);

        if (_animator == null)
            _animator = GetComponentInChildren<Animator>();

        if (_animator != null)
        {
            // Есть ли триггер Shoot в контроллере?
            foreach (var parameter in _animator.parameters)
            {
                if (parameter.type == AnimatorControllerParameterType.Trigger &&
                    parameter.nameHash == _shootTriggerHash)
                {
                    _canTriggerCast = true;
                    break;
                }
            }

            // Ищем слой Cast, чтобы управлять его весом
            for (int i = 0; i < _animator.layerCount; i++)
            {
                if (_animator.GetLayerName(i) == _castLayerName)
                {
                    _castLayerIndex = i;
                    break;
                }
            }

            if (_castLayerIndex < 0)
                Debug.LogWarning($"[ShootAbility] Слой '{_castLayerName}' " +
                                 $"в аниматоре не найден — весом управлять не буду.", this);
        }
    }

    private void Update()
    {
        // Держим вес слоя Cast синхронным с состоянием каста.
        // Вес 0 = слой не пишет в кости вообще, руки свободны для скрипта
        if (_castLayerIndex >= 0 && _animator != null)
        {
            float target = IsCasting ? 1f : 0f;
            float current = _animator.GetLayerWeight(_castLayerIndex);
            if (!Mathf.Approximately(current, target))
                _animator.SetLayerWeight(_castLayerIndex, target);
        }
    }

    // Вызывается AbilitySystem каждый кадр.
    public void Execute(bool isPressed)
    {
        if (!isPressed)
        {
            _wasPressedLastFrame = false;
            return;
        }

        bool firstFrameOfPress = !_wasPressedLastFrame;
        _wasPressedLastFrame = true;

        if (firstFrameOfPress)
        {
            Shoot();
            _lastShotTime = Time.time;
            return;
        }

        if (Time.time >= _lastShotTime + _shootDelay)
        {
            Shoot();
            _lastShotTime = Time.time;
        }
    }

    /// <summary>Запускает каст; пулю спавнит анимационное событие.</summary>
    private void Shoot()
    {
        if (_bullet == null)
        {
            Debug.LogError("[ShootAbility] Не задан префаб пули", this);
            return;
        }

        if (_canTriggerCast)
        {
            _spawnPending = true;
            _castEndTime = Time.time + _castDuration;

            // Вес слоя — сразу в 1, не дожидаясь Update: чтобы слой
            // владел рукой с первого же кадра каста
            if (_castLayerIndex >= 0)
                _animator.SetLayerWeight(_castLayerIndex, 1f);

            _animator.SetTrigger(_shootTriggerHash);

            // Подстраховка: если событие в клипе забыли повесить,
            // пуля всё равно вылетит через _fallbackSpawnDelay
            StartCoroutine(SpawnFallback());
            return;
        }

        SpawnBullet();
    }

    private IEnumerator SpawnFallback()
    {
        yield return new WaitForSeconds(_fallbackSpawnDelay);
        if (_spawnPending)
            SpawnBullet();
    }

    /// <summary>
    /// Спавнит пулю из ладони. Вызывается анимационным событием из клипа Cast.
    /// Позиция — из ладони, но не ниже _minSpawnHeight над ногами.
    /// </summary>
    public void SpawnBullet()
    {
        _spawnPending = false;

        if (_bullet == null)
        {
            Debug.LogError("[ShootAbility] Не задан префаб пули", this);
            return;
        }

        Vector3 spawnPos;
        if (_muzzlePoint != null)
        {
            spawnPos = _muzzlePoint.position;
            float minHeight = transform.position.y + _minSpawnHeight;
            if (spawnPos.y < minHeight)
                spawnPos.y = minHeight;
        }
        else
        {
            spawnPos = transform.position + transform.forward * _spawnOffset
                                        + Vector3.up * _spawnHeight;
        }

        // Направление — вперёд от персонажа, а не от ладони
        Quaternion rotation = Quaternion.LookRotation(transform.forward);

        var bullet = Instantiate(_bullet, spawnPos, rotation);

        var rigidbody = bullet.GetComponent<Rigidbody>();
        if (rigidbody != null)
            rigidbody.velocity = transform.forward * _bulletSpeed;

        var reaction = bullet.GetComponent<CollisionReactionComponent>();
        if (reaction != null)
            reaction.Owner = gameObject;

        Destroy(bullet, _bulletLifetime);
    }
}
