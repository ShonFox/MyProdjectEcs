// Editor/ConfigSelectorEditor.cs
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

/// <summary>
/// Кастомный инспектор для ConfigSelector. Вместо обычного поля
/// с перетаскиванием ассета рисует dropdown со списком ВСЕХ
/// ассетов GameConfig, найденных в проекте.
/// </summary>
[CustomEditor(typeof(ConfigSelector))]
public class ConfigSelectorEditor : Editor
{
    private List<string> _paths = new List<string>();
    private List<GUIContent> _labels = new List<GUIContent>();

    public override void OnInspectorGUI()
    {
        // Прежде чем что-то рисовать, обновляем список ассетов,
        // чтобы новые конфиги сразу попадали в меню
        RefreshAssetList();

        var selector = (ConfigSelector)target;
        var configProperty = serializedObject.FindProperty("_selectedConfig");

        int currentIndex = _paths.IndexOf(
            AssetDatabase.GetAssetPath(configProperty.objectReferenceValue));

        // Сам dropdown: список всех конфигов + пустая позиция «не выбрано»
        int newIndex = EditorGUILayout.Popup(
            new GUIContent("Game Config", "Конфиг, который использует игра"),
            Mathf.Max(currentIndex, -1) + 1, // +1: нулевая строка — «— не выбран —»
            BuildPopupList());

        if (newIndex > 0 && newIndex - 1 != currentIndex)
        {
            // Выбрали конфиг — запоминаем ассет в поле компонента
            var newConfig = AssetDatabase.LoadAssetAtPath<GameConfig>(_paths[newIndex - 1]);
            configProperty.objectReferenceValue = newConfig;
        }
        else if (newIndex == 0)
        {
            configProperty.objectReferenceValue = null;
        }

        serializedObject.ApplyModifiedProperties();

        EditorGUILayout.Space(8);
        DrawApplyButton();
    }

    /// <summary>Находит все ассеты GameConfig в проекте.</summary>
    private void RefreshAssetList()
    {
        _paths.Clear();
        _labels.Clear();

        // Фильтр "t:GameConfig" — стандартный способ искать ассеты конкретного типа
        var guids = AssetDatabase.FindAssets("t:GameConfig");

        foreach (var guid in guids)
        {
            string path = AssetDatabase.GUIDToAssetPath(guid);
            var config = AssetDatabase.LoadAssetAtPath<GameConfig>(path);
            if (config == null) continue;

            _paths.Add(path);
            // В меню показываем имя ассета и откуда он: удобно при нескольких папках
            _labels.Add(new GUIContent($"{config.name}  ({path})"));
        }
    }

    private GUIContent[] BuildPopupList()
    {
        var items = new GUIContent[_labels.Count + 1];
        items[0] = new GUIContent("— не выбран —");
        for (int i = 0; i < _labels.Count; i++)
            items[i + 1] = _labels[i];
        return items;
    }

    /// <summary>Кнопка подставляет выбранный конфиг в GameInstaller сцены.</summary>
    private void DrawApplyButton()
    {
        var selector = (ConfigSelector)target;
        if (selector.Selected == null)
        {
            EditorGUILayout.HelpBox("Конфиг не выбран — игра работает на Dummy-провайдере.",
                MessageType.Info);
            return;
        }

        if (GUILayout.Button("Применить к GameInstaller"))
        {
            var installer = FindObjectOfType<GameInstaller>();
            if (installer == null)
            {
                Debug.LogWarning("[ConfigSelector] GameInstaller в сцене не найден", selector);
                return;
            }

            // Через SerializedObject меняем приватное поле инсталлера
            // — так Unity корректно запишет изменение и отменит по Ctrl+Z
            var installerObject = new SerializedObject(installer);
            var assetField = installerObject.FindProperty("_configAsset");
            assetField.objectReferenceValue = selector.Selected;
            installerObject.ApplyModifiedProperties();

            Debug.Log($"[ConfigSelector] В GameInstaller подставлен конфиг: {selector.Selected.name}",
                selector);
        }
    }
}
