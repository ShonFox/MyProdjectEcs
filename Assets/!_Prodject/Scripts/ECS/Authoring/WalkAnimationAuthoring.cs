// Authoring/WalkAnimationAuthoring.cs — полная замена
using System;
using Unity.Entities;
using UnityEngine;

/// <summary>
/// Процедурная анимация ходьбы: ноги и руки машут синусоидой, когда
/// персонаж реально двигается (скорость считаем по смещению).
///
/// ГЛАВНОЕ НОВОЕ: руки прописываются ПОСЛЕ аниматора. Порядок кадра:
/// Update (наш скрипт) -> аниматор перезаписывает кости -> LateUpdate.
/// Мы кэшируем рассчитанные повороты костей рук и повторно применяем
/// их в LateUpdate — поверх всего, что написал аниматор. Пока играет
/// каст (IsCasting), LateUpdate руки не трогает, ими владеет клип.
/// Каст кончился — скрипт снова последний, и руки машут при ходьбе,
/// что бы ни происходило в аниматоре.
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
    [Tooltip("Насколько прижать руки к корпусу из T-позы, градусы.")]
    [SerializeField] private float _armDrop = 65f;

    [Tooltip("Размах маха руки, градусы. Обычно меньше, чем у ног.")]
    [SerializeField] private float _armSwing = 20f;

    [Tooltip("Сгиб локтя, градусы. 0 — руки палками, 30-40 — живой бег.")]
    [SerializeField] private float _elbowBend = 30f;

    [Header("Общее")]
    [Tooltip("Скорость появления/затухания анимации при старте/остановке.")]
    [SerializeField] private float _blendSpeed = 6f;

    [Header("Знаки (подбираются в Play Mode, потом переносятся в редактор)")]
    [SerializeField] private float _leftSign = 1f;
    [SerializeField] private float _rightSign = 1f;
    [SerializeField] private float _leftArmSign = 1f;
    [SerializeField] private float _rightArmSign = 1f;

    [Header("Каст")]
    [Tooltip("Способность стрельбы этого персонажа. Пока у неё IsCasting = true, " +
             "скрипт не трогает кости рук — ими управляет анимация каста.")]
    [SerializeField] private ShootAbility _shootAbility;

    // Кости рук одним массивом: [0] левое плечо, [1] правое плечо,
    // [2] левое предплечье, [3] правое предплечье
    private Transform[] _armBones;

    // Последние рассчитанные мировые повороты костей рук.
    // LateUpdate повторно применяет их ПОСЛЕ аниматора
    private Quaternion?[] _armCache;

    private bool _wasCastingPrev;

    // --- Позы покоя костей, запомненные в Awake ---
    private Quaternion _restLeftUp;
    private Quaternion _restRightUp;
    private Quaternion _restLeftLow;
    private Quaternion _restRightLow;
    private Quaternion _restLeftArm;
    private Quaternion _restRightArm;
    private Quaternion _restLeftForearm;
    private Quaternion _restRightForearm;

    // --- Состояние анимации ---
    private float _phase;
    private float _weight;
    private Vector3 _lastPosition;
    private bool _wasAnimating;

    private void Awake()
    {
        _lastPosition = transform.position;

        // Автопоиск костей по именам — если не перетащил вручную
        _leftUpperLeg = _leftUpperLeg ? _leftUpperLeg : FindBone("Left_UpperLeg");
        _rightUpperLeg = _rightUpperLeg ? _rightUpperLeg : FindBone("Right_UpperLeg");
        _leftLowerLeg = _leftLowerLeg ? _leftLowerLeg : FindBone("Left_LowerLeg");
        _rightLowerLeg = _rightLowerLeg ? _rightLowerLeg : FindBone("Right_LowerLeg");
        _leftUpperArm = _leftUpperArm ? _leftUpperArm : FindBone("Left_UpperArm");
        _rightUpperArm = _rightUpperArm ? _rightUpperArm : FindBone("Right_UpperArm");
        _leftLowerArm = _leftLowerArm ? _leftLowerArm : FindBone("Left_LowerArm");
        _rightLowerArm = _rightLowerArm ? _rightLowerArm : FindBone("Right_LowerArm");

        // Запоминаем позу покоя каждой кости относительно корня персонажа
        if (_leftUpperLeg != null) _restLeftUp = RelToRoot(_leftUpperLeg);
        if (_rightUpperLeg != null) _restRightUp = RelToRoot(_rightUpperLeg);
        if (_leftLowerLeg != null) _restLeftLow = RelToRoot(_leftLowerLeg);
        if (_rightLowerLeg != null) _restRightLow = RelToRoot(_rightLowerLeg);
        if (_leftUpperArm != null) _restLeftArm = RelToRoot(_leftUpperArm);
        if (_rightUpperArm != null) _restRightArm = RelToRoot(_rightUpperArm);
        if (_leftLowerArm != null) _restLeftForearm = RelToRoot(_leftLowerArm);
        if (_rightLowerArm != null) _restRightForearm = RelToRoot(_rightLowerArm);

        // Массив костей рук и кэш поворотов для LateUpdate
        _armBones = new[] { _leftUpperArm, _rightUpperArm, _leftLowerArm, _rightLowerArm };
        _armCache = new Quaternion?[4];

        // Способность стрельбы: она сообщает, когда руки заняты кастом
        _shootAbility = _shootAbility ? _shootAbility
            : GetComponentInParent<ShootAbility>();
        if (_shootAbility == null)
            _shootAbility = GetComponentInChildren<ShootAbility>();

        Debug.Log($"[Anim] Ноги: L={(_leftUpperLeg != null)}/{(_leftLowerLeg != null)}, " +
                  $"R={(_rightUpperLeg != null)}/{(_rightLowerLeg != null)}; " +
                  $"Руки: L={(_leftUpperArm != null)}/{(_leftLowerArm != null)}, " +
                  $"R={(_rightUpperArm != null)}/{(_rightLowerArm != null)}; " +
                  $"Стрельба: {(_shootAbility != null ? "найдена" : "НЕТ — кэш рук не заведётся")}");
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
            _phase += dt * _frequency * Mathf.Clamp(speed / 5f, 0.5f, 3f);
        }

        // Плавно наращиваем/гасим анимацию
        _weight = Mathf.MoveTowards(_weight, moving ? 1f : 0f, dt * _blendSpeed);

        if (_weight <= 0.001f)
        {
            if (_wasAnimating) ResetBones();
            _wasAnimating = false;
            return;
        }
        _wasAnimating = true;

        // Оси ПЕРСОНАЖА в мировых координатах
        Vector3 swingAxis = transform.right;
        Vector3 pressAxis = transform.forward;
        Quaternion rootRot = transform.rotation;

        // Основная волна шага: от -1 до 1 и обратно
        float a = Mathf.Sin(_phase * 2f * Mathf.PI);

        // ===== НОГИ: в противофазе — работают всегда, даже в касте =====
        float thighL = -_legSwing * a * _weight * _leftSign;
        float thighR = _legSwing * a * _weight * _rightSign;

        SetSwing(_leftUpperLeg, _restLeftUp, thighL, swingAxis, rootRot);
        SetSwing(_rightUpperLeg, _restRightUp, thighR, swingAxis, rootRot);

        float kneeL = thighL + _kneeBend * (0.5f - 0.5f * a) * _weight * _leftSign;
        float kneeR = thighR + _kneeBend * (0.5f + 0.5f * a) * _weight * _rightSign;

        SetSwing(_leftLowerLeg, _restLeftLow, kneeL, swingAxis, rootRot);
        SetSwing(_rightLowerLeg, _restRightLow, kneeR, swingAxis, rootRot);

        // ===== РУКИ: во время каста их ведёт аниматор, не мешаем =====
        if (_shootAbility != null && _shootAbility.IsCasting) return;

        float dropL = _armDrop * _weight;
        float dropR = -_armDrop * _weight;

        float armL = -_armSwing * -a * _weight * _leftArmSign;
        float armR = -_armSwing * a * _weight * _rightArmSign;

        SetArm(_leftUpperArm, _restLeftArm, armL, dropL, swingAxis, pressAxis, rootRot, 0);
        SetArm(_rightUpperArm, _restRightArm, armR, dropR, swingAxis, pressAxis, rootRot, 1);

        float elbowL = armL + _elbowBend * (0.5f + 0.5f * a) * _weight * _leftArmSign;
        float elbowR = armR + _elbowBend * (0.5f - 0.5f * a) * _weight * _rightArmSign;

        SetArm(_leftLowerArm, _restLeftForearm, elbowL, dropL, swingAxis, pressAxis, rootRot, 2);
        SetArm(_rightLowerArm, _restRightForearm, elbowR, dropR, swingAxis, pressAxis, rootRot, 3);
    }

    /// <summary>
    /// Поздний ход: аниматор уже отработал в этом кадре — переписываем
    /// руки своим последним рассчитанным поворотом. Пока каст играет,
    /// руки не трогаем, ими владеет клип.
    /// </summary>
    private void LateUpdate()
    {
        bool casting = _shootAbility != null && _shootAbility.IsCasting;

        if (casting)
        {
            _wasCastingPrev = true;
            return;
        }

        if (_wasCastingPrev)
        {
            _wasCastingPrev = false;
            Debug.Log("[Anim] Каст закончен — руки снова под управлением скрипта ходьбы");
        }

        if (_armCache == null || _armBones == null) return;

        for (int i = 0; i < _armBones.Length; i++)
        {
            if (_armBones[i] != null && _armCache[i].HasValue)
                _armBones[i].rotation = _armCache[i].Value;
        }
    }

    private void SetSwing(Transform bone, Quaternion rest, float angle,
        Vector3 axis, Quaternion rootRot)
    {
        if (bone == null) return;
        bone.rotation = Quaternion.AngleAxis(angle, axis) * (rootRot * rest);
    }

    /// <summary>
    /// Ставит кость руки в позу «покой + прижатие + мах» и запоминает
    /// результат в кэш для LateUpdate. cacheIndex: 0..3 или -1 — без кэша.
    /// </summary>
    private void SetArm(Transform bone, Quaternion rest, float swingAngle,
        float dropAngle, Vector3 swingAxis, Vector3 pressAxis, Quaternion rootRot,
        int cacheIndex)
    {
        if (bone == null) return;
        bone.rotation = Quaternion.AngleAxis(swingAngle, swingAxis)
                      * Quaternion.AngleAxis(dropAngle, pressAxis)
                      * (rootRot * rest);
        if (cacheIndex >= 0 && _armCache != null)
            _armCache[cacheIndex] = bone.rotation;
    }

    /// <summary>Возвращает кости в позу покоя.</summary>
    private void ResetBones()
    {
        Vector3 axis = transform.right;
        Vector3 press = transform.forward;
        Quaternion rootRot = transform.rotation;

        SetSwing(_leftUpperLeg, _restLeftUp, 0f, axis, rootRot);
        SetSwing(_rightUpperLeg, _restRightUp, 0f, axis, rootRot);
        SetSwing(_leftLowerLeg, _restLeftLow, 0f, axis, rootRot);
        SetSwing(_rightLowerLeg, _restRightLow, 0f, axis, rootRot);

        // Руки в покой — и кэш тоже, чтобы LateUpdate держал именно покой
        SetArm(_leftUpperArm, _restLeftArm, 0f, 0f, axis, press, rootRot, 0);
        SetArm(_rightUpperArm, _restRightArm, 0f, 0f, axis, press, rootRot, 1);
        SetArm(_leftLowerArm, _restLeftForearm, 0f, 0f, axis, press, rootRot, 2);
        SetArm(_rightLowerArm, _restRightForearm, 0f, 0f, axis, press, rootRot, 3);
    }

    private Transform FindBone(string name)
    {
        foreach (var t in GetComponentsInChildren<Transform>())
        {
            if (t.name == name) return t;
        }
        return null;
    }

    public void Convert(Entity entity, EntityManager dstManager,
        GameObjectConversionSystem conversionSystem)
    {
        dstManager.AddComponent<WalkAnimationTag>(entity);
    }
}
