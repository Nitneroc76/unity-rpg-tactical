using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Event Bus pour communication découplée entre systèmes
/// </summary>
public static class EventBus
{
    // Dictionnaire : Type d'event → Liste de callbacks
    private static Dictionary<Type, List<Delegate>> eventDictionary = new Dictionary<Type, List<Delegate>>();
    
    /// <summary>
    /// S'abonner à un événement
    /// </summary>
    public static void Subscribe<T>(Action<T> listener) where T : struct
    {
        Type eventType = typeof(T);
        
        if (!eventDictionary.ContainsKey(eventType))
        {
            eventDictionary[eventType] = new List<Delegate>();
        }
        
        if (!eventDictionary[eventType].Contains(listener))
        {
            eventDictionary[eventType].Add(listener);
        }
    }
    
    /// <summary>
    /// Se désabonner d'un événement
    /// </summary>
    public static void Unsubscribe<T>(Action<T> listener) where T : struct
    {
        Type eventType = typeof(T);
        
        if (eventDictionary.ContainsKey(eventType))
        {
            eventDictionary[eventType].Remove(listener);
        }
    }
    
    /// <summary>
    /// Publier un événement
    /// </summary>
    public static void Publish<T>(T eventData) where T : struct
    {
        Type eventType = typeof(T);
        
        if (eventDictionary.ContainsKey(eventType))
        {
            // Copier la liste pour éviter les problèmes si on se désabonne pendant l'invocation
            List<Delegate> callbacks = new List<Delegate>(eventDictionary[eventType]);
            
            foreach (Delegate callback in callbacks)
            {
                try
                {
                    ((Action<T>)callback)?.Invoke(eventData);
                }
                catch (Exception e)
                {
                    Debug.LogError($"[EventBus] Error invoking callback for {eventType.Name}: {e.Message}");
                }
            }
        }
    }
    
    /// <summary>
    /// Nettoyer tous les événements (utile pour les tests)
    /// </summary>
    public static void Clear()
    {
        eventDictionary.Clear();
    }
    
    /// <summary>
    /// Obtenir le nombre de listeners pour un type d'événement
    /// </summary>
    public static int GetListenerCount<T>() where T : struct
    {
        Type eventType = typeof(T);
        return eventDictionary.ContainsKey(eventType) ? eventDictionary[eventType].Count : 0;
    }
}

// ========================================
// ÉVÉNEMENTS DU JEU
// ========================================

/// <summary>
/// Événement : Un personnage a subi des dégâts
/// </summary>
public struct CharacterDamagedEvent
{
    public int damage;
    public Vector2Int position;
}

/// <summary>
/// Événement : Un personnage est mort
/// </summary>
public struct CharacterDiedEvent
{
    public bool isPlayer;
    public Vector2Int position;
}

/// <summary>
/// Événement : PA ou PM ont changé
/// </summary>
public struct ActionPointsChangedEvent
{
    public float currentPA;
    public float maxPA;
    public float currentPM;
    public float maxPM;
}

/// <summary>
/// Événement : Un sort a été lancé
/// </summary>
public struct SpellCastEvent
{
    public string spellName;
    public Vector2Int casterPosition;
    public Vector2Int targetPosition;
}

/// <summary>
/// Événement : Une salle est terminée
/// </summary>
public struct RoomClearedEvent
{
    public int roomIndex;
    public int enemiesKilled;
    public float clearTime;
}