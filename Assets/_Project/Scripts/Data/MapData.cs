using UnityEngine;

/// <summary>
/// ScriptableObject contenant la configuration d'une map de combat
/// </summary>
[CreateAssetMenu(fileName = "NewMap", menuName = "RPG/Map Data")]
public class MapData : ScriptableObject
{
    [Header("Grid Size")]
    public int width = 10;
    public int height = 10;
    
    [Header("Player Spawn Positions")]
    [Tooltip("4 positions possibles pour le joueur au début du combat")]
    public Vector2Int[] playerSpawnPositions = new Vector2Int[4]
    {
        new Vector2Int(1, 1),   // Bas-gauche
        new Vector2Int(1, 8),   // Haut-gauche
        new Vector2Int(8, 1),   // Bas-droite
        new Vector2Int(8, 8)    // Haut-droite
    };
    
    [Header("Enemy Spawn Positions")]
    [Tooltip("Positions de spawn des ennemis")]
    public Vector2Int[] enemySpawnPositions = new Vector2Int[]
    {
        new Vector2Int(7, 7)
    };
    
    [Header("Tile Types (Optional)")]
    [Tooltip("Configuration des types de cases spéciales")]
    public TileConfiguration[] specialTiles;
}

/// <summary>
/// Configuration d'une case spéciale
/// </summary>
[System.Serializable]
public class TileConfiguration
{
    public Vector2Int position;
    public TileType type;
}