using UnityEngine;
using System;
using System.Collections;
using System.Collections.Generic;

/// <summary>
/// Contrôleur principal d'un personnage (joueur ou ennemi)
/// Gère les stats, le déplacement, les PA/PM, les dégâts
/// </summary>
public class CharacterController : MonoBehaviour
{
    #region Data & Configuration
    
    [Header("Character Data")]
    [SerializeField] private CharacterData characterData;
    
    [Header("Type")]
    [SerializeField] private bool isPlayer = true;
    
    public CharacterData Data => characterData;
    public bool IsPlayer => isPlayer;
    
    #endregion
    
    #region Runtime Stats
    
    // Stats actuelles (changent pendant le jeu)
    private float currentPA;
    private float currentPM;
    private int currentHP;
    
    // Multiplicateurs (bonus donjon, équipement, talents)
    private float paRegenMultiplier = 1f;
    private float pmRegenMultiplier = 1f;
    private float attackMultiplier = 1f;
    private float defenseMultiplier = 1f;
    private float speedMultiplier = 1f;
    
    // Bonus flat (équipement, talents)
    private int bonusMaxPA = 0;
    private int bonusMaxPM = 0;
    private int bonusAttack = 0;
    private int bonusDefense = 0;
    private int bonusRange = 0;
    private int bonusCritChance = 0;
    private int bonusSpeed = 0;
    
    // Stats calculées (base + bonus)
    public int TotalMaxPA => characterData.baseMaxPA + bonusMaxPA;
    public int TotalMaxPM => characterData.baseMaxPM + bonusMaxPM;
    public int TotalMaxHP => characterData.baseMaxHP;
    public int TotalAttack => Mathf.RoundToInt((characterData.baseAttack + bonusAttack) * attackMultiplier);
    public int TotalDefense => Mathf.RoundToInt((characterData.baseDefense + bonusDefense) * defenseMultiplier);
    public int TotalRange => characterData.baseRange + bonusRange;
    public int TotalCritChance => characterData.baseCritChance + bonusCritChance;
    public int TotalSpeed => Mathf.RoundToInt((characterData.baseSpeed + bonusSpeed) * speedMultiplier);
    
    // Régénération basée sur la vitesse
    public float PARegenRate => CalculatePARegenRate();
    public float PMRegenRate => CalculatePMRegenRate();
    
    // Propriétés publiques
    public float CurrentPA => currentPA;
    public float CurrentPM => currentPM;
    public int CurrentHP => currentHP;
    
    #endregion
    
    #region Grid Position
    
    private Vector2Int gridPosition;
    private GridSystem gridSystem;
    
    public Vector2Int GridPosition => gridPosition;
    
    #endregion
    
    #region State
    
    private bool isDead = false;
    private bool isMoving = false;
    
    public bool IsDead => isDead;
    public bool IsMoving => isMoving;
    
    #endregion
    
    #region Events
    
    // Events pour l'UI
    public event Action<float, float> OnPAChanged; // current, max
    public event Action<float, float> OnPMChanged;
    public event Action<int, int> OnHPChanged;
    public event Action OnDeath;
    
    #endregion
    
    #region Initialization
    
    private void Awake()
    {
        gridSystem = GridSystem.Instance;
        
        if (gridSystem == null)
        {
            Debug.LogError("[CharacterController] GridSystem not found!");
        }
    }
    
    private void Start()
    {
        InitializeStats();
        InitializePosition();
        NotifyStatsChanged();
        
        Debug.Log($"[Character] {characterData.characterName} initialized at {gridPosition}");
    }
    
    private void InitializeStats()
    {
        // Initialiser avec les stats max
        currentPA = TotalMaxPA;
        currentPM = TotalMaxPM;
        currentHP = TotalMaxHP;
    }
    
    private void InitializePosition()
    {
        // Placer le personnage sur la grille
        gridPosition = gridSystem.WorldToGrid(transform.position);
        
        // Ajuster la position monde pour être bien centré sur la case
        transform.position = gridSystem.GridToWorld(gridPosition);
        
        // Occuper la case
        gridSystem.OccupyTile(gridPosition, gameObject);
    }
    
    #endregion
    
    #region Update - Régénération PA/PM
    
    private void Update()
    {
        if (isDead || isMoving) return;
        
        RegenerateActionPoints();
    }
    
    private void RegenerateActionPoints()
    {
        bool changed = false;
        
        // Régénérer PA
        if (currentPA < TotalMaxPA)
        {
            currentPA = Mathf.Min(currentPA + PARegenRate * Time.deltaTime, TotalMaxPA);
            changed = true;
        }
        
        // Régénérer PM
        if (currentPM < TotalMaxPM)
        {
            currentPM = Mathf.Min(currentPM + PMRegenRate * Time.deltaTime, TotalMaxPM);
            changed = true;
        }
        
        if (changed)
        {
            // Publier événement global
            EventBus.Publish(new ActionPointsChangedEvent
            {
                currentPA = currentPA,
                maxPA = TotalMaxPA,
                currentPM = currentPM,
                maxPM = TotalMaxPM
            });
            
            // Événements locaux pour l'UI
            OnPAChanged?.Invoke(currentPA, TotalMaxPA);
            OnPMChanged?.Invoke(currentPM, TotalMaxPM);
        }
    }
    
    private float CalculatePARegenRate()
    {
        // Base regen * multiplicateur vitesse * multiplicateur bonus
        float baseRegen = characterData.basePARegenRate;
        float speedBonus = 1f + (TotalSpeed / 100f); // +1% par point de vitesse
        
        return baseRegen * speedBonus * paRegenMultiplier;
    }
    
    private float CalculatePMRegenRate()
    {
        float baseRegen = characterData.basePMRegenRate;
        float speedBonus = 1f + (TotalSpeed / 100f);
        
        return baseRegen * speedBonus * pmRegenMultiplier;
    }
    
    #endregion
    
    #region Movement
    
    /// <summary>
    /// Peut-on se déplacer vers cette position ?
    /// </summary>
    public bool CanMoveTo(Vector2Int targetPosition)
    {
        if (isDead || isMoving) return false;
        if (!gridSystem.IsValidGridPosition(targetPosition)) return false;
        
        // Distance Manhattan
        int distance = gridSystem.GetManhattanDistance(gridPosition, targetPosition);
        
        // Vérifier PM suffisants
        if (distance > currentPM) return false;
        
        // Vérifier que la case est walkable
        return gridSystem.IsWalkable(targetPosition);
    }
    
    /// <summary>
    /// Se déplacer vers une position (avec animation)
    /// </summary>
    public void MoveTo(Vector2Int targetPosition, Action onComplete = null)
    {
        if (!CanMoveTo(targetPosition))
        {
            Debug.LogWarning($"[Character] Cannot move to {targetPosition}");
            onComplete?.Invoke();
            return;
        }
        
        // Calculer le coût en PM
        int distance = gridSystem.GetManhattanDistance(gridPosition, targetPosition);
        
        // Consommer PM
        ConsumePM(distance);
        
        // Libérer l'ancienne case
        gridSystem.FreeTile(gridPosition);
        
        // Mettre à jour la position
        gridPosition = targetPosition;
        gridSystem.OccupyTile(gridPosition, gameObject);
        
        // Animation de déplacement
        Vector3 worldTarget = gridSystem.GridToWorld(targetPosition);
        StartCoroutine(MoveAnimation(worldTarget, onComplete));
    }
    
    private IEnumerator MoveAnimation(Vector3 targetPosition, Action onComplete)
    {
        isMoving = true;
        
        Vector3 startPos = transform.position;
        
        // Durée basée sur la vitesse
        float baseDuration = 0.3f;
        float speedFactor = 1f + (TotalSpeed / 100f); // Plus de vitesse = plus rapide
        float duration = baseDuration / speedFactor;
        
        float elapsed = 0f;
        
        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;
            float t = elapsed / duration;
            
            // Lerp avec easing
            float smoothT = Mathf.SmoothStep(0, 1, t);
            transform.position = Vector3.Lerp(startPos, targetPosition, smoothT);
            
            yield return null;
        }
        
        transform.position = targetPosition;
        isMoving = false;
        
        onComplete?.Invoke();
    }
    
    #endregion
    
    #region Action Points Management
    
    public bool HasEnoughPA(int amount)
    {
        return currentPA >= amount;
    }
    
    public void ConsumePA(int amount)
    {
        currentPA = Mathf.Max(0, currentPA - amount);
        
        OnPAChanged?.Invoke(currentPA, TotalMaxPA);
        
        EventBus.Publish(new ActionPointsChangedEvent
        {
            currentPA = currentPA,
            maxPA = TotalMaxPA,
            currentPM = currentPM,
            maxPM = TotalMaxPM
        });
    }
    
    public void ConsumePM(int amount)
    {
        currentPM = Mathf.Max(0, currentPM - amount);
        
        OnPMChanged?.Invoke(currentPM, TotalMaxPM);
        
        EventBus.Publish(new ActionPointsChangedEvent
        {
            currentPA = currentPA,
            maxPA = TotalMaxPA,
            currentPM = currentPM,
            maxPM = TotalMaxPM
        });
    }
    
    #endregion
    
    #region Damage & Healing
    
    public void TakeDamage(int damage)
    {
        if (isDead) return;
        
        // Appliquer les dégâts
        currentHP = Mathf.Max(0, currentHP - damage);
        
        OnHPChanged?.Invoke(currentHP, TotalMaxHP);
        
        // Publier événement
        EventBus.Publish(new CharacterDamagedEvent
        {
            damage = damage,
            position = gridPosition
        });
        
        // fficher floating text
        if (FloatingTextManager.Instance != null)
        {
            FloatingTextManager.Instance.ShowDamage(damage, gridPosition, isCritical: false);
        }
        
        Debug.Log($"[Character] {characterData.characterName} took {damage} damage ({currentHP}/{TotalMaxHP} HP)");
        
        // Mort ?
        if (currentHP <= 0)
        {
            Die();
        }
    }
    
    public void Heal(int amount)
    {
        if (isDead) return;
        
        currentHP = Mathf.Min(currentHP + amount, TotalMaxHP);
        
        OnHPChanged?.Invoke(currentHP, TotalMaxHP);
        
        Debug.Log($"[Character] {characterData.characterName} healed {amount} HP ({currentHP}/{TotalMaxHP})");
    }
    
    private void Die()
    {
        isDead = true;
        
        Debug.Log($"[Character] {characterData.characterName} died");
        
        // Libérer la case
        gridSystem.FreeTile(gridPosition);
        
        // Publier événement
        EventBus.Publish(new CharacterDiedEvent
        {
            isPlayer = isPlayer,
            position = gridPosition
        });
        
        OnDeath?.Invoke();
        
        // Si c'est le joueur, game over
        if (isPlayer)
        {
            GameManager.Instance.OnPlayerDeath();
        }
        
        // Animation de mort + destruction
        StartCoroutine(DeathSequence());
    }
    
    private IEnumerator DeathSequence()
    {
        // TODO: Animation de mort
        
        yield return new WaitForSeconds(1f);
        
        Destroy(gameObject);
    }
    
    #endregion
    
    #region Bonus Application
    
    public void ApplyBonus(BonusData bonus)
    {
        switch (bonus.type)
        {
            case BonusType.AttackPercent:
                attackMultiplier += bonus.value;
                break;
                
            case BonusType.AttackFlat:
                bonusAttack += Mathf.RoundToInt(bonus.value);
                break;
                
            case BonusType.DefensePercent:
                defenseMultiplier += bonus.value;
                break;
                
            case BonusType.DefenseFlat:
                bonusDefense += Mathf.RoundToInt(bonus.value);
                break;
                
            case BonusType.MaxHPPercent:
                int hpBonus = Mathf.RoundToInt(TotalMaxHP * bonus.value);
                currentHP += hpBonus;
                break;
                
            case BonusType.MaxHPFlat:
                currentHP += Mathf.RoundToInt(bonus.value);
                break;
                
            case BonusType.PARegenRate:
                paRegenMultiplier += bonus.value;
                break;
                
            case BonusType.PMRegenRate:
                pmRegenMultiplier += bonus.value;
                break;
                
            case BonusType.MaxPAFlat:
                bonusMaxPA += Mathf.RoundToInt(bonus.value);
                currentPA += bonus.value; // Donner aussi les PA immédiatement
                break;
                
            case BonusType.MaxPMFlat:
                bonusMaxPM += Mathf.RoundToInt(bonus.value);
                currentPM += bonus.value;
                break;
                
            case BonusType.RangeFlat:
                bonusRange += Mathf.RoundToInt(bonus.value);
                break;
                
            case BonusType.CritChance:
                bonusCritChance += Mathf.RoundToInt(bonus.value);
                break;
                
            case BonusType.SpeedPercent:
                speedMultiplier += bonus.value;
                break;
        }
        
        NotifyStatsChanged();
        
        Debug.Log($"[Character] Applied bonus: {bonus.bonusName}");
    }
    
    #endregion
    
    #region Helpers
    
    private void NotifyStatsChanged()
    {
        OnPAChanged?.Invoke(currentPA, TotalMaxPA);
        OnPMChanged?.Invoke(currentPM, TotalMaxPM);
        OnHPChanged?.Invoke(currentHP, TotalMaxHP);
    }
    
    #endregion
    
    #region Debug
    
    private void OnDrawGizmos()
    {
        if (gridSystem == null) return;
        
        // Dessiner la position sur la grille
        Gizmos.color = isPlayer ? Color.green : Color.red;
        Vector3 worldPos = gridSystem.GridToWorld(gridPosition);
        Gizmos.DrawWireSphere(worldPos + Vector3.up, 0.3f);
    }
    
    #endregion
}