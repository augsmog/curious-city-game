using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using System.Linq;
using CuriousCityAutomated.Analytics;

/// <summary>
/// Manages the Time Machine Console where players select historical missions.
/// Provides visual browsing of time periods and mission requirements.
/// </summary>
public class TimeConsoleManager : MonoBehaviour
{
    [Header("UI Elements")]
    public Transform missionListContainer;
    public GameObject missionCardPrefab;
    public Button launchMissionButton;
    public TextMeshProUGUI selectedMissionDetails;
    public Image historicalGlobe;
    public Slider timelineSlider;
    
    [Header("Mission Database")]
    public HistoricalMissionDatabase missionDatabase;
    
    [Header("Visual Effects")]
    public ParticleSystem chronoParticles;
    public AudioSource timeMachineAudio;
    public AudioClip missionSelectSound;
    public AudioClip missionLaunchSound;
    public Animator globeAnimator;
    
    [Header("Mission Requirements UI")]
    public GameObject requirementsPanel;
    public TextMeshProUGUI artifactRequirementText;
    public Image crewRecommendationIcon;
    public TextMeshProUGUI difficultyRating;
    
    // State
    private List<HistoricalMission> availableMissions;
    private List<HistoricalMission> unlockedMissions;
    private HistoricalMission selectedMission;
    private List<GameObject> missionCardInstances;
    
    // Enhanced Analytics Tracking
    private LearningStyleTracker learningTracker;
    private Dictionary<string, MissionExplorationMetrics> explorationMetrics;
    private float missionBrowsingStartTime;
    private int totalMissionInteractions;
    private List<MissionSelectionEvent> selectionHistory;
    private Dictionary<string, float> missionTypePreferences;
    private float currentDecisionStartTime;
    
    // Events
    public static event System.Action<string> OnMissionSelected;
    public static event System.Action<HistoricalMission> OnMissionHighlighted;
    
    private void Start()
    {
        InitializeTimeConsole();
    }
    
    private void InitializeTimeConsole()
    {
        missionCardInstances = new List<GameObject>();
        
        // Initialize enhanced analytics
        learningTracker = FindFirstObjectByType<LearningStyleTracker>();
        explorationMetrics = new Dictionary<string, MissionExplorationMetrics>();
        selectionHistory = new List<MissionSelectionEvent>();
        missionTypePreferences = new Dictionary<string, float>();
        
        // Load mission database
        if (missionDatabase == null)
        {
            missionDatabase = Resources.Load<HistoricalMissionDatabase>("HistoricalMissions");
        }
        
        // Set up UI
        if (launchMissionButton)
        {
            launchMissionButton.onClick.AddListener(LaunchSelectedMission);
            launchMissionButton.interactable = false;
        }
        
        if (timelineSlider)
        {
            timelineSlider.onValueChanged.AddListener(OnTimelineChanged);
        }
        
        LoadAvailableMissions();
        RefreshMissionList();
        
        // Start mission exploration tracking
        StartCoroutine(TrackMissionExplorationBehavior());
    }
    
    private void LoadAvailableMissions()
    {
        if (missionDatabase == null) return;
        
        availableMissions = new List<HistoricalMission>(missionDatabase.missions);
        unlockedMissions = new List<HistoricalMission>();
        
        // Determine which missions are unlocked based on player progress
        var arkSystems = FindFirstObjectByType<ArkSystemsManager>();
        int artifactCount = arkSystems ? arkSystems.GetIntegratedArtifacts().Count : 0;
        
        foreach (var mission in availableMissions)
        {
            if (IsMissionUnlocked(mission, artifactCount))
            {
                unlockedMissions.Add(mission);
            }
        }
        
        // Always unlock the first mission (Egypt) for MVP demo
        var egyptMission = availableMissions.Find(m => m.missionId == "egypt_exploration");
        if (egyptMission != null && !unlockedMissions.Contains(egyptMission))
        {
            unlockedMissions.Add(egyptMission);
        }
    }
    
    private bool IsMissionUnlocked(HistoricalMission mission, int artifactCount)
    {
        // Mission unlock logic
        if (mission.requiredArtifacts <= artifactCount)
        {
            return true;
        }
        
        // Special unlock conditions
        if (mission.unlockConditions != null && mission.unlockConditions.Count > 0)
        {
            // Check if any unlock condition is met
            foreach (var condition in mission.unlockConditions)
            {
                if (CheckUnlockCondition(condition))
                {
                    return true;
                }
            }
        }
        
        return false;
    }
    
    private bool CheckUnlockCondition(string condition)
    {
        // Parse and check various unlock conditions
        if (condition.Contains("morale"))
        {
            var arkSystems = FindFirstObjectByType<ArkSystemsManager>();
            if (arkSystems && arkSystems.GetSystemStates().morale > 0.6f)
            {
                return true;
            }
        }
        
        if (condition.Contains("egypt_completed"))
        {
            // Check if Egypt mission was completed
            // This would be tracked in a persistent data system
            return PlayerPrefs.GetInt("egypt_mission_completed", 0) == 1;
        }
        
        return false;
    }
    
    public void RefreshMissionList()
    {
        ClearMissionCards();
        LoadAvailableMissions();
        CreateMissionCards();
    }
    
    private void ClearMissionCards()
    {
        foreach (var card in missionCardInstances)
        {
            if (card != null)
            {
                Destroy(card);
            }
        }
        missionCardInstances.Clear();
    }
    
    private void CreateMissionCards()
    {
        if (missionListContainer == null || missionCardPrefab == null) return;
        
        foreach (var mission in unlockedMissions)
        {
            CreateMissionCard(mission);
        }
        
        // Create locked mission previews
        foreach (var mission in availableMissions)
        {
            if (!unlockedMissions.Contains(mission))
            {
                CreateLockedMissionCard(mission);
            }
        }
    }
    
    private void CreateMissionCard(HistoricalMission mission)
    {
        var cardInstance = Instantiate(missionCardPrefab, missionListContainer);
        missionCardInstances.Add(cardInstance);
        
        // Set up card components
        var cardButton = cardInstance.GetComponent<Button>();
        var titleText = cardInstance.transform.Find("Title")?.GetComponent<TextMeshProUGUI>();
        var eraText = cardInstance.transform.Find("Era")?.GetComponent<TextMeshProUGUI>();
        var descriptionText = cardInstance.transform.Find("Description")?.GetComponent<TextMeshProUGUI>();
        var difficultyStars = cardInstance.transform.Find("Difficulty");
        var missionImage = cardInstance.transform.Find("Image")?.GetComponent<Image>();
        
        // Populate card data
        if (titleText) titleText.text = mission.title;
        if (eraText) eraText.text = mission.historicalEra;
        if (descriptionText) descriptionText.text = mission.shortDescription;
        if (missionImage && mission.thumbnail) missionImage.sprite = mission.thumbnail;
        
        // Set up difficulty display
        if (difficultyStars)
        {
            for (int i = 0; i < difficultyStars.childCount; i++)
            {
                difficultyStars.GetChild(i).gameObject.SetActive(i < mission.difficultyLevel);
            }
        }
        
        // Set up click handler
        if (cardButton)
        {
            cardButton.onClick.AddListener(() => SelectMission(mission));
        }
        
        // Add mission card component for additional functionality
        var missionCard = cardInstance.GetComponent<MissionCard>();
        if (missionCard == null)
        {
            missionCard = cardInstance.AddComponent<MissionCard>();
        }
        missionCard.Initialize(mission, this);
    }
    
    private void CreateLockedMissionCard(HistoricalMission mission)
    {
        var cardInstance = Instantiate(missionCardPrefab, missionListContainer);
        missionCardInstances.Add(cardInstance);
        
        // Configure as locked
        var cardButton = cardInstance.GetComponent<Button>();
        if (cardButton) cardButton.interactable = false;
        
        // Dim the card
        var cardImage = cardInstance.GetComponent<Image>();
        if (cardImage)
        {
            var color = cardImage.color;
            color.a = 0.5f;
            cardImage.color = color;
        }
        
        // Add lock overlay
        var lockIcon = new GameObject("LockIcon");
        lockIcon.transform.SetParent(cardInstance.transform);
        var lockImage = lockIcon.AddComponent<Image>();
        // Set lock sprite if available
        
        // Add unlock requirement text
        var requirementText = cardInstance.transform.Find("Description")?.GetComponent<TextMeshProUGUI>();
        if (requirementText)
        {
            requirementText.text = $"Requires {mission.requiredArtifacts} artifacts to unlock";
        }
    }
    
    public void SelectMission(HistoricalMission mission)
    {
        float selectionTime = Time.time - currentDecisionStartTime;
        selectedMission = mission;
        totalMissionInteractions++;
        
        // Track detailed mission selection analytics
        var selectionEvent = new MissionSelectionEvent
        {
            missionId = mission.missionId,
            selectionTime = selectionTime,
            timestamp = Time.time,
            browseDuration = Time.time - missionBrowsingStartTime,
            totalOptionsConsidered = explorationMetrics.Count,
            finalChoice = mission.missionId
        };
        
        selectionHistory.Add(selectionEvent);
        
        // Update mission type preferences
        string missionCategory = DetermineMissionCategory(mission);
        if (!missionTypePreferences.ContainsKey(missionCategory))
            missionTypePreferences[missionCategory] = 0f;
        missionTypePreferences[missionCategory] += 1f;
        
        // Comprehensive analytics logging
        if (learningTracker)
        {
            learningTracker.LogDecision("mission_selection", mission.missionId, selectionTime,
                availableMissions.Select(m => m.missionId).ToList());
            
            learningTracker.LogDetailedEvent("mission_selected", 
                $"Player chose {mission.title}", "strategic_planning",
                new Dictionary<string, object>
                {
                    {"mission_id", mission.missionId},
                    {"mission_title", mission.title},
                    {"historical_era", mission.historicalEra},
                    {"difficulty_level", mission.difficultyLevel},
                    {"selection_time", selectionTime},
                    {"browse_duration", Time.time - missionBrowsingStartTime},
                    {"options_explored", explorationMetrics.Count},
                    {"mission_category", missionCategory},
                    {"required_artifacts", mission.requiredArtifacts},
                    {"puzzle_types", mission.puzzleTypes},
                    {"is_repeat_selection", HasSelectedBefore(mission.missionId)},
                    {"difficulty_preference", AnalyzeDifficultyPreference()},
                    {"era_preference", AnalyzeEraPreference()},
                    {"shows_systematic_exploration", ShowsSystematicExploration()}
                });
            
            // Analyze selection pattern for learning style indicators
            AnalyzeMissionSelectionForLearningStyles(mission, selectionEvent);
        }
        
        // Update selection UI
        UpdateMissionDetails(mission);
        UpdateGlobeVisualization(mission);
        
        // Enable launch button
        if (launchMissionButton)
        {
            launchMissionButton.interactable = true;
        }
        
        // Play selection sound
        if (timeMachineAudio && missionSelectSound)
        {
            timeMachineAudio.PlayOneShot(missionSelectSound);
        }
        
        // Trigger events
        OnMissionHighlighted?.Invoke(mission);
    }
    
    private void AnalyzeMissionSelectionForLearningStyles(HistoricalMission mission, MissionSelectionEvent selectionEvent)
    {
        // Analyze what the mission choice reveals about learning preferences
        
        // Quick selection suggests confidence or intuitive decision-making
        if (selectionEvent.selectionTime < 5f)
        {
            if (learningTracker) learningTracker.LogDetailedEvent("intuitive_mission_choice", 
                "Fast mission selection suggests confident decision-making", "decision_confidence");
        }
        else if (selectionEvent.selectionTime > 30f)
        {
            if (learningTracker) learningTracker.LogDetailedEvent("deliberate_mission_choice", 
                "Extended consideration suggests analytical approach", "analytical_thinking");
        }
        
        // Analyze mission characteristics for learning style preferences
        AnalyzeMissionCharacteristicsPreference(mission);
        
        // Analyze exploration pattern before selection
        AnalyzeExplorationPattern(selectionEvent);
        
        // Analyze difficulty-seeking behavior
        AnalyzeDifficultySeekingBehavior(mission);
    }
    
    private void AnalyzeMissionCharacteristicsPreference(HistoricalMission mission)
    {
        // Analyze what mission features attract the player
        
        // Visual-rich missions suggest visual-spatial preference
        if (mission.missionId.Contains("art") || mission.missionId.Contains("visual") || 
            mission.historicalEra.Contains("Renaissance"))
        {
            if (learningTracker) learningTracker.LogDetailedEvent("visual_mission_preference", 
                "Player chose visually-rich historical mission", "visual_spatial_learning");
        }
        
        // Language/writing-focused missions suggest verbal-linguistic preference
        if (mission.puzzleTypes.Any(p => p.Contains("text") || p.Contains("writing") || p.Contains("verbal")))
        {
            if (learningTracker) learningTracker.LogDetailedEvent("verbal_mission_preference", 
                "Player chose language-focused mission", "verbal_linguistic_learning");
        }
        
        // Logic/engineering missions suggest logical-mathematical preference
        if (mission.puzzleTypes.Any(p => p.Contains("logic") || p.Contains("math") || p.Contains("circuit")))
        {
            if (learningTracker) learningTracker.LogDetailedEvent("logical_mission_preference", 
                "Player chose logic-focused mission", "logical_mathematical_learning");
        }
        
        // Social/cultural missions suggest interpersonal preference
        if (mission.missionId.Contains("social") || mission.missionId.Contains("cultural") ||
            mission.historicalEra.Contains("civilization"))
        {
            if (learningTracker) learningTracker.LogDetailedEvent("social_mission_preference", 
                "Player chose socially-focused mission", "interpersonal_learning");
        }
    }
    
    private void AnalyzeExplorationPattern(MissionSelectionEvent selectionEvent)
    {
        bool thoroughExplorer = selectionEvent.totalOptionsConsidered > 2;
        bool systematicExplorer = ShowsSystematicExploration();
        bool quickDecider = selectionEvent.browseDuration < 10f;
        
        if (learningTracker)
        {
            learningTracker.LogDetailedEvent("mission_exploration_pattern", 
                "Analysis of mission exploration behavior", "exploration_strategy",
                new Dictionary<string, object>
                {
                    {"thorough_explorer", thoroughExplorer},
                    {"systematic_explorer", systematicExplorer},
                    {"quick_decider", quickDecider},
                    {"exploration_to_decision_ratio", selectionEvent.browseDuration / selectionEvent.selectionTime}
                });
        }
        
        if (thoroughExplorer)
        {
            if (learningTracker) learningTracker.LogDetailedEvent("thorough_option_exploration", 
                "Player explores multiple options before deciding", "comprehensive_analysis");
        }
        
        if (systematicExplorer)
        {
            if (learningTracker) learningTracker.LogDetailedEvent("systematic_exploration_approach", 
                "Player shows systematic approach to option evaluation", "methodical_thinking");
        }
    }
    
    private void AnalyzeDifficultySeekingBehavior(HistoricalMission mission)
    {
        var playerLevel = GetPlayerExperienceLevel();
        bool seeksChallenging = mission.difficultyLevel > playerLevel;
        bool seeksComfortable = mission.difficultyLevel <= playerLevel;
        
        if (learningTracker)
        {
            learningTracker.LogDetailedEvent("difficulty_preference_analysis", 
                "Analysis of player's difficulty-seeking behavior", "challenge_preference",
                new Dictionary<string, object>
                {
                    {"seeks_challenging", seeksChallenging},
                    {"seeks_comfortable", seeksComfortable},
                    {"difficulty_gap", mission.difficultyLevel - playerLevel},
                    {"risk_taking_tendency", CalculateRiskTakingTendency()}
                });
        }
    }
    
    private IEnumerator TrackMissionExplorationBehavior()
    {
        while (true)
        {
            yield return new WaitForSeconds(1f);
            
            if (learningTracker)
            {
                // Track how long player spends browsing missions
                if (missionBrowsingStartTime > 0 && selectedMission == null)
                {
                    float browsingTime = Time.time - missionBrowsingStartTime;
                    
                    if (browsingTime > 60f) // Extended browsing
                    {
                        learningTracker.LogDetailedEvent("extended_mission_browsing", 
                            "Player spending extended time browsing missions", "decision_hesitation",
                            new Dictionary<string, object>
                            {
                                {"browsing_duration", browsingTime},
                                {"options_explored", explorationMetrics.Count},
                                {"possible_decision_difficulty", true}
                            });
                    }
                }
            }
        }
    }
    
    // Helper methods for mission analytics
    private string DetermineMissionCategory(HistoricalMission mission)
    {
        if (mission.historicalEra.ToLower().Contains("ancient"))
            return "ancient_civilizations";
        else if (mission.historicalEra.ToLower().Contains("medieval"))
            return "medieval_period";
        else if (mission.historicalEra.ToLower().Contains("renaissance"))
            return "renaissance_era";
        else if (mission.missionId.Contains("tech") || mission.missionId.Contains("engineering"))
            return "technology_focused";
        else if (mission.missionId.Contains("art") || mission.missionId.Contains("culture"))
            return "arts_culture";
        else
            return "general_history";
    }
    
    private bool HasSelectedBefore(string missionId)
    {
        return selectionHistory.Any(s => s.missionId == missionId);
    }
    
    private string AnalyzeDifficultyPreference()
    {
        if (selectionHistory.Count < 2) return "insufficient_data";
        
        var difficulties = selectionHistory.Select(s => GetMissionDifficulty(s.missionId)).ToList();
        float averageDifficulty = (float)difficulties.Average(); // Add explicit cast
        
        if (averageDifficulty > 3.5f) return "seeks_challenging";
        else if (averageDifficulty < 2.5f) return "prefers_comfortable";
        else return "balanced_approach";
    }
    
    private string AnalyzeEraPreference()
    {
        if (selectionHistory.Count < 2) return "insufficient_data";
        
        var eras = selectionHistory.Select(s => GetMissionEra(s.missionId)).ToList();
        var eraGroups = eras.GroupBy(e => e).OrderByDescending(g => g.Count());
        
        if (eraGroups.First().Count() > eras.Count * 0.6f)
            return $"prefers_{eraGroups.First().Key}";
        else
            return "diverse_interests";
    }
    
    private bool ShowsSystematicExploration()
    {
        // Analyze if player explores missions in a systematic order
        if (explorationMetrics.Count < 3) return false;
        
        var explorationOrder = explorationMetrics.Keys.ToList();
        // Simple check: are missions explored in the order they appear?
        // More sophisticated analysis could check various systematic patterns
        return true; // Placeholder implementation
    }
    
    private int GetPlayerExperienceLevel()
    {
        // Calculate based on completed missions and performance
        return PlayerPrefs.GetInt("player_experience_level", 1);
    }
    
    private float CalculateRiskTakingTendency()
    {
        if (selectionHistory.Count == 0) return 0.5f;
        
        // Calculate based on difficulty choices relative to player level
        var playerLevel = GetPlayerExperienceLevel();
        var riskScores = selectionHistory.Select(s => 
            Mathf.Max(0f, GetMissionDifficulty(s.missionId) - playerLevel)).ToList();
        
        return riskScores.Average() / 3f; // Normalize to 0-1 range
    }
    
    private int GetMissionDifficulty(string missionId)
    {
        var mission = availableMissions.Find(m => m.missionId == missionId);
        return mission?.difficultyLevel ?? 1;
    }
    
    private string GetMissionEra(string missionId)
    {
        var mission = availableMissions.Find(m => m.missionId == missionId);
        return mission?.historicalEra ?? "unknown";
    }
    
    public void OnMissionCardHovered(HistoricalMission mission)
    {
        // Track mission exploration behavior
        if (!explorationMetrics.ContainsKey(mission.missionId))
        {
            explorationMetrics[mission.missionId] = new MissionExplorationMetrics
            {
                missionId = mission.missionId,
                firstViewTime = Time.time
            };
        }
        
        var metrics = explorationMetrics[mission.missionId];
        metrics.hoverCount++;
        metrics.totalHoverTime += Time.deltaTime;
        
        if (learningTracker)
        {
            learningTracker.LogDetailedEvent("mission_exploration", 
                $"Player exploring {mission.title}", "option_evaluation",
                new Dictionary<string, object>
                {
                    {"mission_id", mission.missionId},
                    {"hover_count", metrics.hoverCount},
                    {"total_hover_time", metrics.totalHoverTime},
                    {"difficulty_level", mission.difficultyLevel},
                    {"shows_interest", metrics.totalHoverTime > 3f}
                });
        }
    }
    
    public void OnMissionBrowsingStarted()
    {
        missionBrowsingStartTime = Time.time;
        currentDecisionStartTime = Time.time;
        
        if (learningTracker)
        {
            learningTracker.LogDetailedEvent("mission_browsing_started", 
                "Player began exploring mission options", "strategic_planning");
        }
    }
    
    private void UpdateMissionDetails(HistoricalMission mission)
    {
        if (selectedMissionDetails)
        {
            string details = $"<b>{mission.title}</b>\n\n" +
                           $"Era: {mission.historicalEra}\n" +
                           $"Location: {mission.location}\n\n" +
                           $"{mission.fullDescription}\n\n" +
                           $"<b>Learning Objectives:</b>\n{mission.learningObjectives}\n\n" +
                           $"<b>Puzzles:</b> {string.Join(", ", mission.puzzleTypes)}";
            
            selectedMissionDetails.text = details;
        }
        
        // Update requirements panel
        if (requirementsPanel)
        {
            requirementsPanel.SetActive(true);
            
            if (artifactRequirementText)
            {
                if (mission.requiredArtifacts > 0)
                {
                    artifactRequirementText.text = $"Requires: {mission.requiredArtifacts} artifacts";
                }
                else
                {
                    artifactRequirementText.text = "No requirements";
                }
            }
            
            if (difficultyRating)
            {
                difficultyRating.text = $"Difficulty: {new string('★', mission.difficultyLevel)}";
            }
        }
    }
    
    private void UpdateGlobeVisualization(HistoricalMission mission)
    {
        if (globeAnimator)
        {
            // Rotate globe to show mission location
            globeAnimator.SetTrigger("RotateToLocation");
        }
        
        if (historicalGlobe && mission.thumbnail)
        {
            // Could show mission-specific globe texture or highlight
            StartCoroutine(GlobeTransition(mission.thumbnail));
        }
    }
    
    private IEnumerator GlobeTransition(Sprite newImage)
    {
        if (historicalGlobe == null) yield break;
        
        // Fade out
        float alpha = 1f;
        while (alpha > 0f)
        {
            alpha -= Time.deltaTime * 2f;
            var color = historicalGlobe.color;
            color.a = alpha;
            historicalGlobe.color = color;
            yield return null;
        }
        
        // Change image
        historicalGlobe.sprite = newImage;
        
        // Fade in
        while (alpha < 1f)
        {
            alpha += Time.deltaTime * 2f;
            var color = historicalGlobe.color;
            color.a = alpha;
            historicalGlobe.color = color;
            yield return null;
        }
    }
    
    private void LaunchSelectedMission()
    {
        if (selectedMission == null) return;
        
        // Play launch sound and effects
        if (timeMachineAudio && missionLaunchSound)
        {
            timeMachineAudio.PlayOneShot(missionLaunchSound);
        }
        
        if (chronoParticles)
        {
            chronoParticles.Play();
        }
        
        // Trigger mission launch
        StartCoroutine(MissionLaunchSequence());
    }
    
    private IEnumerator MissionLaunchSequence()
    {
        // Visual launch sequence
        if (globeAnimator)
        {
            globeAnimator.SetTrigger("LaunchMission");
        }
        
        yield return new WaitForSeconds(1.5f);
        
        // Fire event to start mission
        OnMissionSelected?.Invoke(selectedMission.missionId);
    }
    
    private void OnTimelineChanged(float value)
    {
        // Update visible missions based on timeline position
        // Could filter missions by historical period
    }
    
    public void HighlightAvailableMissions()
    {
        // Called from ArkBridgeManager to guide new players
        if (missionCardInstances.Count > 0)
        {
            StartCoroutine(PulseAvailableMissions());
        }
    }
    
    private IEnumerator PulseAvailableMissions()
    {
        foreach (var card in missionCardInstances)
        {
            if (card != null && card.GetComponent<Button>().interactable)
            {
                var animator = card.GetComponent<Animator>();
                if (animator)
                {
                    animator.SetTrigger("Pulse");
                }
            }
        }
        yield return null;
    }
    
    private void OnDestroy()
    {
        if (launchMissionButton)
        {
            launchMissionButton.onClick.RemoveAllListeners();
        }
        
        if (timelineSlider)
        {
            timelineSlider.onValueChanged.RemoveAllListeners();
        }
    }
}

/// <summary>
/// Individual mission card component for enhanced interactivity
/// </summary>
public class MissionCard : MonoBehaviour
{
    private HistoricalMission mission;
    private TimeConsoleManager timeConsole;
    
    public void Initialize(HistoricalMission missionData, TimeConsoleManager console)
    {
        mission = missionData;
        timeConsole = console;
    }
    
    public void OnPointerEnter()
    {
        // Preview mission on hover
        if (timeConsole && mission != null)
        {
            // Could show preview without full selection
        }
    }
}

/// <summary>
/// Database containing all historical missions
/// </summary>
[CreateAssetMenu(fileName = "HistoricalMissionDatabase", menuName = "Curious City/Historical Mission Database")]
public class HistoricalMissionDatabase : ScriptableObject
{
    public List<HistoricalMission> missions;
}

/// <summary>
/// Data structure for historical missions
/// </summary>
[System.Serializable]
public class HistoricalMission
{
    [Header("Basic Info")]
    public string missionId;
    public string title;
    public string historicalEra;
    public string location;
    
    [Header("Descriptions")]
    [TextArea(2, 4)]
    public string shortDescription;
    [TextArea(4, 8)]
    public string fullDescription;
    [TextArea(3, 6)]
    public string learningObjectives;
    
    [Header("Requirements")]
    public int requiredArtifacts = 0;
    public int difficultyLevel = 1;
    public List<string> unlockConditions;
    
    [Header("Gameplay")]
    public List<string> puzzleTypes;
    public string bossCharacter;
    public List<string> rewardTypes;
    
    [Header("Visuals")]
    public Sprite thumbnail;
    public string sceneToLoad;
    
    [Header("Crew Recommendations")]
    public List<string> recommendedByCrewMembers;
    
    public HistoricalMission()
    {
        puzzleTypes = new List<string>();
        rewardTypes = new List<string>();
        unlockConditions = new List<string>();
        recommendedByCrewMembers = new List<string>();
    }
}

/// <summary>
/// Mission exploration metrics for analytics
/// </summary>
[System.Serializable]
public class MissionExplorationMetrics
{
    public string missionId;
    public int hoverCount;
    public float totalHoverTime;
    public float firstViewTime;
    public bool wasSelected;
    public float selectionTime;
}

/// <summary>
/// Mission selection event for detailed analytics
/// </summary>
[System.Serializable]
public class MissionSelectionEvent
{
    public string missionId;
    public float selectionTime;
    public float timestamp;
    public float browseDuration;
    public int totalOptionsConsidered;
    public string finalChoice;
    public Dictionary<string, object> contextData;
}