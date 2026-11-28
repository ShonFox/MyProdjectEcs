// Systems/EnemyAISystem.cs — полная замена
using Unity.Collections;
using Unity.Entities;
using Unity.Mathematics;
using UnityEngine;
using UnityEngine.AI;

/// <summary>
/// AI врагов (практика 5.6): Utility System + NavMeshAgent.
/// Каждый кадр для каждого врага:
/// 1) считаем ОЦЕНКИ действий (chase — подойти, attack — ударить);
/// 2) выбираем действие с максимальной оценкой;
/// 3) выполняем его: агент идёт к игроку ИЛИ враг стоит и бьёт.
/// ВАЖНО про NavMeshAgent: это обычный Unity-компонент, сущность
/// его не хранит, поэтому из запроса его достать нельзя (Transform —
/// исключение: он встроенный гибридный). Берём его с GameObject'а
/// через GetComponent — как и HealthComponent у игрока.
/// </summary>
public class EnemyAISystem : ComponentSystem
{
    private EntityQuery _aiQuery;     // все враги с мозгом
    private EntityQuery _playerQuery; // игрок (единственный с InputData)

    // Предупреждение про отсутствие NavMeshAgent показываем один раз,
    // иначе оно завалит консоль (врагов много, кадров много)
    private bool _warnedNoAgent;

    protected override void OnCreate()
    {
        _aiQuery = GetEntityQuery(
            ComponentType.ReadOnly<EnemyAIData>(),
            ComponentType.ReadOnly<Transform>());

        // Игрок — единственная сущность с InputData (врагам её никто не вешал)
        _playerQuery = GetEntityQuery(
            ComponentType.ReadOnly<InputData>(),
            ComponentType.ReadOnly<Transform>());
    }

    protected override void OnUpdate()
    {
        // --- НАХОДИМ ИГРОКА ОДИН РАЗ НА КАДР ---
        // Всем врагам нужен один и тот же игрок — глупо искать его в цикле
        Transform player = null;
        HealthComponent playerHealth = null;

        var playerTransforms = _playerQuery.ToComponentArray<Transform>();
        if (playerTransforms.Length > 0)
        {
            player = playerTransforms[0];
            // HealthComponent — MonoBehaviour-компонент (гибрид),
            // поэтому достаём обычным GetComponent с GameObject'а
            playerHealth = player.GetComponent<HealthComponent>();
        }

        // Игрока нет или он без здоровья — врагам не к кому идти и не по кому бить
        if (player == null || playerHealth == null) return;

        float dt = Time.DeltaTime;

        // --- СОБИРАЕМ ДАННЫЕ ВСЕХ ВРАГОВ ---
        // Массивы согласованы по индексу: [i] — один и тот же враг во всех.
        // NavMeshAgent из запроса НЕ достаём (сущность его не хранит) —
        // возьмём ниже с GameObject'а через GetComponent
        var entities = _aiQuery.ToEntityArray(Allocator.TempJob);
        var aiData = _aiQuery.ToComponentDataArray<EnemyAIData>(Allocator.TempJob);
        var transforms = _aiQuery.ToComponentArray<Transform>();

        for (int i = 0; i < entities.Length; i++)
        {
            var ai = aiData[i];
            var tr = transforms[i];

            // NavMeshAgent — обычный Unity-компонент, живёт на GameObject
            var agent = tr.GetComponent<NavMeshAgent>();

            if (agent == null)
            {
                // На враге забыли NavMeshAgent — без него навигации не будет.
                // Не падаем, а честно предупреждаем (один раз) и пропускаем
                if (!_warnedNoAgent)
                {
                    Debug.LogWarning($"[AI] На {tr.name} нет NavMeshAgent — враг не сможет двигаться.");
                    _warnedNoAgent = true;
                }
                continue;
            }

            // Однократная настройка агента из данных компонента
            if (!ai.AgentConfigured)
            {
                agent.speed = ai.ChaseSpeed;                    // скорость бега
                agent.stoppingDistance = ai.AttackRange * 0.9f; // где агент тормозит
                agent.autoBraking = true;                       // плавная остановка
                ai.AgentConfigured = true;
            }

            ai.AttackTimer -= dt; // тикает перезарядка, даже пока враг бежит

            float dist = Vector3.Distance(tr.position, player.position);

            // =====================================================
            // UTILITY SYSTEM: считаем ОЦЕНКУ каждого действия (0..1).
            // Оценка — не «да/нет», а «насколько хочется»: чем выше,
            // тем сильнее враг хочет это действие сейчас.
            // =====================================================

            // ХОЧУ ПОДОЙТИ: тем сильнее, чем дальше от дистанции атаки.
            // saturate прижимает значение к диапазону 0..1
            float chaseScore = dist > ai.AttackRange
                ? math.saturate((dist - ai.AttackRange) / 5f)
                : 0f;

            // ХОЧУ БИТЬ: только если игрок в радиусе.
            // Кулдаун не отменяет желание, но снижает его (0.5) —
            // враг «стоит наготове», а не мечется
            float attackScore = dist <= ai.AttackRange
                ? (ai.AttackTimer <= 0f ? 1f : 0.5f)
                : 0f;

            // Выбираем действие с максимальной оценкой
            if (attackScore >= chaseScore && attackScore > 0f)
                ai.CurrentAction = EnemyAction.Attack;
            else if (chaseScore > 0f)
                ai.CurrentAction = EnemyAction.Chase;
            else
                ai.CurrentAction = EnemyAction.Idle;

            // =====================================================
            // ВЫПОЛНЯЕМ ВЫБРАННОЕ ДЕЙСТВИЕ
            // =====================================================
            switch (ai.CurrentAction)
            {
                case EnemyAction.Chase:
                    // Отдаём агенту точку назначения — пусть сам строит путь
                    // и обходит стены (для этого NavMesh и нужен)
                    agent.isStopped = false;
                    agent.SetDestination(player.position);
                    break;

                case EnemyAction.Attack:
                    // Стоим на месте и бьём
                    agent.isStopped = true;

                    // Поворачиваемся к игроку, чтобы атака «смотрела» на него.
                    // Slerp — плавно, 8 — скорость поворота
                    Vector3 toPlayer = player.position - tr.position;
                    toPlayer.y = 0f;
                    if (toPlayer.sqrMagnitude > 0.001f)
                    {
                        var look = Quaternion.LookRotation(toPlayer);
                        tr.rotation = Quaternion.Slerp(
                            tr.rotation, look, dt * 8f);
                    }

                    // Бьём только когда перезарядка прошла
                    if (ai.AttackTimer <= 0f)
                    {
                        // Тот же механизм, что у зоны урона: минус здоровье игроку
                        playerHealth.ChangeHealth(-ai.AttackDamage);
                        ai.AttackTimer = ai.AttackCooldown;
                    }
                    break;

                case EnemyAction.Idle:
                    // Нечего делать — стоим
                    agent.isStopped = true;
                    break;
            }

            // Записываем обновлённое состояние обратно в компонент
            EntityManager.SetComponentData(entities[i], ai);
        }

        // Возвращаем временные массивы — без Dispose память утекёт
        entities.Dispose();
        aiData.Dispose();
    }
}
