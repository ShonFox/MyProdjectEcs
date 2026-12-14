// Config/GameInstaller.cs
using Zenject;
using UnityEngine;

public class GameInstaller : MonoInstaller
{
    public enum ConfigSource
    {
        Dummy,            // параметры прямо в коде
        ScriptableObject, // параметры из ассета
        File              // параметры из JSON-файла
    }

    [Header("Источник настроек")]
    [SerializeField] private ConfigSource _source = ConfigSource.ScriptableObject;

    [Tooltip("Ассет конфигурации. Нужен только для режима ScriptableObject.")]
    [SerializeField] private GameConfig _configAsset;

    public override void InstallBindings()
    {
        if (_source == ConfigSource.ScriptableObject && _configAsset != null)
        {
            Container.Bind<IConfigProvider>()
                .To<ScriptableObjectConfigProvider>()
                .AsSingle()
                .WithArguments(_configAsset);

            Debug.Log("[DI] Инъекция: ScriptableObject-провайдер");
        }
        else if (_source == ConfigSource.File)
        {
            Container.Bind<IConfigProvider>()
                .To<FileConfigProvider>()
                .AsSingle();

            Debug.Log("[DI] Инъекция: файловый провайдер (JSON, асинхронно)");
        }
        else
        {
            Container.Bind<IConfigProvider>()
                .To<DummyConfigProvider>()
                .AsSingle();

            Debug.Log("[DI] Инъекция: Dummy-провайдер");
        }

        Container.Bind<ConfigService>().AsSingle();
    }
}
