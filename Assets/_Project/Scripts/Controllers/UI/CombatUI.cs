using UnityEngine;
using UnityEngine.UI;
using TMPro;
using System.Collections;

/// <summary>
/// Gère l'UI de combat (barres HP/PA/PM du héro)
/// </summary>
public class CombatUI : MonoBehaviour
{
    [Header("Hero UI References")]
    [SerializeField] private Slider hpBar;
    [SerializeField] private Slider paBar;
    [SerializeField] private Slider pmBar;
    
    [SerializeField] private TextMeshProUGUI hpText;
    [SerializeField] private TextMeshProUGUI paText;
    [SerializeField] private TextMeshProUGUI pmText;
    
    [Header("Player Reference")]
    [SerializeField] private CharacterController playerController;
    
    private void Start()
    {
        // Attendre que le joueur soit spawné
        StartCoroutine(FindPlayerWhenReady());
    }
    
    private IEnumerator FindPlayerWhenReady()
    {
        Debug.Log("[CombatUI] Waiting for player to spawn...");
        
        // Attendre que le combat ait commencé
        while (GameManager.Instance == null || 
               GameManager.Instance.CurrentState != GameManager.GameState.InDungeon)
        {
            yield return new WaitForSeconds(0.2f);
        }
        
        // Maintenant chercher le joueur
        yield return new WaitForSeconds(0.3f); // Délai de sécurité
        
        if (playerController == null)
        {
            GameObject playerObj = GameObject.FindGameObjectWithTag("Player");
            if (playerObj != null)
            {
                playerController = playerObj.GetComponent<CharacterController>();
                
                if (playerController != null && !playerController.IsPlayer)
                {
                    // Mauvais objet ! C'est un ennemi qui a le tag Player par erreur
                    Debug.LogError("[CombatUI] Found object with Player tag but IsPlayer is false!");
                    playerController = null;
                }
            }
        }
        
        if (playerController != null)
        {
            // S'abonner aux événements du joueur
            playerController.OnHPChanged += UpdateHP;
            playerController.OnPAChanged += UpdatePA;
            playerController.OnPMChanged += UpdatePM;
            
            // Initialiser l'affichage
            UpdateHP(playerController.CurrentHP, playerController.TotalMaxHP);
            UpdatePA(playerController.CurrentPA, playerController.TotalMaxPA);
            UpdatePM(playerController.CurrentPM, playerController.TotalMaxPM);
            
            Debug.Log("[CombatUI] UI initialized and connected to player ✅");
        }
        else
        {
            Debug.LogError("[CombatUI] Player controller not found! UI won't update. ❌");
        }
    }
    
    private void UpdateHP(int current, int max)
    {
        if (hpBar != null)
        {
            hpBar.maxValue = max;
            hpBar.value = current;
        }
        
        if (hpText != null)
        {
            hpText.text = $"{current} / {max}";
        }
    }
    
    private void UpdatePA(float current, float max)
    {
        if (paBar != null)
        {
            paBar.maxValue = max;
            paBar.value = current;
        }
        
        if (paText != null)
        {
            // Afficher seulement la partie entière
            int displayPA = Mathf.FloorToInt(current);
            paText.text = $"{displayPA} / {Mathf.FloorToInt(max)}";
        }
    }
    
    private void UpdatePM(float current, float max)
    {
        if (pmBar != null)
        {
            pmBar.maxValue = max;
            pmBar.value = current;
        }
        
        if (pmText != null)
        {
            // Afficher seulement la partie entière
            int displayPM = Mathf.FloorToInt(current);
            pmText.text = $"{displayPM} / {Mathf.FloorToInt(max)}";
        }
    }
    
    private void OnDestroy()
    {
        // Se désabonner pour éviter les memory leaks
        if (playerController != null)
        {
            playerController.OnHPChanged -= UpdateHP;
            playerController.OnPAChanged -= UpdatePA;
            playerController.OnPMChanged -= UpdatePM;
        }
    }
}