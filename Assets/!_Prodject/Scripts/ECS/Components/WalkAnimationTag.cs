// Components/WalkAnimationTag.cs — новый файл
using Unity.Entities;

/// <summary>
/// Пустая метка: «у этой сущности есть процедурная анимация ходьбы».
/// Сама анимация живёт в MonoBehaviour-компоненте (кости — это объекты
/// сцены, не данные ECS), а система только находит таких персонажей.
/// Меткой могут быть и игрок, и враг — система работает со всеми.
/// </summary>
public struct WalkAnimationTag : IComponentData { }
