// Components/EnemyAIData.cs — новый файл
using Unity.Entities;

/// <summary>
/// Действия, между которыми выбирает AI. Новые действия добавляем сюда,
/// а в системе — формулу оценки. Данные (как далеко, как больно) — в инспекторе.
/// </summary>
public enum EnemyAction : byte
{
    Idle,   // стоит (нет игрока или нечего делать)
    Chase,  // подходит к игроку
    Attack  // атакует, стоя на месте
}

/// <summary>
/// Мозг врага: настройки + текущее состояние.
/// Настройки заполняет авторинг из инспектора, состояние меняет AI-система.
/// </summary>
public struct EnemyAIData : IComponentData
{
    /// <summary>С какой дистанции враг может атаковать, юниты.</summary>
    public float AttackRange;

    /// <summary>Сколько здоровья снимает за одну атаку.</summary>
    public float AttackDamage;

    /// <summary>Пауза между атаками, секунды.</summary>
    public float AttackCooldown;

    /// <summary>Скорость преследования. Система запишет её в NavMeshAgent.</summary>
    public float ChaseSpeed;

    /// <summary>Сколько секунд осталось до следующей атаки. Тикает каждый кадр.</summary>
    public float AttackTimer;

    /// <summary>Какое действие выбрано прямо сейчас. Решает Utility System.</summary>
    public EnemyAction CurrentAction;

    /// <summary>Система уже перенесла настройки в NavMeshAgent? Однократная настройка.</summary>
    public bool AgentConfigured;
}
