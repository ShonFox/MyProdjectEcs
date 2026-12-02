// Scripts/Config/DummyConfigProvider.cs
/// <summary>
/// Dummy-провайдер: все параметры прописаны прямо в коде.
/// Смысл: источник, который НЕ зависит ни от ассетов, ни от файлов,
/// ни от сети. Идеален для тестов — тест может создать ConfigService
/// с ним без единого Unity-объекта.
/// </summary>
public class DummyConfigProvider : IConfigProvider
{
    // Значения «лёгкой сложности» — можно смело править под себя
    public float GetPlayerSpeed() => 8f;
    public float GetSprintMultiplier() => 2f;
    public float GetEnemySpeed() => 2.5f;
    public float GetEnemyDamage() => 5f;
    public float GetEnemyAttackCooldown() => 2f;
}
