// Combat/HealthComponent.cs
using System;
using UnityEngine;

/// <summary>
/// Здоровье персонажа. Обычный MonoBehaviour, не ECS:
/// к нему обращаются пули, аптечки, перки и зоны урона.
/// Вешается и на игрока, и на врагов.
///
/// Порядок смерти правильный: сначала все заинтересованные узнают
/// о смерти (событие Died), потом объект уничтожается.
/// </summary>
public class HealthComponent : MonoBehaviour
{
    [Tooltip("Максимальное здоровье.")]
    public float MaxHealth = 100f;

    [Tooltip("Текущее здоровье. Заполняется автоматически при старте.")]
    public float CurrentHealth;

    [Tooltip("Уничтожать ли объект при нуле здоровья (для пуль и врагов — да).")]
    public bool DestroyOnZero = true;

    /// <summary>
    /// Событие смерти. Кто хочет узнать — подписывается:
    /// камера, счётчик убийств, звук, respawn — что угодно.
    /// Вызывается ДО уничтожения объекта.
    /// </summary>
    public event Action Died;

    private bool _died; // защита от двойной смерти в один кадр

    private void Awake()
    {
        CurrentHealth = MaxHealth;
    }

    /// <summary>
    /// Единая точка изменения здоровья: и урон, и лечение идут через неё.
    /// amount > 0 — лечение, amount < 0 — урон.
    /// </summary>
    public void ChangeHealth(float amount)
    {
        if (_died) return; // мёртвый не получает урона

        CurrentHealth = Mathf.Clamp(CurrentHealth + amount, 0f, MaxHealth);
        Debug.Log($"HP: {CurrentHealth}/{MaxHealth}");

        if (CurrentHealth <= 0f && DestroyOnZero)
            Die();
    }

    /// <summary>
    /// Смерть. Сначала уведомляем всех подписчиков, потом уничтожаем.
    /// Если на объекте есть DeathRagdoll — он спавнит труп-рэгдолл
    /// и сам уничтожит оригинал. Нет — уничтожаем как раньше.
    /// </summary>
    private void Die()
    {
        if (_died) return;
        _died = true;

        Debug.Log($"[Health] {name} погиб");

        Died?.Invoke();

        var ragdoll = GetComponent<DeathRagdoll>();
        if (ragdoll != null)
        {
            ragdoll.Die(); // труп + уничтожение внутри
        }
        else
        {
            Destroy(gameObject);
        }
    }
}
