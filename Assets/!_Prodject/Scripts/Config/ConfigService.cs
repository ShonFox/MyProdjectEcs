// Scripts/Config/ConfigService.cs
using UnityEngine;

/// <summary>
/// Сервис настроек — класс, который практика просит сделать инъектируемым.
/// Он не знает, откуда берутся настройки: конструктор получает
/// IConfigProvider, и всё. Подменить источник — значит поменять
/// одну строку в инсталлере, а не переписывать сервис.
/// </summary>
public class ConfigService
{
    private readonly IConfigProvider _provider;

    public ConfigService(IConfigProvider provider)
    {
        _provider = provider;
        // Подпись, чья реализация работает — видно в консоли сразу
        Debug.Log($"[DI] ConfigService получил провайдера: {provider.GetType().Name}");
    }

    // Игрок
    public float PlayerSpeed => _provider.GetPlayerSpeed();
    public float SprintMultiplier => _provider.GetSprintMultiplier();

    // Враги
    public float EnemySpeed => _provider.GetEnemySpeed();
    public float EnemyDamage => _provider.GetEnemyDamage();
    public float EnemyAttackCooldown => _provider.GetEnemyAttackCooldown();
}
