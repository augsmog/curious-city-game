using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using CuriousCityAutomated.Gameplay.Puzzles;
using CuriousCityAutomated.Gameplay.Interactions; // For PuzzleTriggerInteractable and InteractableObject
using System.Linq; // For Select method

namespace CuriousCityAutomated.Environment
{
    /// <summary>
    /// Manages AI-generated skyboxes and converts them to playable 3D environments
    /// Integrates with mission zones for seamless transitions
    /// </summary>
    public class SkyboxZoneManager : MonoBehaviour
    {
        [Header("Zone Configuration")]
        [SerializeField] private List<SkyboxZone> zones = new List<SkyboxZone>();
        [SerializeField] private float transitionDuration = 2f;
        [SerializeField] private AnimationCurve transitionCurve = AnimationCurve.EaseInOut(0, 0, 1, 1);
        
        [Header("Environment Generation")]
        [SerializeField] private bool generateCollisionMesh = true;
        [SerializeField] private float boundaryRadius = 50f;
        
        [Header("Lighting Sync")]
        [SerializeField] private bool syncLightingToSkybox = true;
        [SerializeField] private Light sunLight;
        [SerializeField] private ReflectionProbe reflectionProbe;
        
        private Material currentSkybox;
        private SkyboxZone currentZone;
        private Coroutine transitionCoroutine;
        
        [System.Serializable]
        public class SkyboxZone
        {
            [Header("Zone Identity")]
            public string zoneName = "New Zone";
            public string zoneId = "zone_001";
            
            [Header("Skybox Settings")]
            public Material skyboxMaterial;
            public Material transitionSkybox; // Optional blend skybox
            
            [Header("Environment")]
            public GameObject floorPrefab;
            public float customFloorHeight = 0f;
            public List<InteractionPoint> interactionPoints = new List<InteractionPoint>();
            
            [Header("Lighting")]
            public Gradient ambientGradient;
            public Color fogColor = Color.gray;
            public float fogDensity = 0.01f;
            public LightingPreset lightingPreset;
            
            [Header("Gameplay Elements")]
            public List<GameplayElement> gameplayElements = new List<GameplayElement>();
            public AudioClip ambientAudio;
            public float ambientVolume = 0.5f;
        }
        
        [System.Serializable]
        public class InteractionPoint
        {
            public string pointName;
            public Vector3 position;
            public Vector3 rotation;
            public GameObject prefabToSpawn;
            public bool isPuzzleTrigger;
            public string puzzleType;
        }
        
        [System.Serializable]
        public class GameplayElement
        {
            public GameObject prefab;
            public Vector3 position;
            public Vector3 rotation;
            public Vector3 scale = Vector3.one;
            public bool isInteractable;
        }
        
        [System.Serializable]
        public class LightingPreset
        {
            public float sunIntensity = 1f;
            public Color sunColor = Color.white;
            public Vector3 sunRotation = new Vector3(45f, -30f, 0f);
            public float shadowStrength = 0.75f;
        }
        
        private void Start()
        {
            if (sunLight == null)
                sunLight = FindFirstObjectByType<Light>();
                
            // Create reflection probe if needed
            if (reflectionProbe == null)
            {
                GameObject probeObj = new GameObject("Zone Reflection Probe");
                reflectionProbe = probeObj.AddComponent<ReflectionProbe>();
                reflectionProbe.mode = ReflectionProbeMode.Realtime;
                reflectionProbe.refreshMode = ReflectionProbeRefreshMode.ViaScripting;
            }
            
            // Initialize with first zone if available
            if (zones.Count > 0)
            {
                LoadZone(zones[0].zoneId);
            }
        }
        
        /// <summary>
        /// Load a zone by ID with skybox and environment
        /// </summary>
        public void LoadZone(string zoneId)
        {
            SkyboxZone zone = zones.Find(z => z.zoneId == zoneId);
            if (zone == null)
            {
                Debug.LogError($"Zone {zoneId} not found!");
                return;
            }
            
            if (transitionCoroutine != null)
                StopCoroutine(transitionCoroutine);
                
            transitionCoroutine = StartCoroutine(TransitionToZone(zone));
        }
        
        private IEnumerator TransitionToZone(SkyboxZone newZone)
        {
            // Fade out current zone elements
            if (currentZone != null)
            {
                yield return StartCoroutine(FadeOutZone());
            }
            
            // Transition skybox
            yield return StartCoroutine(TransitionSkybox(newZone.skyboxMaterial));
            
            // Set up new zone
            currentZone = newZone;
            SetupZoneEnvironment();
            
            // Update lighting
            if (syncLightingToSkybox)
            {
                UpdateLightingFromSkybox();
            }
            
            // Fade in new zone
            yield return StartCoroutine(FadeInZone());
        }
        
        private void SetupZoneEnvironment()
        {
            // Clear previous zone objects
            foreach (Transform child in transform)
            {
                Destroy(child.gameObject);
            }
            
            // Create zone parent
            GameObject zoneParent = new GameObject($"Zone_{currentZone.zoneName}");
            zoneParent.transform.SetParent(transform);
            
            // Generate floor/boundary
            if (generateCollisionMesh)
            {
                GenerateZoneBoundary(zoneParent.transform);
            }
            
            // Spawn interaction points
            foreach (var point in currentZone.interactionPoints)
            {
                CreateInteractionPoint(point, zoneParent.transform);
            }
            
            // Spawn gameplay elements
            foreach (var element in currentZone.gameplayElements)
            {
                CreateGameplayElement(element, zoneParent.transform);
            }
            
            // Set up ambient audio
            if (currentZone.ambientAudio != null)
            {
                AudioSource ambientSource = zoneParent.AddComponent<AudioSource>();
                ambientSource.clip = currentZone.ambientAudio;
                ambientSource.loop = true;
                ambientSource.volume = currentZone.ambientVolume;
                ambientSource.Play();
            }
            
            // Apply fog settings
            RenderSettings.fog = true;
            RenderSettings.fogColor = currentZone.fogColor;
            RenderSettings.fogDensity = currentZone.fogDensity;
        }
        
        private void GenerateZoneBoundary(Transform parent)
        {
            // Create floor
            GameObject floor = GameObject.CreatePrimitive(PrimitiveType.Plane);
            floor.name = "Zone Floor";
            floor.transform.SetParent(parent);
            floor.transform.position = new Vector3(0, currentZone.customFloorHeight, 0);
            floor.transform.localScale = new Vector3(boundaryRadius / 5f, 1, boundaryRadius / 5f);
            
            // Make invisible but keep collision
            MeshRenderer renderer = floor.GetComponent<MeshRenderer>();
            renderer.enabled = false;
            
            // Add boundary walls (invisible colliders)
            CreateInvisibleWall(parent, new Vector3(boundaryRadius, 0, 0), new Vector3(0, 90, 0));
            CreateInvisibleWall(parent, new Vector3(-boundaryRadius, 0, 0), new Vector3(0, 90, 0));
            CreateInvisibleWall(parent, new Vector3(0, 0, boundaryRadius), new Vector3(0, 0, 0));
            CreateInvisibleWall(parent, new Vector3(0, 0, -boundaryRadius), new Vector3(0, 0, 0));
        }
        
        private void CreateInvisibleWall(Transform parent, Vector3 position, Vector3 rotation)
        {
            GameObject wall = GameObject.CreatePrimitive(PrimitiveType.Cube);
            wall.name = "Boundary Wall";
            wall.transform.SetParent(parent);
            wall.transform.position = position;
            wall.transform.rotation = Quaternion.Euler(rotation);
            wall.transform.localScale = new Vector3(1, 10, boundaryRadius * 2);
            
            // Make invisible
            Destroy(wall.GetComponent<MeshRenderer>());
            
            // Keep collider
            wall.layer = LayerMask.NameToLayer("Default");
        }
        
        private void CreateInteractionPoint(InteractionPoint point, Transform parent)
        {
            GameObject pointObj = new GameObject($"InteractionPoint_{point.pointName}");
            pointObj.transform.SetParent(parent);
            pointObj.transform.position = point.position;
            pointObj.transform.rotation = Quaternion.Euler(point.rotation);
            
            if (point.prefabToSpawn != null)
            {
                GameObject spawned = Instantiate(point.prefabToSpawn, pointObj.transform);
                
                if (point.isPuzzleTrigger)
                {
                    // Add puzzle trigger component
                    var trigger = spawned.AddComponent<PuzzleTriggerInteractable>();
                    trigger.puzzleType = point.puzzleType;
                    trigger.interactionPrompt = $"Press E to start {point.pointName}";
                }
            }
            else
            {
                // Create default interaction marker
                GameObject marker = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                marker.transform.SetParent(pointObj.transform);
                marker.transform.localScale = Vector3.one * 0.5f;
                
                // Make it glow
                var renderer = marker.GetComponent<MeshRenderer>();
                renderer.material.color = Color.yellow;
                renderer.material.EnableKeyword("_EMISSION");
                renderer.material.SetColor("_EmissionColor", Color.yellow);
            }
        }
        
        private void CreateGameplayElement(GameplayElement element, Transform parent)
        {
            if (element.prefab == null) return;
            
            GameObject obj = Instantiate(element.prefab, parent);
            obj.transform.position = element.position;
            obj.transform.rotation = Quaternion.Euler(element.rotation);
            obj.transform.localScale = element.scale;
            
            if (element.isInteractable)
            {
                // Ensure it has a collider
                if (obj.GetComponent<Collider>() == null)
                {
                    obj.AddComponent<BoxCollider>();
                }
                
                // Add interaction capability if not present
                if (obj.GetComponent<InteractableObject>() == null)
                {
                    obj.AddComponent<InteractableObject>();
                }
            }
        }
        
        private IEnumerator TransitionSkybox(Material newSkybox)
        {
            if (currentSkybox == newSkybox) yield break;
            
            float elapsed = 0f;
            Material oldSkybox = RenderSettings.skybox;
            
            // Create transition material if needed
            Material transitionMat = new Material(Shader.Find("Skybox/Blend"));
            
            while (elapsed < transitionDuration)
            {
                elapsed += Time.deltaTime;
                float t = transitionCurve.Evaluate(elapsed / transitionDuration);
                
                // Simple fade - in production, use shader that blends two skyboxes
                RenderSettings.skybox = newSkybox;
                RenderSettings.skybox.SetFloat("_Exposure", Mathf.Lerp(0, 1, t));
                
                yield return null;
            }
            
            RenderSettings.skybox = newSkybox;
            currentSkybox = newSkybox;
            
            // Update reflection probe
            if (reflectionProbe != null)
            {
                reflectionProbe.RenderProbe();
            }
        }
        
        private void UpdateLightingFromSkybox()
        {
            if (currentZone.lightingPreset != null && sunLight != null)
            {
                sunLight.intensity = currentZone.lightingPreset.sunIntensity;
                sunLight.color = currentZone.lightingPreset.sunColor;
                sunLight.transform.rotation = Quaternion.Euler(currentZone.lightingPreset.sunRotation);
                sunLight.shadowStrength = currentZone.lightingPreset.shadowStrength;
            }
            
            // Update ambient lighting
            if (currentZone.ambientGradient != null)
            {
                RenderSettings.ambientMode = AmbientMode.Trilight;
                RenderSettings.ambientSkyColor = currentZone.ambientGradient.Evaluate(0.7f);
                RenderSettings.ambientEquatorColor = currentZone.ambientGradient.Evaluate(0.5f);
                RenderSettings.ambientGroundColor = currentZone.ambientGradient.Evaluate(0.3f);
            }
        }
        
        private IEnumerator FadeOutZone()
        {
            // Fade out zone elements
            yield return new WaitForSeconds(0.5f);
        }
        
        private IEnumerator FadeInZone()
        {
            // Fade in zone elements
            yield return new WaitForSeconds(0.5f);
        }
        
        /// <summary>
        /// Get interaction points for current zone
        /// </summary>
        public List<Vector3> GetCurrentZoneInteractionPoints()
        {
            if (currentZone == null) return new List<Vector3>();
            
            return currentZone.interactionPoints.Select(p => p.position).ToList();
        }
        
        /// <summary>
        /// Trigger zone change from exploration
        /// </summary>
        public void OnPlayerEnterZone(string zoneId)
        {
            LoadZone(zoneId);
        }
        
#if UNITY_EDITOR
        private void OnDrawGizmos()
        {
            // Draw zone boundaries
            Gizmos.color = Color.yellow;
            Gizmos.DrawWireCube(transform.position, new Vector3(boundaryRadius * 2, 10, boundaryRadius * 2));
            
            // Draw interaction points
            if (zones != null)
            {
                foreach (var zone in zones)
                {
                    if (zone.interactionPoints != null)
                    {
                        Gizmos.color = Color.green;
                        foreach (var point in zone.interactionPoints)
                        {
                            Gizmos.DrawWireSphere(point.position, 1f);
                            if (point.isPuzzleTrigger)
                            {
                                Gizmos.color = Color.cyan;
                                Gizmos.DrawCube(point.position + Vector3.up * 2, Vector3.one);
                            }
                        }
                    }
                }
            }
        }
#endif
    }
}