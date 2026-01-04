using UnityEngine;
using System;

/// <summary>
/// Singleton gérant l'état global du jeu
/// </summary>
public class GameManager : MonoBehaviour
{
    #region Singleton
    
    public static GameManager Instance { get; private set; }
    
    private void Awake()
    {
        if (Instance == null)
        {
            Instance = this;
            DontDestroyOnLoad(gameObject);
            Debug.Log("[GameManager] Initialized");
        }
        else
        {
            Destroy(gameObject);
            return;
        }
        
        Initialize();
    }
    
    #endregion
    
    #region État du jeu
    
    public enum GameState
    {
        MainMenu,
        LoadingDungeon,
        PlacingPlayer,
        InDungeon,
        BonusSelection,
        Victory,
        Defeat,
        PvPMatchmaking,
        InPvP
    }
    
    [Header("Game State")]
    [SerializeField] private GameState currentState = GameState.MainMenu;
    
    public event Action<GameState> OnGameStateChanged;
    
    public GameState CurrentState => currentState;
    
    public void ChangeState(GameState newState)
    {
        if (currentState == newState) return;
        
        Debug.Log($"[GameManager] State changed: {currentState} → {newState}");
        
        currentState = newState;
        OnGameStateChanged?.Invoke(newState);
    }
    
    #endregion
    
    #region Initialization
    
    private void Initialize()
    {
        Debug.Log("[GameManager] Initializing game systems...");
        OnGameStateChanged += HandleStateChange;
        
        // Déclencher le premier état
        HandleStateChange(currentState);
    }
    
    #endregion
    
    #region Event Handlers
    
    private void HandleStateChange(GameState newState)
    {
        switch (newState)
        {
            case GameState.MainMenu:
                Debug.Log("[GameManager] Loading main menu...");
                break;
                
            case GameState.LoadingDungeon:
                Debug.Log("[GameManager] Loading dungeon...");
                break;
                
            case GameState.PlacingPlayer:
                Debug.Log("[GameManager] Waiting for player placement...");
                break;
                
            case GameState.InDungeon:
                Debug.Log("[GameManager] Combat started!");
                break;
                
            case GameState.BonusSelection:
                Debug.Log("[GameManager] Showing bonus selection...");
                break;
                
            case GameState.Victory:
                Debug.Log("[GameManager] Victory!");
                break;
                
            case GameState.Defeat:
                Debug.Log("[GameManager] Defeat!");
                break;
        }
    }
    
    #endregion
    
    #region Public Methods
    
    public void NextRoom()
    {
        ChangeState(GameState.BonusSelection);
    }
    
    public void OnPlayerDeath()
    {
        ChangeState(GameState.Defeat);
    }
    
    #endregion
    
    private void OnDestroy()
    {
        if (OnGameStateChanged != null)
        {
            OnGameStateChanged -= HandleStateChange;
        }
    }
}
