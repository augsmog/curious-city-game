using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using CuriousCityAutomated.Data;  // For MissionResults
using System.Linq;  // Add this to enable Take() method
using CuriousCityAutomated.Analytics;

/// <summary>
/// Manages post-mission sequences including artifact integration ceremonies,
/// crew reactions, Chrona evolution, and progress dashboard updates.
/// Creates emotional payoff for successful missions.
/// </summary>
public class PostMissionManager : MonoBehaviour
{
    [Header("UI Panels")]
    public GameObject postMissionPanel;
    public GameObject artifactCeremonyPanel;
    public GameObject crewReactionPanel;
    public GameObject chronaEvolutionPanel;
    public GameObject progressUpdatePanel;
    public GameObject insightSummaryPanel;
    
    [Header("Artifact Integration Ceremony")]
    public Transform artifactDisplaySlot;
    public ParticleSystem integrationParticles;
    public AudioSource ceremonyAudioSource;
    public AudioClip ceremonialMusic;
    public AudioClip integrationSound;
    public Light ceremonialLighting;
    
    [Header("Crew Reaction System")]
    public Transform crewMemberContainer;
    public GameObject crewReactionBubblePrefab;
    public AudioSource crewVoiceSource;
    public List<AudioClip> crewReactionSounds;
    
    [Header("Chrona Evolution Display")]
    public Slider empathyEvolutionSlider;
    public Slider logicEvolutionSlider;
    public TextMeshProUGUI evolutionDescriptionText;
    public Image chronaVisualEvolution;
    public ParticleSystem evolutionGlow;
    
    [Header("Progress Dashboard")]
    public Slider arkProgressSlider;
    public Slider moraleSlider;
    public Slider powerSlider;
    public Slider populationSlider;
    public TextMeshProUGUI progressSummaryText;
    public GameObject newUnlockAlert;
    
    [Header("Learning Insights")]
    public TextMeshProUGUI insightTitleText;
    public TextMeshProUGUI insightSummaryText;
    public Transform learningStyleContainer;
    public GameObject learningStyleBarPrefab;
    public Button shareInsightsButton;
    
    [Header("Navigation")]
    public Button continueButton;
    public Button returnToArkButton;
    public Button viewReportButton;
    
    // State Management
    private MissionResults currentResults;
    private bool sequenceActive = false;
    private Queue<IEnumerator> sequenceQueue;
    
    // Dependencies
    private ArkSystemsManager arkSystems;
    private ChronaAI chronaAI;
    private CrewInteractionManager crewManager;
    private LearningStyleTracker learningTracker;
    
    // Events
    public static event System.Action OnPostMissionSequenceComplete;
    public static event System.Action<string> OnNewContentUnlocked;
    
    private void Start()
    {
        InitializePostMissionManager();
    }
    
    private void InitializePostMissionManager()
    {
        sequenceQueue = new Queue<IEnumerator>();
        
        // Get dependencies
        arkSystems = FindFirstObjectByType<ArkSystemsManager>();
        chronaAI = FindFirstObjectByType<ChronaAI>();
        crewManager = FindFirstObjectByType<CrewInteractionManager>();
        learningTracker = FindFirstObjectByType<LearningStyleTracker>();
        
        // Set up UI
        if (continueButton)
        {
            continueButton.onClick.AddListener(AdvanceSequence);
        }
        
        if (returnToArkButton)
        {
            returnToArkButton.onClick.AddListener(ReturnToArkBridge);
        }
        
        if (viewReportButton)
        {
            viewReportButton.onClick.AddListener(ShowDetailedReport);
        }
        
        if (shareInsightsButton)
        {
            shareInsightsButton.onClick.AddListener(ShareLearningInsights);
        }
        
        // Initially hide all panels
        HideAllPanels();
    }
    
    public void StartPostMissionSequence(MissionResults results)
    {
        if (sequenceActive) return;
        
        currentResults = results;
        sequenceActive = true;
        
        // Show main post-mission panel
        if (postMissionPanel)
        {
            postMissionPanel.SetActive(true);
        }
        
        // Build sequence queue
        BuildSequenceQueue();
        
        // Start the sequence
        StartCoroutine(ExecutePostMissionSequence());
    }
    
    private void BuildSequenceQueue()
    {
        sequenceQueue.Clear();
        
        // Always start with a brief pause
        sequenceQueue.Enqueue(WaitSequence(1f));
        
        // Mission success celebration
        if (currentResults.success)
        {
            sequenceQueue.Enqueue(MissionSuccessSequence());
        }
        
        // Artifact integration ceremony (if artifact recovered)
        if (currentResults.artifactRecovered && currentResults.artifact != null)
        {
            sequenceQueue.Enqueue(ArtifactIntegrationCeremony());
        }
        
        // Crew reactions
        sequenceQueue.Enqueue(CrewReactionSequence());
        
        // Chrona evolution (if personality changed)
        if (chronaAI && HasChronaEvolved())
        {
            sequenceQueue.Enqueue(ChronaEvolutionSequence());
        }
        
        // Ark progress update
        sequenceQueue.Enqueue(ArkProgressUpdateSequence());
        
        // Learning insights summary
        if (learningTracker)
        {
            sequenceQueue.Enqueue(LearningInsightSequence());
        }
        
        // Completion sequence
        sequenceQueue.Enqueue(SequenceCompletionSequence());
    }
    
    private IEnumerator ExecutePostMissionSequence()
    {
        while (sequenceQueue.Count > 0)
        {
            var currentSequence = sequenceQueue.Dequeue();
            yield return StartCoroutine(currentSequence);
        }
        
        sequenceActive = false;
        OnPostMissionSequenceComplete?.Invoke();
    }
    
    private IEnumerator WaitSequence(float duration)
    {
        yield return new WaitForSeconds(duration);
    }
    
    private IEnumerator MissionSuccessSequence()
    {
        // Celebratory opening
        var successText = postMissionPanel.transform.Find("SuccessText")?.GetComponent<TextMeshProUGUI>();
        if (successText)
        {
            successText.text = $"Mission {currentResults.missionId} Complete!";
            successText.gameObject.SetActive(true);
        }
        
        // Play success audio
        if (ceremonyAudioSource && ceremonialMusic)
        {
            ceremonyAudioSource.clip = ceremonialMusic;
            ceremonyAudioSource.Play();
        }
        
        yield return new WaitForSeconds(2f);
    }
    
    private IEnumerator ArtifactIntegrationCeremony()
    {
        if (artifactCeremonyPanel)
        {
            artifactCeremonyPanel.SetActive(true);
        }
        
        // Display artifact info
        var artifactNameText = artifactCeremonyPanel.transform.Find("ArtifactName")?.GetComponent<TextMeshProUGUI>();
        var artifactDescText = artifactCeremonyPanel.transform.Find("ArtifactDescription")?.GetComponent<TextMeshProUGUI>();
        var benefitText = artifactCeremonyPanel.transform.Find("SystemBenefit")?.GetComponent<TextMeshProUGUI>();
        
        if (artifactNameText) artifactNameText.text = currentResults.artifact.name;
        if (artifactDescText) artifactDescText.text = currentResults.artifact.description;
        if (benefitText) benefitText.text = currentResults.artifact.systemBenefit;
        
        // Visual ceremony
        if (artifactDisplaySlot && currentResults.artifact.icon)
        {
            var artifactIcon = artifactDisplaySlot.GetComponent<Image>();
            if (artifactIcon == null)
            {
                var iconObject = new GameObject("ArtifactIcon");
                iconObject.transform.SetParent(artifactDisplaySlot);
                artifactIcon = iconObject.AddComponent<Image>();
            }
            artifactIcon.sprite = currentResults.artifact.icon;
        }
        
        yield return new WaitForSeconds(1f);
        
        // Integration particle effects
        if (integrationParticles)
        {
            integrationParticles.Play();
        }
        
        // Play integration sound
        if (ceremonyAudioSource && integrationSound)
        {
            ceremonyAudioSource.PlayOneShot(integrationSound);
        }
        
        // Lighting effects
        if (ceremonialLighting)
        {
            StartCoroutine(LightingEffect());
        }
        
        yield return new WaitForSeconds(3f);
        
        // Apply artifact to ark systems
        if (arkSystems)
        {
            arkSystems.IntegrateArtifact(currentResults.artifact);
        }
        
        yield return new WaitForSeconds(1f);
        
        if (artifactCeremonyPanel)
        {
            artifactCeremonyPanel.SetActive(false);
        }
    }
    
    private IEnumerator LightingEffect()
    {
        if (ceremonialLighting == null) yield break;
        
        var originalIntensity = ceremonialLighting.intensity;
        var targetIntensity = originalIntensity * 2f;
        
        // Brighten
        float time = 0f;
        while (time < 1f)
        {
            time += Time.deltaTime;
            ceremonialLighting.intensity = Mathf.Lerp(originalIntensity, targetIntensity, time);
            yield return null;
        }
        
        yield return new WaitForSeconds(1f);
        
        // Return to normal
        time = 0f;
        while (time < 1f)
        {
            time += Time.deltaTime;
            ceremonialLighting.intensity = Mathf.Lerp(targetIntensity, originalIntensity, time);
            yield return null;
        }
    }
    
    private IEnumerator CrewReactionSequence()
    {
        if (crewReactionPanel)
        {
            crewReactionPanel.SetActive(true);
        }
        
        // Generate crew reactions based on mission results
        var crewReactions = GenerateCrewReactions();
        
        foreach (var reaction in crewReactions)
        {
            yield return StartCoroutine(ShowCrewReaction(reaction));
            yield return new WaitForSeconds(1.5f);
        }
        
        yield return new WaitForSeconds(1f);
        
        if (crewReactionPanel)
        {
            crewReactionPanel.SetActive(false);
        }
    }
    
    private IEnumerator ShowCrewReaction(CrewReaction reaction)
    {
        if (crewReactionBubblePrefab == null || crewMemberContainer == null) yield break;
        
        var reactionBubble = Instantiate(crewReactionBubblePrefab, crewMemberContainer);
        
        // Set up reaction content
        var crewNameText = reactionBubble.transform.Find("CrewName")?.GetComponent<TextMeshProUGUI>();
        var reactionText = reactionBubble.transform.Find("ReactionText")?.GetComponent<TextMeshProUGUI>();
        var crewPortrait = reactionBubble.transform.Find("Portrait")?.GetComponent<Image>();
        
        if (crewNameText) crewNameText.text = reaction.crewMemberName;
        if (reactionText) reactionText.text = reaction.reactionMessage;
        if (crewPortrait && reaction.portrait) crewPortrait.sprite = reaction.portrait;
        
        // Play voice clip
        if (crewVoiceSource && crewReactionSounds.Count > 0)
        {
            var randomClip = crewReactionSounds[Random.Range(0, crewReactionSounds.Count)];
            crewVoiceSource.PlayOneShot(randomClip);
        }
        
        // Animate in
        var canvasGroup = reactionBubble.GetComponent<CanvasGroup>();
        if (canvasGroup == null) canvasGroup = reactionBubble.AddComponent<CanvasGroup>();
        
        canvasGroup.alpha = 0f;
        float time = 0f;
        while (time < 0.5f)
        {
            time += Time.deltaTime;
            canvasGroup.alpha = Mathf.Lerp(0f, 1f, time / 0.5f);
            yield return null;
        }
        
        yield return new WaitForSeconds(2f);
        
        // Animate out
        time = 0f;
        while (time < 0.5f)
        {
            time += Time.deltaTime;
            canvasGroup.alpha = Mathf.Lerp(1f, 0f, time / 0.5f);
            yield return null;
        }
        
        Destroy(reactionBubble);
    }
    
    private List<CrewReaction> GenerateCrewReactions()
    {
        var reactions = new List<CrewReaction>();
        
        // Generate contextual reactions based on mission results
        if (currentResults.success)
        {
            reactions.Add(new CrewReaction
            {
                crewMemberName = "Tali",
                reactionMessage = "Excellent work! The crew's spirits are lifted by your success.",
                emotionalTone = "positive"
            });
            
            if (currentResults.artifactRecovered)
            {
                reactions.Add(new CrewReaction
                {
                    crewMemberName = "Ford",
                    reactionMessage = "This artifact will strengthen our defenses. Well done.",
                    emotionalTone = "approving"
                });
            }
        }
        
        return reactions;
    }
    
    private bool HasChronaEvolved()
    {
        if (chronaAI == null) return false;
        
        var personality = chronaAI.GetPersonalityState();
        return personality.totalInteractions > 0; // Simple check for now
    }
    
    private IEnumerator ChronaEvolutionSequence()
    {
        if (chronaEvolutionPanel)
        {
            chronaEvolutionPanel.SetActive(true);
        }
        
        var personality = chronaAI.GetPersonalityState();
        
        // Update evolution sliders
        if (empathyEvolutionSlider)
        {
            float currentEmpathy = empathyEvolutionSlider.value;
            float targetEmpathy = personality.empathyLevel / 2f; // Scale to 0-1
            
            yield return StartCoroutine(AnimateSlider(empathyEvolutionSlider, currentEmpathy, targetEmpathy));
        }
        
        if (logicEvolutionSlider)
        {
            float currentLogic = logicEvolutionSlider.value;
            float targetLogic = personality.logicalCore / 2f; // Scale to 0-1
            
            yield return StartCoroutine(AnimateSlider(logicEvolutionSlider, currentLogic, targetLogic));
        }
        
        // Update evolution description
        if (evolutionDescriptionText)
        {
            string description = GenerateEvolutionDescription(personality);
            evolutionDescriptionText.text = description;
        }
        
        // Visual evolution effects
        if (evolutionGlow)
        {
            evolutionGlow.Play();
        }
        
        yield return new WaitForSeconds(3f);
        
        if (chronaEvolutionPanel)
        {
            chronaEvolutionPanel.SetActive(false);
        }
    }
    
    private string GenerateEvolutionDescription(ChronaPersonalityState personality)
    {
        if (personality.IsEmpathyDominant())
        {
            return "Chrona is developing deeper emotional understanding through your compassionate choices.";
        }
        else
        {
            return "Chrona is becoming more analytically sophisticated through your logical approaches.";
        }
    }
    
    private IEnumerator AnimateSlider(Slider slider, float startValue, float endValue)
    {
        float time = 0f;
        float duration = 1.5f;
        
        while (time < duration)
        {
            time += Time.deltaTime;
            slider.value = Mathf.Lerp(startValue, endValue, time / duration);
            yield return null;
        }
        
        slider.value = endValue;
    }
    
    private IEnumerator ArkProgressUpdateSequence()
    {
        if (progressUpdatePanel)
        {
            progressUpdatePanel.SetActive(true);
        }
        
        if (arkSystems)
        {
            var systemState = arkSystems.GetSystemStates();
            
            // Animate progress bars
            if (arkProgressSlider) yield return StartCoroutine(AnimateSlider(arkProgressSlider, arkProgressSlider.value, systemState.colonyProgress));
            if (moraleSlider) yield return StartCoroutine(AnimateSlider(moraleSlider, moraleSlider.value, systemState.morale));
            if (powerSlider) yield return StartCoroutine(AnimateSlider(powerSlider, powerSlider.value, systemState.power));
            if (populationSlider) yield return StartCoroutine(AnimateSlider(populationSlider, populationSlider.value, systemState.population));
            
            // Update summary text
            if (progressSummaryText)
            {
                progressSummaryText.text = $"Colony Progress: {systemState.colonyProgress:P0}\n" +
                                         $"All systems functioning at optimal levels.\n" +
                                         $"Ready for next mission phase.";
            }
            
            // Check for new unlocks
            CheckForNewUnlocks(systemState);
        }
        
        yield return new WaitForSeconds(2f);
        
        if (progressUpdatePanel)
        {
            progressUpdatePanel.SetActive(false);
        }
    }
    
    private void CheckForNewUnlocks(ArkSystemState systemState)
    {
        // Check if new content has been unlocked
        if (systemState.colonyProgress > 0.5f && newUnlockAlert)
        {
            newUnlockAlert.SetActive(true);
            OnNewContentUnlocked?.Invoke("diplomatic_missions");
        }
    }
    
    private IEnumerator LearningInsightSequence()
    {
        if (insightSummaryPanel)
        {
            insightSummaryPanel.SetActive(true);
        }
        
        // Generate learning insights
        var sessionInsight = learningTracker.GenerateSessionInsight();
        var learningProfile = learningTracker.GenerateLearningProfile();
        
        // Display insights
        if (insightTitleText)
        {
            insightTitleText.text = "Learning Progress Report";
        }
        
        if (insightSummaryText && sessionInsight != null)
        {
            // Simply convert to string regardless of type
            insightSummaryText.text = sessionInsight.ToString();
        }
        
        // Create learning style bars
        CreateLearningStyleBars(learningProfile);
        
        yield return new WaitForSeconds(4f);
        
        if (insightSummaryPanel)
        {
            insightSummaryPanel.SetActive(false);
        }
    }
    
    private void CreateLearningStyleBars(LearningStyleProfile profile)
    {
        if (learningStyleContainer == null || learningStyleBarPrefab == null) return;
        
        // Clear existing bars
        foreach (Transform child in learningStyleContainer)
        {
            Destroy(child.gameObject);
        }
        
        // Create bars for top learning styles
        foreach (var style in profile.dominantLearningStyles.Take(3))
        {
            var barInstance = Instantiate(learningStyleBarPrefab, learningStyleContainer);
            
            var styleNameText = barInstance.transform.Find("StyleName")?.GetComponent<TextMeshProUGUI>();
            var strengthBar = barInstance.transform.Find("StrengthBar")?.GetComponent<Slider>();
            
            if (styleNameText)
            {
                styleNameText.text = FormatLearningStyleName(style);
            }
            
            if (strengthBar && profile.learningStyleStrengths.ContainsKey(style))
            {
                strengthBar.value = profile.learningStyleStrengths[style];
            }
        }
    }
    
    private string FormatLearningStyleName(string style)
    {
        return style.Replace("-", " ").Replace("_", " ").ToTitleCase();
    }
    
    private IEnumerator SequenceCompletionSequence()
    {
        // Show navigation options
        if (continueButton) continueButton.gameObject.SetActive(true);
        if (returnToArkButton) returnToArkButton.gameObject.SetActive(true);
        if (viewReportButton) viewReportButton.gameObject.SetActive(true);
        
        // Wait for player interaction
        yield return null;
    }
    
    private void AdvanceSequence()
    {
        // Skip current sequence or advance
        StopAllCoroutines();
        StartCoroutine(SequenceCompletionSequence());
    }
    
    private void ReturnToArkBridge()
    {
        // End learning session
        if (learningTracker)
        {
            learningTracker.EndSession();
        }
        
        // Return to Ark Bridge scene
        UnityEngine.SceneManagement.SceneManager.LoadScene("ArkBridgeScene");
    }
    
    private void ShowDetailedReport()
    {
        // Show detailed learning analytics report
        // This could open a separate report scene or detailed UI panel
        Debug.Log("Detailed report requested - implement based on platform needs");
    }
    
    private void ShareLearningInsights()
    {
        // Share insights with parents/teachers
        // This could generate a PDF, email, or save to device
        Debug.Log("Share insights requested - implement based on platform needs");
    }
    
    private void HideAllPanels()
    {
        if (postMissionPanel) postMissionPanel.SetActive(false);
        if (artifactCeremonyPanel) artifactCeremonyPanel.SetActive(false);
        if (crewReactionPanel) crewReactionPanel.SetActive(false);
        if (chronaEvolutionPanel) chronaEvolutionPanel.SetActive(false);
        if (progressUpdatePanel) progressUpdatePanel.SetActive(false);
        if (insightSummaryPanel) insightSummaryPanel.SetActive(false);
    }
    
    private void OnDestroy()
    {
        if (continueButton) continueButton.onClick.RemoveAllListeners();
        if (returnToArkButton) returnToArkButton.onClick.RemoveAllListeners();
        if (viewReportButton) viewReportButton.onClick.RemoveAllListeners();
        if (shareInsightsButton) shareInsightsButton.onClick.RemoveAllListeners();
    }
}

/// <summary>
/// Crew reaction data structure
/// </summary>
[System.Serializable]
public class CrewReaction
{
    public string crewMemberName;
    public string reactionMessage;
    public string emotionalTone;
    public Sprite portrait;
    public AudioClip voiceClip;
}

/// <summary>
/// Extension method for string formatting
/// </summary>
public static class StringExtensions
{
    public static string ToTitleCase(this string input)
    {
        if (string.IsNullOrEmpty(input)) return input;
        
        var words = input.Split(' ');
        for (int i = 0; i < words.Length; i++)
        {
            if (words[i].Length > 0)
            {
                words[i] = char.ToUpper(words[i][0]) + words[i].Substring(1).ToLower();
            }
        }
        return string.Join(" ", words);
    }
}