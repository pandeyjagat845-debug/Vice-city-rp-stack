using UnityEngine;
using System.Collections.Generic;
using System.Linq;

/// <summary>
/// Economy System - Handles currency, prices, inflation, and market dynamics
/// </summary>
public class EconomySystem : MonoBehaviour, IGameSystem
{
    [System.Serializable]
    public class Item
    {
        public string ItemId { get; set; }
        public string ItemName { get; set; }
        public long BasePrice { get; set; }
        public long CurrentPrice { get; set; }
        public float DemandMultiplier { get; set; } = 1f;
        public float SupplyMultiplier { get; set; } = 1f;
        public enum ItemCategory { Weapon, Armor, Vehicle, Property, Consumable, Collectible }
        public ItemCategory Category { get; set; }
    }

    [System.Serializable]
    public class Job
    {
        public string JobId { get; set; }
        public string JobName { get; set; }
        public long PayPerMinute { get; set; }
        public int DifficultyLevel { get; set; }
        public bool IsActive { get; set; }
    }

    public static EconomySystem Instance { get; private set; }

    [Header("Economy Settings")]
    [SerializeField] private float inflationRate = 0.001f; // 0.1% per game hour
    [SerializeField] private float deflationRate = 0.0002f;
    [SerializeField] private long baseCurrency = 1000000000; // 1 billion base currency

    private Dictionary<string, Item> marketItems = new Dictionary<string, Item>();
    private Dictionary<string, Job> availableJobs = new Dictionary<string, Job>();
    private long totalGameCurrency = 0;
    private long transactionVolume = 0;
    private float marketInflation = 0f; // -1 to 1 scale
    private bool isInitialized = false;
    private int jobsInProgress = 0;

    // Events
    public delegate void PriceChangedHandler(Item item, long oldPrice, long newPrice);
    public delegate void JobCompletedHandler(Job job, long reward);
    public delegate void InflationChangedHandler(float newInflation);

    public event PriceChangedHandler OnPriceChanged;
    public event JobCompletedHandler OnJobCompleted;
    public event InflationChangedHandler OnInflationChanged;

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
        Debug.Log("[EconomySystem] Initializing economy system...");
        totalGameCurrency = baseCurrency;
        CreateMarketItems();
        CreateAvailableJobs();
        isInitialized = true;
    }

    public void UpdateSystem(float deltaTime)
    {
        if (!isInitialized) return;

        // Update market prices based on supply/demand
        UpdateMarketPrices(deltaTime);

        // Update inflation
        UpdateInflation(deltaTime);
    }

    public void Shutdown()
    {
        Debug.Log("[EconomySystem] Shutting down economy system...");
    }

    public string GetSystemName() => "EconomySystem";

    private void CreateMarketItems()
    {
        Debug.Log("[EconomySystem] Creating market items...");

        Item[] items = new Item[]
        {
            new Item { ItemId = "item_01", ItemName = "9mm Pistol", BasePrice = 250, Category = Item.ItemCategory.Weapon },
            new Item { ItemId = "item_02", ItemName = "Combat Shotgun", BasePrice = 1000, Category = Item.ItemCategory.Weapon },
            new Item { ItemId = "item_03", ItemName = "AK-47", BasePrice = 2500, Category = Item.ItemCategory.Weapon },
            new Item { ItemId = "item_04", ItemName = "Body Armor", BasePrice = 500, Category = Item.ItemCategory.Armor },
            new Item { ItemId = "item_05", ItemName = "Pizza", BasePrice = 15, Category = Item.ItemCategory.Consumable },
            new Item { ItemId = "item_06", ItemName = "Coffee", BasePrice = 10, Category = Item.ItemCategory.Consumable },
            new Item { ItemId = "item_07", ItemName = "Health Pack", BasePrice = 50, Category = Item.ItemCategory.Consumable },
            new Item { ItemId = "item_08", ItemName = "Dildo", BasePrice = 25, Category = Item.ItemCategory.Collectible }
        };

        foreach (var item in items)
        {
            item.CurrentPrice = item.BasePrice;
            marketItems[item.ItemId] = item;
        }

        Debug.Log($"[EconomySystem] Created {marketItems.Count} market items");
    }

    private void CreateAvailableJobs()
    {
        Debug.Log("[EconomySystem] Creating available jobs...");

        Job[] jobs = new Job[]
        {
            new Job { JobId = "job_01", JobName = "Taxi Driver", PayPerMinute = 50, DifficultyLevel = 1, IsActive = true },
            new Job { JobId = "job_02", JobName = "Drug Dealer", PayPerMinute = 200, DifficultyLevel = 3, IsActive = true },
            new Job { JobId = "job_03", JobName = "Courier", PayPerMinute = 100, DifficultyLevel = 2, IsActive = true },
            new Job { JobId = "job_04", JobName = "Security Guard", PayPerMinute = 75, DifficultyLevel = 1, IsActive = true },
            new Job { JobId = "job_05", JobName = "Hitman", PayPerMinute = 300, DifficultyLevel = 4, IsActive = true },
            new Job { JobId = "job_06", JobName = "Car Thief", PayPerMinute = 150, DifficultyLevel = 3, IsActive = true }
        };

        foreach (var job in jobs)
        {
            availableJobs[job.JobId] = job;
        }

        Debug.Log($"[EconomySystem] Created {availableJobs.Count} jobs");
    }

    private void UpdateMarketPrices(float deltaTime)
    {
        foreach (var item in marketItems.Values)
        {
            long oldPrice = item.CurrentPrice;

            // Calculate new price based on supply/demand and inflation
            float priceMultiplier = (item.DemandMultiplier / item.SupplyMultiplier) * (1f + marketInflation);
            item.CurrentPrice = (long)(item.BasePrice * priceMultiplier);

            // Ensure minimum price
            if (item.CurrentPrice < 1)
                item.CurrentPrice = 1;

            // Gradually decay supply/demand multipliers back to 1
            item.DemandMultiplier = Mathf.Lerp(item.DemandMultiplier, 1f, deltaTime * 0.1f);
            item.SupplyMultiplier = Mathf.Lerp(item.SupplyMultiplier, 1f, deltaTime * 0.1f);

            if (oldPrice != item.CurrentPrice)
            {
                OnPriceChanged?.Invoke(item, oldPrice, item.CurrentPrice);
            }
        }
    }

    private void UpdateInflation(float deltaTime)
    {
        // Inflation changes slowly over time
        float inflationChange = (transactionVolume > baseCurrency * 0.1f) ? inflationRate : -deflationRate;
        marketInflation += inflationChange * deltaTime;
        marketInflation = Mathf.Clamp(marketInflation, -0.5f, 0.5f);

        OnInflationChanged?.Invoke(marketInflation);

        // Reset transaction volume periodically
        transactionVolume = 0;
    }

    public long GetItemPrice(string itemId)
    {
        if (marketItems.TryGetValue(itemId, out var item))
            return item.CurrentPrice;
        return 0;
    }

    public void SetItemDemand(string itemId, float demandMultiplier)
    {
        if (marketItems.TryGetValue(itemId, out var item))
        {
            item.DemandMultiplier = Mathf.Max(0.1f, demandMultiplier);
            Debug.Log($"[EconomySystem] Demand for {item.ItemName} set to {demandMultiplier}");
        }
    }

    public void SetItemSupply(string itemId, float supplyMultiplier)
    {
        if (marketItems.TryGetValue(itemId, out var item))
        {
            item.SupplyMultiplier = Mathf.Max(0.1f, supplyMultiplier);
            Debug.Log($"[EconomySystem] Supply of {item.ItemName} set to {supplyMultiplier}");
        }
    }

    public void RecordTransaction(long amount)
    {
        transactionVolume += amount;
        totalGameCurrency += amount;
    }

    public long CompleteJob(string jobId, float completionPercentage = 1f)
    {
        if (!availableJobs.TryGetValue(jobId, out var job))
            return 0;

        // 1 game minute = 1 second in real time
        long reward = (long)(job.PayPerMinute * completionPercentage);
        RecordTransaction(reward);
        OnJobCompleted?.Invoke(job, reward);

        Debug.Log($"[EconomySystem] Job {job.JobName} completed. Reward: {reward}");
        return reward;
    }

    public Job GetJobById(string jobId)
    {
        if (availableJobs.TryGetValue(jobId, out var job))
            return job;
        return null;
    }

    public IReadOnlyList<Job> GetAvailableJobs(int difficultyLevel = -1)
    {
        if (difficultyLevel < 0)
            return availableJobs.Values.ToList();
        
        return availableJobs.Values.Where(j => j.DifficultyLevel == difficultyLevel).ToList();
    }

    public Dictionary<string, object> GetEconomyStats()
    {
        return new Dictionary<string, object>
        {
            { "TotalCurrency", totalGameCurrency },
            { "CurrentInflation", marketInflation },
            { "MarketItems", marketItems.Count },
            { "AvailableJobs", availableJobs.Count },
            { "JobsInProgress", jobsInProgress }
        };
    }
}
