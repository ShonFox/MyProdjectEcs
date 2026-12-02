// Scripts/Config/ScriptableObjectConfigProvider.cs
using UnityEngine;

/// <summary>
/// Провайдер, читающий настройки из ScriptableObject-ассета.
/// Именно этот вариант мы обычно вешаем в билд.
/// Зависимость (ассет) приходит снаружи через конструктор —
/// провайдер только читает, ничего не ищет и не создаёт сам.
/// </summary>
public class ScriptableObjectConfigProvider : IConfigProvider
{
    private readonly GameConfig _config;

    public ScriptableObjectConfigProvider(GameConfig config)
    {
        _config = config;
    }

    public float GetPlayerSpeed() => _config != null ? _config.PlayerSpeed : 5f;
    public float GetSprintMultiplier() => _config != null ? _config.SprintMultiplier : 2f;
    public float GetEnemySpeed() => _config != null ? _config.EnemySpeed : 3f;
    public float GetEnemyDamage() => _config != null ? _config.EnemyDamage : 10f;
    public float GetEnemyAttackCooldown() => _config != null ? _config.EnemyAttackCooldown : 1.5f;
}
