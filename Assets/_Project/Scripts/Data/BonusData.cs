using UnityEngine;

/// <summary>
/// ScriptableObject pour les bonus roguelike du donjon
/// </summary>
[CreateAssetMenu(fileName = "NewBonus", menuName = "RPG/Bonus Data")]
public class BonusData : ScriptableObject
{
    [Header("Identity")]
    public string bonusName = "Force Brutale";
    public Sprite icon;
    
    [TextArea(2, 4)]
    public string description = "+20% d'attaque";
    
    [Header("Bonus Effect")]
    public BonusType type;
    public float value;     // Valeur (ex: 0.2 = +20%, ou 10 = +10 flat)
    
    [Header("Visuals")]
    public Color bonusColor = Color.yellow;
}

/// <summary>
/// Types de bonus disponibles
/// </summary>
public enum BonusType
{
    // Stats offensives
    AttackPercent,      // +X% d'attaque
    AttackFlat,         // +X d'attaque
    CritChance,         // +X% de critique
    RangeFlat,          // +X de portée
    
    // Stats défensives
    DefensePercent,     // +X% de défense
    DefenseFlat,        // +X de défense
    MaxHPPercent,       // +X% de HP max
    MaxHPFlat,          // +X de HP max
    
    // Régénération
    PARegenRate,        // +X% de regen PA/sec
    PMRegenRate,        // +X% de regen PM/sec
    MaxPAFlat,          // +X PA max
    MaxPMFlat,          // +X PM max
    
    // Utilitaires
    SpeedPercent,       // +X% de vitesse
    WisdomFlat,         // +X de sagesse (XP)
    ProspectionFlat,    // +X de prospection (drop)
    
    // Effets spéciaux
    Lifesteal,          // +X% de vol de vie
    Thorns              // +X% de dégâts renvoyés
}