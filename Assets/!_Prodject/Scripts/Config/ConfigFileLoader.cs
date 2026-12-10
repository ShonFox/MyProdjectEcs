// Config/ConfigFileLoader.cs
using System.IO;
using UnityEngine;
using Zenject;

/// <summary>
/// Запускает асинхронную загрузку конфига при старте сцены.
/// Повесь на объект SceneContext — Zenject сам впрыснет провайдера.
/// </summary>
public class ConfigFileLoader : MonoBehaviour
{
    [Inject] private IConfigProvider _provider;

    private void Start()
    {
        // Загрузку запускаем только если выбран файловый источник
        if (_provider is FileConfigProvider fileProvider)
        {
            string url = Path.Combine(
                Application.streamingAssetsPath, "gameConfig.json");

            _ = fileProvider.LoadAsync(url);
        }
    }
}
