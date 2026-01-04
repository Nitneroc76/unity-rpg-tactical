using UnityEngine;
using System.Collections.Generic;

/// <summary>
/// Gère la grille de combat tactique dynamique
/// </summary>
public class GridSystem : MonoBehaviour
{
    public static GridSystem Instance { get; private set; }
    
    [Header("Grid Configuration")]
    [SerializeField] private int gridWidth = 10;
    [SerializeField] private int gridHeight = 10;
    public int GridWidth => gridWidth;
    public int GridHeight => gridHeight;
    [SerializeField] private float tileSize = 1f;
    
    [Header("Prefab")]
    [SerializeField] private GameObject tilePrefab;
    
    [Header("Materials")]
    [SerializeField] private Material normalMaterialEven;
    [SerializeField] private Material normalMaterialOdd;
    [SerializeField] private Material hoverMaterial;
    [SerializeField] private Material movePreviewMaterial;
    [SerializeField] private Material attackPreviewMaterial;
    [SerializeField] private Material spawnPreviewMaterial;
    
    // Grille de tiles
    private GameObject[,] tiles;
    private TileType[,] tileTypes;
    
    // Dictionnaire : Position → Entité sur cette case
    private Dictionary<Vector2Int, GameObject> occupiedTiles = new Dictionary<Vector2Int, GameObject>();
    
    // Properties
    public int Width => gridWidth;
    public int Height => gridHeight;
    public float TileSize => tileSize;
    
    #region Initialization
    
    private void Awake()
    {
        if (Instance == null)
        {
            Instance = this;
        }
        else
        {
            Destroy(gameObject);
            return;
        }
    }
    
    private void Start()
    {
        GenerateGrid();
    }
    
    private void GenerateGrid()
    {
        tiles = new GameObject[gridWidth, gridHeight];
        tileTypes = new TileType[gridWidth, gridHeight];
        
        for (int x = 0; x < gridWidth; x++)
        {
            for (int y = 0; y < gridHeight; y++)
            {
                // Position monde de la tile
                Vector3 worldPosition = new Vector3(x * tileSize, 0, y * tileSize);
                
                // Créer la tile
                GameObject tile = CreateTile(worldPosition, x, y);
                tile.name = $"Tile_{x}_{y}";
                
                // Stocker dans le tableau
                tiles[x, y] = tile;
                tileTypes[x, y] = TileType.Normal; // Par défaut
            }
        }
        
        // Centrer la caméra sur la grille
        //CenterCameraOnGrid();
        
        Debug.Log($"[GridSystem] Generated grid {gridWidth}x{gridHeight}");
    }
    
    private GameObject CreateTile(Vector3 position, int x, int y)
    {
        GameObject tile;
        
        if (tilePrefab != null)
        {
            tile = Instantiate(tilePrefab, position, Quaternion.identity, transform);
        }
        else
        {
            // Créer un cube par défaut si pas de prefab
            tile = GameObject.CreatePrimitive(PrimitiveType.Cube);
            tile.transform.position = position;
            tile.transform.localScale = new Vector3(tileSize * 0.95f, 0.1f, tileSize * 0.95f);
            tile.transform.parent = transform;
        }
        
        // Matériau alterné (damier)
        MeshRenderer renderer = tile.GetComponent<MeshRenderer>();
        if (renderer != null)
        {
            bool isEven = (x + y) % 2 == 0;
            
            if (normalMaterialEven != null && normalMaterialOdd != null)
            {
                renderer.material = isEven ? normalMaterialEven : normalMaterialOdd;
            }
            else
            {
                // Couleur par défaut si pas de matériau
                renderer.material = new Material(Shader.Find("Standard"));
                renderer.material.color = isEven ? Color.white : Color.gray;
            }
        }
        
        return tile;
    }
    
    private void CenterCameraOnGrid()
    {
        Camera mainCamera = Camera.main;
        if (mainCamera != null)
        {
            Vector3 gridCenter = new Vector3(
                (gridWidth - 1) * tileSize / 2f,
                10f,
                (gridHeight - 1) * tileSize / 2f
            );
            
            mainCamera.transform.position = gridCenter + new Vector3(0, 10, -10);
            mainCamera.transform.LookAt(gridCenter);
        }
    }
    
    #endregion
    
    #region Position Conversion
    
    /// <summary>
    /// Convertir position monde → position grille
    /// </summary>
    public Vector2Int WorldToGrid(Vector3 worldPosition)
    {
        int x = Mathf.RoundToInt(worldPosition.x / tileSize);
        int y = Mathf.RoundToInt(worldPosition.z / tileSize);
        return new Vector2Int(x, y);
    }
    
    /// <summary>
    /// Convertir position grille → position monde
    /// </summary>
    public Vector3 GridToWorld(Vector2Int gridPosition)
    {
        return new Vector3(
            gridPosition.x * tileSize,
            0.05f, // Légèrement au-dessus du sol
            gridPosition.y * tileSize
        );
    }
    
    /// <summary>
    /// Vérifier si une position grille est valide
    /// </summary>
    public bool IsValidGridPosition(Vector2Int position)
    {
        return position.x >= 0 && position.x < gridWidth &&
               position.y >= 0 && position.y < gridHeight;
    }
    
    #endregion
    
    #region Tile Occupation
    
    /// <summary>
    /// Enregistrer qu'une entité occupe une case
    /// </summary>
    public void OccupyTile(Vector2Int position, GameObject entity)
    {
        if (!IsValidGridPosition(position))
        {
            Debug.LogWarning($"[GridSystem] Invalid position: {position}");
            return;
        }
        
        occupiedTiles[position] = entity;
    }
    
    /// <summary>
    /// Libérer une case
    /// </summary>
    public void FreeTile(Vector2Int position)
    {
        if (occupiedTiles.ContainsKey(position))
        {
            occupiedTiles.Remove(position);
        }
    }
    
    /// <summary>
    /// Vérifier si une case est occupée
    /// </summary>
    public bool IsTileOccupied(Vector2Int position)
    {
        return occupiedTiles.ContainsKey(position);
    }
    
    /// <summary>
    /// Obtenir l'entité sur une case
    /// </summary>
    public GameObject GetEntityAt(Vector2Int position)
    {
        return occupiedTiles.ContainsKey(position) ? occupiedTiles[position] : null;
    }
    
    #endregion
    
    #region Tile Types & Line of Sight
    
    /// <summary>
    /// Définir le type d'une case
    /// </summary>
    public void SetTileType(Vector2Int position, TileType type)
    {
        if (!IsValidGridPosition(position)) return;
        
        tileTypes[position.x, position.y] = type;
    }
    
    /// <summary>
    /// Obtenir le type d'une case
    /// </summary>
    public TileType GetTileType(Vector2Int position)
    {
        if (!IsValidGridPosition(position)) return TileType.Normal;
        
        return tileTypes[position.x, position.y];
    }
    
    /// <summary>
    /// Vérifier si une case bloque le déplacement
    /// </summary>
    public bool IsWalkable(Vector2Int position)
    {
        if (!IsValidGridPosition(position)) return false;
        if (IsTileOccupied(position)) return false;
        
        TileType type = GetTileType(position);
        return type != TileType.Tree && type != TileType.Rock;
    }
    
   /// <summary>
    /// Vérifie s'il y a une ligne de vue entre deux positions
    /// Utilise l'algorithme de Bresenham
    /// </summary>
    public bool HasLineOfSight(Vector2Int from, Vector2Int to, bool ignoreEntities = false)
    {
        if (from == to) return true;
        
        // Algorithme de Bresenham pour tracer une ligne
        int dx = Mathf.Abs(to.x - from.x);
        int dy = Mathf.Abs(to.y - from.y);
        
        int x = from.x;
        int y = from.y;
        
        int stepX = from.x < to.x ? 1 : -1;
        int stepY = from.y < to.y ? 1 : -1;
        
        int error = dx - dy;
        
        // Parcourir toutes les cases entre from et to
        while (x != to.x || y != to.y)
        {
            Vector2Int currentPos = new Vector2Int(x, y);
            
            // Ne pas vérifier la case de départ
            if (currentPos != from)
            {
                // Vérifier si la case bloque la ligne de vue
                if (BlocksLineOfSight(currentPos, ignoreEntities))
                {
                    return false; // Ligne de vue bloquée
                }
            }
            
            int error2 = error * 2;
            
            if (error2 > -dy)
            {
                error -= dy;
                x += stepX;
            }
            
            if (error2 < dx)
            {
                error += dx;
                y += stepY;
            }
        }
        
        return true; // Ligne de vue dégagée
    }

    /// <summary>
    /// Vérifie si une case bloque la ligne de vue
    /// </summary>
    private bool BlocksLineOfSight(Vector2Int position, bool ignoreEntities)
    {
        if (!IsValidGridPosition(position))
            return true; // Hors limites = bloqué
        
        // Vérifier le type de case
        TileType tileType = GetTileType(position);
        
        // Les arbres bloquent la ligne de vue
        if (tileType == TileType.Tree)
            return true;
        
        // Les roches ne bloquent PAS la ligne de vue (comme spécifié)
        
        // Vérifier s'il y a une entité sur cette case (personnage)
        if (!ignoreEntities && IsTileOccupied(position))
        {
            // Il y a quelqu'un sur cette case → bloque la ligne de vue
            return true;
        }
        
        return false;
    }
    
    /// <summary>
    /// Algorithme de Bresenham pour tracer une ligne
    /// </summary>
    private List<Vector2Int> GetLinePositions(Vector2Int from, Vector2Int to)
    {
        List<Vector2Int> line = new List<Vector2Int>();
        
        int x0 = from.x, y0 = from.y;
        int x1 = to.x, y1 = to.y;
        
        int dx = Mathf.Abs(x1 - x0);
        int dy = Mathf.Abs(y1 - y0);
        int sx = x0 < x1 ? 1 : -1;
        int sy = y0 < y1 ? 1 : -1;
        int err = dx - dy;
        
        while (true)
        {
            line.Add(new Vector2Int(x0, y0));
            
            if (x0 == x1 && y0 == y1) break;
            
            int e2 = 2 * err;
            
            if (e2 > -dy)
            {
                err -= dy;
                x0 += sx;
            }
            
            if (e2 < dx)
            {
                err += dx;
                y0 += sy;
            }
        }
        
        return line;
    }
    
    #endregion
    
    #region Tile Highlighting
    
    /// <summary>
    /// Highlight une case
    /// </summary>
    public void HighlightTile(Vector2Int position, Material material)
    {
        if (!IsValidGridPosition(position)) return;
        
        MeshRenderer renderer = tiles[position.x, position.y].GetComponent<MeshRenderer>();
        if (renderer != null)
        {
            renderer.material = material;
        }
    }
    
    /// <summary>
    /// Reset une tile à son matériau normal
    /// </summary>
    public void ResetTile(Vector2Int position)
    {
        if (!IsValidGridPosition(position)) return;
        
        bool isEven = (position.x + position.y) % 2 == 0;
        Material normalMat = isEven ? normalMaterialEven : normalMaterialOdd;
        
        MeshRenderer renderer = tiles[position.x, position.y].GetComponent<MeshRenderer>();
        if (renderer != null && normalMat != null)
        {
            renderer.material = normalMat;
        }
    }
    
    /// <summary>
    /// Highlight plusieurs tiles
    /// </summary>
    public void HighlightTiles(List<Vector2Int> positions, Material material)
    {
        foreach (Vector2Int pos in positions)
        {
            HighlightTile(pos, material);
        }
    }
    
    /// <summary>
    /// Reset toutes les tiles
    /// </summary>
    public void ResetAllTiles()
    {
        for (int x = 0; x < gridWidth; x++)
        {
            for (int y = 0; y < gridHeight; y++)
            {
                ResetTile(new Vector2Int(x, y));
            }
        }
    }
    
    #endregion
    
    #region Pathfinding Helpers
    
    /// <summary>
    /// Obtenir les voisins accessibles d'une case
    /// </summary>
    public List<Vector2Int> GetWalkableNeighbors(Vector2Int position)
    {
        List<Vector2Int> neighbors = new List<Vector2Int>();
        
        Vector2Int[] directions = new Vector2Int[]
        {
            new Vector2Int(0, 1),   // Haut
            new Vector2Int(0, -1),  // Bas
            new Vector2Int(1, 0),   // Droite
            new Vector2Int(-1, 0)   // Gauche
        };
        
        foreach (Vector2Int dir in directions)
        {
            Vector2Int neighbor = position + dir;
            
            if (IsWalkable(neighbor))
            {
                neighbors.Add(neighbor);
            }
        }
        
        return neighbors;
    }
    
    /// <summary>
    /// Distance Manhattan entre 2 cases
    /// </summary>
    public int GetManhattanDistance(Vector2Int a, Vector2Int b)
    {
        return Mathf.Abs(a.x - b.x) + Mathf.Abs(a.y - b.y);
    }
    
    #endregion
}

/// <summary>
/// Types de cases
/// </summary>
public enum TileType
{
    Normal,     // Case normale
    Water,      // Eau
    Fire,       // Feu
    Tree,       // Arbre (bloque LDV + infranchissable)
    Rock        // Roche (infranchissable mais permet LDV)
}