// Config/GameConfigData.cs
using System;

/// <summary>
/// Данные конфигурации из JSON-файла. Обычный сериализуемый класс,
/// никаких ScriptableObject — требование практики. Поля повторяют
/// GameConfig, чтобы JsonUtility читал файл без сюрпризов.
/// </summary>
[Serializable]
public class GameConfigData
{
    public float PlayerSpeed = 5f;
    public float SprintMultiplier = 2f;
    public float EnemySpeed = 3f;
    public float EnemyDamage = 10f;
    public float EnemyAttackCooldown = 1.5f;
}
