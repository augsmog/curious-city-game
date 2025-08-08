using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using System.IO;
using CuriousCityAutomated.Environment;

namespace CuriousCityAutomated.Editor
{
    public class SkyboxImportTool : EditorWindow
    {
        private Texture2D skyboxTexture;
        private string zoneName = "NewZone";
        private Material previewMaterial;
        private GameObject previewSphere;
        
        // Lighting presets
        private float sunIntensity = 1.0f;
        private Color sunColor = Color.white;
        private Vector3 sunRotation = new Vector3(45f, -30f, 0f);
        private float shadowStrength = 0.7f;
        
        // Environment settings
        private Color fogColor = Color.gray;
        private float fogDensity = 0.01f;
        private Gradient ambientGradient;
        
        [MenuItem("Curious City/Skybox Import Tool")]
        public static void ShowWindow()
        {
            GetWindow<SkyboxImportTool>("Skybox Import Tool");
        }
        
        private void OnGUI()
        {
            GUILayout.Label("SkyBox AI Import Tool", EditorStyles.boldLabel);
            
            EditorGUILayout.Space();
            
            // Texture input
            EditorGUILayout.BeginHorizontal();
            skyboxTexture = (Texture2D)EditorGUILayout.ObjectField("Skybox Texture", skyboxTexture, typeof(Texture2D), false);
            if (GUILayout.Button("Browse SkyBox AI Folder", GUILayout.Width(150)))
            {
                BrowseSkyboxFolder();
            }
            EditorGUILayout.EndHorizontal();
            
            zoneName = EditorGUILayout.TextField("Zone Name", zoneName);
            
            EditorGUILayout.Space();
            EditorGUILayout.LabelField("Lighting Configuration", EditorStyles.boldLabel);
            
            sunIntensity = EditorGUILayout.Slider("Sun Intensity", sunIntensity, 0f, 3f);
            sunColor = EditorGUILayout.ColorField("Sun Color", sunColor);
            sunRotation = EditorGUILayout.Vector3Field("Sun Rotation", sunRotation);
            shadowStrength = EditorGUILayout.Slider("Shadow Strength", shadowStrength, 0f, 1f);
            
            EditorGUILayout.Space();
            EditorGUILayout.LabelField("Environment Settings", EditorStyles.boldLabel);
            
            fogColor = EditorGUILayout.ColorField("Fog Color", fogColor);
            fogDensity = EditorGUILayout.Slider("Fog Density", fogDensity, 0f, 0.1f);
            
            EditorGUILayout.Space();
            
            if (skyboxTexture != null)
            {
                if (GUILayout.Button("Preview Skybox", GUILayout.Height(30)))
                {
                    PreviewSkybox();
                }
                
                EditorGUILayout.Space();
                
                EditorGUILayout.BeginHorizontal();
                if (GUILayout.Button("Create Skybox Material", GUILayout.Height(40)))
                {
                    CreateSkyboxMaterial();
                }
                
                if (GUILayout.Button("Create Complete Zone", GUILayout.Height(40)))
                {
                    CreateCompleteZone();
                }
                EditorGUILayout.EndHorizontal();
            }
            
            EditorGUILayout.Space();
            EditorGUILayout.LabelField("Quick Actions", EditorStyles.boldLabel);
            
            if (GUILayout.Button("Apply to Current Scene"))
            {
                ApplyToCurrentScene();
            }
            
            if (GUILayout.Button("Save as Preset"))
            {
                SaveAsPreset();
            }
        }
        
        private void BrowseSkyboxFolder()
        {
            string path = EditorUtility.OpenFolderPanel("Select SkyBox AI Export Folder", "", "");
            if (!string.IsNullOrEmpty(path))
            {
                // Find first PNG in folder
                string[] pngFiles = Directory.GetFiles(path, "*.png");
                if (pngFiles.Length > 0)
                {
                    string relativePath = "Assets" + pngFiles[0].Replace(Application.dataPath, "");
                    skyboxTexture = AssetDatabase.LoadAssetAtPath<Texture2D>(relativePath);
                }
            }
        }
        
        private void PreviewSkybox()
        {
            if (previewMaterial == null)
            {
                previewMaterial = new Material(Shader.Find("Skybox/Panoramic"));
            }
            
            previewMaterial.SetTexture("_MainTex", skyboxTexture);
            RenderSettings.skybox = previewMaterial;
            
            // Update lighting
            Light sunLight = GameObject.FindFirstObjectByType<Light>();
            if (sunLight != null)
            {
                sunLight.intensity = sunIntensity;
                sunLight.color = sunColor;
                sunLight.transform.rotation = Quaternion.Euler(sunRotation);
            }
            
            RenderSettings.fog = true;
            RenderSettings.fogColor = fogColor;
            RenderSettings.fogDensity = fogDensity;
        }
        
        private void CreateSkyboxMaterial()
        {
            string texturePath = AssetDatabase.GetAssetPath(skyboxTexture);
            string materialPath = Path.GetDirectoryName(texturePath) + "/" + zoneName + "_Skybox.mat";
            
            Material skyboxMat = new Material(Shader.Find("Skybox/Panoramic"));
            skyboxMat.SetTexture("_MainTex", skyboxTexture);
            
            AssetDatabase.CreateAsset(skyboxMat, materialPath);
            AssetDatabase.SaveAssets();
            
            EditorUtility.DisplayDialog("Success", "Skybox material created at: " + materialPath, "OK");
        }
        
        private void CreateCompleteZone()
        {
            // Create zone GameObject
            GameObject zoneObject = new GameObject(zoneName + "_Zone");
            
            // Add SkyboxZone component
            var skyboxZoneManager = GameObject.FindFirstObjectByType<SkyboxZoneManager>();
            if (skyboxZoneManager == null)
            {
                GameObject managerObject = new GameObject("SkyboxZoneManager");
                skyboxZoneManager = managerObject.AddComponent<SkyboxZoneManager>();
            }
            
            // Create zone collider
            BoxCollider zoneCollider = zoneObject.AddComponent<BoxCollider>();
            zoneCollider.size = new Vector3(50f, 20f, 50f);
            zoneCollider.isTrigger = true;
            
            // Create floor
            GameObject floor = GameObject.CreatePrimitive(PrimitiveType.Plane);
            floor.name = zoneName + "_Floor";
            floor.transform.parent = zoneObject.transform;
            floor.transform.localScale = new Vector3(5f, 1f, 5f);
            
            // Apply materials and settings
            CreateSkyboxMaterial();
            
            EditorUtility.DisplayDialog("Success", "Complete zone created: " + zoneName, "OK");
        }
        
        private void ApplyToCurrentScene()
        {
            if (skyboxTexture == null) return;
            
            PreviewSkybox();
            
            // Save current settings to scene
            EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
        }
        
        private void SaveAsPreset()
        {
            SkyboxPreset preset = ScriptableObject.CreateInstance<SkyboxPreset>();
            preset.zoneName = zoneName;
            preset.skyboxTexture = skyboxTexture;
            preset.sunIntensity = sunIntensity;
            preset.sunColor = sunColor;
            preset.sunRotation = sunRotation;
            preset.shadowStrength = shadowStrength;
            preset.fogColor = fogColor;
            preset.fogDensity = fogDensity;
            
            string path = EditorUtility.SaveFilePanelInProject(
                "Save Skybox Preset",
                zoneName + "_Preset",
                "asset",
                "Save skybox preset"
            );
            
            if (!string.IsNullOrEmpty(path))
            {
                AssetDatabase.CreateAsset(preset, path);
                AssetDatabase.SaveAssets();
            }
        }
    }
    
    [System.Serializable]
    public class SkyboxPreset : ScriptableObject
    {
        public string zoneName;
        public Texture2D skyboxTexture;
        public float sunIntensity;
        public Color sunColor;
        public Vector3 sunRotation;
        public float shadowStrength;
        public Color fogColor;
        public float fogDensity;
    }
}