// Scripts/AutoStairs.cs — полная замена
using UnityEngine;

/// <summary>
/// Автоматический подъём по ступеням и пандусам без прыжка + гравитация.
///
/// Три режима по вертикали:
/// 1. НА ЗЕМЛЕ: магнит мягко прижимает к поверхности (ступени, пандусы).
/// 2. МАЛЕНЬКИЙ СПУСК: те же 0,4 м — сходя со ступеньки, плавно опускаемся.
/// 3. ПАДЕНИЕ: земли под ногами нет (вышел за край здания/карты) —
///    падаем с ускорением, как настоящий физический объект.
///
/// Горизонталь по-прежнему двигает ECS-система — мы только вертикаль.
/// </summary>
[RequireComponent(typeof(Rigidbody))]
public class AutoStairs : MonoBehaviour
{
    [Header("Подъём")]
    [Tooltip("Максимальная высота ступени, которую забираем без прыжка.")]
    [SerializeField] private float _maxStepHeight = 0.5f;

    [Tooltip("Как далеко вперёд смотрим (примерно радиус капсулы).")]
    [SerializeField] private float _probeDistance = 0.6f;

    [Tooltip("Скорость плавного подъёма на ступень.")]
    [SerializeField] private float _liftSpeed = 10f;

    [Header("Спуск и гравитация")]
    [Tooltip("На сколько вниз «магнит» подтягивает к поверхности.")]
    [SerializeField] private float _snapDownDistance = 0.4f;

    [Tooltip("Ускорение свободного падения. 9.81 — земная гравитация.")]
    [SerializeField] private float _gravity = 25f;

    [Tooltip("Максимальная скорость падения, м/с — защита от tunnels.")]
    [SerializeField] private float _maxFallSpeed = 30f;

    private Rigidbody _rb;
    private Vector3 _lastPosition;
    private bool _justLifted;
    private float _fallSpeed; // текущая скорость падения

    private void Awake()
    {
        _rb = GetComponent<Rigidbody>();
        _lastPosition = transform.position;
    }

    private void FixedUpdate()
    {
        // Скорость считаем по смещению — как в анимации ходьбы.
        // Так компонент не зависит от того, ЧТО двигает персонажа
        Vector3 delta = transform.position - _lastPosition;
        _lastPosition = transform.position;
        Vector3 moveDir = new Vector3(delta.x, 0f, delta.z);
        bool moving = moveDir.sqrMagnitude > 0.0001f;

        if (moving)
        {
            StepUp(moveDir.normalized);
        }
        else
        {
            _justLifted = false;
        }

        HandleVertical();
    }

    /// <summary>Смотрит вперёд: есть ли ступень не выше порога? Есть — поднимаем.</summary>
    private void StepUp(Vector3 dir)
    {
        // 1) Луч на высоте колена: упёрлись ли во что-то впереди?
        Vector3 kneeOrigin = transform.position + Vector3.up * 0.1f;
        if (!Physics.Raycast(kneeOrigin, dir, out RaycastHit kneeHit,
                _probeDistance, ~0, QueryTriggerInteraction.Ignore))
            return;

        // 2) Меряем высоту препятствия: луч вниз с высоты «шага»
        Vector3 topProbe = kneeHit.point + Vector3.up * (_maxStepHeight + 0.1f);
        if (!Physics.Raycast(topProbe, Vector3.down, out RaycastHit topHit,
                _maxStepHeight + 0.2f, ~0, QueryTriggerInteraction.Ignore))
            return; // верхушка выше порога — сюда только прыжком

        float lift = topHit.point.y - transform.position.y;
        if (lift <= 0.02f || lift > _maxStepHeight)
            return;

        // 3) Плавно поднимаем на найденную высоту
        Vector3 target = _rb.position;
        target.y += lift;
        _rb.position = Vector3.MoveTowards(_rb.position, target,
            _liftSpeed * Time.fixedDeltaTime);
        _justLifted = true;
        _fallSpeed = 0f; // стоим на твёрдом — падение отменяется
    }

    /// <summary>
    /// Вся вертикаль в одном месте: магнит на земле, падение в воздухе.
    /// </summary>
    private void HandleVertical()
    {
        if (_justLifted) return; // только что поднялись — не мешаем подъёму

        // Ищем землю под ногами. Порог = магнит + запас на падение:
        // если земля в пределах магнита — прижимаемся (режим 1 и 2)
        float maxGroundDistance = _snapDownDistance + 0.05f;
        Vector3 origin = transform.position + Vector3.up * 0.05f;

        if (Physics.Raycast(origin, Vector3.down, out RaycastHit hit,
                maxGroundDistance + _maxFallSpeed * Time.fixedDeltaTime, // чтобы не проскочить пол на большой скорости
                ~0, QueryTriggerInteraction.Ignore))
        {
            float drop = transform.position.y - hit.point.y;

            if (drop <= maxGroundDistance)
            {
                // ЗЕМЛЯ: прижимаемся (или уже прижаты)
                if (drop > 0.02f)
                {
                    Vector3 target = _rb.position;
                    target.y -= drop;
                    _rb.position = Vector3.MoveTowards(_rb.position, target,
                        _liftSpeed * Time.fixedDeltaTime);
                }
                _fallSpeed = 0f; // коснулись — скорость падения сброшена
            }
            else
            {
                // Земля есть, но далеко — ПАДАЕМ к ней (режим 3)
                Fall(Time.fixedDeltaTime, hit.point.y);
            }
        }
        else
        {
            // Земли под ногами нет вообще (за краем карты) — падаем в пустоту
            Fall(Time.fixedDeltaTime, float.NegativeInfinity);
        }
    }

    /// <summary>Падение с ускорением. floorY — где пол, если известен.</summary>
    private void Fall(float dt, float floorY)
    {
        _fallSpeed = Mathf.Min(_fallSpeed + _gravity * dt, _maxFallSpeed);
        float fall = _fallSpeed * dt;

        // Не проваливаемся сквозь найденный пол
        if (!float.IsNegativeInfinity(floorY))
        {
            float distanceToFloor = transform.position.y - fall - floorY;
            if (distanceToFloor < 0f)
            {
                fall = transform.position.y - floorY; // ровно до пола
                _fallSpeed = 0f;
            }
        }

        Vector3 target = _rb.position;
        target.y -= fall;
        _rb.position = target;
    }
}

