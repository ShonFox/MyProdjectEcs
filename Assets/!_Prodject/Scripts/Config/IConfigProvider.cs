// Scripts/Config/IConfigProvider.cs
/// <summary>
/// Договор «кто умеет отдать настройки игры». Все потребители
/// знают только про этот интерфейс — реализации меняются свободно.
/// Это паттерн Strategy: за одним разъёмом могут прятаться разные
/// источники настроек.
/// </summary>
public interface IConfigProvider
{
    float GetPlayerSpeed();
    float GetSprintMultiplier();
    float GetEnemySpeed();
    float GetEnemyDamage();
    float GetEnemyAttackCooldown();
}
