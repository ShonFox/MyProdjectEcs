// Scripts/Perks/PlayerGlowController.cs — новый файл
using System.Collections;
using UnityEngine;

/// <summary>
/// Управление жёлтым свечением персонажа (шейдер CharacterGlow).
/// - при подборе отскока (RicochetPerk) свечение включается автоматически;
/// - кнопка G (и UI-кнопка, если захочешь) переключает свечение вкл/выкл;
/// - яркость меняется плавно, без «щёлканья».
/// Меняем свойство _GlowStrength в материале — шейдер остается один.
/// </summary>
public class PlayerGlowController : MonoBehaviour
{
    [Tooltip("Максимальная яркость свечения (см. слайдер в шейдере).")]
    [SerializeField] private float _glowStrength = 3f;

    [Tooltip("Скорость нарастания/затухания свечения.")]
    [SerializeField] private float _fadeSpeed = 4f;

    [Tooltip("Имя свойства в Shader Graph. Не менять, если делала по инструкции.")]
    [SerializeField] private string _property = "_GlowStrength";

    private Renderer[] _renderers;
    private Material[] _originalMats; // обычные материалы, чтобы вернуть при выключении
    private Material _glowMat;        // материал со свечением
    private float _current;           // текущая яркость 0..glowStrength
    private bool _enabledByUser = true; // состояние кнопки
    private bool _pickedPerk;         // подобрал ли отскок
    private Coroutine _fade;

    private void Awake()
    {
        // Собираем ВСЕ рендереры персонажа (скин + аксессуары),
        // запоминаем их обычные материалы
        _renderers = GetComponentsInChildren<Renderer>();
        _originalMats = new Material[_renderers.Length];
        for (int i = 0; i < _renderers.Length; i++)
            _originalMats[i] = _renderers[i].material;

        // Материал свечения берём по имени из папки — можно и перетащить в инспекторе,
        // так надёжнее; поле _glowMat можно задать вручную
        _glowMat = Resources.Load<Material>("CharacterGlow_Mat");
        if (_glowMat == null)
            Debug.LogWarning("[Glow] Материал CharacterGlow_Mat не найден в Resources. " +
                             "Перетащи его в поле _glowMat в инспекторе или положи в Assets/Resources.");
    }

    /// <summary>
    /// Вызывается при подборе отскока. Включает свечение.
    /// </summary>
    public void OnRicochetPicked()
    {
        _pickedPerk = true;
        Debug.Log("[Glow] Отскок подобран — свечение включается");
        FadeTo(_glowStrength);
    }

    /// <summary>Переключатель: G в игре или UI-кнопка.</summary>
    public void Toggle()
    {
        _enabledByUser = !_enabledByUser;
        Debug.Log($"[Glow] Кнопка: свечение {(_enabledByUser ? "ВКЛ" : "ВЫКЛ")}");

        // Если отскок поднят и пользователь не выключил — светим,
        // иначе гасим
        FadeTo(_pickedPerk && _enabledByUser ? _glowStrength : 0f);
    }

    private void Update()
    {
        if (Input.GetKeyDown(KeyCode.G)) Toggle();
    }

    /// <summary>
    /// Плавно приводит яркость к цели. Пока яркость > 0 — материал свечения
    /// назначен рендерерам; при полном затухании возвращаем обычные.
    /// </summary>
    private void FadeTo(float target)
    {
        if (_fade != null) StopCoroutine(_fade);
        _fade = StartCoroutine(FadeRoutine(target));
    }

    private IEnumerator FadeRoutine(float target)
    {
        // Применяем материал свечения, если ещё не применён
        if (target > 0f)
        {
            for (int i = 0; i < _renderers.Length; i++)
                _renderers[i].material = _glowMat;
        }

        // Плавно ведём яркость к цели
        while (Mathf.Abs(_current - target) > 0.01f)
        {
            _current = Mathf.MoveTowards(_current, target, _fadeSpeed * Time.deltaTime);
            _glowMat.SetFloat(_property, _current);
            yield return null;
        }
        _current = target;
        _glowMat.SetFloat(_property, _current);

        // Полностью потухли — возвращаем обычные материалы
        if (target <= 0f)
        {
            for (int i = 0; i < _renderers.Length; i++)
                _renderers[i].material = _originalMats[i];
        }
    }
}
