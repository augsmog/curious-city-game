using System.Collections;
using UnityEngine;
using UnityEngine.Networking;

namespace CuriousCityAutomated.Environment
{
    /// <summary>
    /// Load skybox textures at runtime from URLs or StreamingAssets
    /// Useful for reducing build size or dynamic content
    /// </summary>
    public class RuntimeSkyboxLoader : MonoBehaviour
    {
        [Header("Skybox URLs or Paths")]
        public string riverbankSkyboxPath = "Skyboxes/riverbank.jpg";
        public string scribesSkyboxPath = "Skyboxes/scribes.jpg";
        public string tombSkyboxPath = "Skyboxes/tomb.jpg";
        
        private Material skyboxMaterialTemplate;
        
        private void Start()
        {
            // Create template material
            skyboxMaterialTemplate = new Material(Shader.Find("Skybox/Panoramic"));
            
            // Load first skybox
            StartCoroutine(LoadSkybox(riverbankSkyboxPath));
        }
        
        public IEnumerator LoadSkybox(string path)
        {
            string fullPath = System.IO.Path.Combine(Application.streamingAssetsPath, path);
            
            using (UnityWebRequest www = UnityWebRequestTexture.GetTexture(fullPath))
            {
                yield return www.SendWebRequest();
                
                if (www.result == UnityWebRequest.Result.Success)
                {
                    Texture2D skyboxTexture = DownloadHandlerTexture.GetContent(www);
                    
                    // Create new skybox material
                    Material newSkybox = new Material(skyboxMaterialTemplate);
                    newSkybox.SetTexture("_MainTex", skyboxTexture);
                    
                    // Apply
                    RenderSettings.skybox = newSkybox;
                    
                    Debug.Log($"Loaded skybox: {path}");
                }
                else
                {
                    Debug.LogError($"Failed to load skybox: {www.error}");
                }
            }
        }
    }
}