// Systems/WalkAnimationSystem.cs
using Unity.Entities;
using UnityEngine;

/// <summary>
/// Ќаходит всех персонажей с анимацией ходьбы и просит их Ђпоанимироватьс€ї.
/// —ама математика Ч в WalkAnimationAuthoring.Animate: там ссылки на кости
/// и состо€ние шага. —истема лишь оркеструет: нашЄл Ч вызвал.
/// –аботает и дл€ игрока, и дл€ врагов Ч метка одна на всех.
///
/// —“–ј’ќ¬ ј: если персонаж только что погиб, его GameObject уничтожаетс€
/// в конце кадра, а сущность в запросе ещЄ числитс€ Ч еЄ Transform в этот
/// момент уже null. Ѕез проверки система падает с
/// MissingReferenceException каждый кадр между смертью и удалением сущности.
/// </summary>
public class WalkAnimationSystem : ComponentSystem
{
    private EntityQuery _query;

    protected override void OnCreate()
    {
        _query = GetEntityQuery(
            ComponentType.ReadOnly<WalkAnimationTag>(),
            ComponentType.ReadOnly<Transform>());
    }

    protected override void OnUpdate()
    {
        float dt = Time.DeltaTime;

        var transforms = _query.ToComponentArray<Transform>();
        for (int i = 0; i < transforms.Length; i++)
        {
            // ќбъект уничтожен, а сущность ещЄ в запросе Ч пропускаем
            if (transforms[i] == null) continue;

            // Ћогика анимации Ч MonoBehaviour на том же объекте
            var anim = transforms[i].GetComponent<WalkAnimationAuthoring>();
            if (anim != null) anim.Animate(dt);
        }
    }
}
