// Systems/WalkAnimationSystem.cs
using Unity.Entities;
using UnityEngine;

/// <summary>
/// Находит всех персонажей с анимацией ходьбы и просит их «поанимироваться».
/// Сама математика — в WalkAnimationAuthoring.Animate: там ссылки на кости
/// и состояние шага. Система лишь оркеструет: нашёл — вызвал.
/// Работает и для игрока, и для врагов — метка одна на всех.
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
            // Логика анимации — MonoBehaviour на том же объекте
            var anim = transforms[i].GetComponent<WalkAnimationAuthoring>();
            if (anim != null) anim.Animate(dt);
        }
    }
}
