using UnityEngine;
using System.Collections.Generic;
using System.Linq;

/// <summary>
/// Player Manager - Handles player data, progression, and statistics
/// </summary>
public class PlayerManager : MonoBehaviour, IGameSystem
{
    public static PlayerManager Instance { get; private set; }

    [System.Serializable]
    public class PlayerData
    {
        public string PlayerId { get; set; }
        public string PlayerName { get; set; }
        public int Level { get; set; }
        public long Experience { get; set; }
        public long Money { get; set; }
        public Vector3 LastPosition { get; set; }
        public int WantedLevel { get; set; }
        public int Health { get; set; }
        public int Armor { get; set; }
        public float PlayTime { get; set; }
        public int KillCount { get; set; }
        public int DeathCount { get; set; }
        public int MissionCount { get; set; }
        public float Reputation { get; set; }
    }

    [System.Serializable]
    public class PlayerStats
    {
        public int Strength { get; set; }
        public int Stamina { get; set; }
        public int Accuracy { get; set; }
        public int Driving { get; set; }
        public int Flying { get; set; }
        public int Swimming { get; set; }
    }

    [System.Serializable]
    public class PlayerProperty
    {
        public string PropertyId { get; set; }
        public string PropertyName { get; set; }
        public Vector3 Location { get; set; }
        public long PurchasePrice { get; set; }
        public bool IsOwned { get; set; }
    }

    private PlayerData currentPlayer;
    private PlayerStats playerStats = new PlayerStats();
    private Dictionary<string, PlayerData> loadedPlayers = new Dictionary<string, PlayerData>();
    private List<PlayerProperty> ownedProperties = new List<PlayerProperty>();
    private bool isInitialized = false;

    // Events
    public delegate void PlayerDataChangedHandler(PlayerData playerData);
    public delegate void LevelUpHandler(int newLevel);
    public delegate void MoneyChangedHandler(long newMoney);
    public delegate void WantedLevelChangedHandler(int newWantedLevel);

    public event PlayerDataChangedHandler OnPlayerDataChanged;
    public event LevelUpHandler OnLevelUp;
    public event MoneyChangedHandler OnMoneyChanged;
    public event WantedLevelChangedHandler OnWantedLevelChanged;

    public PlayerData CurrentPlayer => currentPlayer;
    public PlayerStats PlayerStats => playerStats;
    public IReadOnlyList<PlayerProperty> OwnedProperties => ownedProperties.AsReadOnly();

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;
    }

    public void Initialize()
    {
        Debug.Log("[PlayerManager] Initializing Player Manager...");
        CreateNewPlayer("Player_" + System.Guid.NewGuid().ToString());
        InitializePlayerStats();
        isInitialized = true;
    }

    public void UpdateSystem(float deltaTime)
    {
        if (!isInitialized) return;
        if (currentPlayer == null) return;

        // Update playtime
        currentPlayer.PlayTime += deltaTime;
    }

    public void Shutdown()
    {
        Debug.Log("[PlayerManager] Shutting down Player Manager...");
        SavePlayerData();
    }

    public string GetSystemName() => "PlayerManager";

    public void CreateNewPlayer(string playerId)
    {
        currentPlayer = new PlayerData
        {
            PlayerId = playerId,
            PlayerName = "Player",
            Level = 1,
            Experience = 0,
            Money = 5000,
            LastPosition = Vector3.zero,
            WantedLevel = 0,
            Health = 100,
            Armor = 0,
            PlayTime = 0f,
            KillCount = 0,
            DeathCount = 0,
            MissionCount = 0,
            Reputation = 0f
        };
        loadedPlayers[playerId] = currentPlayer;
        Debug.Log($"[PlayerManager] New player created: {playerId}");
    }

    private void InitializePlayerStats()
    {
        playerStats.Strength = 50;
        playerStats.Stamina = 50;
        playerStats.Accuracy = 40;
        playerStats.Driving = 30;
        playerStats.Flying = 20;
        playerStats.Swimming = 50;
    }

    public void AddExperience(long amount)
    {
        if (currentPlayer == null) return;

        currentPlayer.Experience += amount;
        int previousLevel = currentPlayer.Level;
        currentPlayer.Level = (int)(currentPlayer.Experience / 1000) + 1;

        if (currentPlayer.Level > previousLevel)
        {
            OnLevelUp?.Invoke(currentPlayer.Level);
            Debug.Log($"[PlayerManager] Level up! New level: {currentPlayer.Level}");
        }

        OnPlayerDataChanged?.Invoke(currentPlayer);
    }

    public void AddMoney(long amount)
    {
        if (currentPlayer == null) return;

        long previousMoney = currentPlayer.Money;
        currentPlayer.Money += amount;

        if (currentPlayer.Money < 0)
            currentPlayer.Money = 0;

        OnMoneyChanged?.Invoke(currentPlayer.Money);
        Debug.Log($"[PlayerManager] Money changed: {previousMoney} -> {currentPlayer.Money}");
    }

    public void RemoveMoney(long amount)
    {
        AddMoney(-amount);
    }

    public bool CanAfford(long amount)
    {
        return currentPlayer != null && currentPlayer.Money >= amount;
    }

    public void SetWantedLevel(int level)
    {
        if (currentPlayer == null) return;

        level = Mathf.Clamp(level, 0, 6);
        currentPlayer.WantedLevel = level;
        OnWantedLevelChanged?.Invoke(level);
        Debug.Log($"[PlayerManager] Wanted level set to: {level}");
    }

    public void IncreaseWantedLevel(int amount = 1)
    {
        if (currentPlayer != null)
            SetWantedLevel(currentPlayer.WantedLevel + amount);
    }

    public void DecreaseWantedLevel(int amount = 1)
    {
        if (currentPlayer != null)
            SetWantedLevel(currentPlayer.WantedLevel - amount);
    }

    public void SetHealth(int health)
    {
        if (currentPlayer == null) return;
        currentPlayer.Health = Mathf.Clamp(health, 0, 100);
    }

    public void TakeDamage(int damage)
    {
        if (currentPlayer == null) return;

        // Armor absorbs 50% of damage
        int armorDamage = Mathf.Min(damage / 2, currentPlayer.Armor);
        currentPlayer.Armor -= armorDamage;
        int healthDamage = damage - armorDamage;
        currentPlayer.Health -= healthDamage;

        if (currentPlayer.Health < 0)
        {
            currentPlayer.Health = 0;
            currentPlayer.DeathCount++;
        }
    }

    public void Heal(int amount)
    {
        if (currentPlayer == null) return;
        currentPlayer.Health = Mathf.Min(currentPlayer.Health + amount, 100);
    }

    public void AddArmor(int amount)
    {
        if (currentPlayer == null) return;
        currentPlayer.Armor = Mathf.Min(currentPlayer.Armor + amount, 100);
    }

    public void AddKill()
    {
        if (currentPlayer == null) return;
        currentPlayer.KillCount++;
    }

    public void CompleteMission()
    {
        if (currentPlayer == null) return;
        currentPlayer.MissionCount++;
    }

    public void UpdateReputation(float delta)
    {
        if (currentPlayer == null) return;
        currentPlayer.Reputation += delta;
    }

    public void AddProperty(PlayerProperty property)
    {
        if (property != null)
        {
            ownedProperties.Add(property);
            Debug.Log($"[PlayerManager] Property added: {property.PropertyName}");
        }
    }

    public void RemoveProperty(string propertyId)
    {
        var property = ownedProperties.FirstOrDefault(p => p.PropertyId == propertyId);
        if (property != null)
        {
            ownedProperties.Remove(property);
            Debug.Log($"[PlayerManager] Property removed: {property.PropertyName}");
        }
    }

    public void SavePlayerData()
    {
        if (currentPlayer == null) return;
        Debug.Log($"[PlayerManager] Saving player data for: {currentPlayer.PlayerName}");
        // TODO: Implement save to JSON or cloud
    }

    public void LoadPlayerData(string playerId)
    {
        if (loadedPlayers.TryGetValue(playerId, out var playerData))
        {
            currentPlayer = playerData;
            Debug.Log($"[PlayerManager] Loaded player: {currentPlayer.PlayerName}");
        }
    }

    public Dictionary<string, object> GetPlayerStats()
    {
        if (currentPlayer == null) return new Dictionary<string, object>();

        return new Dictionary<string, object>
        {
            { "Name", currentPlayer.PlayerName },
            { "Level", currentPlayer.Level },
            { "Experience", currentPlayer.Experience },
            { "Money", currentPlayer.Money },
            { "Health", currentPlayer.Health },
            { "Armor", currentPlayer.Armor },
            { "WantedLevel", currentPlayer.WantedLevel },
            { "PlayTime", currentPlayer.PlayTime },
            { "Kills", currentPlayer.KillCount },
            { "Deaths", currentPlayer.DeathCount },
            { "Missions", currentPlayer.MissionCount },
            { "Reputation", currentPlayer.Reputation }
        };
    }
}
