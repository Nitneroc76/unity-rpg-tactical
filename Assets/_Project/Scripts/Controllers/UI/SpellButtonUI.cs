using UnityEngine;
using UnityEngine.UI;
using TMPro;

/// <summary>
/// Gère l'affichage d'un bouton de sort (cooldown, PA insuffisants, etc.)
/// </summary>
public class SpellButtonUI : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private Image iconImage;
    [SerializeField] private Slider cooldownOverlay;
    [SerializeField] private TextMeshProUGUI cooldownText;
    [SerializeField] private TextMeshProUGUI paCostText;
    [SerializeField] private Image buttonImage;
    
    [Header("Colors")]
    [SerializeField] private Color normalColor = Color.white;
    [SerializeField] private Color insufficientPAColor = new Color(0.5f, 0.5f, 0.5f, 1f);
    [SerializeField] private Color paCostNormalColor = new Color(0.4f, 0.8f, 1f); // Bleu
    [SerializeField] private Color paCostInsufficientColor = Color.red;
    
    private SpellController spellController;
    private CharacterController playerController;
    private int spellIndex;
    
    private bool hasRedBorder = false;
    private Outline outline;
    
    public void Initialize(SpellController controller, CharacterController player, int index)
    {
        spellController = controller;
        playerController = player;
        spellIndex = index;
        
        // Ajouter outline pour la bordure rouge
        if (buttonImage != null && outline == null)
        {
            outline = buttonImage.gameObject.AddComponent<Outline>();
            outline.effectColor = Color.red;
            outline.effectDistance = new Vector2(3, 3);
            outline.enabled = false;
        }
    }
    
    private void Update()
    {
        if (spellController == null || playerController == null)
        {
            Debug.LogWarning($"[SpellButtonUI] NULL refs! SC:{spellController != null} PC:{playerController != null}");
            return;
        }
        
        UpdateVisuals();
    }
    
    private void UpdateVisuals()
    {
        SpellData spell = spellController.EquippedSpells[spellIndex];
        if (spell == null)
        {
            Debug.LogWarning($"[SpellButtonUI] Spell at index {spellIndex} is null");
            return;
        }
        
        float cooldown = spellController.GetCooldown(spellIndex);
        bool hasEnoughPA = playerController.HasEnoughPA(spell.paCost);
        
        // COOLDOWN ACTIF
        if (cooldown > 0f)
        {
            ShowCooldown(cooldown, spell.cooldownDuration);
            DisableRedBorder();
        }
        // PAS ASSEZ DE PA
        else if (!hasEnoughPA)
        {
            ShowInsufficientPA();
            EnableRedBorder();
        }
        // DISPONIBLE
        else
        {
            ShowAvailable();
            DisableRedBorder();
        }
    }
    
    private void ShowCooldown(float remaining, float total)
    {
        // Activer l'overlay
        if (cooldownOverlay != null)
        {
            cooldownOverlay.gameObject.SetActive(true);
            
            // Slider de gauche à droite (se vide)
            float fillAmount = remaining / total;
            cooldownOverlay.value = fillAmount;
        }
        
        // Afficher le temps restant
        if (cooldownText != null)
        {
            cooldownText.gameObject.SetActive(true);
            cooldownText.text = $"{remaining:F1}s";
        }
        
        // Icône normale
        if (iconImage != null)
        {
            iconImage.color = normalColor;
        }
        
        // Coût PA normal
        if (paCostText != null)
        {
            paCostText.color = paCostNormalColor;
        }
    }
    
    private void ShowInsufficientPA()
    {
        // Désactiver l'overlay de cooldown
        if (cooldownOverlay != null)
        {
            cooldownOverlay.gameObject.SetActive(false);
        }
        
        if (cooldownText != null)
        {
            cooldownText.gameObject.SetActive(false);
        }
        
        // Icône grisée
        if (iconImage != null)
        {
            iconImage.color = insufficientPAColor;
        }
        
        // Coût PA en rouge
        if (paCostText != null)
        {
            paCostText.color = paCostInsufficientColor;
        }
    }
    
    private void ShowAvailable()
    {
        // Désactiver l'overlay de cooldown
        if (cooldownOverlay != null)
        {
            cooldownOverlay.gameObject.SetActive(false);
        }
        
        if (cooldownText != null)
        {
            cooldownText.gameObject.SetActive(false);
        }
        
        // Icône normale
        if (iconImage != null)
        {
            iconImage.color = normalColor;
        }
        
        // Coût PA normal
        if (paCostText != null)
        {
            paCostText.color = paCostNormalColor;
        }
    }
    
    private void EnableRedBorder()
    {
        if (outline != null && !hasRedBorder)
        {
            outline.enabled = true;
            hasRedBorder = true;
        }
    }
    
    private void DisableRedBorder()
    {
        if (outline != null && hasRedBorder)
        {
            outline.enabled = false;
            hasRedBorder = false;
        }
    }
}