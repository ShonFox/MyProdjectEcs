// Authoring/WalkAnimationAuthoring.cs — полная замена
using Unity.Entities;
using UnityEngine;

/// <summary>
/// Процедурная анимация ходьбы: ноги и руки машут синусоидой, когда
/// персонаж реально двигается (скорость считаем по смещению).
/// Подходит и игроку, и врагу — источник движения неважен.
///
/// Кости крутятся вокруг ОСЕЙ ПЕРСОНАЖА в мире, а не вокруг локальных
/// осей костей — поэтому конечности не уводятся вбок или вверх.
///
/// Руки делаются из T-позы в два движения:
/// 1) ОПУСКАНИЕ (armDrop): поворот вокруг оси «вперёд персонажа»
///    прижимает растопыренную руку к корпусу;
/// 2) МАХ (armSwing): поворот вокруг оси «право персонажа» качает
///    уже прижатую руку вперёд-назад, перекрёстно к ногам.
/// </summary>
public class WalkAnimationAuthoring : MonoBehaviour, IConvertGameObjectToEntity
{
    [Header("Кости ног (оставь пустыми — найдутся по именам сами)")]
    [SerializeField] private Transform _leftUpperLeg;
    [SerializeField] private Transform _rightUpperLeg;
    [SerializeField] private Transform _leftLowerLeg;
    [SerializeField] private Transform _rightLowerLeg;

    [Header("Кости рук (оставь пустыми — найдутся по именам сами)")]
    [SerializeField] private Transform _leftUpperArm;
    [SerializeField] private Transform _rightUpperArm;
    [SerializeField] private Transform _leftLowerArm;
    [SerializeField] private Transform _rightLowerArm;

    [Header("Ноги")]
    [Tooltip("Шагов в секунду при обычной ходьбе.")]
    [SerializeField] private float _frequency = 2f;

    [Tooltip("Размах маха ноги, градусы.")]
    [SerializeField] private float _legSwing = 30f;

    [Tooltip("Сгиб колена, градусы.")]
    [SerializeField] private float _kneeBend = 40f;

    [Header("Руки")]
    [Tooltip("Насколько прижать руки к корпусу из T-позы, градусы. " +
             "0 — руки торчат в стороны как у aircraft carrier, " +
             "70 — руки вдоль тела. Если руки пошли ВВЕРХ — поставь минус.")]
    [SerializeField] private float _armDrop = 65f;

    [Tooltip("Размах маха руки, градусы. Обычно меньше, чем у ног.")]
    [SerializeField] private float _armSwing = 20f;

    [Tooltip("Сгиб локтя, градусы. 0 — руки палками, 30-40 — живой бег.")]
    [SerializeField] private float _elbowBend = 30f;

    [Header("Общее")]
    [Tooltip("Скорость появления/затухания анимации при старте/остановке.")]
    [SerializeField] private float _blendSpeed = 6f;

    [Header("Знаки (подбираются в Play Mode, потом переносятся в редактор)")]
    [Tooltip("Знак ЛЕВОЙ ноги: 1 или -1.")]
    [SerializeField] private float _leftSign = 1f;

    [Tooltip("Знак ПРАВОЙ ноги. Ось общая, поэтому обычно РАВЕН левому.")]
    [SerializeField] private float _rightSign = 1f;

    [Tooltip("Знак ЛЕВОЙ руки.")]
    [SerializeField] private float _leftArmSign = 1f;

    [Tooltip("Знак ПРАВОЙ руки. Обычно равен знаку левой руки.")]
    [SerializeField] private float _rightArmSign = 1f;

    // --- Позы покоя костей, запомненные в Awake ---
    // Храним ОТНОСИТЕЛЬНО корня: персонаж поворачивается,
    // и поза покоя должна «ехать» вместе с ним
    private Quaternion _restLeftUp;
    private Quaternion _restRightUp;
    private Quaternion _restLeftLow;
    private Quaternion _restRightLow;
    private Quaternion _restLeftArm;
    private Quaternion _restRightArm;
    private Quaternion _restLeftForearm;
    private Quaternion _restRightForearm;

    // --- Состояние анимации (живёт на объекте, переживает кадры) ---
    private float _phase;          // текущая фаза шага (в полных циклах)
    private float _weight;         // 0 — стоим, 1 — полный размах
    private Vector3 _lastPosition; // где были в прошлом кадре
    private bool _wasAnimating;    // анимировали ли в прошлом кадре

    private void Awake()
    {
        _lastPosition = transform.position;

        // Автопоиск костей по именам — если автор не перетащил вручную
        _leftUpperLeg = _leftUpperLeg ? _leftUpperLeg : FindBone("Left_UpperLeg");
        _rightUpperLeg = _rightUpperLeg ? _rightUpperLeg : FindBone("Right_UpperLeg");
        _leftLowerLeg = _leftLowerLeg ? _leftLowerLeg : FindBone("Left_LowerLeg");
        _rightLowerLeg = _rightLowerLeg ? _rightLowerLeg : FindBone("Right_LowerLeg");
        _leftUpperArm = _leftUpperArm ? _leftUpperArm : FindBone("Left_UpperArm");
        _rightUpperArm = _rightUpperArm ? _rightUpperArm : FindBone("Right_UpperArm");
        _leftLowerArm = _leftLowerArm ? _leftLowerArm : FindBone("Left_LowerArm");
        _rightLowerArm = _rightLowerArm ? _rightLowerArm : FindBone("Right_LowerArm");

        // Запоминаем позу покоя КАЖДОЙ кости относительно корня персонажа
        if (_leftUpperLeg != null) _restLeftUp = RelToRoot(_leftUpperLeg);
        if (_rightUpperLeg != null) _restRightUp = RelToRoot(_rightUpperLeg);
        if (_leftLowerLeg != null) _restLeftLow = RelToRoot(_leftLowerLeg);
        if (_rightLowerLeg != null) _restRightLow = RelToRoot(_rightLowerLeg);
        if (_leftUpperArm != null) _restLeftArm = RelToRoot(_leftUpperArm);
        if (_rightUpperArm != null) _restRightArm = RelToRoot(_rightUpperArm);
        if (_leftLowerArm != null) _restLeftForearm = RelToRoot(_leftLowerArm);
        if (_rightLowerArm != null) _restRightForearm = RelToRoot(_rightLowerArm);

        // Диагностика: сразу видно, какие кости нашлись, а какие — нет
        Debug.Log($"[Anim] Ноги: L={(_leftUpperLeg != null)}/{(_leftLowerLeg != null)}, " +
                  $"R={(_rightUpperLeg != null)}/{(_rightLowerLeg != null)}; " +
                  $"Руки: L={(_leftUpperArm != null)}/{(_leftLowerArm != null)}, " +
                  $"R={(_rightUpperArm != null)}/{(_rightLowerArm != null)}");
    }

    /// <summary>Поворот кости, выраженный в системе координат корня.</summary>
    private Quaternion RelToRoot(Transform bone)
    {
        return Quaternion.Inverse(transform.rotation) * bone.rotation;
    }

    /// <summary>
    /// Вызывается системой каждый кадр. Считает скорость по смещению
    /// и крутит кости. Работает и для игрока, и для врагов.
    /// </summary>
    public void Animate(float dt)
    {
        // Скорость: сколько прошли за кадр, делённое на время кадра
        Vector3 delta = transform.position - _lastPosition;
        _lastPosition = transform.position;
        float speed = delta.magnitude / Mathf.Max(dt, 0.0001f);

        bool moving = speed > 0.05f; // порог: гасим дрожь на месте

        if (moving)
        {
            // Фаза течёт пропорционально реальной скорости:
            // быстрее бежим — чаще шаги (частота = базовая × скорость/5)
            _phase += dt * _frequency * Mathf.Clamp(speed / 5f, 0.5f, 3f);
        }

        // Плавно наращиваем/гасим анимацию, чтобы не было «щёлканья»
        _weight = Mathf.MoveTowards(_weight, moving ? 1f : 0f, dt * _blendSpeed);

        if (_weight <= 0.001f)
        {
            // Совсем остановились: вернуть кости в позу покоя один раз
            if (_wasAnimating) ResetBones();
            _wasAnimating = false;
            return;
        }
        _wasAnimating = true;

        // Оси ПЕРСОНАЖА в мировых координатах:
        // right — ось маха (вперёд-назад), forward — ось прижимания рук
        Vector3 swingAxis = transform.right;
        Vector3 pressAxis = transform.forward;
        Quaternion rootRot = transform.rotation;

        // Основная волна шага: от -1 до 1 и обратно
        float a = Mathf.Sin(_phase * 2f * Mathf.PI);

        // ===== НОГИ: в противофазе =====
        float thighL = -_legSwing * a * _weight * _leftSign;
        float thighR = _legSwing * a * _weight * _rightSign;

        SetSwing(_leftUpperLeg, _restLeftUp, thighL, swingAxis, rootRot);
        SetSwing(_rightUpperLeg, _restRightUp, thighR, swingAxis, rootRot);

        // Колено: сгибается, когда нога уходит назад
        float kneeL = thighL + _kneeBend * (0.5f - 0.5f * a) * _weight * _leftSign;
        float kneeR = thighR + _kneeBend * (0.5f + 0.5f * a) * _weight * _rightSign;

        SetSwing(_leftLowerLeg, _restLeftLow, kneeL, swingAxis, rootRot);
        SetSwing(_rightLowerLeg, _restRightLow, kneeR, swingAxis, rootRot);

        // ===== РУКИ: прижать к корпусу и махать перекрёстно =====
        // Прижимание: левая рука (смотрит в -X) опускается положительным
        // углом вокруг forward, правая (в +X) — отрицательным.
        // Прижимание масштабируем на _weight, чтобы при остановке
        // персонаж плавно возвращался в исходную T-позу
        float dropL = _armDrop * _weight;
        float dropR = -_armDrop * _weight;

        // Мах: рука той же стороны идёт против ноги (перекрёстная координация)
        float armL = -_armSwing * -a * _weight * _leftArmSign;
        float armR = -_armSwing * a * _weight * _rightArmSign;

        SetArm(_leftUpperArm, _restLeftArm, armL, dropL, swingAxis, pressAxis, rootRot);
        SetArm(_rightUpperArm, _restRightArm, armR, dropR, swingAxis, pressAxis, rootRot);

        // Локоть: сгибается, когда рука уходит вперёд (как у бегуна).
        // Знак подгоняем знаком маха руки — сгиб живёт на той же оси
        float elbowL = armL + _elbowBend * (0.5f + 0.5f * a) * _weight * _leftArmSign;
        float elbowR = armR + _elbowBend * (0.5f - 0.5f * a) * _weight * _rightArmSign;

        SetArm(_leftLowerArm, _restLeftForearm, elbowL, dropL, swingAxis, pressAxis, rootRot);
        SetArm(_rightLowerArm, _restRightForearm, elbowR, dropR, swingAxis, pressAxis, rootRot);
    }

    /// <summary>
    /// Ставит кость в позу «покой + поворот на angle вокруг оси персонажа».
    /// Поворот применяется В МИРЕ — локальные оси кости не участвуют.
    /// </summary>
    private void SetSwing(Transform bone, Quaternion rest, float angle,
        Vector3 axis, Quaternion rootRot)
    {
        if (bone == null) return;
        bone.rotation = Quaternion.AngleAxis(angle, axis) * (rootRot * rest);
    }

    /// <summary>
    /// Ставит кость руки в позу «покой + прижатие + мах»:
    /// сначала прижимаем к корпусу (pressAxis), потом машем (swingAxis).
    /// </summary>
    private void SetArm(Transform bone, Quaternion rest, float swingAngle,
        float dropAngle, Vector3 swingAxis, Vector3 pressAxis, Quaternion rootRot)
    {
        if (bone == null) return;
        bone.rotation = Quaternion.AngleAxis(swingAngle, swingAxis)
                      * Quaternion.AngleAxis(dropAngle, pressAxis)
                      * (rootRot * rest);
    }

    /// <summary>Возвращает все кости в позу покоя.</summary>
    private void ResetBones()
    {
        Vector3 axis = transform.right;
        Quaternion rootRot = transform.rotation;
        SetSwing(_leftUpperLeg, _restLeftUp, 0f, axis, rootRot);
        SetSwing(_rightUpperLeg, _restRightUp, 0f, axis, rootRot);
        SetSwing(_leftLowerLeg, _restLeftLow, 0f, axis, rootRot);
        SetSwing(_rightLowerLeg, _restRightLow, 0f, axis, rootRot);
        // Руки в покое — тоже в исходную T-позу: персонаж «потягивается»
        SetSwing(_leftUpperArm, _restLeftArm, 0f, axis, rootRot);
        SetSwing(_rightUpperArm, _restRightArm, 0f, axis, rootRot);
        SetSwing(_leftLowerArm, _restLeftForearm, 0f, axis, rootRot);
        SetSwing(_rightLowerArm, _restRightForearm, 0f, axis, rootRot);
    }

    private Transform FindBone(string name)
    {
        // Ищем кость по точному имени среди всех потомков
        foreach (var t in GetComponentsInChildren<Transform>())
        {
            if (t.name == name) return t;
        }
        return null;
    }

    public void Convert(Entity entity, EntityManager dstManager,
        GameObjectConversionSystem conversionSystem)
    {
        // Только метка: система найдёт сущность, а кости возьмёт с объекта
        dstManager.AddComponent<WalkAnimationTag>(entity);
    }
}
