// Scripts/Config/GameInstaller.cs
using Zenject;
using UnityEngine;

/// <summary>
/// Инсталлер — место, где мы описываем сборку зависимостей
/// (Composition Root). Переключатель Source в инспекторе решает,
/// КАКОЙ провайдер получит все запросы IConfigProvider в сцене.
/// Потребители код не меняют — этим и ценен паттерн.
/// </summary>
public class GameInstaller : MonoInstaller
{
    public enum ConfigSource
    {
        Dummy,           // параметры прямо в коде
        ScriptableObject // параметры из ассета
    }

    [Header("Источник настроек")]
    [Tooltip("Dummy — значения в коде. ScriptableObject — из ассета.")]
    [SerializeField] private ConfigSource _source = ConfigSource.ScriptableObject;

    [Tooltip("Ассет конфигурации. Нужен только для режима ScriptableObject.")]
    [SerializeField] private GameConfig _configAsset;

    public override void InstallBindings()
    {
        // ЕДИНСТВЕННОЕ место решения: какой класс отдаст настройки.
        // Вся игра дальше работает через интерфейс и не знает разницы
        if (_source == ConfigSource.ScriptableObject && _configAsset != null)
        {
            Container.Bind<IConfigProvider>()
                .To<ScriptableObjectConfigProvider>()
                .AsSingle()
                .WithArguments(_configAsset); // передаём ассет в конструктор

            Debug.Log("[DI] Инъекция: ScriptableObject-провайдер");
        }
        else
        {
            Container.Bind<IConfigProvider>()
                .To<DummyConfigProvider>()
                .AsSingle();

            Debug.Log("[DI] Инъекция: Dummy-провайдер");
        }

        // Сервис один на всех: кто ни попросит — получит тот же экземпляр
        Container.Bind<ConfigService>().AsSingle();
    }
}
