using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
using CuriousCityAutomated.Data;  // For MissionResults
using CuriousCityAutomated.Gameplay.Puzzles;

/// <summary>
/// Manages scene transitions and loading sequences between different game scenes.
/// Handles fade effects, loading screens, and scene data persistence.
/// </summary>
public class SceneTransitionManager : MonoBehaviour
{
    [Header("Transition Settings")]
    public float fadeInDuration = 1f;
    public float fadeOutDuration = 1f;
    public float minimumLoadTime = 0.5f;
    
    [Header("UI Elements")]
    public GameObject loadingScreen;
    public UnityEngine.UI.Image fadeImage;
    public TMPro.TextMeshProUGUI loadingText;
    public UnityEngine.UI.Slider loadingBar;
    
    [Header("Scene Names")]
    public string preloadSceneName = "_Preload";
    public string arkBridgeSceneName = "ArkBridgeScene";
    public string egyptSceneName = "EgyptExplorationScene";
    
    // Singleton instance
    private static SceneTransitionManager instance;
    public static SceneTransitionManager Instance
    {
        get
        {
            if (instance == null)
            {
                instance = FindFirstObjectByType<SceneTransitionManager>();
                if (instance == null)
                {
                    GameObject go = new GameObject("SceneTransitionManager");
                    instance = go.AddComponent<SceneTransitionManager>();
                    DontDestroyOnLoad(go);
                }
            }
            return instance;
        }
    }
    
    // State
    private bool isTransitioning = false;
    private Coroutine currentTransition;
    private string pendingSceneName;
    private Dictionary<string, object> sceneTransitionData;
    
    private void Awake()
    {
        if (instance != null && instance != this)
        {
            Destroy(gameObject);
            return;
        }
        
        instance = this;
        DontDestroyOnLoad(gameObject);
        
        sceneTransitionData = new Dictionary<string, object>();
        
        // Ensure UI elements are set up
        if (fadeImage != null)
        {
            fadeImage.gameObject.SetActive(true);
            SetFadeAlpha(0f);
        }
        
        if (loadingScreen != null)
        {
            loadingScreen.SetActive(false);
        }
    }
    
    /// <summary>
    /// Transition to a specific scene with fade effect
    /// </summary>
    public void TransitionToScene(string sceneName, Dictionary<string, object> transitionData = null)
    {
        if (isTransitioning)
        {
            Debug.LogWarning($"Already transitioning to {pendingSceneName}. Ignoring request for {sceneName}");
            return;
        }
        
        pendingSceneName = sceneName;
        if (transitionData != null)
        {
            sceneTransitionData = transitionData;
        }
        
        currentTransition = StartCoroutine(TransitionSequence(sceneName));
    }
    
    /// <summary>
    /// Quick transition without loading screen
    /// </summary>
    public void QuickTransition(string sceneName)
    {
        if (isTransitioning) return;
        
        currentTransition = StartCoroutine(QuickTransitionSequence(sceneName));
    }
    
    /// <summary>
    /// Transition to Ark Bridge scene
    /// </summary>
    public void TransitionToArkBridge(MissionResults missionResults = null)
    {
        var data = new Dictionary<string, object>();
        if (missionResults != null)
        {
            data["missionResults"] = missionResults;
            data["showPostMission"] = true;
        }
        
        TransitionToScene(arkBridgeSceneName, data);
    }
    
    /// <summary>
    /// Transition to historical mission
    /// </summary>
    public void TransitionToMission(string missionId, string sceneName)
    {
        var data = new Dictionary<string, object>
        {
            ["missionId"] = missionId,
            ["startTime"] = Time.time
        };
        
        TransitionToScene(sceneName, data);
    }
    
    private IEnumerator TransitionSequence(string sceneName)
    {
        isTransitioning = true;
        
        // Fade out
        yield return StartCoroutine(FadeOut());
        
        // Show loading screen
        if (loadingScreen != null)
        {
            loadingScreen.SetActive(true);
            if (loadingText != null)
            {
                loadingText.text = $"Loading {GetSceneDisplayName(sceneName)}...";
            }
        }
        
        // Start async loading
        AsyncOperation asyncLoad = SceneManager.LoadSceneAsync(sceneName);
        asyncLoad.allowSceneActivation = false;
        
        float startTime = Time.time;
        float progress = 0f;
        
        // Update loading bar
        while (!asyncLoad.isDone)
        {
            progress = Mathf.Clamp01(asyncLoad.progress / 0.9f);
            
            if (loadingBar != null)
            {
                loadingBar.value = progress;
            }
            
            // Ensure minimum load time for smooth experience
            if (asyncLoad.progress >= 0.9f && Time.time - startTime >= minimumLoadTime)
            {
                asyncLoad.allowSceneActivation = true;
            }
            
            yield return null;
        }
        
        // Hide loading screen
        if (loadingScreen != null)
        {
            loadingScreen.SetActive(false);
        }
        
        // Fade in
        yield return StartCoroutine(FadeIn());
        
        isTransitioning = false;
        pendingSceneName = null;
        
        // Notify scene loaded
        OnSceneLoaded(sceneName);
    }
    
    private IEnumerator QuickTransitionSequence(string sceneName)
    {
        isTransitioning = true;
        
        // Quick fade
        yield return StartCoroutine(FadeOut(fadeOutDuration * 0.5f));
        
        // Load scene directly
        SceneManager.LoadScene(sceneName);
        
        yield return StartCoroutine(FadeIn(fadeInDuration * 0.5f));
        
        isTransitioning = false;
        
        OnSceneLoaded(sceneName);
    }
    
    private IEnumerator FadeOut(float duration = -1f)
    {
        if (fadeImage == null) yield break;
        
        float actualDuration = duration > 0 ? duration : fadeOutDuration;
        float elapsed = 0f;
        
        while (elapsed < actualDuration)
        {
            elapsed += Time.deltaTime;
            float alpha = Mathf.Clamp01(elapsed / actualDuration);
            SetFadeAlpha(alpha);
            yield return null;
        }
        
        SetFadeAlpha(1f);
    }
    
    private IEnumerator FadeIn(float duration = -1f)
    {
        if (fadeImage == null) yield break;
        
        float actualDuration = duration > 0 ? duration : fadeInDuration;
        float elapsed = 0f;
        
        while (elapsed < actualDuration)
        {
            elapsed += Time.deltaTime;
            float alpha = 1f - Mathf.Clamp01(elapsed / actualDuration);
            SetFadeAlpha(alpha);
            yield return null;
        }
        
        SetFadeAlpha(0f);
    }
    
    private void SetFadeAlpha(float alpha)
    {
        if (fadeImage != null)
        {
            Color color = fadeImage.color;
            color.a = alpha;
            fadeImage.color = color;
            
            // Enable/disable raycast blocking
            fadeImage.raycastTarget = alpha > 0.01f;
        }
    }
    
    private void OnSceneLoaded(string sceneName)
    {
        // Find and notify relevant managers in the new scene
        if (sceneName == arkBridgeSceneName)
        {
            var arkManager = FindFirstObjectByType<ArkBridgeManager>();
            if (arkManager != null && sceneTransitionData.ContainsKey("missionResults"))
            {
                var missionResults = sceneTransitionData["missionResults"] as MissionResults;
                if (missionResults != null)
                {
                    // Pass both parameters - missionId and results
                    arkManager.OnMissionCompleted(missionResults.missionId, missionResults);
                }
            }
        }
        else if (sceneName == egyptSceneName || sceneName.Contains("Mission"))
        {
            var missionManager = FindFirstObjectByType<HistoricalMissionSceneManager>();
            if (missionManager != null && sceneTransitionData.ContainsKey("missionId"))
            {
                // Instead of calling StartMission which doesn't exist, 
                // we can store the missionId for the manager to retrieve
                string missionId = sceneTransitionData["missionId"] as string;
                // The HistoricalMissionSceneManager should check for this data in its Start method
                Debug.Log($"Mission {missionId} loaded in scene {sceneName}");
            }
        }
        
        // Clear transition data
        sceneTransitionData.Clear();
    }
    
    private string GetSceneDisplayName(string sceneName)
    {
        // Convert scene names to display-friendly format
        if (sceneName == arkBridgeSceneName) return "Ark Bridge";
        if (sceneName == egyptSceneName) return "Ancient Egypt";
        if (sceneName.Contains("Mission")) return "Historical Mission";
        return sceneName;
    }
    
    /// <summary>
    /// Get data passed during scene transition
    /// </summary>
    public T GetTransitionData<T>(string key)
    {
        if (sceneTransitionData.ContainsKey(key))
        {
            return (T)sceneTransitionData[key];
        }
        return default(T);
    }
    
    /// <summary>
    /// Check if currently transitioning
    /// </summary>
    public bool IsTransitioning()
    {
        return isTransitioning;
    }
    
    /// <summary>
    /// Force stop any ongoing transition
    /// </summary>
    public void CancelTransition()
    {
        if (currentTransition != null)
        {
            StopCoroutine(currentTransition);
            currentTransition = null;
        }
        
        isTransitioning = false;
        pendingSceneName = null;
        
        SetFadeAlpha(0f);
        if (loadingScreen != null)
        {
            loadingScreen.SetActive(false);
        }
    }
}