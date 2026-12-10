// Config/FileConfigProvider.cs
using System;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.Networking;

/// <summary>
/// Провайдер, читающий настройки из JSON-файла в StreamingAssets.
/// Тот же разъём IConfigProvider, что у остальных реализаций —
/// потребители не меняются.
///
/// Асинхронность: загрузка идёт через UnityWebRequest и Task.Yield —
/// каждый кадр ожидания возвращается игре, фриза при старте нет.
/// Пока файл не дочитан, провайдер отдаёт значения по умолчанию.
/// </summary>
public class FileConfigProvider : IConfigProvider
{
    private GameConfigData _data = new GameConfigData(); // дефолты до загрузки

    public bool IsReady { get; private set; }

    /// <summary>Срабатывает один раз, когда конфиг прочитан.</summary>
    public event Action Loaded;

    public async Task LoadAsync(string url)
    {
        Debug.Log($"[Config] читаю файл: {url}");

        using (var request = UnityWebRequest.Get(url))
        {
            var operation = request.SendWebRequest();

            // Ожидание без блокировки: каждый кадр — уступаем игре
            while (!operation.isDone)
                await Task.Yield();

            // Новый API вместо устаревших isNetworkError/isHttpError (CS0618)
            if (request.result != UnityWebRequest.Result.Success)
            {
                Debug.LogError($"[Config] файл не прочитан: {request.error}. " +
                               "Игра живёт на значениях по умолчанию.");
                return;
            }

            var parsed = JsonUtility.FromJson<GameConfigData>(
                request.downloadHandler.text);

            if (parsed != null)
                _data = parsed;

            IsReady = true;
            Debug.Log("[Config] файл применён: " +
                      $"PlayerSpeed={_data.PlayerSpeed}, EnemyDamage={_data.EnemyDamage}");

            Loaded?.Invoke();
        }
    }

    // Геттеры никогда не возвращают нули: до загрузки — дефолты, после — файл
    public float GetPlayerSpeed() => _data.PlayerSpeed;
    public float GetSprintMultiplier() => _data.SprintMultiplier;
    public float GetEnemySpeed() => _data.EnemySpeed;
    public float GetEnemyDamage() => _data.EnemyDamage;
    public float GetEnemyAttackCooldown() => _data.EnemyAttackCooldown;
}
