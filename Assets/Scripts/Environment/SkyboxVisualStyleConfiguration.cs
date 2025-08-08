using UnityEngine;
using UnityEngine.SceneManagement;

namespace CuriousCityAutomated.Environment
{
    [CreateAssetMenu(fileName = "SkyboxStyleGuide", menuName = "Curious City/Skybox Style Guide")]
    public class SkyboxStyleGuide : ScriptableObject
    {
        [Header("Global Consistency Settings")]
        public float globalSaturationMultiplier = 1.1f; // Slightly vibrant
        public float globalContrastBoost = 1.05f;
        
        [Header("Time Period Color Palettes")]
        public ColorPalette egyptianPalette = new ColorPalette
        {
            primaryColor = new Color(0.85f, 0.65f, 0.35f), // Sandy gold
            secondaryColor = new Color(0.2f, 0.4f, 0.8f),  // Nile blue
            accentColor = new Color(0.9f, 0.1f, 0.1f),     // Hieroglyph red
            fogTint = new Color(0.95f, 0.9f, 0.75f)        // Desert haze
        };
        
        public ColorPalette greekPalette = new ColorPalette
        {
            primaryColor = new Color(0.9f, 0.9f, 0.85f),   // Marble white
            secondaryColor = new Color(0.3f, 0.5f, 0.9f),  // Mediterranean blue
            accentColor = new Color(0.8f, 0.6f, 0.2f),     // Bronze
            fogTint = new Color(0.85f, 0.9f, 1.0f)         // Sea mist
        };
        
        [Header("Lighting Templates")]
        public LightingTemplate outdoorTemplate = new LightingTemplate
        {
            sunIntensityRange = new Vector2(1.0f, 1.5f),
            shadowStrengthRange = new Vector2(0.6f, 0.8f),
            ambientIntensityMultiplier = 1.2f
        };
        
        public LightingTemplate indoorTemplate = new LightingTemplate
        {
            sunIntensityRange = new Vector2(0.3f, 0.7f),
            shadowStrengthRange = new Vector2(0.3f, 0.5f),
            ambientIntensityMultiplier = 0.8f
        };
        
        [Header("Transition Settings")]
        public float standardTransitionDuration = 2.0f;
        public AnimationCurve transitionCurve = AnimationCurve.EaseInOut(0, 0, 1, 1);
        
        [Header("UI Integration")]
        public float skyboxBlurForUI = 0.3f; // Blur amount when UI is open
        public Color uiOverlayTint = new Color(0, 0, 0, 0.3f); // Darken for readability
        
        [System.Serializable]
        public class ColorPalette
        {
            public Color primaryColor;
            public Color secondaryColor;
            public Color accentColor;
            public Color fogTint;
            
            public Color GetInterpolatedFog(float timeOfDay)
            {
                // 0 = dawn, 0.5 = noon, 1 = dusk
                float intensity = Mathf.Clamp01(Mathf.Cos(timeOfDay * Mathf.PI * 2) * 0.5f + 0.5f);
                return Color.Lerp(fogTint * 0.7f, fogTint, intensity);
            }
        }
        
        [System.Serializable]
        public class LightingTemplate
        {
            public Vector2 sunIntensityRange;
            public Vector2 shadowStrengthRange;
            public float ambientIntensityMultiplier;
            
            public float GetSunIntensity(float weatherIntensity = 1.0f)
            {
                return Mathf.Lerp(sunIntensityRange.x, sunIntensityRange.y, weatherIntensity);
            }
        }
        
        // Apply style guide to a skybox material
        public void ApplyStyleToMaterial(Material skyboxMaterial, ColorPalette palette)
        {
            if (skyboxMaterial == null) return;
            
            // Adjust tint based on palette
            skyboxMaterial.SetColor("_Tint", Color.Lerp(Color.white, palette.primaryColor, 0.1f));
            
            // Adjust exposure for consistency
            skyboxMaterial.SetFloat("_Exposure", 1.3f);
            
            // Rotation for variety
            skyboxMaterial.SetFloat("_Rotation", Random.Range(0f, 360f));
        }
        
        // Generate complementary lighting for skybox
        public void ConfigureLightingForZone(Light sunLight, ColorPalette palette, bool isIndoor)
        {
            if (sunLight == null) return;
            
            LightingTemplate template = isIndoor ? indoorTemplate : outdoorTemplate;
            
            sunLight.intensity = template.GetSunIntensity();
            sunLight.color = Color.Lerp(Color.white, palette.secondaryColor, 0.2f);
            
            // Configure ambient
            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = palette.primaryColor * template.ambientIntensityMultiplier;
            RenderSettings.ambientEquatorColor = palette.secondaryColor * 0.8f;
            RenderSettings.ambientGroundColor = palette.fogTint * 0.4f;
        }
    }
    
    // Helper component to automatically apply style guide
    public class SkyboxStyleApplicator : MonoBehaviour
    {
        public SkyboxStyleGuide styleGuide;
        public bool autoApplyOnStart = true;
        
        private void Start()
        {
            if (autoApplyOnStart && styleGuide != null)
            {
                ApplyCurrentStyle();
            }
        }
        
        public void ApplyCurrentStyle()
        {
            Material currentSkybox = RenderSettings.skybox;
            Light sunLight = GameObject.FindFirstObjectByType<Light>();
            
            // Determine which palette to use based on scene name or tags
            SkyboxStyleGuide.ColorPalette currentPalette = styleGuide.egyptianPalette;
            
            if (SceneManager.GetActiveScene().name.Contains("Egypt"))
            {
                currentPalette = styleGuide.egyptianPalette;
            }
            else if (SceneManager.GetActiveScene().name.Contains("Greek"))
            {
                currentPalette = styleGuide.greekPalette;
            }
            
            styleGuide.ApplyStyleToMaterial(currentSkybox, currentPalette);
            styleGuide.ConfigureLightingForZone(sunLight, currentPalette, false);
            
            // Apply fog
            RenderSettings.fog = true;
            RenderSettings.fogColor = currentPalette.GetInterpolatedFog(0.5f);
            RenderSettings.fogMode = FogMode.ExponentialSquared;
            RenderSettings.fogDensity = 0.02f;
        }
    }
}