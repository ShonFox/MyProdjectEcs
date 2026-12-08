// Traps/CrushTrap.cs
using DG.Tweening;
using UnityEngine;

/// <summary>
/// Ловушка-пресс: тяжёлый блок зацикленно поднимается, замирает наверху
/// и обрушивается вниз. В момент удара по зоне под блоком определяется,
/// кто там стоит, и всем найденным наносится урон через HealthComponent.
///
/// Ловушка — обычный MonoBehaviour: она не двигается, не нуждается
/// в системах и её удобнее настраивать прямо в сцене/префабе.
/// </summary>
public class CrushTrap : MonoBehaviour
{
    [Header("Анимация блока")]
    [Tooltip("Сам блок, который двигается (дочерний объект).")]
    [SerializeField] private Transform _block;

    [Tooltip("Насколько высоко поднимается блок, в метрах.")]
    [SerializeField] private float _upHeight = 3f;

    [Tooltip("Длительность подъёма, сек.")]
    [SerializeField] private float _upDuration = 1.2f;

    [Tooltip("Пауза наверху (предупреждение игроку — успей уйти), сек.")]
    [SerializeField] private float _topPause = 0.4f;

    [Tooltip("Длительность падения, сек. Маленькое значение = резкий удар.")]
    [SerializeField] private float _slamDuration = 0.12f;

    [Tooltip("Пауза внизу, сек.")]
    [SerializeField] private float _bottomPause = 0.6f;

    [Header("Урон")]
    [SerializeField] private float _damage = 25f;

    [Tooltip("Половина размера зоны удара под блоком, метры.")]
    [SerializeField] private float _hitHalfExtent = 1.2f;

    [Tooltip("Слои, которым ловушка наносит урон (поставь Player, Enemy).")]
    [SerializeField] private LayerMask _hitMask;

    private Vector3 _blockHome;   // исходная позиция блока
    private Sequence _cycleTween; // зацикленная анимация

    private void Awake()
    {
        _blockHome = _block.position;
    }

    private void Start()
    {
        // Одна последовательность и есть вся анимация ловушки:
        // подъём — пауза — резкий удар — урон — пауза. Минус один
        // в SetLoops = бесконечный цикл.
        _cycleTween = DOTween.Sequence()
            .Append(_block.DOMoveY(_blockHome.y + _upHeight, _upDuration)
                .SetEase(Ease.InOutSine))
            .AppendInterval(_topPause)
            .Append(_block.DOMoveY(_blockHome.y, _slamDuration)
                .SetEase(Ease.InQuad)) // ускоряющееся падение = тяжесть блока
            .AppendCallback(Smash)     // урон ровно в момент удара
            .AppendInterval(_bottomPause)
            .SetLoops(-1);
    }

    /// <summary>Наносит урон всем, кто оказался под блоком в момент удара.</summary>
    private void Smash()
    {
        // Зона удара: куб под нижней гранью блока
        var center = _block.position + Vector3.down * (_hitHalfExtent * 0.5f);

        var hits = Physics.OverlapBox(
            center,
            Vector3.one * _hitHalfExtent,
            Quaternion.identity,
            _hitMask);

        foreach (var hit in hits)
        {
            // Коллайдер может быть на кости или дочернем объекте,
            // а HealthComponent — на корне. Поднимаемся к нему.
            var health = hit.GetComponentInParent<HealthComponent>();
            if (health != null)
                health.ChangeHealth(-_damage);
        }
    }

    private void OnDisable()
    {
        // При выключении ловушки останавливаем анимацию,
        // чтобы она не продолжала двигать объект в фоне
        _cycleTween?.Kill();
    }

    // Визуализация зоны удара в редакторе — чтобы настроить вслепую
    private void OnDrawGizmosSelected()
    {
        var target = _block != null ? _block : transform;
        Gizmos.color = Color.red;
        Gizmos.DrawWireCube(
            target.position + Vector3.down * (_hitHalfExtent * 0.5f),
            Vector3.one * _hitHalfExtent * 2f);
    }
}
