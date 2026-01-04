using UnityEngine;
using System.Collections.Generic;

/// <summary>
/// Gère le démarrage du combat et le placement du joueur
/// </summary>
public class CombatStarter : MonoBehaviour
{
    [Header("Configuration")]
    [SerializeField] private MapData currentMap;
    
    [Header("Prefabs")]
    [SerializeField] private GameObject playerPrefab;
    [SerializeField] private GameObject enemyPrefab;
    
    [Header("Materials")]
    [SerializeField] private Material spawnHighlightMaterial;
    
    private GridSystem gridSystem;
    private GameManager gameManager;
    
    private bool isWaitingForPlayerPlacement = false;
    private List<Vector2Int> highlightedSpawnPositions = new List<Vector2Int>();
    
    private GameObject playerInstance;
    
    #region Initialization
    
    private void Awake(){
        gridSystem = GridSystem.Instance;
        
        if (gridSystem == null)
        {
            Debug.LogError("[CombatStarter] GridSystem not found!");
        }
    }
    
    private void Start()
    {
        // Attendre que GameManager soit prêt
        gameManager = GameManager.Instance;
        
        if (gameManager == null)
        {
            Debug.LogError("[CombatStarter] GameManager not found! Make sure GameManager exists in the scene.");
            return;
        }
        
        // NOUVEAU : Spawner les ennemis AVANT le placement du joueur
        SpawnEnemies();
        
        // Démarrer le placement du joueur
        StartPlayerPlacement();
    }
    
    #endregion
    
    #region Player Placement
    
    private void StartPlayerPlacement()
    {
        Debug.Log("[CombatStarter] Waiting for player placement...");
        
        // Changer l'état du jeu
        gameManager.ChangeState(GameManager.GameState.PlacingPlayer);
        
        // Highlight les 4 positions possibles
        HighlightSpawnPositions();
        
        isWaitingForPlayerPlacement = true;
    }
    
    private void HighlightSpawnPositions()
    {
        if (currentMap == null || currentMap.playerSpawnPositions == null)
        {
            Debug.LogError("[CombatStarter] No map data or spawn positions configured!");
            return;
        }
        
        highlightedSpawnPositions.Clear();
        
        foreach (Vector2Int spawnPos in currentMap.playerSpawnPositions)
        {
            if (gridSystem.IsValidGridPosition(spawnPos))
            {
                // Highlight la case
                if (spawnHighlightMaterial != null)
                {
                    gridSystem.HighlightTile(spawnPos, spawnHighlightMaterial);
                }
                
                highlightedSpawnPositions.Add(spawnPos);
            }
        }
        
        Debug.Log($"[CombatStarter] {highlightedSpawnPositions.Count} spawn positions available");
    }
    
    #endregion
    
    #region Input Handling
    
    private void Update()
    {
        if (isWaitingForPlayerPlacement)
        {
            HandlePlayerPlacementInput();
        }
    }
    
    private void HandlePlayerPlacementInput()
    {
        // Clic gauche pour placer
        if (Input.GetMouseButtonDown(0))
        {
            Vector2Int clickedPos = GetMouseGridPosition();
            
            if (highlightedSpawnPositions.Contains(clickedPos))
            {
                PlacePlayer(clickedPos);
            }
            else
            {
                Debug.Log("[CombatStarter] Invalid spawn position clicked");
            }
        }
    }
    
    private Vector2Int GetMouseGridPosition()
    {
        Ray ray = Camera.main.ScreenPointToRay(Input.mousePosition);
        RaycastHit hit;
        
        if (Physics.Raycast(ray, out hit))
        {
            Vector3 worldPos = hit.point;
            return gridSystem.WorldToGrid(worldPos);
        }
        
        return new Vector2Int(-1, -1);
    }
    
    #endregion
    
    #region Spawn Entities
    
    private void PlacePlayer(Vector2Int position)
    {
        Debug.Log($"[CombatStarter] Placing player at {position}");
        
        // NOUVEAU : Reset les highlights des spawn positions
        foreach (Vector2Int spawnPos in highlightedSpawnPositions)
        {
            gridSystem.ResetTile(spawnPos);
        }
        highlightedSpawnPositions.Clear();
        
        // Spawner le joueur
        Vector3 worldPos = gridSystem.GridToWorld(position);
        
        if (playerPrefab != null)
        {
            playerInstance = Instantiate(playerPrefab, worldPos, Quaternion.identity);
            playerInstance.name = "Player";
            playerInstance.tag = "Player";
        }
        else
        {
            Debug.LogError("[CombatStarter] Player prefab not assigned!");
        }
        
        isWaitingForPlayerPlacement = false;
        
        // Démarrer le combat
        StartCombat();
    }
    
    private void SpawnEnemies()
    {
        if (currentMap == null || currentMap.enemySpawnPositions == null)
        {
            Debug.LogWarning("[CombatStarter] No enemy spawn positions configured");
            return;
        }
        
        foreach (Vector2Int enemyPos in currentMap.enemySpawnPositions)
        {
            if (!gridSystem.IsValidGridPosition(enemyPos))
            {
                Debug.LogWarning($"[CombatStarter] Invalid enemy position: {enemyPos}");
                continue;
            }
            
            Vector3 worldPos = gridSystem.GridToWorld(enemyPos);
            
            if (enemyPrefab != null)
            {
                GameObject enemy = Instantiate(enemyPrefab, worldPos, Quaternion.identity);
                enemy.name = $"Enemy_{enemyPos.x}_{enemyPos.y}";
            }
            else
            {
                Debug.LogError("[CombatStarter] Enemy prefab not assigned!");
            }
        }
        
        Debug.Log($"[CombatStarter] Spawned {currentMap.enemySpawnPositions.Length} enemies");
    }
    
    private void StartCombat()
    {
        Debug.Log("[CombatStarter] Combat started!");
        
        // Changer l'état du jeu
        gameManager.ChangeState(GameManager.GameState.InDungeon);
    }
    
    #endregion
    
    #region Debug
    
    private void OnDrawGizmos()
    {
        if (currentMap == null || gridSystem == null) return;
        
        // Dessiner les positions de spawn du joueur
        Gizmos.color = Color.green;
        foreach (Vector2Int spawnPos in currentMap.playerSpawnPositions)
        {
            Vector3 worldPos = gridSystem.GridToWorld(spawnPos);
            Gizmos.DrawWireCube(worldPos + Vector3.up * 0.5f, Vector3.one * 0.8f);
        }
        
        // Dessiner les positions de spawn des ennemis
        Gizmos.color = Color.red;
        if (currentMap.enemySpawnPositions != null)
        {
            foreach (Vector2Int enemyPos in currentMap.enemySpawnPositions)
            {
                Vector3 worldPos = gridSystem.GridToWorld(enemyPos);
                Gizmos.DrawWireCube(worldPos + Vector3.up * 0.5f, Vector3.one * 0.8f);
            }
        }
    }
    
    #endregion
}