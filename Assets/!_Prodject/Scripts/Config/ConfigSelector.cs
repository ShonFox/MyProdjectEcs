// Config/ConfigSelector.cs
using UnityEngine;

/// <summary>
/// Выбор конфига игры в редакторе. Сам выбор делает Editor-скрипт:
/// он находит все ассеты GameConfig в проекте и рисует их dropdown-меню.
/// </summary>
public class ConfigSelector : MonoBehaviour
{
    [SerializeField] private GameConfig _selectedConfig;

    public GameConfig Selected => _selectedConfig;
}
