// Scripts/Config/GameConfig.cs
using UnityEngine;

/// <summary>
/// Ассет с настройками игры. Геймдизайнер создаёт его в Project
/// (ПКМ → Create → Game → Game Config) и правит прямо в редакторе,
/// не трогая код. Это «чертёж настроек», а не сами настройки.
/// Здесь и параметры игрока, и параметры врагов — а куда цифры
/// попадут в игре, решает инсталлер, а не сам ассет.
/// </summary>
[CreateAssetMenu(fileName = "GameConfig", menuName = "Game/Game Config")]
public class GameConfig : ScriptableObject
{
    [Header("Игрок")]
    [Tooltip("Базовая скорость игрока.")]
    public float PlayerSpeed = 5f;

    [Tooltip("Множитель спринта.")]
    public float SprintMultiplier = 2f;

    [Header("Враги")]
    [Tooltip("Скорость преследования врага.")]
    public float EnemySpeed = 3f;

    [Tooltip("Урон одной атаки врага.")]
    public float EnemyDamage = 10f;

    [Tooltip("Пауза между атаками врага, секунды.")]
    public float EnemyAttackCooldown = 1.5f;

    private void OnEnable()
    {
        // Страховка от «пустых» ассетов: нулевые значения — источник загадок
        if (PlayerSpeed <= 0f) PlayerSpeed = 5f;
        if (SprintMultiplier <= 0f) SprintMultiplier = 2f;
        if (EnemySpeed <= 0f) EnemySpeed = 3f;
        if (EnemyDamage <= 0f) EnemyDamage = 10f;
        if (EnemyAttackCooldown <= 0f) EnemyAttackCooldown = 1.5f;
    }
}
