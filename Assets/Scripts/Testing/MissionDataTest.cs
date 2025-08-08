// MissionDataTest.cs - Test script to verify data flow
using UnityEngine;
using CuriousCityAutomated.Core;
using CuriousCityAutomated.Data;
using CuriousCityAutomated.Gameplay.Puzzles;

namespace CuriousCityAutomated.Testing
{
    /// <summary>
    /// Test script to verify mission data is being collected properly
    /// Add this to a GameObject in your scene for testing
    /// </summary>
    public class MissionDataTest : MonoBehaviour
    {
        [Header("Testing Controls")]
        [SerializeField] private bool enableDetailedLogging = true;
        
        [Header("References (Auto-populated)")]
        [SerializeField] private MissionDataManager dataManager;
        [SerializeField] private HistoricalMissionSceneManager missionManager;
        [SerializeField] private PuzzleManager puzzleManager;
        
        [Header("Current Data Preview")]
        [SerializeField] private string currentMissionId;
        [SerializeField] private int puzzlesCompleted;
        [SerializeField] private int totalPuzzles;
        [SerializeField] private float missionTime;
        [SerializeField] private bool missionActive;
        
        private void Start()
        {
            // Find references
            dataManager = FindFirstObjectByType<MissionDataManager>();
            missionManager = FindFirstObjectByType<HistoricalMissionSceneManager>();
            puzzleManager = FindFirstObjectByType<PuzzleManager>();
            
            if (enableDetailedLogging)
            {
                Debug.Log("=== Mission Data Test Started ===");
                Debug.Log($"DataManager found: {dataManager != null}");
                Debug.Log($"MissionManager found: {missionManager != null}");
                Debug.Log($"PuzzleManager found: {puzzleManager != null}");
            }
            
            // Subscribe to events for testing
            SubscribeToEvents();
        }
        
        private void Update()
        {
            // Update preview data
            if (dataManager != null)
            {
                var results = dataManager.GetCurrentMissionResults();
                if (results != null)
                {
                    currentMissionId = results.missionId;
                    puzzlesCompleted = results.puzzlesCompleted;
                    totalPuzzles = results.totalPuzzles;
                    missionTime = Time.time;
                    missionActive = true;
                }
            }
        }
        
        private void SubscribeToEvents()
        {
            // Subscribe to all events to log them
            PuzzleManager.OnPuzzleStarted += OnPuzzleStartedTest;
            PuzzleManager.OnPuzzleCompleted += OnPuzzleCompletedTest;
            HistoricalMissionSceneManager.OnZoneExplored += OnZoneExploredTest;
            HistoricalMissionSceneManager.OnMissionCompleted += OnMissionCompletedTest;
        }
        
        private void OnPuzzleStartedTest(string puzzleType)
        {
            if (enableDetailedLogging)
            {
                Debug.Log($"[TEST] Puzzle Started Event: {puzzleType}");
            }
        }
        
        private void OnPuzzleCompletedTest(string puzzleType, CuriousCityAutomated.Gameplay.Puzzles.PuzzleResults results)
        {
            if (enableDetailedLogging)
            {
                Debug.Log($"[TEST] Puzzle Completed Event: {puzzleType}");
                Debug.Log($"  - Solved: {results.wasSolved}");
                Debug.Log($"  - Time: {results.completionTime:F1}s");
                Debug.Log($"  - Hints: {results.hintsUsed}");
                Debug.Log($"  - Attempts: {results.attempts}");
            }
        }
        
        private void OnZoneExploredTest(string zoneName)
        {
            if (enableDetailedLogging)
            {
                Debug.Log($"[TEST] Zone Explored Event: {zoneName}");
            }
        }
        
        private void OnMissionCompletedTest(MissionResults results)
        {
            if (enableDetailedLogging)
            {
                Debug.Log($"[TEST] Mission Completed Event!");
                Debug.Log($"=== MISSION RESULTS ===");
                Debug.Log($"Mission: {results.missionName}");
                Debug.Log($"Success: {results.success}");
                Debug.Log($"Artifact: {results.artifactRecovered}");
                Debug.Log($"Puzzles: {results.puzzlesCompleted}/{results.totalPuzzles}");
                Debug.Log($"Time: {results.completionTime:F1}s");
                Debug.Log($"Score: {results.CalculateOverallScore():F0}/100");
                Debug.Log($"Learning Style: {results.dominantLearningStyle}");
                Debug.Log($"======================");
            }
        }
        
        [ContextMenu("Test Puzzle Start")]
        private void TestPuzzleStart()
        {
            if (puzzleManager != null)
            {
                puzzleManager.StartPuzzle("ChronoCircuits");
            }
            else
            {
                Debug.LogError("PuzzleManager not found!");
            }
        }
        
        [ContextMenu("Show Current Mission Data")]
        private void ShowCurrentMissionData()
        {
            if (dataManager != null)
            {
                var results = dataManager.GetCurrentMissionResults();
                var puzzles = dataManager.GetPuzzleResults();
                
                Debug.Log($"=== CURRENT MISSION DATA ===");
                Debug.Log($"Mission: {results.missionName}");
                Debug.Log($"Puzzles Completed: {puzzles.Count}");
                foreach (var puzzle in puzzles)
                {
                    Debug.Log($"  - {puzzle.puzzleType}: {(puzzle.wasSolved ? "Solved" : "Failed")} in {puzzle.completionTime:F1}s");
                }
                Debug.Log($"===========================");
            }
        }
        
        private void OnDestroy()
        {
            // Unsubscribe from events
            PuzzleManager.OnPuzzleStarted -= OnPuzzleStartedTest;
            PuzzleManager.OnPuzzleCompleted -= OnPuzzleCompletedTest;
            HistoricalMissionSceneManager.OnZoneExplored -= OnZoneExploredTest;
            HistoricalMissionSceneManager.OnMissionCompleted -= OnMissionCompletedTest;
        }
    }
}