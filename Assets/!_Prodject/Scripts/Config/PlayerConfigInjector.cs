// Scripts/Config/PlayerConfigInjector.cs — полная замена
using Unity.Collections;
using Unity.Entities;
using UnityEngine;
using UnityEngine.AI;
using TMPro;
using Zenject;

/// <summary>
/// Мостик между миром DI и миром игры. Zenject сам находит этот класс
/// в сцене и зальёт в [Inject]-поле готовый ConfigService.
/// Дальше класс раздаёт настройки тем, кому они нужны:
/// - игроку: PlayerConfigData (далее сработают ConfigApplySystem и ConfigDisplaySystem);
/// - врагам: EnemyAIData и NavMeshAgent напрямую.
/// Кнопка R перечитывает конфиг прямо в Play Mode — меняй значения
/// в ассете и жми R, враги изменятся на глазах.
/// </summary>
public class PlayerConfigInjector : MonoBehaviour
{
    // Zenject сам подставит экземпляр — мы его не создаём
    [Inject] private ConfigService _config;

    private TMP_Text _label;

    private void Start()
    {
        if (_config == null)
        {
            Debug.LogWarning("[DI] ConfigService не пришёл — SceneContext настроен?");
            return;
        }
        ApplyAll();
    }

    private void Update()
    {
        // Живая подстройка: перечитать конфиг по кнопке
        if (Input.GetKeyDown(KeyCode.R)) ApplyAll();
    }

    private void ApplyAll()
    {
        var em = World.DefaultGameObjectInjectionWorld.EntityManager;

        // ===== ИГРОК =====
        var playerQuery = em.CreateEntityQuery(typeof(PlayerConfigData));
        var players = playerQuery.ToEntityArray(Allocator.Temp);
        for (int i = 0; i < players.Length; i++)
        {
            var cfg = em.GetComponentData<PlayerConfigData>(players[i]);
            cfg.Speed = _config.PlayerSpeed;
            cfg.Loaded = true; // «настройки пришли» — цепочка ConfigApply поехала
            em.SetComponentData(players[i], cfg);
        }
        players.Dispose();

        // ===== ВРАГИ =====
        // ВАЖНО: Transform объявлен В ЗАПРОСЕ — иначе ToComponentArray<Transform>()
        // бросит InvalidOperationException («component type was not declared»)
        var enemyQuery = em.CreateEntityQuery(new ComponentType[]
        {
            typeof(EnemyAIData),
            typeof(Transform)
        });
        var enemies = enemyQuery.ToEntityArray(Allocator.Temp);
        var enemyTransforms = enemyQuery.ToComponentArray<Transform>();
        for (int i = 0; i < enemies.Length; i++)
        {
            var ai = em.GetComponentData<EnemyAIData>(enemies[i]);
            ai.AttackDamage = _config.EnemyDamage;
            ai.AttackCooldown = _config.EnemyAttackCooldown;
            ai.ChaseSpeed = _config.EnemySpeed;
            ai.AgentConfigured = false; // AI-система перенастроит агента
            em.SetComponentData(enemies[i], ai);

            // Скорость агента обновим сразу, не дожидаясь кадра
            var agent = enemyTransforms[i].GetComponent<NavMeshAgent>();
            if (agent != null) agent.speed = _config.EnemySpeed;
        }
        int enemyCount = enemies.Length;
        enemies.Dispose();

        // ===== ЭКРАН: сводка сложности, чтобы результат был виден сразу =====
        if (_label == null)
        {
            var labelObject = GameObject.Find("DifficultyLabel");
            if (labelObject != null) _label = labelObject.GetComponent<TMP_Text>();
        }
        if (_label != null)
        {
            _label.text = $"Сложность: игрок {_config.PlayerSpeed}, " +
                          $"враги {_config.EnemySpeed} / урон {_config.EnemyDamage} " +
                          $"(R — применить заново)";
        }

        Debug.Log($"[DI] Применено: игрок {_config.PlayerSpeed}, " +
                  $"враги: скорость {_config.EnemySpeed}, урон {_config.EnemyDamage}, " +
                  $"кулдаун {_config.EnemyAttackCooldown}. Врагов обновлено: {enemyCount}");
    }
}
