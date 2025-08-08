using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace CuriousCityAutomated.Environment
{
    /// <summary>
    /// Optimized skybox loading and management for performance
    /// </summary>
    public class OptimizedSkyboxManager : MonoBehaviour
    {
        [Header("Performance Settings")]
        [SerializeField] private bool useTextureStreaming = true;
        [SerializeField] private int maxTextureSize = 2048; // Limit for mobile/lower-end
        [SerializeField] private bool preloadAdjacentZones = true;
        
        [Header("Memory Management")]
        [SerializeField] private int maxCachedSkyboxes = 3;
        private Dictionary<string, Material> skyboxCache = new Dictionary<string, Material>();
        private Queue<string> cacheOrder = new Queue<string>();
        
        [Header("LOD Settings")]
        [SerializeField] private bool useLODSkyboxes = true;
        [SerializeField] private float highQualityDistance = 30f;
        [SerializeField] private float mediumQualityDistance = 60f;
        
        private SkyboxZoneManager zoneManager;
        private Coroutine preloadCoroutine;
        
        private void Start()
        {
            zoneManager = GetComponent<SkyboxZoneManager>();
            
            if (useTextureStreaming)
            {
                QualitySettings.streamingMipmapsActive = true;
                QualitySettings.streamingMipmapsMemoryBudget = 512; // MB
            }
        }
        
        public void LoadSkyboxOptimized(string zoneName, string skyboxPath)
        {
            // Check cache first
            if (skyboxCache.ContainsKey(zoneName))
            {
                ApplySkybox(skyboxCache[zoneName]);
                return;
            }
            
            StartCoroutine(LoadSkyboxAsync(zoneName, skyboxPath));
        }
        
        private IEnumerator LoadSkyboxAsync(string zoneName, string skyboxPath)
        {
            // Show loading indicator
            ShowLoadingIndicator(true);
            
            // Load texture asynchronously
            ResourceRequest request = Resources.LoadAsync<Texture2D>(skyboxPath);
            yield return request;
            
            Texture2D skyboxTexture = request.asset as Texture2D;
            
            if (skyboxTexture != null)
            {
                // Optimize texture based on platform
                OptimizeTextureForPlatform(skyboxTexture);
                
                // Create material
                Material skyboxMat = new Material(Shader.Find("Skybox/Panoramic"));
                skyboxMat.SetTexture("_MainTex", skyboxTexture);
                
                // Cache management
                CacheSkybox(zoneName, skyboxMat);
                
                // Apply
                ApplySkybox(skyboxMat);
                
                // Preload adjacent zones
                if (preloadAdjacentZones)
                {
                    PreloadAdjacentZones(zoneName);
                }
            }
            
            ShowLoadingIndicator(false);
        }
        
        private void OptimizeTextureForPlatform(Texture2D texture)
        {
            // Detect platform and adjust
            if (SystemInfo.systemMemorySize < 4096) // Less than 4GB RAM
            {
                // Reduce texture size for low-end devices
                TextureScale.Bilinear(texture, maxTextureSize, maxTextureSize / 2);
            }
            
            // Apply compression based on platform
            #if UNITY_ANDROID || UNITY_IOS
                texture.Compress(true);
            #endif
        }
        
        private void CacheSkybox(string zoneName, Material skyboxMat)
        {
            // Implement LRU cache
            if (skyboxCache.Count >= maxCachedSkyboxes)
            {
                // Remove oldest
                string oldestKey = cacheOrder.Dequeue();
                if (skyboxCache.ContainsKey(oldestKey))
                {
                    Destroy(skyboxCache[oldestKey]);
                    skyboxCache.Remove(oldestKey);
                }
            }
            
            skyboxCache[zoneName] = skyboxMat;
            cacheOrder.Enqueue(zoneName);
        }
        
        private void ApplySkybox(Material skyboxMat)
        {
            // Smooth transition
            if (RenderSettings.skybox != null)
            {
                StartCoroutine(TransitionSkybox(RenderSettings.skybox, skyboxMat));
            }
            else
            {
                RenderSettings.skybox = skyboxMat;
            }
        }
        
        private IEnumerator TransitionSkybox(Material from, Material to)
        {
            float elapsed = 0f;
            float duration = 1.5f;
            
            // Create transition material
            Material transitionMat = new Material(Shader.Find("Skybox/Blend 2 Skyboxes"));
            transitionMat.SetTexture("_FrontTex", from.GetTexture("_MainTex"));
            transitionMat.SetTexture("_BackTex", to.GetTexture("_MainTex"));
            
            RenderSettings.skybox = transitionMat;
            
            while (elapsed < duration)
            {
                elapsed += Time.deltaTime;
                float t = elapsed / duration;
                transitionMat.SetFloat("_Blend", t);
                yield return null;
            }
            
            RenderSettings.skybox = to;
            Destroy(transitionMat);
        }
        
        private void PreloadAdjacentZones(string currentZone)
        {
            // Define zone relationships
            Dictionary<string, List<string>> adjacentZones = new Dictionary<string, List<string>>
            {
                { "riverbank", new List<string> { "scribes", "docks" } },
                { "scribes", new List<string> { "riverbank", "tomb" } },
                { "tomb", new List<string> { "scribes", "treasury" } }
            };
            
            if (adjacentZones.ContainsKey(currentZone))
            {
                foreach (string adjacent in adjacentZones[currentZone])
                {
                    if (!skyboxCache.ContainsKey(adjacent))
                    {
                        // Preload in background
                        StartCoroutine(PreloadSkyboxSilent(adjacent));
                    }
                }
            }
        }
        
        private IEnumerator PreloadSkyboxSilent(string zoneName)
        {
            // Load without applying
            string path = $"Skyboxes/Egypt/{zoneName}";
            ResourceRequest request = Resources.LoadAsync<Texture2D>(path);
            yield return request;
            
            if (request.asset != null)
            {
                Texture2D texture = request.asset as Texture2D;
                Material mat = new Material(Shader.Find("Skybox/Panoramic"));
                mat.SetTexture("_MainTex", texture);
                CacheSkybox(zoneName, mat);
            }
        }
        
        private void ShowLoadingIndicator(bool show)
        {
            // Implement your loading UI here
            if (show)
            {
                Debug.Log("Loading skybox...");
            }
        }
        
        // LOD system for distant skyboxes
        public void UpdateSkyboxLOD(float distanceToPlayer)
        {
            if (!useLODSkyboxes) return;
            
            Material currentSkybox = RenderSettings.skybox;
            if (currentSkybox == null) return;
            
            if (distanceToPlayer < highQualityDistance)
            {
                currentSkybox.SetFloat("_MipMapBias", 0f);
            }
            else if (distanceToPlayer < mediumQualityDistance)
            {
                currentSkybox.SetFloat("_MipMapBias", 1f);
            }
            else
            {
                currentSkybox.SetFloat("_MipMapBias", 2f);
            }
        }
        
        private void OnDestroy()
        {
            // Clean up cached materials
            foreach (var kvp in skyboxCache)
            {
                if (kvp.Value != null)
                {
                    Destroy(kvp.Value);
                }
            }
            skyboxCache.Clear();
        }
    }
    
    // Helper class for texture scaling
    public static class TextureScale
    {
        public static void Bilinear(Texture2D tex, int newWidth, int newHeight)
        {
            // Implementation of bilinear texture scaling
            // This is a simplified version - use Unity's built-in texture importer settings in production
            tex.Reinitialize(newWidth, newHeight);
            tex.Apply();
        }
    }
}