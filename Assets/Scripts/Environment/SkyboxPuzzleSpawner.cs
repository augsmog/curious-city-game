using UnityEngine;
using CuriousCityAutomated.Gameplay.Puzzles;
using CuriousCityAutomated.Gameplay.Interactions;

namespace CuriousCityAutomated.Environment
{
    /// <summary>
    /// Spawns puzzle triggers at predefined locations in skybox environments
    /// </summary>
    public class SkyboxPuzzleSpawner : MonoBehaviour
    {
        [Header("Puzzle Prefabs")]
        public GameObject puzzleTriggerPrefab;
        
        [Header("Puzzle Configurations")]
        public PuzzleSpawnPoint[] puzzleSpawnPoints;
        
        [System.Serializable]
        public class PuzzleSpawnPoint
        {
            public string puzzleName;
            public string puzzleType;
            public Vector3 position;
            public Vector3 rotation;
            public string requiredZone;
            public GameObject visualIndicator;
        }
        
        private void Start()
        {
            SpawnAllPuzzles();
        }
        
        private void SpawnAllPuzzles()
        {
            foreach (var spawnPoint in puzzleSpawnPoints)
            {
                CreatePuzzleTrigger(spawnPoint);
            }
        }
        
        private void CreatePuzzleTrigger(PuzzleSpawnPoint spawnPoint)
        {
            // Create trigger object
            GameObject triggerObj = new GameObject($"PuzzleTrigger_{spawnPoint.puzzleName}");
            triggerObj.transform.position = spawnPoint.position;
            triggerObj.transform.rotation = Quaternion.Euler(spawnPoint.rotation);
            
            // Add collider
            BoxCollider collider = triggerObj.AddComponent<BoxCollider>();
            collider.isTrigger = true;
            collider.size = new Vector3(3, 3, 3);
            
            // Add interaction
            PuzzleTriggerInteractable trigger = triggerObj.AddComponent<PuzzleTriggerInteractable>();
            trigger.puzzleType = spawnPoint.puzzleType;
            trigger.interactionPrompt = $"Press E to examine {spawnPoint.puzzleName}";
            
            // Add visual indicator
            if (spawnPoint.visualIndicator != null)
            {
                Instantiate(spawnPoint.visualIndicator, triggerObj.transform);
            }
            else
            {
                // Default indicator
                GameObject indicator = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                indicator.transform.SetParent(triggerObj.transform);
                indicator.transform.localPosition = Vector3.up;
                indicator.transform.localScale = Vector3.one * 0.5f;
                
                // Make it glow
                var renderer = indicator.GetComponent<Renderer>();
                Material glowMat = new Material(Shader.Find("Standard"));
                glowMat.EnableKeyword("_EMISSION");
                glowMat.SetColor("_EmissionColor", Color.cyan * 2f);
                renderer.material = glowMat;
            }
        }
    }
}