using UnityEngine;
using System.Collections.Generic;

/// <summary>
/// Gère le lancement des sorts par un personnage
/// </summary>
[RequireComponent(typeof(CharacterController))]
public class SpellController : MonoBehaviour
{
    [Header("Equipped Spells")]
    [SerializeField] private SpellData[] equippedSpells = new SpellData[4];
    
    private CharacterController characterController;
    private GridSystem gridSystem;
    
    // Cooldowns actuels (temps restant en secondes)
    private float[] currentCooldowns = new float[4];
    
    public SpellData[] EquippedSpells => equippedSpells;
    
    #region Initialization
    
    private void Awake()
    {
        characterController = GetComponent<CharacterController>();
        gridSystem = GridSystem.Instance;
    }
    
    private void Update()
    {
        // Réduire les cooldowns
        UpdateCooldowns();
    }
    
    #endregion
    
    #region Cooldown Management
    
    private void UpdateCooldowns()
    {
        for (int i = 0; i < currentCooldowns.Length; i++)
        {
            if (currentCooldowns[i] > 0f)
            {
                currentCooldowns[i] -= Time.deltaTime;
                
                if (currentCooldowns[i] < 0f)
                {
                    currentCooldowns[i] = 0f;
                }
            }
        }
    }
    
    public float GetCooldown(int spellIndex)
    {
        if (spellIndex < 0 || spellIndex >= currentCooldowns.Length)
            return 0f;
        
        return currentCooldowns[spellIndex];
    }
    
    #endregion
    
    #region Spell Casting
    
    /// <summary>
    /// Peut-on lancer ce sort ?
    /// </summary>
    public bool CanCastSpell(int spellIndex)
    {
        if (spellIndex < 0 || spellIndex >= equippedSpells.Length)
            return false;
        
        SpellData spell = equippedSpells[spellIndex];
        if (spell == null)
            return false;
        
        // Vérifier PA
        if (!characterController.HasEnoughPA(spell.paCost))
            return false;
        
        // Vérifier cooldown
        if (currentCooldowns[spellIndex] > 0f)
            return false;
        
        return true;
    }
    
    /// <summary>
    /// Lancer un sort sur une position
    /// </summary>
    public bool CastSpell(int spellIndex, Vector2Int targetPosition)
    {
        if (!CanCastSpell(spellIndex))
        {
            Debug.LogWarning($"[SpellController] Cannot cast spell {spellIndex}");
            return false;
        }
        
        SpellData spell = equippedSpells[spellIndex];
        
        // Vérifier portée
        int distance = gridSystem.GetManhattanDistance(characterController.GridPosition, targetPosition);
        int effectiveRange = GetEffectiveRange(spell);
        
        if (distance > effectiveRange)
        {
            Debug.LogWarning($"[SpellController] Target out of range ({distance} > {effectiveRange})");
            return false;
        }
        
        // Vérifier ligne de vue
        if (spell.requiresLineOfSight)
        {
            if (!gridSystem.HasLineOfSight(characterController.GridPosition, targetPosition, ignoreEntities: false))
            {
                Debug.LogWarning("[SpellController] No line of sight to target");
                return false;
            }
        }
        
        // Consommer PA
        characterController.ConsumePA(spell.paCost);
        
        // Appliquer le sort
        ApplySpellEffects(spell, targetPosition);
        
        // Mettre en cooldown
        if (spell.cooldownDuration > 0f)
        {
            currentCooldowns[spellIndex] = spell.cooldownDuration;
            Debug.Log($"[SpellController] {spell.spellName} on cooldown for {spell.cooldownDuration}s");
        }
        
        // Publier événement
        EventBus.Publish(new SpellCastEvent
        {
            spellName = spell.spellName,
            casterPosition = characterController.GridPosition,
            targetPosition = targetPosition
        });
        
        Debug.Log($"[SpellController] Cast {spell.spellName} at {targetPosition}");
        
        return true;
    }
    
    #endregion
    
    #region Spell Effects
    
    private void ApplySpellEffects(SpellData spell, Vector2Int targetPosition)
    {
        // Récupérer toutes les cases affectées (selon l'AOE)
        List<Vector2Int> affectedTiles = GetAffectedTiles(spell, targetPosition);
        
        foreach (Vector2Int tilePos in affectedTiles)
        {
            // Vérifier s'il y a une entité sur cette case
            GameObject entity = gridSystem.GetEntityAt(tilePos);
            
            if (entity != null)
            {
                CharacterController target = entity.GetComponent<CharacterController>();
                
                if (target != null)
                {
                    // Calculer les dégâts
                    int damage = CalculateDamage(spell);
                    
                    // Infliger les dégâts
                    target.TakeDamage(damage);
                    
                    Debug.Log($"[SpellController] {spell.spellName} hit {target.Data.characterName} for {damage} damage");
                }
            }
        }
        
        // TODO: VFX, son, animation
    }
    
    private int CalculateDamage(SpellData spell)
    {
        int baseDamage = spell.baseDamage;
        
        // Les dégâts augmentent avec l'Attaque du lanceur ?
        if (spell.scalesWithAttack)
        {
            baseDamage += characterController.TotalAttack;
        }
        
        // TODO: Critique, résistances, etc.
        
        return baseDamage;
    }
    
    #endregion
    
    #region Range & AOE
    
    /// <summary>
    /// Portée effective du sort (base + bonus PO du personnage)
    /// </summary>
    public int GetEffectiveRange(SpellData spell)
    {
        int range = spell.baseRange;
        
        if (spell.scalesWithRange)
        {
            range += characterController.TotalRange;
        }
        
        return range;
    }
    
    /// <summary>
    /// Cases dans la portée du sort
    /// </summary>
    public List<Vector2Int> GetTilesInRange(SpellData spell)
    {
        List<Vector2Int> tiles = new List<Vector2Int>();
        
        if (spell == null || gridSystem == null)
            return tiles;
        
        Vector2Int casterPos = characterController.GridPosition;
        int effectiveRange = GetEffectiveRange(spell);
        
        // Parcourir toutes les cases de la grille
        for (int x = 0; x < gridSystem.GridWidth; x++)
        {
            for (int y = 0; y < gridSystem.GridHeight; y++)
            {
                Vector2Int tilePos = new Vector2Int(x, y);
                int distance = gridSystem.GetManhattanDistance(casterPos, tilePos);
                
                if (distance > 0 && distance <= effectiveRange)
                {
                    // Vérifier ligne de vue si nécessaire
                    if (!spell.requiresLineOfSight)
                    {
                        // Pas besoin de ligne de vue
                        tiles.Add(tilePos);
                    }
                    else
                    {
                        // Vérifier ligne de vue en INCLUANT les entités
                        if (gridSystem.HasLineOfSight(casterPos, tilePos, ignoreEntities: false))
                        {
                            tiles.Add(tilePos);
                        }
                    }
                }
            }
        }
        
        return tiles;
    }
    
    /// <summary>
    /// Cases dans la portée du sort avec info ligne de vue
    /// </summary>
    public (List<Vector2Int> validTiles, List<Vector2Int> blockedTiles) GetTilesInRangeWithLOS(SpellData spell)
    {
        List<Vector2Int> validTiles = new List<Vector2Int>();
        List<Vector2Int> blockedTiles = new List<Vector2Int>();
        
        if (spell == null || gridSystem == null)
            return (validTiles, blockedTiles);
        
        Vector2Int casterPos = characterController.GridPosition;
        int effectiveRange = GetEffectiveRange(spell);
        
        // Parcourir toutes les cases de la grille
        for (int x = 0; x < gridSystem.GridWidth; x++)
        {
            for (int y = 0; y < gridSystem.GridHeight; y++)
            {
                Vector2Int tilePos = new Vector2Int(x, y);
                int distance = gridSystem.GetManhattanDistance(casterPos, tilePos);
                
                if (distance > 0 && distance <= effectiveRange)
                {
                    if (!spell.requiresLineOfSight)
                    {
                        // Pas besoin de ligne de vue
                        validTiles.Add(tilePos);
                    }
                    else
                    {
                        // Vérifier ligne de vue
                        if (gridSystem.HasLineOfSight(casterPos, tilePos, ignoreEntities: false))
                        {
                            validTiles.Add(tilePos);
                        }
                        else
                        {
                            blockedTiles.Add(tilePos);
                        }
                    }
                }
            }
        }
        
        return (validTiles, blockedTiles);
    }
    
    /// <summary>
    /// Cases affectées par l'AOE du sort
    /// </summary>
    private List<Vector2Int> GetAffectedTiles(SpellData spell, Vector2Int targetPosition)
    {
        List<Vector2Int> affected = new List<Vector2Int>();
        
        switch (spell.areaShape)
        {
            case AreaShape.Single:
                affected.Add(targetPosition);
                break;
                
            case AreaShape.Cross:
                affected.Add(targetPosition);
                // Haut, bas, gauche, droite
                for (int i = 1; i <= spell.aoeRadius; i++)
                {
                    affected.Add(targetPosition + new Vector2Int(0, i));   // Haut
                    affected.Add(targetPosition + new Vector2Int(0, -i));  // Bas
                    affected.Add(targetPosition + new Vector2Int(i, 0));   // Droite
                    affected.Add(targetPosition + new Vector2Int(-i, 0));  // Gauche
                }
                break;
                
            case AreaShape.Circle:
                // Toutes les cases dans le rayon
                for (int x = -spell.aoeRadius; x <= spell.aoeRadius; x++)
                {
                    for (int y = -spell.aoeRadius; y <= spell.aoeRadius; y++)
                    {
                        Vector2Int pos = targetPosition + new Vector2Int(x, y);
                        int dist = gridSystem.GetManhattanDistance(targetPosition, pos);
                        
                        if (dist <= spell.aoeRadius)
                        {
                            affected.Add(pos);
                        }
                    }
                }
                break;
                
            case AreaShape.Line:
                // Ligne entre le lanceur et la cible
                // TODO: Implémenter ligne droite
                affected.Add(targetPosition);
                break;
        }
        
        // Filtrer les cases invalides
        affected.RemoveAll(pos => !gridSystem.IsValidGridPosition(pos));
        
        return affected;
    }
    
    #endregion
}