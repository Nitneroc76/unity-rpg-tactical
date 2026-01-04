using UnityEngine;
using TMPro;

/// <summary>
/// Gère la création de textes flottants (dégâts, soins, etc.)
/// </summary>
public class FloatingTextManager : MonoBehaviour
{
    public static FloatingTextManager Instance { get; private set; }
    
    [Header("Prefab")]
    [SerializeField] private GameObject floatingTextPrefab;
    
    [Header("Canvas")]
    [SerializeField] private Canvas canvas;
    
    private GridSystem gridSystem;
    private Camera mainCamera;
    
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
        gridSystem = GridSystem.Instance;
        mainCamera = Camera.main;
        
        // Si pas de canvas assigné, utiliser le premier trouvé
        if (canvas == null)
        {
            canvas = FindObjectOfType<Canvas>();
        }
    }
    
    /// <summary>
    /// Afficher un texte de dégâts
    /// </summary>
    public void ShowDamage(int damage, Vector2Int gridPosition, bool isCritical = false)
    {
        Color color = isCritical ? new Color(1f, 0.5f, 0f) : Color.red; // Orange pour critique, rouge pour normal
        string text = isCritical ? $"{damage}!" : damage.ToString();
        
        CreateFloatingText(text, gridPosition, color);
    }
    
    /// <summary>
    /// Afficher un texte de soin
    /// </summary>
    public void ShowHealing(int amount, Vector2Int gridPosition)
    {
        CreateFloatingText($"+{amount}", gridPosition, Color.green);
    }
    
    /// <summary>
    /// Afficher un texte personnalisé
    /// </summary>
    public void ShowText(string message, Vector2Int gridPosition, Color color)
    {
        CreateFloatingText(message, gridPosition, color);
    }
    
    private void CreateFloatingText(string message, Vector2Int gridPosition, Color color)
    {
        if (floatingTextPrefab == null || canvas == null)
        {
            Debug.LogWarning("[FloatingTextManager] Prefab or Canvas not assigned!");
            return;
        }
        
        // Convertir position grille → monde
        Vector3 worldPosition = gridSystem.GridToWorld(gridPosition);
        worldPosition += Vector3.up * 1.5f; // Au-dessus du personnage
        
        // Convertir monde → écran
        Vector2 screenPosition = RectTransformUtility.WorldToScreenPoint(mainCamera, worldPosition);
        
        // Créer le texte
        GameObject textObj = Instantiate(floatingTextPrefab, canvas.transform);
        RectTransform rectTransform = textObj.GetComponent<RectTransform>();
        
        // Positionner
        Vector2 localPoint;
        RectTransformUtility.ScreenPointToLocalPointInRectangle(
            canvas.GetComponent<RectTransform>(),
            screenPosition,
            canvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : mainCamera,
            out localPoint
        );
        
        rectTransform.anchoredPosition = localPoint;
        
        // Initialiser
        FloatingText floatingText = textObj.GetComponent<FloatingText>();
        if (floatingText != null)
        {
            floatingText.Initialize(message, color);
        }
    }
}