using UnityEngine;
using TMPro;

/// <summary>
/// Texte qui apparaît et monte au-dessus d'un personnage (dégâts, soins, etc.)
/// </summary>
public class FloatingText : MonoBehaviour
{
    [Header("Animation Settings")]
    [SerializeField] private float moveSpeed = 2f;
    [SerializeField] private float fadeSpeed = 1f;
    [SerializeField] private float lifetime = 2f;
    
    private TextMeshProUGUI textMesh;
    private RectTransform rectTransform;
    private CanvasGroup canvasGroup;
    
    private float timer = 0f;
    private Vector3 moveDirection = Vector3.up;
    
    private void Awake()
    {
        textMesh = GetComponent<TextMeshProUGUI>();
        rectTransform = GetComponent<RectTransform>();
        
        // Ajouter CanvasGroup pour le fade
        canvasGroup = gameObject.AddComponent<CanvasGroup>();
    }
    
    private void Update()
    {
        // Monter
        rectTransform.anchoredPosition += (Vector2)(moveDirection * moveSpeed * Time.deltaTime * 100f);
        
        // Fade out
        timer += Time.deltaTime;
        float alpha = 1f - (timer / lifetime);
        canvasGroup.alpha = alpha;
        
        // Détruire quand invisible
        if (timer >= lifetime)
        {
            Destroy(gameObject);
        }
    }
    
    /// <summary>
    /// Initialiser le texte avec un message et une couleur
    /// </summary>
    public void Initialize(string message, Color color)
    {
        if (textMesh != null)
        {
            textMesh.text = message;
            textMesh.color = color;
        }
    }
}