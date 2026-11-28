// Authoring/EnemyAIAuthoring.cs — новый файл
using Unity.Entities;
using UnityEngine;

/// <summary>
/// Вешается на врага (там, где уже есть Health Component и тег Enemy).
/// Переносит настройки AI в компонент EnemyAIData.
/// ВАЖНО: на этом же объекте должен стоять NavMeshAgent (обычный Unity-компонент,
/// Add Component → Nav Mesh Agent). Сам агент мы в сущность не конвертируем —
/// система найдёт его на GameObject'е, как и Transform.
/// </summary>
public class EnemyAIAuthoring : MonoBehaviour, IConvertGameObjectToEntity
{
    [Header("Атака")]
    [Tooltip("С какой дистанции враг атакует, юниты.")]
    [SerializeField] private float _attackRange = 2f;

    [Tooltip("Урон за одну атаку.")]
    [SerializeField] private float _attackDamage = 10f;

    [Tooltip("Пауза между атаками, секунды.")]
    [SerializeField] private float _attackCooldown = 1.5f;

    [Header("Преследование")]
    [Tooltip("Скорость преследования. Записывается в NavMesh Agent при старте.")]
    [SerializeField] private float _chaseSpeed = 3f;

    public void Convert(Entity entity, EntityManager dstManager,
        GameObjectConversionSystem conversionSystem)
    {
        dstManager.AddComponentData(entity, new EnemyAIData
        {
            AttackRange = _attackRange,
            AttackDamage = _attackDamage,
            AttackCooldown = _attackCooldown,
            ChaseSpeed = _chaseSpeed,
            AttackTimer = 0f,          // первая атака доступна сразу
            CurrentAction = EnemyAction.Idle,
            AgentConfigured = false
        });
    }
}
