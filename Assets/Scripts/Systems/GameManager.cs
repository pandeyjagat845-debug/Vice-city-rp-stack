using UnityEngine;
using System.Collections.Generic;
using System.Linq;

/// <summary>
/// Core Game Manager - Handles overall game state, initialization, and lifecycle
/// </summary>
public class GameManager : MonoBehaviour
{
    public static GameManager Instance { get; private set; }

    [System.Serializable]
    public class GameState
    {
        public bool IsInitialized { get; set; }
        public bool IsPaused { get; set; }
        public bool IsMultiplayer { get; set; }
        public float GameTime { get; set; }
        public int CurrentDay { get; set; }
        public int CurrentHour { get; set; }
        public GameDifficulty Difficulty { get; set; }
    }

    public enum GameDifficulty { Easy, Normal, Hard, Hardcore }
    public enum GameMode { SinglePlayer, Multiplayer, Sandbox }

    private GameState gameState = new GameState();
    private GameMode currentGameMode = GameMode.SinglePlayer;
    private Dictionary<string, IGameSystem> gameSystems = new Dictionary<string, IGameSystem>();
    private float timeScale = 1f;
    private bool isShuttingDown = false;

    public GameState CurrentGameState => gameState;
    public GameMode CurrentGameMode => currentGameMode;
    public float TimeScale => timeScale;
    public bool IsGameActive => gameState.IsInitialized && !gameState.IsPaused;

    // Events
    public delegate void GameStateChangedHandler(GameState newState);
    public delegate void PauseHandler(bool isPaused);
    public delegate void TimeTickHandler(int hour, int day);

    public event GameStateChangedHandler OnGameStateChanged;
    public event PauseHandler OnGamePaused;
    public event TimeTickHandler OnTimeTick;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
        DontDestroyOnLoad(gameObject);
        InitializeGame();
    }

    private void Start()
    {
        // Load game systems
        RegisterGameSystems();
        StartAllSystems();
    }

    private void Update()
    {
        if (!gameState.IsInitialized || gameState.IsPaused) return;

        UpdateGameTime();
        UpdateGameSystems();
        HandleInput();
    }

    private void OnDestroy()
    {
        ShutdownGame();
    }

    public void InitializeGame()
    {
        Debug.Log("[GameManager] Initializing game...");
        gameState.IsInitialized = true;
        gameState.IsPaused = false;
        gameState.Difficulty = GameDifficulty.Normal;
        gameState.GameTime = 0f;
        gameState.CurrentDay = 1;
        gameState.CurrentHour = 6; // Start at 6 AM
    }

    public void RegisterGameSystems()
    {
        Debug.Log("[GameManager] Registering game systems...");
        
        var allSystems = GetComponentsInChildren<IGameSystem>(true);
        foreach (var system in allSystems)
        {
            string systemName = system.GetType().Name;
            gameSystems[systemName] = system;
            Debug.Log($"[GameManager] Registered system: {systemName}");
        }
    }

    public void StartAllSystems()
    {
        Debug.Log("[GameManager] Starting all game systems...");
        foreach (var system in gameSystems.Values)
        {
            system.Initialize();
        }
    }

    private void UpdateGameSystems()
    {
        foreach (var system in gameSystems.Values)
        {
            system.UpdateSystem(Time.deltaTime);
        }
    }

    public T GetGameSystem<T>(string systemName = null) where T : IGameSystem
    {
        string name = systemName ?? typeof(T).Name;
        if (gameSystems.TryGetValue(name, out var system))
        {
            return (T)system;
        }
        Debug.LogWarning($"[GameManager] System not found: {name}");
        return default;
    }

    private void UpdateGameTime()
    {
        // In-game time progresses 60x faster (1 real minute = 1 in-game hour)
        gameState.GameTime += Time.deltaTime * 60f;

        // Update in-game hour
        int previousHour = gameState.CurrentHour;
        gameState.CurrentHour = ((int)(gameState.GameTime / 60f) + 6) % 24;

        // Check if day changed
        if (gameState.CurrentHour < previousHour)
        {
            gameState.CurrentDay++;
        }

        OnTimeTick?.Invoke(gameState.CurrentHour, gameState.CurrentDay);
    }

    private void HandleInput()
    {
        // Pause/Resume with P key
        if (Input.GetKeyDown(KeyCode.P))
        {
            TogglePause();
        }

        // Time scale adjustment (for testing)
        if (Input.GetKeyDown(KeyCode.Plus))
        {
            timeScale = Mathf.Min(timeScale + 0.5f, 2f);
            Time.timeScale = timeScale;
        }
        if (Input.GetKeyDown(KeyCode.Minus))
        {
            timeScale = Mathf.Max(timeScale - 0.5f, 0.5f);
            Time.timeScale = timeScale;
        }
    }

    public void TogglePause()
    {
        gameState.IsPaused = !gameState.IsPaused;
        Time.timeScale = gameState.IsPaused ? 0f : timeScale;
        OnGamePaused?.Invoke(gameState.IsPaused);
        Debug.Log($"[GameManager] Game paused: {gameState.IsPaused}");
    }

    public void SetDifficulty(GameDifficulty difficulty)
    {
        gameState.Difficulty = difficulty;
        OnGameStateChanged?.Invoke(gameState);
        Debug.Log($"[GameManager] Difficulty set to: {difficulty}");
    }

    public void SetGameMode(GameMode mode)
    {
        currentGameMode = mode;
        gameState.IsMultiplayer = (mode == GameMode.Multiplayer);
        Debug.Log($"[GameManager] Game mode set to: {mode}");
    }

    public void ShutdownGame()
    {
        if (isShuttingDown) return;
        isShuttingDown = true;

        Debug.Log("[GameManager] Shutting down game systems...");
        foreach (var system in gameSystems.Values.Reverse())
        {
            system.Shutdown();
        }
    }

    public Dictionary<string, object> GetGameStats()
    {
        return new Dictionary<string, object>
        {
            { "CurrentDay", gameState.CurrentDay },
            { "CurrentHour", gameState.CurrentHour },
            { "Difficulty", gameState.Difficulty.ToString() },
            { "GameMode", currentGameMode.ToString() },
            { "IsPaused", gameState.IsPaused },
            { "TimeScale", timeScale },
            { "ActiveSystems", gameSystems.Count }
        };
    }
}

/// <summary>
/// Interface for all game systems
/// </summary>
public interface IGameSystem
{
    void Initialize();
    void UpdateSystem(float deltaTime);
    void Shutdown();
    string GetSystemName();
}