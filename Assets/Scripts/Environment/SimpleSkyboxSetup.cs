using UnityEngine;
using CuriousCityAutomated.Gameplay.Puzzles;

namespace CuriousCityAutomated.Environment
{
    /// <summary>
    /// Simplified skybox zone setup for quick implementation
    /// </summary>
    public class SimpleSkyboxSetup : MonoBehaviour
    {
        [Header("Skybox Materials")]
        public Material riverbankSkybox;
        public Material scribesSkybox;
        public Material tombSkybox;
        
        [Header("Zone Triggers")]
        public BoxCollider riverbankZone;
        public BoxCollider scribesZone;
        public BoxCollider tombZone;
        
        [Header("Puzzle Locations")]
        public Transform chronoCircuitLocation;
        public Transform scrollSecretsLocation;
        public Transform pyramidBuilderLocation;
        
        private void Start()
        {
            // Set initial skybox
            if (riverbankSkybox != null)
                RenderSettings.skybox = riverbankSkybox;
        }
        
        private void OnTriggerEnter(Collider other)
        {
            if (other.CompareTag("Player"))
            {
                // Determine which zone
                if (other.bounds.Intersects(riverbankZone.bounds))
                {
                    EnterRiverbank();
                }
                else if (other.bounds.Intersects(scribesZone.bounds))
                {
                    EnterScribes();
                }
                else if (other.bounds.Intersects(tombZone.bounds))
                {
                    EnterTomb();
                }
            }
        }
        
        public void EnterRiverbank()
        {
            RenderSettings.skybox = riverbankSkybox;
            RenderSettings.fog = true;
            RenderSettings.fogColor = new Color(0.7f, 0.85f, 1f); // Light blue
            RenderSettings.fogDensity = 0.01f;
            
            Debug.Log("Entered Riverbank Zone");
        }
        
        public void EnterScribes()
        {
            RenderSettings.skybox = scribesSkybox;
            RenderSettings.fog = true;
            RenderSettings.fogColor = new Color(0.9f, 0.8f, 0.7f); // Sandy
            RenderSettings.fogDensity = 0.02f;
            
            Debug.Log("Entered Scribes' Quarters");
        }
        
        public void EnterTomb()
        {
            RenderSettings.skybox = tombSkybox;
            RenderSettings.fog = true;
            RenderSettings.fogColor = new Color(0.2f, 0.15f, 0.1f); // Dark
            RenderSettings.fogDensity = 0.05f;
            
            Debug.Log("Entered Tomb Chamber");
        }
    }
}