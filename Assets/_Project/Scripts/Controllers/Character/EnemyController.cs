using UnityEngine;
using System.Collections;

/// <summary>
/// Contrôleur d'ennemi avec IA basique
/// </summary>
[RequireComponent(typeof(CharacterController))]
public class EnemyController : MonoBehaviour
{
    [Header("AI Settings")]
    [SerializeField] private float thinkInterval = 1f;  // Intervalle entre les décisions (secondes)
    [SerializeField] private int attackDamage = 15;     // Dégâts de l'attaque de base
    [SerializeField] private int attackRange = 1;       // Portée d'attaque (cases)
    [SerializeField] private int attackPACost = 3;      // Coût en PA de l'attaque
    
    private CharacterController characterController;
    private CharacterController playerTarget;
    private GridSystem gridSystem;
    
    private bool isThinking = false;
    
    #region Initialization
    
    private void Awake()
    {
        characterController = GetComponent<CharacterController>();
        gridSystem = GridSystem.Instance;
    }
    
   private void Start()
    {
        // NE PAS chercher le joueur tout de suite
        // On le cherchera quand le combat commence
        
        // Démarrer la boucle d'IA
        StartCoroutine(AILoop());
        
        Debug.Log($"[Enemy] {characterController.Data.characterName} AI started");
    }
    
    private void FindPlayer()
    {
        // Chercher le GameObject avec le tag "Player"
        GameObject playerObj = GameObject.FindGameObjectWithTag("Player");
        
        if (playerObj != null)
        {
            playerTarget = playerObj.GetComponent<CharacterController>();
            
            if (playerTarget != null)
            {
                Debug.Log($"[Enemy] Target found: {playerTarget.Data.characterName}");
            }
            else
            {
                Debug.LogError("[Enemy] Player found but has no CharacterController!");
            }
        }
        else
        {
            Debug.LogError("[Enemy] No GameObject with tag 'Player' found!");
        }
    }
    
    #endregion
    
    #region AI Loop
    
    private IEnumerator AILoop()
    {
        // Attendre un peu avant de commencer
        yield return new WaitForSeconds(1f);
        
        // Attendre que le combat ait vraiment commencé
        while (GameManager.Instance.CurrentState != GameManager.GameState.InDungeon)
        {
            yield return new WaitForSeconds(0.5f);
        }
        
        // NOUVEAU : Chercher le joueur maintenant qu'il existe
        FindPlayer();
        
        if (playerTarget == null)
        {
            Debug.LogError("[Enemy] Still no player found after combat started!");
            yield break; // Arrêter la coroutine
        }
        
        // Boucle principale
        while (!characterController.IsDead)
        {
            yield return new WaitForSeconds(thinkInterval);
            
            if (!isThinking && !characterController.IsMoving)
            {
                DecideAction();
            }
        }
    }
    
    #endregion
    
    #region Decision Making
    
    private void DecideAction()
    {
        if (playerTarget == null || playerTarget.IsDead)
        {
            // Pas de cible valide
            return;
        }
        
        isThinking = true;
        
        // Distance au joueur
        int distanceToPlayer = gridSystem.GetManhattanDistance(
            characterController.GridPosition,
            playerTarget.GridPosition
        );
        
        Debug.Log($"[Enemy] Distance to player: {distanceToPlayer}");
        
        // Décision : Attaquer ou se rapprocher
        if (CanAttackPlayer(distanceToPlayer))
        {
            AttackPlayer();
        }
        else if (characterController.CurrentPM >= 1)
        {
            MoveTowardsPlayer();
        }
        else
        {
            // Pas assez de PM pour bouger, on attend
            Debug.Log($"[Enemy] Waiting for PM... ({characterController.CurrentPM:F1}/{characterController.TotalMaxPM})");
        }
        
        isThinking = false;
    }
    
    #endregion
    
    #region Attack
    
    private bool CanAttackPlayer(int distance)
    {
        // Peut attaquer si :
        // 1. Assez de PA
        // 2. Dans la portée
        // 3. Ligne de vue
        
        if (characterController.CurrentPA < attackPACost)
        {
            Debug.Log($"[Enemy] Not enough PA to attack ({characterController.CurrentPA:F1}/{attackPACost})");
            return false;
        }
        
        if (distance > attackRange)
        {
            return false;
        }
        
        // Vérifier ligne de vue
        if (!gridSystem.HasLineOfSight(characterController.GridPosition, playerTarget.GridPosition))
        {
            Debug.Log("[Enemy] No line of sight to player");
            return false;
        }
        
        return true;
    }
    
    private void AttackPlayer()
    {
        Debug.Log($"[Enemy] Attacking player for {attackDamage} damage!");
        
        // Consommer PA
        characterController.ConsumePA(attackPACost);
        
        // Infliger dégâts
        int finalDamage = CalculateDamage();
        playerTarget.TakeDamage(finalDamage);
        
        // TODO: Animation d'attaque, VFX, son
    }
    
    private int CalculateDamage()
    {
        int baseDamage = attackDamage + characterController.TotalAttack;
        int defense = playerTarget.TotalDefense;
        
        // Formule simple
        int finalDamage = Mathf.Max(1, baseDamage - defense);
        
        // Critique ?
        if (Random.Range(0, 100) < characterController.TotalCritChance)
        {
            finalDamage *= 2;
            Debug.Log("[Enemy] CRITICAL HIT!");
        }
        
        return finalDamage;
    }
    
    #endregion
    
    #region Movement
    
    private void MoveTowardsPlayer()
    {
        // Trouver la case la plus proche du joueur qu'on peut atteindre
        Vector2Int targetPos = FindBestMovePosition();
        
        if (targetPos != characterController.GridPosition)
        {
            Debug.Log($"[Enemy] Moving towards player: {characterController.GridPosition} → {targetPos}");
            characterController.MoveTo(targetPos);
        }
        else
        {
            Debug.Log("[Enemy] No valid move found");
        }
    }
    
    private Vector2Int FindBestMovePosition()
    {
        Vector2Int currentPos = characterController.GridPosition;
        Vector2Int playerPos = playerTarget.GridPosition;
        
        Vector2Int bestPos = currentPos;
        int bestDistance = gridSystem.GetManhattanDistance(currentPos, playerPos);
        
        // Directions : haut, bas, gauche, droite
        Vector2Int[] directions = new Vector2Int[]
        {
            new Vector2Int(0, 1),   // Haut
            new Vector2Int(0, -1),  // Bas
            new Vector2Int(1, 0),   // Droite
            new Vector2Int(-1, 0)   // Gauche
        };
        
        foreach (Vector2Int dir in directions)
        {
            Vector2Int newPos = currentPos + dir;
            
            // Vérifier si on peut bouger vers cette case
            if (characterController.CanMoveTo(newPos))
            {
                int distanceToPlayer = gridSystem.GetManhattanDistance(newPos, playerPos);
                
                // Meilleure position si plus proche du joueur
                if (distanceToPlayer < bestDistance)
                {
                    bestDistance = distanceToPlayer;
                    bestPos = newPos;
                }
            }
        }
        
        return bestPos;
    }
    
    #endregion
    
    #region Debug
    
    private void OnDrawGizmos()
    {
        if (gridSystem == null || characterController == null) return;
        
        // Dessiner la portée d'attaque
        Gizmos.color = Color.red;
        Vector3 worldPos = gridSystem.GridToWorld(characterController.GridPosition);
        Gizmos.DrawWireSphere(worldPos + Vector3.up, attackRange * gridSystem.TileSize);
        
        // Ligne vers le joueur
        if (playerTarget != null && !playerTarget.IsDead)
        {
            Gizmos.color = Color.yellow;
            Vector3 playerPos = gridSystem.GridToWorld(playerTarget.GridPosition);
            Gizmos.DrawLine(worldPos + Vector3.up, playerPos + Vector3.up);
        }
    }
    
    #endregion
}