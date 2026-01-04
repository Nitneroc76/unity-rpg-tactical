using UnityEngine;
using UnityEngine.UI;
using System.Collections.Generic;

/// <summary>
/// Gère la barre de sorts/invocations/déplacement
/// </summary>
public class HotbarUI : MonoBehaviour
{
    [Header("Buttons")]
    [SerializeField] private Button moveButton;
    [SerializeField] private Button[] spellButtons = new Button[4]; // A, Z, E, R
    
    [Header("Player Reference")]
    [SerializeField] private CharacterController playerController;
    [SerializeField] private SpellController spellController;
    
    [Header("Preview Materials")]
    [SerializeField] private Material movePreviewMaterial;
    [SerializeField] private Material spellRangePreviewMaterial;
    [SerializeField] private Material spellRangeBlockedMaterial; // NOUVEAU
    [SerializeField] private Material spellTargetPreviewMaterial;
    
    private GridSystem gridSystem;
    
    // Move preview
    private bool isMovePreviewActive = false;
    private List<Vector2Int> reachableTiles = new List<Vector2Int>();
    
    // Spell preview
    private bool isSpellPreviewActive = false;
    private int activeSpellIndex = -1;
    private List<Vector2Int> spellValidTiles = new List<Vector2Int>();
    private List<Vector2Int> spellBlockedTiles = new List<Vector2Int>();
    
    // Hover
    private Vector2Int lastHoveredTile = new Vector2Int(-1, -1);
    
    #region Initialization
    
    private void Start()
    {
        gridSystem = GridSystem.Instance;
        
        // Connecter le bouton de déplacement
        if (moveButton != null)
        {
            moveButton.onClick.AddListener(OnMoveButtonClicked);
        }
        
        // Connecter les boutons de sorts
        for (int i = 0; i < spellButtons.Length; i++)
        {
            int spellIndex = i; // Capture pour la closure
            if (spellButtons[i] != null)
            {
                spellButtons[i].onClick.AddListener(() => OnSpellButtonClicked(spellIndex));
            }
        }
        
        // S'abonner aux événements de la grille pour refresh
        EventBus.Subscribe<ActionPointsChangedEvent>(OnActionPointsChanged);
        
        // Trouver le joueur
        StartCoroutine(FindPlayerWhenReady());
    }
    
    private System.Collections.IEnumerator FindPlayerWhenReady()
    {
        // Attendre que le joueur soit spawné
        while (playerController == null)
        {
            GameObject playerObj = GameObject.FindGameObjectWithTag("Player");
            if (playerObj != null)
            {
                playerController = playerObj.GetComponent<CharacterController>();
                spellController = playerObj.GetComponent<SpellController>();
                
                if (playerController != null && playerController.IsPlayer)
                {
                    Debug.Log("[HotbarUI] Player found and connected ✅");
                    InitializeSpellButtons();
                    break;
                }
            }
            yield return new WaitForSeconds(0.2f);
        }
    }
    
    private void OnDestroy()
    {
        // Se désabonner
        EventBus.Unsubscribe<ActionPointsChangedEvent>(OnActionPointsChanged);
    }
    
    #endregion
    
    #region Event Handlers
    
    private void OnActionPointsChanged(ActionPointsChangedEvent evt)
    {
        // Rafraîchir les previews actives
        if (isMovePreviewActive)
        {
            RefreshMovePreview();
        }
        else if (isSpellPreviewActive)
        {
            RefreshSpellPreview();
        }
    }
    
    #endregion
    
    #region Input Handling
    
    private void Update()
    {
        // Raccourcis clavier (mapping AZERTY → QWERTY)
        if (Input.GetKeyDown(KeyCode.D))
        {
            OnMoveButtonClicked();
        }
        
        if (Input.GetKeyDown(KeyCode.Q)) // A en AZERTY
        {
            OnSpellButtonClicked(0);
        }
        
        if (Input.GetKeyDown(KeyCode.W)) // Z en AZERTY
        {
            OnSpellButtonClicked(1);
        }
        
        if (Input.GetKeyDown(KeyCode.E))
        {
            OnSpellButtonClicked(2);
        }
        
        if (Input.GetKeyDown(KeyCode.R))
        {
            OnSpellButtonClicked(3);
        }
        
        // Gérer le hover dans les previews
        if (isSpellPreviewActive || isMovePreviewActive)
        {
            UpdateHoverPreview();
        }
        
        // Gérer les clics selon le mode actif
        if (isMovePreviewActive)
        {
            HandleMovePreviewClick();
        }
        else if (isSpellPreviewActive)
        {
            HandleSpellPreviewClick();
        }
        
        // Annuler avec Echap ou clic droit
        if ((isMovePreviewActive || isSpellPreviewActive) && 
            (Input.GetKeyDown(KeyCode.Escape) || Input.GetMouseButtonDown(1)))
        {
            CancelAllPreviews();
        }
    }
    
    #endregion
    
    #region Move Preview
    
    private void OnMoveButtonClicked()
    {
        if (playerController == null)
        {
            Debug.LogWarning("[HotbarUI] No player controller found!");
            return;
        }
        
        if (isMovePreviewActive)
        {
            // Même bouton → Désactiver
            CancelAllPreviews();
        }
        else
        {
            // Annuler les autres previews puis activer celle-ci
            CancelAllPreviews();
            ShowMovePreview();
        }
    }
    
    private void ShowMovePreview()
    {
        if (playerController == null || gridSystem == null) return;
        
        // Calculer toutes les cases accessibles
        reachableTiles = GetReachableTiles(playerController.GridPosition, (int)playerController.CurrentPM);
        
        if (reachableTiles.Count == 0)
        {
            Debug.Log("[HotbarUI] No tiles in range (not enough PM)");
            return;
        }
        
        // Highlight les cases
        if (movePreviewMaterial != null)
        {
            gridSystem.HighlightTiles(reachableTiles, movePreviewMaterial);
        }
        
        isMovePreviewActive = true;
        
        Debug.Log($"[HotbarUI] Move preview active ({reachableTiles.Count} tiles)");
    }

    private void InitializeSpellButtons()
    {
        for (int i = 0; i < spellButtons.Length; i++)
        {
            if (spellButtons[i] != null)
            {
                // Le script est sur le MÊME GameObject que le Button
                SpellButtonUI buttonUI = spellButtons[i].GetComponent<SpellButtonUI>();
                
                if (buttonUI == null)
                {
                    Debug.LogWarning($"[HotbarUI] No SpellButtonUI on button {i}!");
                }
                else
                {
                    buttonUI.Initialize(spellController, playerController, i);
                    Debug.Log($"[HotbarUI] Button {i} initialized ✅");
                }
            }
        }
        
        Debug.Log("[HotbarUI] Spell buttons initialization complete");
    }
    
    private void RefreshMovePreview()
    {
        if (!isMovePreviewActive) return;
        
        // Sauvegarder la case actuellement survolée
        Vector2Int currentHover = lastHoveredTile;
        
        // Reset l'ancien preview
        gridSystem.ResetAllTiles();
        
        // Recalculer les cases accessibles
        reachableTiles = GetReachableTiles(playerController.GridPosition, (int)playerController.CurrentPM);
        
        if (reachableTiles.Count == 0)
        {
            isMovePreviewActive = false;
            lastHoveredTile = new Vector2Int(-1, -1);
            return;
        }
        
        // Réappliquer le highlight de base
        if (movePreviewMaterial != null)
        {
            gridSystem.HighlightTiles(reachableTiles, movePreviewMaterial);
        }
        
        // Réappliquer le hover si la case est toujours valide
        if (currentHover != new Vector2Int(-1, -1) && reachableTiles.Contains(currentHover))
        {
            if (spellTargetPreviewMaterial != null)
            {
                gridSystem.HighlightTile(currentHover, spellTargetPreviewMaterial);
            }
            lastHoveredTile = currentHover;
        }
        else
        {
            lastHoveredTile = new Vector2Int(-1, -1);
        }
    }
    
    private void CancelMovePreview()
    {
        if (!isMovePreviewActive) return;
        
        gridSystem.ResetAllTiles();
        reachableTiles.Clear();
        isMovePreviewActive = false;
    }
    
    private void HandleMovePreviewClick()
    {
        if (Input.GetMouseButtonDown(0)) // Clic gauche
        {
            Vector2Int clickedPos = GetMouseGridPosition();
            
            if (reachableTiles.Contains(clickedPos))
            {
                // Trouver le chemin sans diagonale
                List<Vector2Int> path = FindPath(playerController.GridPosition, clickedPos);
                
                if (path != null && path.Count > 0)
                {
                    // Déplacer le joueur le long du chemin
                    StartCoroutine(MoveAlongPath(path));
                }
            }
        }
    }
    
    private System.Collections.IEnumerator MoveAlongPath(List<Vector2Int> path)
    {
        // Annuler le preview
        CancelAllPreviews();
        
        // Déplacer case par case
        foreach (Vector2Int nextPos in path)
        {
            bool moveComplete = false;
            
            playerController.MoveTo(nextPos, () => 
            {
                moveComplete = true;
            });
            
            // Attendre que le déplacement soit terminé
            yield return new WaitUntil(() => moveComplete);
        }
    }
    
    #endregion
    
    #region Spell Preview
    
    private void OnSpellButtonClicked(int spellIndex)
    {
        Debug.Log($"[HotbarUI] OnSpellButtonClicked called with index {spellIndex}");
        
        if (spellController == null)
        {
            Debug.LogError("[HotbarUI] SpellController is NULL!");
            return;
        }
        
        Debug.Log($"[HotbarUI] SpellController found, checking spell slot {spellIndex}");
        
        // Vérifier que le sort existe
        if (spellController.EquippedSpells[spellIndex] == null)
        {
            Debug.LogWarning($"[HotbarUI] No spell equipped in slot {spellIndex}");
            return;
        }
        
        Debug.Log($"[HotbarUI] Spell found: {spellController.EquippedSpells[spellIndex].spellName}");
        
        if (isSpellPreviewActive && activeSpellIndex == spellIndex)
        {
            // Même bouton → Désactiver
            Debug.Log("[HotbarUI] Same spell button, canceling preview");
            CancelAllPreviews();
        }
        else
        {
            // Annuler les autres previews puis activer celle-ci
            Debug.Log("[HotbarUI] Different spell, showing preview");
            CancelAllPreviews();
            ShowSpellPreview(spellIndex);
        }
    }
    
    private void ShowSpellPreview(int spellIndex)
    {
        if (!spellController.CanCastSpell(spellIndex))
        {
            Debug.Log($"[HotbarUI] Cannot cast spell {spellIndex} (not enough PA or on cooldown)");
            return;
        }
        
        SpellData spell = spellController.EquippedSpells[spellIndex];
        
        // Calculer les cases valides ET bloquées
        var (validTiles, blockedTiles) = spellController.GetTilesInRangeWithLOS(spell);
        
        spellValidTiles = validTiles;
        spellBlockedTiles = blockedTiles;
        
        if (spellValidTiles.Count == 0 && spellBlockedTiles.Count == 0)
        {
            Debug.Log($"[HotbarUI] No tiles in range for {spell.spellName}");
            return;
        }
        
        // Highlight les cases valides (opaques)
        if (spellRangePreviewMaterial != null && spellValidTiles.Count > 0)
        {
            gridSystem.HighlightTiles(spellValidTiles, spellRangePreviewMaterial);
        }
        
        // Highlight les cases bloquées (transparentes)
        if (spellRangeBlockedMaterial != null && spellBlockedTiles.Count > 0)
        {
            gridSystem.HighlightTiles(spellBlockedTiles, spellRangeBlockedMaterial);
        }
        
        isSpellPreviewActive = true;
        activeSpellIndex = spellIndex;
        
        Debug.Log($"[HotbarUI] Spell preview active: {spell.spellName} ({spellValidTiles.Count} valid, {spellBlockedTiles.Count} blocked)");
    }
    
    private void RefreshSpellPreview()
    {
        if (!isSpellPreviewActive || activeSpellIndex < 0) return;
        
        // Sauvegarder la case actuellement survolée
        Vector2Int currentHover = lastHoveredTile;
        
        // Reset l'ancien preview
        gridSystem.ResetAllTiles();
        
        // Vérifier qu'on peut toujours lancer le sort
        if (!spellController.CanCastSpell(activeSpellIndex))
        {
            CancelSpellPreview();
            return;
        }
        
        SpellData spell = spellController.EquippedSpells[activeSpellIndex];
        
        // Recalculer les cases valides ET bloquées
        var (validTiles, blockedTiles) = spellController.GetTilesInRangeWithLOS(spell);
        
        spellValidTiles = validTiles;
        spellBlockedTiles = blockedTiles;
        
        if (spellValidTiles.Count == 0 && spellBlockedTiles.Count == 0)
        {
            CancelSpellPreview();
            return;
        }
        
        // Réappliquer le highlight de base
        if (spellRangePreviewMaterial != null && spellValidTiles.Count > 0)
        {
            gridSystem.HighlightTiles(spellValidTiles, spellRangePreviewMaterial);
        }
        
        if (spellRangeBlockedMaterial != null && spellBlockedTiles.Count > 0)
        {
            gridSystem.HighlightTiles(spellBlockedTiles, spellRangeBlockedMaterial);
        }
        
        // Réappliquer le hover si la case est toujours valide
        if (currentHover != new Vector2Int(-1, -1) && spellValidTiles.Contains(currentHover))
        {
            if (spellTargetPreviewMaterial != null)
            {
                gridSystem.HighlightTile(currentHover, spellTargetPreviewMaterial);
            }
            lastHoveredTile = currentHover;
        }
        else
        {
            lastHoveredTile = new Vector2Int(-1, -1);
        }
    }
    
    private void CancelSpellPreview()
    {
        if (!isSpellPreviewActive) return;
        
        gridSystem.ResetAllTiles();
        spellValidTiles.Clear();
        spellBlockedTiles.Clear();
        isSpellPreviewActive = false;
        activeSpellIndex = -1;
    }
    
    private void HandleSpellPreviewClick()
    {
        if (Input.GetMouseButtonDown(0)) // Clic gauche
        {
            Vector2Int clickedPos = GetMouseGridPosition();
            
            // Seulement les cases VALIDES sont cliquables
            if (spellValidTiles.Contains(clickedPos))
            {
                // Lancer le sort
                bool success = spellController.CastSpell(activeSpellIndex, clickedPos);
                
                if (success)
                {
                    // Annuler le preview
                    CancelAllPreviews();
                }
            }
            else if (spellBlockedTiles.Contains(clickedPos))
            {
                Debug.Log("[HotbarUI] Cannot target blocked tile (no line of sight)");
            }
        }
    }
    
    #endregion
    
    #region Helpers
    
    private void UpdateHoverPreview()
    {
        Vector2Int hoveredTile = GetMouseGridPosition();
        
        // Si on survole une nouvelle case
        if (hoveredTile != lastHoveredTile)
        {
            // Reset l'ancienne case survolée
            if (lastHoveredTile != new Vector2Int(-1, -1))
            {
                // Remettre le matériau de preview normal
                if (isMovePreviewActive && reachableTiles.Contains(lastHoveredTile))
                {
                    gridSystem.HighlightTile(lastHoveredTile, movePreviewMaterial);
                }
                else if (isSpellPreviewActive)
                {
                    if (spellValidTiles.Contains(lastHoveredTile))
                    {
                        gridSystem.HighlightTile(lastHoveredTile, spellRangePreviewMaterial);
                    }
                    else if (spellBlockedTiles.Contains(lastHoveredTile))
                    {
                        gridSystem.HighlightTile(lastHoveredTile, spellRangeBlockedMaterial);
                    }
                }
            }
            
            // Highlight la nouvelle case survolée
            if (hoveredTile != new Vector2Int(-1, -1))
            {
                if (isMovePreviewActive && reachableTiles.Contains(hoveredTile))
                {
                    if (spellTargetPreviewMaterial != null)
                    {
                        gridSystem.HighlightTile(hoveredTile, spellTargetPreviewMaterial);
                    }
                }
                else if (isSpellPreviewActive && spellValidTiles.Contains(hoveredTile))
                {
                    if (spellTargetPreviewMaterial != null)
                    {
                        gridSystem.HighlightTile(hoveredTile, spellTargetPreviewMaterial);
                    }
                }
            }
            
            lastHoveredTile = hoveredTile;
        }
    }
    
    private void CancelAllPreviews()
    {
        lastHoveredTile = new Vector2Int(-1, -1);
        CancelMovePreview();
        CancelSpellPreview();
    }
    
    private Vector2Int GetMouseGridPosition()
    {
        Ray ray = Camera.main.ScreenPointToRay(Input.mousePosition);
        RaycastHit hit;
        
        if (Physics.Raycast(ray, out hit))
        {
            return gridSystem.WorldToGrid(hit.point);
        }
        
        return new Vector2Int(-1, -1);
    }
    
    #endregion
    
    #region Pathfinding (Move)
    
    private List<Vector2Int> GetReachableTiles(Vector2Int start, int range)
    {
        List<Vector2Int> reachable = new List<Vector2Int>();
        Queue<(Vector2Int pos, int dist)> queue = new Queue<(Vector2Int, int)>();
        HashSet<Vector2Int> visited = new HashSet<Vector2Int>();
        
        queue.Enqueue((start, 0));
        visited.Add(start);
        
        while (queue.Count > 0)
        {
            var (current, distance) = queue.Dequeue();
            
            if (distance > 0 && distance <= range)
            {
                reachable.Add(current);
            }
            
            if (distance < range)
            {
                foreach (Vector2Int neighbor in gridSystem.GetWalkableNeighbors(current))
                {
                    if (!visited.Contains(neighbor))
                    {
                        visited.Add(neighbor);
                        queue.Enqueue((neighbor, distance + 1));
                    }
                }
            }
        }
        
        return reachable;
    }
    
    private List<Vector2Int> FindPath(Vector2Int start, Vector2Int goal)
    {
        Dictionary<Vector2Int, Vector2Int> cameFrom = new Dictionary<Vector2Int, Vector2Int>();
        Dictionary<Vector2Int, int> gScore = new Dictionary<Vector2Int, int>();
        
        PriorityQueue<Vector2Int> openSet = new PriorityQueue<Vector2Int>();
        
        gScore[start] = 0;
        openSet.Enqueue(start, 0);
        
        while (openSet.Count > 0)
        {
            Vector2Int current = openSet.Dequeue();
            
            if (current == goal)
            {
                return ReconstructPath(cameFrom, current);
            }
            
            foreach (Vector2Int neighbor in gridSystem.GetWalkableNeighbors(current))
            {
                int tentativeGScore = gScore[current] + 1;
                
                if (!gScore.ContainsKey(neighbor) || tentativeGScore < gScore[neighbor])
                {
                    cameFrom[neighbor] = current;
                    gScore[neighbor] = tentativeGScore;
                    int fScore = tentativeGScore + gridSystem.GetManhattanDistance(neighbor, goal);
                    openSet.Enqueue(neighbor, fScore);
                }
            }
        }
        
        return null;
    }
    
    private List<Vector2Int> ReconstructPath(Dictionary<Vector2Int, Vector2Int> cameFrom, Vector2Int current)
    {
        List<Vector2Int> path = new List<Vector2Int>();
        
        while (cameFrom.ContainsKey(current))
        {
            path.Add(current);
            current = cameFrom[current];
        }
        
        path.Reverse();
        return path;
    }
    
    #endregion
}

/// <summary>
/// Priority Queue simple pour A*
/// </summary>
public class PriorityQueue<T>
{
    private List<(T item, int priority)> elements = new List<(T, int)>();
    
    public int Count => elements.Count;
    
    public void Enqueue(T item, int priority)
    {
        elements.Add((item, priority));
    }
    
    public T Dequeue()
    {
        int bestIndex = 0;
        
        for (int i = 1; i < elements.Count; i++)
        {
            if (elements[i].priority < elements[bestIndex].priority)
            {
                bestIndex = i;
            }
        }
        
        T bestItem = elements[bestIndex].item;
        elements.RemoveAt(bestIndex);
        return bestItem;
    }
}