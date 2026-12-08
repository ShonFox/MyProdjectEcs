// Combat/DeathRagdoll.cs
using Unity.Entities;
using UnityEngine;

/// <summary>
/// Смерть через рассыпание: спавнит заранее собранный труп-рэгдолл
/// в позе умирающего, копирует позу костей и убивает оригинал.
///
/// Сущность запоминаем сами при конверсии (IConvertGameObjectToEntity) —
/// так не зависим от версии пакета Entities и её API.
/// </summary>
public class DeathRagdoll : MonoBehaviour, IConvertGameObjectToEntity
{
    [Tooltip("Префаб трупа-рэгдолла (собран через Ragdoll Builder).")]
    [SerializeField] private GameObject _ragdollPrefab;

    [Tooltip("Сколько секунд труп валяется, прежде чем исчезнуть.")]
    [SerializeField] private float _corpseLifetime = 5f;

    // Сущность этого объекта, захваченная при конверсии сцены
    private Entity _entity = Entity.Null;

    public void Convert(Entity entity, EntityManager dstManager,
        GameObjectConversionSystem conversionSystem)
    {
        _entity = entity;
    }

    /// <summary>
    /// Вызывается HealthComponent'ом при обнулении HP.
    /// </summary>
    public void Die()
    {
        if (_ragdollPrefab != null)
        {
            var corpse = Instantiate(_ragdollPrefab,
                transform.position, transform.rotation);
            CopyPoseTo(corpse);
            Destroy(corpse, _corpseLifetime);
        }

        // Убиваем ECS-сущность ПЕРЕД уничтожением GameObject:
        // иначе системы успеют ещё раз обратиться к мёртвому Transform
        DestroyLinkedEntity();

        // Оригинал уходит сразу — труп его заменяет
        Destroy(gameObject);
    }

    private void DestroyLinkedEntity()
    {
        var world = World.DefaultGameObjectInjectionWorld;
        if (world == null) return;

        var manager = world.EntityManager;
        if (_entity == Entity.Null || !manager.Exists(_entity)) return;

        manager.DestroyEntity(_entity);
    }

    /// <summary>Копирует мировые позы костей умирающего в труп.</summary>
    private void CopyPoseTo(GameObject corpse)
    {
        foreach (var bone in GetComponentsInChildren<Transform>())
        {
            var copy = FindDeep(corpse.transform, bone.name);
            if (copy == null) continue;

            copy.position = bone.position;
            copy.rotation = bone.rotation;
        }
    }

    private static Transform FindDeep(Transform root, string name)
    {
        if (root.name == name) return root;
        foreach (Transform child in root)
        {
            var found = FindDeep(child, name);
            if (found != null) return found;
        }
        return null;
    }
}
