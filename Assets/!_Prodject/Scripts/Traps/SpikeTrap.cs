// Traps/SpikeTrap.cs
using DG.Tweening;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Ловушка-шипы: из плиты зацикленно выстреливают шипы.
/// В момент вылета все, кто стоит на плите, получают урон
/// через HealthComponent. Кого бить — решают теги, как и
/// в остальном проекте. Шипы — только визуал: коллайдеры им
/// не нужны, урон наносит проверка зоны OverlapBox.
/// </summary>
public class SpikeTrap : MonoBehaviour
{
    [Header("Шипы")]
    [Tooltip("Родитель, в детях которого стоят шипы.")]
    [SerializeField] private Transform _spikesRoot;

    [Tooltip("На сколько метров шип выезжает из плиты.")]
    [SerializeField] private float _spikeTravel = 0.6f;

    [Tooltip("Время вылета шипов, сек. Маленькое = резкий удар.")]
    [SerializeField] private float _popDuration = 0.1f;

    [Tooltip("Сколько шипы стоят вытянутыми, сек.")]
    [SerializeField] private float _holdTime = 0.8f;

    [Tooltip("Время убирания шипов, сек.")]
    [SerializeField] private float _retractDuration = 0.5f;

    [Tooltip("Пауза между циклами, сек.")]
    [SerializeField] private float _idleTime = 1.5f;

    [Header("Урон")]
    [SerializeField] private float _damage = 20f;

    [Tooltip("Кому наносится урон по тегу. Можно перечислить несколько: Player, Enemy.")]
    [SerializeField] private string[] _targetTags = { "Player", "Enemy" };

    [Tooltip("Половина ширины зоны урона над плитой, метры.")]
    [SerializeField] private float _hitHalfExtent = 1.1f;

    private readonly List<Transform> _spikes = new List<Transform>();
    private readonly List<float> _shownLocalY = new List<float>();
    private Sequence _cycle;

    private void Awake()
    {
        // Шипы — дети _spikesRoot, запоминаем их показанное положение
        foreach (Transform spike in _spikesRoot)
        {
            _spikes.Add(spike);
            _shownLocalY.Add(spike.localPosition.y);
            // Стартовое состояние — спрятаны в плите
            spike.localPosition = new Vector3(
                spike.localPosition.x,
                spike.localPosition.y - _spikeTravel,
                spike.localPosition.z);
        }
    }

    private void Start()
    {
        _cycle = DOTween.Sequence()
            .AppendInterval(_idleTime)
            // Вылет: резкий, чуть «отскакивающий» наверх
            .Append(AnimateSpikes(up: true, _popDuration, Ease.OutQuad))
            .AppendCallback(Smash) // урон в момент, когда шипы вышли
            .AppendInterval(_holdTime)
            // Убираются медленнее — виднее момент опасности
            .Append(AnimateSpikes(up: false, _retractDuration, Ease.InOutSine))
            .SetLoops(-1);
    }

    /// <summary>Параллельно двигает все шипы вверх или вниз.</summary>
    private Tween AnimateSpikes(bool up, float duration, Ease ease)
    {
        var parallel = DOTween.Sequence();

        for (int i = 0; i < _spikes.Count; i++)
        {
            float targetY = up ? _shownLocalY[i] : _shownLocalY[i] - _spikeTravel;

            parallel.Join(_spikes[i].DOLocalMoveY(targetY, duration).SetEase(ease));
        }
        return parallel;
    }

    /// <summary>Урон всем с нужными тегами в зоне шипов в момент вылета.</summary>
    private void Smash()
    {
        // Зона: куб над плитой высотой в вылет шипов
        var center = transform.position + Vector3.up * (_spikeTravel * 0.5f);
        var halfExtent = new Vector3(_hitHalfExtent, _spikeTravel * 0.5f, _hitHalfExtent);

        // В маске передаём everything: фильтруем не слоями, а тегами.
        // OverlapBox с маской All всё равно не найдёт триггеры и выключенные объекты
        var hits = Physics.OverlapBox(center, halfExtent, Quaternion.identity, ~0);

        foreach (var hit in hits)
        {
            // Поднимаемся от коллайдера к корню персонажа:
            // коллайдер может висеть на кости, а тег и HealthComponent — на корне
            var target = hit.attachedRigidbody != null
                ? hit.attachedRigidbody.gameObject
                : hit.gameObject;

            // СВЕТОФОР: покажет, кого ловушка нашла в момент удара
            Debug.Log($"[SpikeTrap] зона задела {target.name}, тег {target.tag}", this);

            if (!HasAnyTag(target)) continue;

            var health = target.GetComponentInParent<HealthComponent>();
            if (health != null)
                health.ChangeHealth(-_damage);
        }
    }

    private bool HasAnyTag(GameObject target)
    {
        foreach (var tag in _targetTags)
            if (target.CompareTag(tag)) return true;
        return false;
    }

    private void OnDisable()
    {
        _cycle?.Kill();
    }

    // Подсветка зоны урона в редакторе — для настройки вслепую
    private void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.red;
        var center = transform.position + Vector3.up * (_spikeTravel * 0.5f);
        var halfExtent = new Vector3(_hitHalfExtent, _spikeTravel * 0.5f, _hitHalfExtent);
        Gizmos.DrawWireCube(center, halfExtent * 2f);
    }
}
