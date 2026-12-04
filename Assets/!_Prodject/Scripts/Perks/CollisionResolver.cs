// Scripts/CollisionResolver.cs — новый файл
using UnityEngine;

/// <summary>
/// Расталкиватель капсулы игрока из геометрии. Нужен потому, что
/// Transform персонажа двигает ECS-система напрямую, а кинематический
/// Rigidbody физику игнорирует. Компонент после каждого кадра находит
/// пересечения капсулы со статичной геометрией и выталкивает наружу
/// по кратчайшему пути. Работает вместе с AutoStairs: тот поднимает
/// на ступени, этот не даёт пройти сквозь стену.
/// </summary>
[RequireComponent(typeof(CapsuleCollider))]
public class CollisionResolver : MonoBehaviour
{
    [Tooltip("С чем сталкиваемся. Все слои, кроме слоя игрока.")]
    [SerializeField] private LayerMask _obstacles = ~0;

    [Tooltip("Запас, чтобы капсула не «дрожала» на поверхности.")]
    [SerializeField] private float _skin = 0.01f;

    [Tooltip("Максимальное выталкивание за кадр — защита от телепортов.")]
    [SerializeField] private float _maxPush = 1.5f;

    private CapsuleCollider _capsule;

    private void Awake()
    {
        _capsule = GetComponent<CapsuleCollider>();
    }

    private void LateUpdate()
    {
        if (_capsule == null) return;

        var t = transform;

        // Два центра сфер капсулы: сверху и снизу (ось Y по умолчанию)
        Vector3 axis = t.up;
        Vector3 center = t.TransformPoint(_capsule.center);
        float half = Mathf.Max(_capsule.height * 0.5f - _capsule.radius, 0f);
        Vector3 p1 = center + axis * half;
        Vector3 p2 = center - axis * half;

        var overlaps = Physics.OverlapCapsule(p1, p2, _capsule.radius,
            _obstacles, QueryTriggerInteraction.Ignore);

        Vector3 totalPush = Vector3.zero;
        for (int i = 0; i < overlaps.Length; i++)
        {
            Collider other = overlaps[i];
            if (other == _capsule) continue; // себя не расталкиваем

            if (Physics.ComputePenetration(
                    _capsule, t.position, t.rotation,
                    other, other.transform.position, other.transform.rotation,
                    out Vector3 dir, out float dist))
            {
                totalPush += dir * dist;
            }
        }

        // Сдвигаемся ровно на выталкивание + запас, чтобы не залипать
        if (totalPush.sqrMagnitude > 0.0001f)
        {
            if (totalPush.magnitude > _maxPush) totalPush = totalPush.normalized * _maxPush;
            t.position += totalPush + totalPush.normalized * _skin;
        }
    }
}
