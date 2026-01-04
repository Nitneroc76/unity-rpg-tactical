using UnityEngine;

/// <summary>
/// Script de test pour déplacer le joueur avec les flèches
/// </summary>
public class PlayerInputTest : MonoBehaviour
{
    [SerializeField] private CharacterController playerController;
    
    private void Update()
    {
        // Déplacement avec les flèches
        if (Input.GetKeyDown(KeyCode.UpArrow))
        {
            TryMove(Vector2Int.up); // Haut (0, 1)
        }
        else if (Input.GetKeyDown(KeyCode.DownArrow))
        {
            TryMove(Vector2Int.down); // Bas (0, -1)
        }
        else if (Input.GetKeyDown(KeyCode.RightArrow))
        {
            TryMove(Vector2Int.right); // Droite (1, 0)
        }
        else if (Input.GetKeyDown(KeyCode.LeftArrow))
        {
            TryMove(Vector2Int.left); // Gauche (-1, 0)
        }
        
        // Afficher les stats dans la console (touche Espace)
        if (Input.GetKeyDown(KeyCode.Space))
        {
            PrintStats();
        }
    }
    
    private void TryMove(Vector2Int direction)
    {
        Vector2Int targetPos = playerController.GridPosition + direction;
        
        if (playerController.CanMoveTo(targetPos))
        {
            playerController.MoveTo(targetPos);
            Debug.Log($"Moving to {targetPos}");
        }
        else
        {
            Debug.Log($"Cannot move to {targetPos} - Not enough PM or blocked");
        }
    }
    
    private void PrintStats()
    {
        Debug.Log($"=== PLAYER STATS ===");
        Debug.Log($"Position: {playerController.GridPosition}");
        Debug.Log($"PA: {playerController.CurrentPA:F1} / {playerController.TotalMaxPA}");
        Debug.Log($"PM: {playerController.CurrentPM:F1} / {playerController.TotalMaxPM}");
        Debug.Log($"HP: {playerController.CurrentHP} / {playerController.TotalMaxHP}");
        Debug.Log($"Attack: {playerController.TotalAttack}");
        Debug.Log($"Defense: {playerController.TotalDefense}");
        Debug.Log($"Speed: {playerController.TotalSpeed}");
        Debug.Log($"PA Regen: {playerController.PARegenRate:F2} PA/sec");
        Debug.Log($"==================");
    }
}