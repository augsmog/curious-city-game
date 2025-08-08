// MissionIntegrationHelper.cs
using UnityEngine;
using CuriousCityAutomated.Data;
using CuriousCityAutomated.Gameplay.Puzzles;
using System.Collections;

namespace CuriousCityAutomated.Core
{
    /// <summary>
    /// Helper component that ensures proper data flow between mission systems
    /// Add this to the same GameObject as MissionDataManager
    /// </summary>
    public class MissionIntegrationHelper : MonoBehaviour
    {
        [Header("References")]
        [SerializeField] private MissionDataManager dataManager;
        [SerializeField] private PuzzleManager puzzleManager;
        [SerializeField] private HistoricalMissionSceneManager missionManager;

        private void Awake()
        {
            // Get references if not assigned
            if (dataManager == null)
                dataManager = GetComponent<MissionDataManager>();
            
            if (puzzleManager == null)
                puzzleManager = FindFirstObjectByType<PuzzleManager>();
            
            if (missionManager == null)
                missionManager = FindFirstObjectByType<HistoricalMissionSceneManager>();
        }

        private void Start()
        {
            // Hook into PuzzleManager to track hints and mistakes
            if (puzzleManager != null)
            {
                StartCoroutine(MonitorPuzzleActivity());
            }
        }

        private IEnumerator MonitorPuzzleActivity()
        {
            string lastActivePuzzle = "";
            
            while (true)
            {
                // Track active puzzle
                if (puzzleManager.IsPuzzleActive)
                {
                    // This is a workaround since we can't modify the original scripts
                    // In a full implementation, you'd add proper events to PuzzleManager
                }
                
                yield return new WaitForSeconds(0.5f);
            }
        }

        /// <summary>
        /// Call this when a hint is used (hook into hint button)
        /// </summary>
        public void OnHintUsed()
        {
            if (dataManager != null && puzzleManager != null && puzzleManager.IsPuzzleActive)
            {
                // We need to determine current puzzle type
                // This is a limitation without modifying original scripts
                dataManager.RecordPuzzleHint("current_puzzle");
            }
        }

        /// <summary>
        /// Call this when a mistake is made in a puzzle
        /// </summary>
        public void OnPuzzleMistake()
        {
            if (dataManager != null && puzzleManager != null && puzzleManager.IsPuzzleActive)
            {
                dataManager.RecordPuzzleMistake("current_puzzle");
            }
        }
    }
}