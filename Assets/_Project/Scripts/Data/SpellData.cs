using UnityEngine;

/// <summary>
/// ScriptableObject contenant les stats d'un sort
/// </summary>
[CreateAssetMenu(fileName = "NewSpell", menuName = "RPG/Spell Data")]
public class SpellData : ScriptableObject
{
    [Header("Identity")]
    public string spellName = "Fireball";
    public Sprite icon;
    
    [TextArea(3, 5)]
    public string description = "Lance une boule de feu infligeant des dégâts";
    
    [Header("Costs")]
    public int paCost = 3;
    public float cooldownDuration = 0f;  // Cooldown en secondes (0 = pas de cooldown)
    
    [Header("Effects")]
    public int baseDamage = 50;
    public int baseRange = 5;
    public bool requiresLineOfSight = true;
    public bool scalesWithAttack = true;    // Les dégâts augmentent avec l'Attaque du lanceur
    public bool scalesWithRange = true;     // La portée augmente avec le PO du lanceur
    
    [Header("Area of Effect")]
    public AreaShape areaShape = AreaShape.Single;
    public int aoeRadius = 0;
    
    [Header("Visuals")]
    public GameObject projectilePrefab;
    public GameObject impactVFX;
    public AudioClip castSound;
    public Color spellColor = Color.red;
}

/// <summary>
/// Forme de la zone d'effet
/// </summary>
public enum AreaShape
{
    Single,     // Case unique
    Cross,      // Croix (+ autour de la cible)
    Circle,     // Cercle
    Line        // Ligne droite
}