using UnityEngine;

/// <summary>
/// ScriptableObject contenant les stats de base d'un personnage
/// </summary>
[CreateAssetMenu(fileName = "NewCharacter", menuName = "RPG/Character Data")]
public class CharacterData : ScriptableObject
{
    [Header("Identity")]
    public string characterName = "Hero";
    public Sprite portrait;
    
    [Header("Base Combat Stats")]
    public int baseMaxHP = 200;
    public int baseAttack = 20;
    public int baseDefense = 10;
    
    [Header("Action Points")]
    public int baseMaxPA = 6;
    public int baseMaxPM = 6;
    public float basePARegenRate = 1f;  // PA par seconde
    public float basePMRegenRate = 1f;  // PM par seconde
    
    [Header("Additional Stats")]
    public int baseRange = 5;           // PO (Portée)
    public int baseCritChance = 5;      // % de critique
    public int baseWisdom = 0;          // Bonus XP
    public int baseProspection = 0;     // Bonus drop
    public int baseSpeed = 10;          // Vitesse (affecte animation + regen PA/PM)
    
    [Header("Visuals")]
    public GameObject prefab;
    public RuntimeAnimatorController animator;
    public Color characterColor = Color.white;
}