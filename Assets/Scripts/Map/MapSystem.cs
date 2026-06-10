using UnityEngine;
using System.Collections.Generic;
using System.Linq;

/// <summary>
/// Map System - Manages Vice City map with districts, zones, and points of interest
/// </summary>
public class MapSystem : MonoBehaviour, IGameSystem
{
    [System.Serializable]
    public class District
    {
        public string DistrictId { get; set; }
        public string DistrictName { get; set; }
        public Vector3 Center { get; set; }
        public float Radius { get; set; }
        public int[] ZoneIds { get; set; }
        public int SafetyRating { get; set; } // 1-10
        public List<PointOfInterest> PointsOfInterest { get; set; } = new List<PointOfInterest>();
    }

    [System.Serializable]
    public class Zone
    {
        public int ZoneId { get; set; }
        public string ZoneName { get; set; }
        public string DistrictId { get; set; }
        public Vector3 Center { get; set; }
        public Vector3 Size { get; set; }
        public int GangControlled { get; set; } // 0 = Neutral, 1+ = Gang ID
        public List<PointOfInterest> Locations { get; set; } = new List<PointOfInterest>();
    }

    [System.Serializable]
    public class PointOfInterest
    {
        public string PoiId { get; set; }
        public string PoiName { get; set; }
        public Vector3 Position { get; set; }
        public enum PoiType { Shop, Bar, Safehouse, GangTurf, Police, Hospital, Garage, Club, Restaurant, Gym }
        public PoiType Type { get; set; }
        public bool IsDiscovered { get; set; }
        public GameObject GameObject { get; set; }
    }

    public static MapSystem Instance { get; private set; }

    [SerializeField] private Vector3 mapSize = new Vector3(100f, 50f, 100f);
    [SerializeField] private int zoneGridSize = 10; // 10x10 zones
    
    private Dictionary<string, District> districts = new Dictionary<string, District>();
    private Dictionary<int, Zone> zones = new Dictionary<int, Zone>();
    private Dictionary<string, PointOfInterest> pointsOfInterest = new Dictionary<string, PointOfInterest>();
    private bool isInitialized = false;

    // Events
    public delegate void PoiDiscoveredHandler(PointOfInterest poi);
    public delegate void ZoneControlChangedHandler(Zone zone, int controlledBy);

    public event PoiDiscoveredHandler OnPoiDiscovered;
    public event ZoneControlChangedHandler OnZoneControlChanged;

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
        Debug.Log("[MapSystem] Initializing map system...");
        GenerateMapLayout();
        CreateDistricts();
        CreateZones();
        CreatePointsOfInterest();
        isInitialized = true;
    }

    public void UpdateSystem(float deltaTime)
    {
        // Map system doesn't need constant updates
    }

    public void Shutdown()
    {
        Debug.Log("[MapSystem] Shutting down map system...");
    }

    public string GetSystemName() => "MapSystem";

    private void GenerateMapLayout()
    {
        Debug.Log($"[MapSystem] Generating map layout. Size: {mapSize}");
        // Terrain generation would happen here
        // For now, we just set up the data structures
    }

    private void CreateDistricts()
    {
        Debug.Log("[MapSystem] Creating districts...");

        District[] districtData = new District[]
        {
            new District
            {
                DistrictId = "dist_01",
                DistrictName = "Ocean Beach",
                Center = new Vector3(20f, 0f, 20f),
                Radius = 15f,
                SafetyRating = 4
            },
            new District
            {
                DistrictId = "dist_02",
                DistrictName = "Downtown",
                Center = new Vector3(50f, 0f, 50f),
                Radius = 20f,
                SafetyRating = 3
            },
            new District
            {
                DistrictId = "dist_03",
                DistrictName = "Vice Point",
                Center = new Vector3(30f, 0f, 70f),
                Radius = 18f,
                SafetyRating = 2
            },
            new District
            {
                DistrictId = "dist_04",
                DistrictName = "Little Havana",
                Center = new Vector3(70f, 0f, 40f),
                Radius = 16f,
                SafetyRating = 2
            }
        };

        foreach (var district in districtData)
        {
            districts[district.DistrictId] = district;
            Debug.Log($"[MapSystem] Created district: {district.DistrictName}");
        }
    }

    private void CreateZones()
    {
        Debug.Log("[MapSystem] Creating zones...");

        int zoneId = 0;
        float zoneSize = mapSize.x / zoneGridSize;

        for (int x = 0; x < zoneGridSize; x++)
        {
            for (int z = 0; z < zoneGridSize; z++)
            {
                Zone zone = new Zone
                {
                    ZoneId = zoneId,
                    ZoneName = $"Zone_{x}_{z}",
                    Center = new Vector3(x * zoneSize + zoneSize / 2, 0f, z * zoneSize + zoneSize / 2),
                    Size = new Vector3(zoneSize, 50f, zoneSize),
                    GangControlled = 0
                };

                zones[zoneId] = zone;
                zoneId++;
            }
        }

        Debug.Log($"[MapSystem] Created {zones.Count} zones");
    }

    private void CreatePointsOfInterest()
    {
        Debug.Log("[MapSystem] Creating points of interest...");

        PointOfInterest[] poiData = new PointOfInterest[]
        {
            new PointOfInterest { PoiId = "poi_01", PoiName = "Ammunition", Position = new Vector3(25f, 0f, 25f), Type = PointOfInterest.PoiType.Shop },
            new PointOfInterest { PoiId = "poi_02", PoiName = "Clothes Store", Position = new Vector3(30f, 0f, 30f), Type = PointOfInterest.PoiType.Shop },
            new PointOfInterest { PoiId = "poi_03", PoiName = "Bunch of Tools", Position = new Vector3(55f, 0f, 55f), Type = PointOfInterest.PoiType.Garage },
            new PointOfInterest { PoiId = "poi_04", PoiName = "Malibu Club", Position = new Vector3(35f, 0f, 70f), Type = PointOfInterest.PoiType.Club },
            new PointOfInterest { PoiId = "poi_05", PoiName = "Ocean View Hotel", Position = new Vector3(20f, 0f, 15f), Type = PointOfInterest.PoiType.Safehouse },
            new PointOfInterest { PoiId = "poi_06", PoiName = "Downtown Gym", Position = new Vector3(50f, 0f, 50f), Type = PointOfInterest.PoiType.Gym },
            new PointOfInterest { PoiId = "poi_07", PoiName = "Police Station", Position = new Vector3(60f, 0f, 20f), Type = PointOfInterest.PoiType.Police },
            new PointOfInterest { PoiId = "poi_08", PoiName = "General Hospital", Position = new Vector3(80f, 0f, 60f), Type = PointOfInterest.PoiType.Hospital }
        };

        foreach (var poi in poiData)
        {
            pointsOfInterest[poi.PoiId] = poi;
        }

        Debug.Log($"[MapSystem] Created {pointsOfInterest.Count} points of interest");
    }

    public District GetDistrictAtPosition(Vector3 position)
    {
        foreach (var district in districts.Values)
        {
            float distance = Vector3.Distance(position, district.Center);
            if (distance <= district.Radius)
                return district;
        }
        return null;
    }

    public Zone GetZoneAtPosition(Vector3 position)
    {
        foreach (var zone in zones.Values)
        {
            if (IsPositionInZone(position, zone))
                return zone;
        }
        return null;
    }

    private bool IsPositionInZone(Vector3 position, Zone zone)
    {
        Vector3 boundsMin = zone.Center - zone.Size / 2;
        Vector3 boundsMax = zone.Center + zone.Size / 2;

        return position.x >= boundsMin.x && position.x <= boundsMax.x &&
               position.z >= boundsMin.z && position.z <= boundsMax.z;
    }

    public PointOfInterest GetNearestPoi(Vector3 position, float maxDistance = 100f)
    {
        PointOfInterest nearest = null;
        float nearestDistance = maxDistance;

        foreach (var poi in pointsOfInterest.Values)
        {
            float distance = Vector3.Distance(position, poi.Position);
            if (distance < nearestDistance)
            {
                nearestDistance = distance;
                nearest = poi;
            }
        }

        return nearest;
    }

    public void DiscoverPoi(string poiId)
    {
        if (pointsOfInterest.TryGetValue(poiId, out var poi))
        {
            if (!poi.IsDiscovered)
            {
                poi.IsDiscovered = true;
                OnPoiDiscovered?.Invoke(poi);
                Debug.Log($"[MapSystem] Discovered POI: {poi.PoiName}");
            }
        }
    }

    public void SetZoneControl(int zoneId, int gangId)
    {
        if (zones.TryGetValue(zoneId, out var zone))
        {
            zone.GangControlled = gangId;
            OnZoneControlChanged?.Invoke(zone, gangId);
            Debug.Log($"[MapSystem] Zone {zone.ZoneName} now controlled by gang {gangId}");
        }
    }

    public IReadOnlyDictionary<string, District> GetAllDistricts() => districts;
    public IReadOnlyDictionary<int, Zone> GetAllZones() => zones;
    public IReadOnlyDictionary<string, PointOfInterest> GetAllPois() => pointsOfInterest;
}
