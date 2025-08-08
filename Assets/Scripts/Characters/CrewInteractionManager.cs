using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using CuriousCityAutomated.Data;  // For MissionResults
using System.Linq;
using CuriousCityAutomated.Analytics;

/// <summary>
/// Manages crew member interactions, dialogue, and side quest system.
/// Creates a living city feel where crew members react to mission outcomes and player choices.
/// </summary>
public class CrewInteractionManager : MonoBehaviour
{
    [Header("UI Elements")]
    public Transform crewListContainer;
    public GameObject crewMemberPrefab;
    public GameObject dialoguePanel;
    public TextMeshProUGUI dialogueText;
    public TextMeshProUGUI speakerNameText;
    public Image speakerPortrait;
    public Button continueDialogueButton;
    public Button[] dialogueChoiceButtons;
    
    [Header("Crew Database")]
    public CrewDatabase crewDatabase;
    
    [Header("Chatter System")]
    public GameObject chatterBubblePrefab;
    public Transform[] chatterLocations; // Café, viewing deck, engineering bay, etc.
    public float chatterInterval = 30f;
    
    [Header("Audio")]
    public AudioSource dialogueAudioSource;
    public List<AudioClip> crewVoiceClips;
    
    // State Management
    private List<CrewMember> activeCrewMembers;
    private CrewMember currentSpeaker;
    private Queue<DialogueNode> currentDialogueQueue;
    private Dictionary<string, CrewQuestState> activeQuests;
    private Dictionary<string, float> crewRelationships;
    private List<GameObject> crewUIInstances;
    
    // Enhanced Analytics Tracking
    private LearningStyleTracker learningTracker;
    private Dictionary<string, SocialInteractionMetrics> socialMetrics;
    private Dictionary<string, List<DialogueChoice>> dialogueHistory;
    private float conversationStartTime;
    private int totalSocialInteractions;
    private Dictionary<string, float> emotionalResponsePatterns;
    private List<SocialLearningEvent> socialLearningEvents;
    
    // Events
    public static event System.Action<string, float> OnRelationshipChanged;
    public static event System.Action<CrewQuest> OnQuestStarted;
    public static event System.Action<string> OnQuestCompleted;
    
    private void Start()
    {
        InitializeCrewSystem();
        StartCoroutine(ChatterSystem());
    }
    
    private void InitializeCrewSystem()
    {
        activeCrewMembers = new List<CrewMember>();
        currentDialogueQueue = new Queue<DialogueNode>();
        activeQuests = new Dictionary<string, CrewQuestState>();
        crewRelationships = new Dictionary<string, float>();
        crewUIInstances = new List<GameObject>();
        
        // Initialize enhanced analytics
        learningTracker = FindFirstObjectByType<LearningStyleTracker>();
        socialMetrics = new Dictionary<string, SocialInteractionMetrics>();
        dialogueHistory = new Dictionary<string, List<DialogueChoice>>();
        emotionalResponsePatterns = new Dictionary<string, float>();
        socialLearningEvents = new List<SocialLearningEvent>();
        
        // Load crew database
        if (crewDatabase == null)
        {
            crewDatabase = Resources.Load<CrewDatabase>("CrewData");
        }
        
        // Initialize crew members
        LoadCrewMembers();
        
        // Set up UI
        if (continueDialogueButton)
        {
            continueDialogueButton.onClick.AddListener(AdvanceDialogue);
        }
        
        SetupDialogueChoiceButtons();
        
        dialoguePanel?.SetActive(false);
        
        // Start social behavior tracking
        StartCoroutine(TrackSocialBehaviorPatterns());
    }
    
    private void LoadCrewMembers()
    {
        if (crewDatabase == null) return;
        
        // Add core crew members for MVP
        foreach (var crewMember in crewDatabase.coreCrewMembers)
        {
            activeCrewMembers.Add(crewMember);
            crewRelationships[crewMember.characterId] = crewMember.startingRelationship;
        }
        
        CreateCrewUI();
    }
    
    private void CreateCrewUI()
    {
        if (crewListContainer == null || crewMemberPrefab == null) return;
        
        foreach (var crewMember in activeCrewMembers)
        {
            CreateCrewMemberUI(crewMember);
        }
    }
    
    private void CreateCrewMemberUI(CrewMember crewMember)
    {
        var uiInstance = Instantiate(crewMemberPrefab, crewListContainer);
        crewUIInstances.Add(uiInstance);
        
        // Set up crew member display
        var nameText = uiInstance.transform.Find("Name")?.GetComponent<TextMeshProUGUI>();
        var roleText = uiInstance.transform.Find("Role")?.GetComponent<TextMeshProUGUI>();
        var portraitImage = uiInstance.transform.Find("Portrait")?.GetComponent<Image>();
        var interactButton = uiInstance.GetComponent<Button>();
        var relationshipBar = uiInstance.transform.Find("RelationshipBar")?.GetComponent<Slider>();
        var questIndicator = uiInstance.transform.Find("QuestIndicator");
        
        // Populate data
        if (nameText) nameText.text = crewMember.displayName;
        if (roleText) roleText.text = crewMember.role;
        if (portraitImage && crewMember.portrait) portraitImage.sprite = crewMember.portrait;
        
        // Set up relationship display
        if (relationshipBar)
        {
            relationshipBar.value = GetRelationshipLevel(crewMember.characterId);
        }
        
        // Set up interaction button
        if (interactButton)
        {
            interactButton.onClick.AddListener(() => StartInteraction(crewMember));
        }
        
        // Check for available quests
        UpdateQuestIndicator(crewMember, questIndicator);
        
        // Add crew member component for additional functionality
        var crewComponent = uiInstance.GetComponent<CrewMemberUI>();
        if (crewComponent == null)
        {
            crewComponent = uiInstance.AddComponent<CrewMemberUI>();
        }
        crewComponent.Initialize(crewMember, this);
    }
    
    private void UpdateQuestIndicator(CrewMember crewMember, Transform questIndicator)
    {
        if (questIndicator == null) return;
        
        bool hasAvailableQuest = HasAvailableQuest(crewMember);
        questIndicator.gameObject.SetActive(hasAvailableQuest);
        
        if (hasAvailableQuest)
        {
            // Could add different indicators for different quest types
            var questIcon = questIndicator.GetComponent<Image>();
            if (questIcon)
            {
                questIcon.color = Color.yellow; // Available quest
            }
        }
    }
    
    private bool HasAvailableQuest(CrewMember crewMember)
    {
        // Check if crew member has available quests based on current game state
        var arkSystems = FindFirstObjectByType<ArkSystemsManager>();
        if (arkSystems == null) return false;
        
        var systemState = arkSystems.GetSystemStates();
        int artifactCount = arkSystems.GetIntegratedArtifacts().Count;
        
        foreach (var quest in crewMember.availableQuests)
        {
            if (IsQuestAvailable(quest, systemState, artifactCount))
            {
                return true;
            }
        }
        
        return false;
    }
    
    private bool IsQuestAvailable(CrewQuest quest, ArkSystemState systemState, int artifactCount)
    {
        // Check quest availability conditions
        if (activeQuests.ContainsKey(quest.questId))
        {
            return false; // Already active or completed
        }
        
        // Check requirements
        if (quest.requiredArtifacts > artifactCount)
        {
            return false;
        }
        
        if (quest.requiredMorale > systemState.morale)
        {
            return false;
        }
        
        return true;
    }
    
    public void StartInteraction(CrewMember crewMember)
    {
        currentSpeaker = crewMember;
        conversationStartTime = Time.time;
        totalSocialInteractions++;
        
        // Initialize social metrics for this crew member if needed
        if (!socialMetrics.ContainsKey(crewMember.characterId))
        {
            socialMetrics[crewMember.characterId] = new SocialInteractionMetrics
            {
                characterId = crewMember.characterId,
                characterName = crewMember.displayName
            };
        }
        
        var metrics = socialMetrics[crewMember.characterId];
        metrics.interactionCount++;
        metrics.lastInteractionTime = Time.time;
        
        // Determine conversation type based on current state
        string conversationId = DetermineConversationType(crewMember);
        
        // Log detailed social interaction initiation
        if (learningTracker)
        {
            learningTracker.LogDetailedEvent("social_interaction_initiated", 
                $"Player chose to interact with {crewMember.displayName}", "social_choice",
                new Dictionary<string, object>
                {
                    {"character_name", crewMember.displayName},
                    {"character_role", crewMember.role},
                    {"conversation_type", conversationId},
                    {"relationship_level", GetRelationshipLevel(crewMember.characterId)},
                    {"total_interactions_today", metrics.interactionCount},
                    {"time_since_last_interaction", Time.time - metrics.lastInteractionTime}
                });
            
            // Analyze social preference patterns
            AnalyzeSocialPreferencePattern(crewMember, conversationId);
        }
        
        // Load appropriate dialogue
        var dialogue = GetCrewDialogue(crewMember, conversationId);
        
        if (dialogue != null && dialogue.Count > 0)
        {
            currentDialogueQueue.Clear();
            foreach (var node in dialogue)
            {
                currentDialogueQueue.Enqueue(node);
            }
            
            ShowDialoguePanel();
            StartCoroutine(PlayDialogueSequence());
        }
    }
    
    private void AnalyzeSocialPreferencePattern(CrewMember crewMember, string conversationId)
    {
        // Analyze what this interaction choice reveals about learning preferences
        
        // Track character type preferences
        string characterAnalysis = AnalyzeCharacterTypePreference(crewMember);
        
        if (learningTracker)
        {
            learningTracker.LogDetailedEvent("social_preference_analysis", 
                characterAnalysis, "social_learning_style",
                new Dictionary<string, object>
                {
                    {"character_type", crewMember.role},
                    {"interaction_motivation", conversationId},
                    {"social_comfort_level", CalculateSocialComfortLevel(crewMember)},
                    {"prefers_authority_figures", DoesPreferAuthorityFigures()},
                    {"prefers_peer_interactions", DoesPreferPeerInteractions()},
                    {"emotional_engagement_level", CalculateEmotionalEngagement(crewMember)}
                });
        }
        
        // Update learning style preferences based on social choices
        UpdateSocialLearningPreferences(crewMember, conversationId);
    }
    
    private string AnalyzeCharacterTypePreference(CrewMember crewMember)
    {
        switch (crewMember.role.ToLower())
        {
            case "security":
            case "authority":
                return "Player seeks structured, authoritative guidance";
            case "morale":
            case "social":
                return "Player enjoys empathetic, supportive interactions";
            case "technical":
            case "engineer":
                return "Player interested in logical, problem-solving discussions";
            case "cultural":
            case "historian":
                return "Player drawn to creative, cultural perspectives";
            default:
                return "Player explores diverse social perspectives";
        }
    }
    
    private void UpdateSocialLearningPreferences(CrewMember crewMember, string conversationId)
    {
        // Update learning style weights based on social interaction patterns
        if (crewMember.role.ToLower().Contains("social") || crewMember.role.ToLower().Contains("morale"))
        {
            // Indicates interpersonal learning preference
            if (learningTracker) learningTracker.LogDetailedEvent("interpersonal_learning_indicator", 
                "Player seeks social/emotional guidance", "learning_style_evidence");
        }
        
        if (conversationId.Contains("logical") || conversationId.Contains("problem"))
        {
            // Indicates logical-mathematical preference even in social context
            if (learningTracker) learningTracker.LogDetailedEvent("logical_social_approach", 
                "Player applies logical thinking to social situations", "learning_style_evidence");
        }
        
        if (conversationId.Contains("creative") || conversationId.Contains("cultural"))
        {
            // Indicates visual-spatial or musical learning preferences
            if (learningTracker) learningTracker.LogDetailedEvent("creative_social_interest", 
                "Player drawn to creative/cultural social interactions", "learning_style_evidence");
        }
    }
    
    private IEnumerator TrackSocialBehaviorPatterns()
    {
        while (true)
        {
            yield return new WaitForSeconds(5f); // Check every 5 seconds
            
            if (learningTracker)
            {
                // Analyze overall social engagement patterns
                AnalyzeOverallSocialPatterns();
                
                // Track social learning progression
                TrackSocialLearningProgression();
            }
        }
    }
    
    private void AnalyzeOverallSocialPatterns()
    {
        if (socialMetrics.Count == 0) return;
        
        // Calculate social interaction distribution
        var interactionCounts = socialMetrics.Values.Select(m => m.interactionCount).ToList();
        float totalInteractions = interactionCounts.Sum();
        
        if (totalInteractions == 0) return;
        
        // Analyze interaction balance
        bool hasBalancedSocialApproach = CalculateInteractionBalance(interactionCounts);
        bool prefersSingleCharacter = HasSingleCharacterPreference(interactionCounts);
        string socialPattern = DetermineSocialPattern(interactionCounts);
        
        if (learningTracker)
        {
            learningTracker.LogDetailedEvent("social_pattern_analysis", 
                "Analysis of overall social interaction patterns", "social_behavior_analysis",
                new Dictionary<string, object>
                {
                    {"total_social_interactions", totalInteractions},
                    {"has_balanced_approach", hasBalancedSocialApproach},
                    {"prefers_single_character", prefersSingleCharacter},
                    {"social_pattern", socialPattern},
                    {"social_comfort_level", CalculateOverallSocialComfort()},
                    {"relationship_building_tendency", CalculateRelationshipBuildingTendency()}
                });
        }
    }
    
    private void TrackSocialLearningProgression()
    {
        // Track how social skills and preferences develop over time
        var progressionMetrics = new Dictionary<string, float>
        {
            ["social_confidence"] = CalculateSocialConfidence(),
            ["empathy_development"] = CalculateEmpathyDevelopment(),
            ["communication_skills"] = CalculateCommunicationSkills(),
            ["relationship_maintenance"] = CalculateRelationshipMaintenance()
        };
        
        if (learningTracker)
        {
            learningTracker.LogDetailedEvent("social_learning_progression", 
                "Tracking development of social learning skills", "skill_development",
                new Dictionary<string, object>(progressionMetrics.Select(kvp => 
                    new KeyValuePair<string, object>(kvp.Key, kvp.Value))));
        }
    }
    
    private string DetermineConversationType(CrewMember crewMember)
    {
        // Determine what type of conversation to have
        if (HasAvailableQuest(crewMember))
        {
            return "quest_offer";
        }
        
        var arkSystems = FindFirstObjectByType<ArkSystemsManager>();
        if (arkSystems != null)
        {
            var systemState = arkSystems.GetSystemStates();
            
            if (systemState.morale < 0.4f && crewMember.concerns.Contains("morale"))
            {
                return "concern_morale";
            }
            
            if (systemState.power < 0.3f && crewMember.concerns.Contains("power"))
            {
                return "concern_power";
            }
        }
        
        // Check relationship level for different conversation types
        float relationship = GetRelationshipLevel(crewMember.characterId);
        if (relationship > 0.7f)
        {
            return "friendly_chat";
        }
        else if (relationship < 0.3f)
        {
            return "distant_professional";
        }
        
        return "standard_greeting";
    }
    
    private List<DialogueNode> GetCrewDialogue(CrewMember crewMember, string conversationId)
    {
        // Get dialogue from crew member's dialogue set
        foreach (var dialogueSet in crewMember.dialogueSets)
        {
            if (dialogueSet.conversationId == conversationId)
            {
                return dialogueSet.dialogueNodes;
            }
        }
        
        // Fallback to default dialogue
        var defaultSet = crewMember.dialogueSets.Find(s => s.conversationId == "standard_greeting");
        return defaultSet?.dialogueNodes ?? new List<DialogueNode>();
    }
    
    private void ShowDialoguePanel()
    {
        if (dialoguePanel)
        {
            dialoguePanel.SetActive(true);
        }
        
        // Set up speaker info
        if (speakerNameText && currentSpeaker != null)
        {
            speakerNameText.text = currentSpeaker.displayName;
        }
        
        if (speakerPortrait && currentSpeaker?.portrait != null)
        {
            speakerPortrait.sprite = currentSpeaker.portrait;
        }
    }
    
    private IEnumerator PlayDialogueSequence()
    {
        while (currentDialogueQueue.Count > 0)
        {
            var currentNode = currentDialogueQueue.Dequeue();
            
            // Display dialogue text
            if (dialogueText)
            {
                yield return StartCoroutine(TypewriterDialogue(currentNode.text));
            }
            
            // Play voice clip if available
            PlayCrewVoiceClip(currentSpeaker);
            
            // Handle choices or continue
            if (currentNode.choices != null && currentNode.choices.Count > 0)
            {
                ShowDialogueChoices(currentNode.choices);
                yield return new WaitUntil(() => Input.GetKeyDown(KeyCode.Space) || currentDialogueQueue.Count == 0);
            }
            else
            {
                // Show continue button
                if (continueDialogueButton)
                {
                    continueDialogueButton.gameObject.SetActive(true);
                }
                
                yield return new WaitUntil(() => Input.GetKeyDown(KeyCode.Space));
                
                if (continueDialogueButton)
                {
                    continueDialogueButton.gameObject.SetActive(false);
                }
            }
            
            // Process dialogue effects
            ProcessDialogueEffects(currentNode);
        }
        
        HideDialoguePanel();
    }
    
    private IEnumerator TypewriterDialogue(string text)
    {
        if (dialogueText == null) yield break;
        
        dialogueText.text = "";
        
        foreach (char c in text)
        {
            dialogueText.text += c;
            yield return new WaitForSeconds(0.02f);
        }
    }
    
    private void ShowDialogueChoices(List<DialogueChoice> choices)
    {
        for (int i = 0; i < dialogueChoiceButtons.Length && i < choices.Count; i++)
        {
            var button = dialogueChoiceButtons[i];
            var choice = choices[i];
            
            button.gameObject.SetActive(true);
            
            var buttonText = button.GetComponentInChildren<TextMeshProUGUI>();
            if (buttonText)
            {
                buttonText.text = choice.choiceText;
            }
            
            // Remove previous listeners and add new one
            button.onClick.RemoveAllListeners();
            button.onClick.AddListener(() => SelectDialogueChoice(choice));
        }
        
        // Hide unused buttons
        for (int i = choices.Count; i < dialogueChoiceButtons.Length; i++)
        {
            dialogueChoiceButtons[i].gameObject.SetActive(false);
        }
    }
    
    private void SelectDialogueChoice(DialogueChoice choice)
    {
        float decisionTime = Time.time - conversationStartTime;
        
        // Track dialogue choice for analytics
        if (currentSpeaker != null)
        {
            if (!dialogueHistory.ContainsKey(currentSpeaker.characterId))
            {
                dialogueHistory[currentSpeaker.characterId] = new List<DialogueChoice>();
            }
            dialogueHistory[currentSpeaker.characterId].Add(choice);
            
            // Detailed analytics logging
            if (learningTracker)
            {
                learningTracker.LogDecision("dialogue_choice", choice.choiceText, decisionTime,
                    GetAvailableChoiceTexts());
                
                learningTracker.LogDetailedEvent("dialogue_choice_made", 
                    $"Player selected dialogue option", "social_decision_making",
                    new Dictionary<string, object>
                    {
                        {"choice_text", choice.choiceText},
                        {"choice_type", AnalyzeChoiceType(choice)},
                        {"emotional_tone", AnalyzeChoiceEmotionalTone(choice)},
                        {"decision_time", decisionTime},
                        {"relationship_impact", choice.relationshipChange},
                        {"character_name", currentSpeaker.displayName},
                        {"conversation_depth", dialogueHistory[currentSpeaker.characterId].Count},
                        {"shows_empathy", DoesChoiceShowEmpathy(choice)},
                        {"shows_logic", DoesChoiceShowLogic(choice)},
                        {"shows_curiosity", DoesChoiceShowCuriosity(choice)}
                    });
                
                // Analyze choice for learning style indicators
                AnalyzeChoiceForLearningStyles(choice, decisionTime);
            }
        }
        
        // Hide choice buttons
        foreach (var button in dialogueChoiceButtons)
        {
            button.gameObject.SetActive(false);
        }
        
        // Process choice effects
        if (choice.relationshipChange != 0 && currentSpeaker != null)
        {
            ChangeRelationship(currentSpeaker.characterId, choice.relationshipChange);
            
            // Track emotional response patterns
            TrackEmotionalResponse(choice);
        }
        
        // Add follow-up dialogue if any
        if (!string.IsNullOrEmpty(choice.followUpText))
        {
            var followUpNode = new DialogueNode
            {
                text = choice.followUpText,
                speaker = currentSpeaker?.characterId ?? "Unknown"
            };
            currentDialogueQueue.Enqueue(followUpNode);
        }
        
        // Start quest if applicable
        if (!string.IsNullOrEmpty(choice.triggersQuest))
        {
            StartQuest(choice.triggersQuest);
        }
    }
    
    private string AnalyzeChoiceType(DialogueChoice choice)
    {
        string choiceText = choice.choiceText.ToLower();
        
        if (choiceText.Contains("help") || choiceText.Contains("support"))
            return "supportive";
        else if (choiceText.Contains("question") || choiceText.Contains("why") || choiceText.Contains("how"))
            return "inquisitive";
        else if (choiceText.Contains("agree") || choiceText.Contains("yes"))
            return "agreeable";
        else if (choiceText.Contains("disagree") || choiceText.Contains("no") || choiceText.Contains("but"))
            return "challenging";
        else if (choiceText.Contains("understand") || choiceText.Contains("feel"))
            return "empathetic";
        else if (choiceText.Contains("think") || choiceText.Contains("analyze") || choiceText.Contains("logical"))
            return "analytical";
        else
            return "neutral";
    }
    
    private string AnalyzeChoiceEmotionalTone(DialogueChoice choice)
    {
        string choiceText = choice.choiceText.ToLower();
        
        if (choiceText.Contains("sorry") || choiceText.Contains("sad") || choiceText.Contains("worried"))
            return "concerned";
        else if (choiceText.Contains("happy") || choiceText.Contains("excited") || choiceText.Contains("great"))
            return "positive";
        else if (choiceText.Contains("angry") || choiceText.Contains("frustrated") || choiceText.Contains("annoyed"))
            return "negative";
        else if (choiceText.Contains("curious") || choiceText.Contains("interesting") || choiceText.Contains("wonder"))
            return "curious";
        else
            return "neutral";
    }
    
    private bool DoesChoiceShowEmpathy(DialogueChoice choice)
    {
        string choiceText = choice.choiceText.ToLower();
        return choiceText.Contains("understand") || choiceText.Contains("feel") || 
               choiceText.Contains("care") || choiceText.Contains("help") ||
               choiceText.Contains("sorry") || choiceText.Contains("support");
    }
    
    private bool DoesChoiceShowLogic(DialogueChoice choice)
    {
        string choiceText = choice.choiceText.ToLower();
        return choiceText.Contains("think") || choiceText.Contains("reason") || 
               choiceText.Contains("logical") || choiceText.Contains("analyze") ||
               choiceText.Contains("solution") || choiceText.Contains("plan");
    }
    
    private bool DoesChoiceShowCuriosity(DialogueChoice choice)
    {
        string choiceText = choice.choiceText.ToLower();
        return choiceText.Contains("why") || choiceText.Contains("how") || 
               choiceText.Contains("what") || choiceText.Contains("curious") ||
               choiceText.Contains("learn") || choiceText.Contains("explore");
    }
    
    private void AnalyzeChoiceForLearningStyles(DialogueChoice choice, float decisionTime)
    {
        // Quick decisions suggest confidence or impulsivity
        if (decisionTime < 3f)
        {
            if (learningTracker) learningTracker.LogDetailedEvent("quick_social_decision", 
                "Fast dialogue choice suggests social confidence", "social_confidence");
        }
        else if (decisionTime > 10f)
        {
            if (learningTracker) learningTracker.LogDetailedEvent("deliberate_social_decision", 
                "Thoughtful dialogue choice suggests reflective approach", "social_reflection");
        }
        
        // Analyze choice content for learning style indicators
        if (DoesChoiceShowEmpathy(choice))
        {
            if (learningTracker) learningTracker.LogDetailedEvent("empathetic_response_chosen", 
                "Player chose empathetic dialogue option", "interpersonal_learning");
        }
        
        if (DoesChoiceShowLogic(choice))
        {
            if (learningTracker) learningTracker.LogDetailedEvent("logical_response_chosen", 
                "Player chose logical dialogue option", "logical_mathematical_learning");
        }
        
        if (DoesChoiceShowCuriosity(choice))
        {
            if (learningTracker) learningTracker.LogDetailedEvent("curious_response_chosen", 
                "Player chose curious dialogue option", "exploratory_learning");
        }
    }
    
    private void TrackEmotionalResponse(DialogueChoice choice)
    {
        string emotionalTone = AnalyzeChoiceEmotionalTone(choice);
        
        if (!emotionalResponsePatterns.ContainsKey(emotionalTone))
        {
            emotionalResponsePatterns[emotionalTone] = 0f;
        }
        emotionalResponsePatterns[emotionalTone] += 1f;
        
        // Track emotional consistency or variety
        var totalResponses = emotionalResponsePatterns.Values.Sum();
        var dominantEmotion = emotionalResponsePatterns.OrderByDescending(kvp => kvp.Value).First();
        
        bool hasEmotionalConsistency = (dominantEmotion.Value / totalResponses) > 0.6f;
        
        if (learningTracker)
        {
            learningTracker.LogDetailedEvent("emotional_response_pattern", 
                "Tracking emotional response consistency", "emotional_intelligence",
                new Dictionary<string, object>
                {
                    {"current_emotion", emotionalTone},
                    {"dominant_emotion", dominantEmotion.Key},
                    {"emotional_consistency", hasEmotionalConsistency},
                    {"emotional_variety", emotionalResponsePatterns.Count}
                });
        }
    }
    
    private List<string> GetAvailableChoiceTexts()
    {
        // This would return the current available dialogue choices
        // Implementation depends on current dialogue state
        return new List<string> { "Choice 1", "Choice 2", "Choice 3" };
    }
    
    // Helper methods for social analytics
    private float CalculateSocialComfortLevel(CrewMember crewMember)
    {
        if (!socialMetrics.ContainsKey(crewMember.characterId)) return 0.5f;
        
        var metrics = socialMetrics[crewMember.characterId];
        // More interactions and faster decision times suggest comfort
        return Mathf.Clamp01((metrics.interactionCount / 10f) + 0.3f);
    }
    
    private bool DoesPreferAuthorityFigures()
    {
        return socialMetrics.Values
            .Where(m => GetCrewMemberByName(m.characterName)?.role.ToLower().Contains("authority") == true)
            .Sum(m => m.interactionCount) > socialMetrics.Values.Sum(m => m.interactionCount) * 0.4f;
    }
    
    private bool DoesPreferPeerInteractions()
    {
        return socialMetrics.Values
            .Where(m => GetCrewMemberByName(m.characterName)?.role.ToLower().Contains("peer") == true)
            .Sum(m => m.interactionCount) > socialMetrics.Values.Sum(m => m.interactionCount) * 0.4f;
    }
    
    private float CalculateEmotionalEngagement(CrewMember crewMember)
    {
        // Calculate based on dialogue choices and relationship changes
        return GetRelationshipLevel(crewMember.characterId);
    }
    
    private bool CalculateInteractionBalance(List<int> interactionCounts)
{
    if (interactionCounts.Count < 2) return true;
    
    float average = (float)interactionCounts.Average(); // Add explicit cast
    float variance = 0f;
    
    // Calculate variance manually to avoid LINQ's double conversion
    foreach (int count in interactionCounts)
    {
        variance += Mathf.Pow(count - average, 2);
    }
    variance /= interactionCounts.Count;
    
    return variance < (average * 0.5f); // Low variance indicates balance
}
    
    private bool HasSingleCharacterPreference(List<int> interactionCounts)
    {
        if (interactionCounts.Count < 2) return false;
        
        int maxInteractions = interactionCounts.Max();
        int totalInteractions = interactionCounts.Sum();
        return (float)maxInteractions / totalInteractions > 0.7f;
    }
    
    private string DetermineSocialPattern(List<int> interactionCounts)
    {
        if (HasSingleCharacterPreference(interactionCounts))
            return "focused_relationship_builder";
        else if (CalculateInteractionBalance(interactionCounts))
            return "social_explorer";
        else
            return "selective_social_learner";
    }
    
    private float CalculateOverallSocialComfort()
{
    if (socialMetrics.Count == 0) return 0.5f;
    
    // Manually calculate average
    float sum = 0f;
    int count = 0;
    
    foreach (var metric in socialMetrics.Values)
    {
        var crewMember = GetCrewMemberByName(metric.characterName);
        if (crewMember != null)
        {
            sum += CalculateSocialComfortLevel(crewMember);
            count++;
        }
    }
    
    return count > 0 ? sum / count : 0.5f;
}

private float CalculateRelationshipBuildingTendency()
{
    if (crewRelationships.Count == 0) return 0.5f;
    
    // Manually calculate average
    float sum = 0f;
    foreach (float relationship in crewRelationships.Values)
    {
        sum += relationship;
    }
    return sum / crewRelationships.Count;
}
    
    private float CalculateSocialConfidence()
    {
        // Based on interaction frequency and decision speed
        return Mathf.Clamp01(totalSocialInteractions / 20f);
    }
    
    private float CalculateEmpathyDevelopment()
    {
        // Based on empathetic dialogue choices
        return emotionalResponsePatterns.GetValueOrDefault("empathetic", 0f) / 
               Mathf.Max(1f, emotionalResponsePatterns.Values.Sum());
    }
    
    private float CalculateCommunicationSkills()
    {
        if (crewRelationships.Count == 0) return 0.5f;
        
        // Manually calculate average
        float sum = 0f;
        foreach (float relationship in crewRelationships.Values)
        {
            sum += relationship;
        }
        return sum / crewRelationships.Count;
    }
    
    private float CalculateRelationshipMaintenance()
    {
        if (socialMetrics.Count == 0) return 0f;
        
        // Manually calculate average to avoid double conversion
        float sum = 0f;
        foreach (var metric in socialMetrics.Values)
        {
            sum += metric.interactionCount;
        }
        float average = sum / socialMetrics.Count;
        
        return average / 10f;
    }
    
    private CrewMember GetCrewMemberByName(string name)
    {
        return activeCrewMembers.Find(cm => cm.displayName == name);
    }
    
    private void ProcessDialogueEffects(DialogueNode node)
    {
        // Process any effects from the dialogue node
        if (node.relationshipChange != 0 && currentSpeaker != null)
        {
            ChangeRelationship(currentSpeaker.characterId, node.relationshipChange);
        }
        
        if (!string.IsNullOrEmpty(node.triggersQuest))
        {
            StartQuest(node.triggersQuest);
        }
    }
    
    private void PlayCrewVoiceClip(CrewMember crewMember)
    {
        if (dialogueAudioSource == null || crewVoiceClips.Count == 0) return;
        
        // Select voice clip based on crew member personality
        var clipIndex = Mathf.Abs(crewMember.characterId.GetHashCode()) % crewVoiceClips.Count;
        var clip = crewVoiceClips[clipIndex];
        
        if (clip != null)
        {
            dialogueAudioSource.pitch = crewMember.voicePitch;
            dialogueAudioSource.PlayOneShot(clip);
        }
    }
    
    private void HideDialoguePanel()
    {
        if (dialoguePanel)
        {
            dialoguePanel.SetActive(false);
        }
        
        currentSpeaker = null;
    }
    
    private void AdvanceDialogue()
    {
        // This will be caught by the dialogue sequence coroutine
    }
    
    private void SetupDialogueChoiceButtons()
    {
        // Initialize choice buttons as hidden
        foreach (var button in dialogueChoiceButtons)
        {
            if (button != null)
            {
                button.gameObject.SetActive(false);
            }
        }
    }
    
    public void ChangeRelationship(string crewMemberId, float change)
    {
        if (crewRelationships.ContainsKey(crewMemberId))
        {
            crewRelationships[crewMemberId] = Mathf.Clamp01(crewRelationships[crewMemberId] + change);
        }
        else
        {
            crewRelationships[crewMemberId] = Mathf.Clamp01(0.5f + change);
        }
        
        OnRelationshipChanged?.Invoke(crewMemberId, crewRelationships[crewMemberId]);
        RefreshCrewStatus();
    }
    
    public float GetRelationshipLevel(string crewMemberId)
    {
        return crewRelationships.GetValueOrDefault(crewMemberId, 0.5f);
    }
    
    private void StartQuest(string questId)
    {
        var quest = FindQuestById(questId);
        if (quest != null && !activeQuests.ContainsKey(questId))
        {
            var questState = new CrewQuestState
            {
                quest = quest,
                isActive = true,
                startTime = System.DateTime.Now
            };
            
            activeQuests[questId] = questState;
            OnQuestStarted?.Invoke(quest);
        }
    }
    
    private CrewQuest FindQuestById(string questId)
    {
        foreach (var crewMember in activeCrewMembers)
        {
            var quest = crewMember.availableQuests.Find(q => q.questId == questId);
            if (quest != null) return quest;
        }
        return null;
    }
    
    public void TriggerMissionReactions(MissionResults results)
    {
        // Trigger crew reactions to mission outcomes
        StartCoroutine(ProcessMissionReactions(results));
    }
    
    private IEnumerator ProcessMissionReactions(MissionResults results)
    {
        yield return new WaitForSeconds(1f);
        
        foreach (var crewMember in activeCrewMembers)
        {
            if (ShouldReactToMission(crewMember, results))
            {
                TriggerChatter(crewMember, GenerateMissionReaction(crewMember, results));
                yield return new WaitForSeconds(2f);
            }
        }
    }
    
    private bool ShouldReactToMission(CrewMember crewMember, MissionResults results)
    {
        // Determine if crew member should react based on their interests and mission outcome
        if (results.success && crewMember.interests.Contains(results.missionId))
        {
            return true;
        }
        
        if (results.artifactRecovered && crewMember.interests.Contains(results.artifact.type))
        {
            return true;
        }
        
        return Random.Range(0f, 1f) < 0.3f; // 30% chance for general reaction
    }
    
    private string GenerateMissionReaction(CrewMember crewMember, MissionResults results)
    {
        // Generate contextual reaction based on crew member and mission
        if (results.success)
        {
            var positiveReactions = crewMember.missionReactions.FindAll(r => r.Contains("success") || r.Contains("good"));
            if (positiveReactions.Count > 0)
            {
                return positiveReactions[Random.Range(0, positiveReactions.Count)];
            }
        }
        
        return "Interesting mission outcome...";
    }
    
    private void TriggerChatter(CrewMember crewMember, string message)
    {
        if (chatterBubblePrefab == null || chatterLocations.Length == 0) return;
        
        var location = chatterLocations[Random.Range(0, chatterLocations.Length)];
        var chatterBubble = Instantiate(chatterBubblePrefab, location);
        
        var chatterText = chatterBubble.GetComponentInChildren<TextMeshProUGUI>();
        if (chatterText)
        {
            chatterText.text = $"{crewMember.displayName}: {message}";
        }
        
        // Auto-destroy after a few seconds
        Destroy(chatterBubble, 5f);
    }
    
    private IEnumerator ChatterSystem()
    {
        while (true)
        {
            yield return new WaitForSeconds(chatterInterval);
            
            // Generate ambient chatter based on current ship state
            if (Random.Range(0f, 1f) < 0.7f) // 70% chance
            {
                GenerateAmbientChatter();
            }
        }
    }
    
    private void GenerateAmbientChatter()
    {
        if (activeCrewMembers.Count == 0) return;
        
        var randomCrew = activeCrewMembers[Random.Range(0, activeCrewMembers.Count)];
        var arkSystems = FindFirstObjectByType<ArkSystemsManager>();
        
        string chatterMessage = "Just another day on the Ark...";
        
        if (arkSystems != null)
        {
            var systemState = arkSystems.GetSystemStates();
            
            if (systemState.morale < 0.4f)
            {
                chatterMessage = "Things have been tough lately...";
            }
            else if (systemState.colonyProgress > 0.6f)
            {
                chatterMessage = "We're getting closer to our new home!";
            }
        }
        
        TriggerChatter(randomCrew, chatterMessage);
    }
    
    public void RefreshCrewStatus()
    {
        // Refresh all crew UI elements
        for (int i = 0; i < crewUIInstances.Count && i < activeCrewMembers.Count; i++)
        {
            var uiInstance = crewUIInstances[i];
            var crewMember = activeCrewMembers[i];
            
            var relationshipBar = uiInstance.transform.Find("RelationshipBar")?.GetComponent<Slider>();
            if (relationshipBar)
            {
                relationshipBar.value = GetRelationshipLevel(crewMember.characterId);
            }
            
            var questIndicator = uiInstance.transform.Find("QuestIndicator");
            UpdateQuestIndicator(crewMember, questIndicator);
        }
    }
    
    private void OnDestroy()
    {
        if (continueDialogueButton)
        {
            continueDialogueButton.onClick.RemoveAllListeners();
        }
        
        foreach (var button in dialogueChoiceButtons)
        {
            if (button != null)
            {
                button.onClick.RemoveAllListeners();
            }
        }
    }
}

/// <summary>
/// Individual crew member UI component
/// </summary>
public class CrewMemberUI : MonoBehaviour
{
    private CrewMember crewMember;
    private CrewInteractionManager manager;
    
    public void Initialize(CrewMember member, CrewInteractionManager interactionManager)
    {
        crewMember = member;
        manager = interactionManager;
    }
}

/// <summary>
/// Database containing crew member data
/// </summary>
[CreateAssetMenu(fileName = "CrewDatabase", menuName = "Curious City/Crew Database")]
public class CrewDatabase : ScriptableObject
{
    public List<CrewMember> coreCrewMembers;
}

/// <summary>
/// Individual crew member data
/// </summary>
[System.Serializable]
public class CrewMember
{
    [Header("Basic Info")]
    public string characterId;
    public string displayName;
    public string role;
    public Sprite portrait;
    
    [Header("Personality")]
    public List<string> interests;
    public List<string> concerns;
    public float voicePitch = 1f;
    public float startingRelationship = 0.5f;
    
    [Header("Dialogue")]
    public List<CrewDialogueSet> dialogueSets;
    public List<string> missionReactions;
    
    [Header("Quests")]
    public List<CrewQuest> availableQuests;
}

[System.Serializable]
public class CrewDialogueSet
{
    public string conversationId;
    public List<DialogueNode> dialogueNodes;
}

[System.Serializable]
public class DialogueNode
{
    [TextArea(2, 4)]
    public string text;
    public string speaker;
    public List<DialogueChoice> choices;
    public float relationshipChange = 0f;
    public string triggersQuest = "";
}

[System.Serializable]
public class DialogueChoice
{
    [TextArea(1, 2)]
    public string choiceText;
    [TextArea(2, 4)]
    public string followUpText;
    public float relationshipChange = 0f;
    public string triggersQuest = "";
}

[System.Serializable]
public class CrewQuest
{
    public string questId;
    public string title;
    public string description;
    public int requiredArtifacts = 0;
    public float requiredMorale = 0f;
    public List<string> rewards;
}

[System.Serializable]
public class CrewQuestState
{
    public CrewQuest quest;
    public bool isActive;
    public bool isCompleted;
    public System.DateTime startTime;
    public float progress;
}

/// <summary>
/// Social interaction metrics for individual crew members
/// </summary>
[System.Serializable]
public class SocialInteractionMetrics
{
    public string characterId;
    public string characterName;
    public int interactionCount;
    public float totalInteractionTime;
    public float lastInteractionTime;
    public List<string> dialogueChoiceTypes = new List<string>();
    public Dictionary<string, int> emotionalResponseCounts = new Dictionary<string, int>();
    public float averageDecisionTime;
    public float relationshipGrowthRate;
}

/// <summary>
/// Individual social learning event for detailed analytics
/// </summary>
[System.Serializable]
public class SocialLearningEvent
{
    public string eventType;
    public string characterInvolved;
    public float timestamp;
    public string choiceType;
    public string emotionalTone;
    public float decisionTime;
    public float relationshipImpact;
    public Dictionary<string, object> contextData;
}