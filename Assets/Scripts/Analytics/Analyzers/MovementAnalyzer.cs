using System.Collections.Generic;
using UnityEngine;
using System.Linq;
using CuriousCityAutomated.Gameplay.Puzzles;
using CuriousCityAutomated.Analytics;

/// <summary>
/// Analyzes player movement patterns for learning style insights
/// </summary>
public class MovementAnalyzer : MonoBehaviour
{
    [Header("Analysis Configuration")]
    public float sampleInterval = 0.5f;
    public int historySize = 100;
    public float zoneDetectionRadius = 5f;
    
    // Dependencies
    private LearningStyleTracker learningTracker;
    private Transform playerTransform;
    
    // Movement tracking
    private List<MovementSample> movementHistory;
    private Vector3 lastPosition;
    private float totalDistance;
    private float lastSampleTime;
    
    // Pattern analysis
    private Dictionary<string, float> zoneTimeTracking;
    private List<Vector3> explorationPath;
    private int directionChangeCount;
    private float averageSpeed;
    
    // Behavioral metrics
    private bool isSystematicExplorer;
    private bool prefersStraightPaths;
    private float explorationEfficiency;
    
    [System.Serializable]
    public class MovementSample
    {
        public Vector3 position;
        public Vector3 velocity;
        public float timestamp;
        public string zone;
        public bool isRunning;
        public bool isBacktracking;
    }
    
    void Start()
    {
        InitializeAnalyzer();
    }
    
    void InitializeAnalyzer()
    {
        learningTracker = FindFirstObjectByType<LearningStyleTracker>();
        playerTransform = GetComponent<Transform>();
        
        movementHistory = new List<MovementSample>();
        zoneTimeTracking = new Dictionary<string, float>();
        explorationPath = new List<Vector3>();
        
        lastPosition = playerTransform.position;
        lastSampleTime = Time.time;
    }
    
    void Update()
    {
        if (Time.time - lastSampleTime >= sampleInterval)
        {
            AnalyzeMovement();
            lastSampleTime = Time.time;
        }
    }
    
    void AnalyzeMovement()
    {
        Vector3 currentPosition = playerTransform.position;
        Vector3 velocity = (currentPosition - lastPosition) / sampleInterval;
        float speed = velocity.magnitude;
        
        // Create movement sample
        var sample = new MovementSample
        {
            position = currentPosition,
            velocity = velocity,
            timestamp = Time.time,
            zone = DetectCurrentZone(currentPosition),
            isRunning = speed > 4f,
            isBacktracking = IsBacktracking(currentPosition)
        };
        
        // Update tracking
        movementHistory.Add(sample);
        if (movementHistory.Count > historySize)
        {
            movementHistory.RemoveAt(0);
        }
        
        explorationPath.Add(currentPosition);
        totalDistance += Vector3.Distance(lastPosition, currentPosition);
        
        // Update zone time tracking
        if (!string.IsNullOrEmpty(sample.zone))
        {
            if (!zoneTimeTracking.ContainsKey(sample.zone))
                zoneTimeTracking[sample.zone] = 0f;
            zoneTimeTracking[sample.zone] += sampleInterval;
        }
        
        // Analyze patterns
        if (movementHistory.Count >= 10)
        {
            AnalyzeMovementPatterns();
        }
        
        lastPosition = currentPosition;
    }
    
    string DetectCurrentZone(Vector3 position)
    {
        // Find nearest zone based on colliders or predefined areas
        Collider[] nearbyColliders = Physics.OverlapSphere(position, zoneDetectionRadius);
        
        foreach (var collider in nearbyColliders)
        {
            var zone = collider.GetComponent<ExplorationZone>();
            if (zone != null)
            {
                return zone.zoneName;
            }
        }
        
        return "general_area";
    }
    
    bool IsBacktracking(Vector3 currentPosition)
    {
        if (explorationPath.Count < 10) return false;
        
        // Check if current position is near a previous position
        for (int i = 0; i < explorationPath.Count - 5; i++)
        {
            if (Vector3.Distance(currentPosition, explorationPath[i]) < 3f)
            {
                return true;
            }
        }
        
        return false;
    }
    
    void AnalyzeMovementPatterns()
    {
        // Calculate average speed
        averageSpeed = movementHistory.Average(s => s.velocity.magnitude);
        
        // Detect direction changes
        directionChangeCount = CountDirectionChanges();
        
        // Analyze exploration style
        isSystematicExplorer = AnalyzeSystematicExploration();
        prefersStraightPaths = AnalyzeStraightPathPreference();
        explorationEfficiency = CalculateExplorationEfficiency();
        
        // Log insights
        if (learningTracker && Time.frameCount % 60 == 0) // Log every second
        {
            LogMovementInsights();
        }
    }
    
    int CountDirectionChanges()
    {
        int changes = 0;
        for (int i = 2; i < movementHistory.Count; i++)
        {
            Vector3 dir1 = movementHistory[i - 1].velocity.normalized;
            Vector3 dir2 = movementHistory[i].velocity.normalized;
            
            float angle = Vector3.Angle(dir1, dir2);
            if (angle > 45f)
            {
                changes++;
            }
        }
        return changes;
    }
    
    bool AnalyzeSystematicExploration()
    {
        // Check for grid-like movement patterns
        var recentMovements = movementHistory.TakeLast(20).ToList();
        
        int straightSegments = 0;
        int turnCount = 0;
        
        for (int i = 1; i < recentMovements.Count; i++)
        {
            float angle = Vector3.Angle(recentMovements[i - 1].velocity, recentMovements[i].velocity);
            
            if (angle < 10f)
                straightSegments++;
            else if (angle > 80f && angle < 100f)
                turnCount++; // Right angle turns
        }
        
        return turnCount > 3 && straightSegments > 10;
    }
    
    bool AnalyzeStraightPathPreference()
    {
        var recentMovements = movementHistory.TakeLast(10).ToList();
        return recentMovements.Count(s => Vector3.Angle(s.velocity, recentMovements[0].velocity) < 15f) > 7;
    }
    
    float CalculateExplorationEfficiency()
    {
        if (explorationPath.Count < 20) return 1f;
        
        // Calculate area covered vs distance traveled
        float minX = explorationPath.Min(p => p.x);
        float maxX = explorationPath.Max(p => p.x);
        float minZ = explorationPath.Min(p => p.z);
        float maxZ = explorationPath.Max(p => p.z);
        
        float areaCovered = (maxX - minX) * (maxZ - minZ);
        float efficiency = areaCovered / totalDistance;
        
        return Mathf.Clamp01(efficiency * 10f); // Normalize
    }
    
    void LogMovementInsights()
    {
        var backtrackingRate = movementHistory.Count(s => s.isBacktracking) / (float)movementHistory.Count;
        var runningRate = movementHistory.Count(s => s.isRunning) / (float)movementHistory.Count;
        
        learningTracker.LogDetailedEvent("movement_pattern_analysis", 
            "Comprehensive movement pattern analysis", 
            "spatial_navigation",
            new Dictionary<string, object>
            {
                {"average_speed", averageSpeed},
                {"direction_changes", directionChangeCount},
                {"is_systematic", isSystematicExplorer},
                {"prefers_straight_paths", prefersStraightPaths},
                {"exploration_efficiency", explorationEfficiency},
                {"backtracking_rate", backtrackingRate},
                {"running_rate", runningRate},
                {"zones_visited", zoneTimeTracking.Count},
                {"total_distance", totalDistance}
            });
        
        // Log learning style indicators
        if (isSystematicExplorer)
        {
            learningTracker.LogDetailedEvent("systematic_exploration_detected", 
                "Player shows methodical exploration approach", 
                "logical_mathematical_indicator");
        }
        
        if (runningRate > 0.7f)
        {
            learningTracker.LogDetailedEvent("high_activity_movement", 
                "Player shows kinesthetic learning preference through active movement", 
                "kinesthetic_indicator");
        }
        
        if (backtrackingRate > 0.3f)
        {
            learningTracker.LogDetailedEvent("thorough_exploration", 
                "Player revisits areas suggesting thorough learning approach", 
                "deep_learning_indicator");
        }
    }
    
    public MovementAnalytics GetAnalytics()
    {
        var analytics = new MovementAnalytics
        {
            totalDistance = totalDistance,
            averageSpeed = averageSpeed,
            directionChanges = directionChangeCount,
            explorationEfficiency = explorationEfficiency,
            pathPoints = new List<Vector3>(explorationPath),
            zoneTimeSpent = new Dictionary<string, float>(zoneTimeTracking)
        };
        
        return analytics;
    }
    
    public Dictionary<string, float> GetZonePreferences()
    {
        var totalTime = zoneTimeTracking.Values.Sum();
        var preferences = new Dictionary<string, float>();
        
        foreach (var kvp in zoneTimeTracking)
        {
            preferences[kvp.Key] = kvp.Value / totalTime;
        }
        
        return preferences;
    }
    
    void OnDrawGizmosSelected()
    {
        if (!Application.isPlaying || explorationPath == null) return;
        
        // Draw exploration path
        Gizmos.color = Color.green;
        for (int i = 1; i < explorationPath.Count; i++)
        {
            Gizmos.DrawLine(explorationPath[i - 1], explorationPath[i]);
        }
        
        // Draw current analysis
        if (isSystematicExplorer)
        {
            Gizmos.color = Color.blue;
            Gizmos.DrawWireCube(transform.position, Vector3.one * 2f);
        }
    }
}