using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using TMPro;
using UnityEngine.UI;
using CuriousCityAutomated.Data;  // For PlayerChoice, MissionResults

/// <summary>
/// Chrona AI system that manages personality evolution, dialogue, and emotional adaptation
/// based on player choices. Central to the educational feedback loop.
/// </summary>
public class ChronaAI : MonoBehaviour
{
    [Header("Personality State")]
    public ChronaPersonalityState personality;
    
    [Header("UI Elements")]
    public GameObject hologramContainer;
    public TextMeshProUGUI dialogueText;
    public Image hologramVisual;
    public Slider empathySlider;
    public Slider logicSlider;
    public Button continueButton;
    
    [Header("Visual Representation")]
    public Color empathyColor = Color.cyan;
    public Color logicColor = Color.yellow;
    public ParticleSystem hologramParticles;
    public Animator hologramAnimator;
    
    [Header("Audio")]
    public AudioSource voiceSource;
    public List<AudioClip> empathyVoiceClips;
    public List<AudioClip> logicVoiceClips;
    
    [Header("Dialogue Database")]
    public ChronaDialogueDatabase dialogueDatabase;
    
    // Current state
    private Queue<DialogueEntry> currentDialogueQueue;
    private bool isActivelyTalking = false;
    private string currentMissionContext = "";
    
    // Events
    public static event System.Action<float, float> OnPersonalityChange;
    public static event System.Action<string> OnDialogueComplete;
    
    private void Start()
    {
        InitializeChrona();
    }
    
    private void InitializeChrona()
    {
        if (personality == null)
        {
            personality = new ChronaPersonalityState();
        }
        
        currentDialogueQueue = new Queue<DialogueEntry>();
        
        // Set up UI
        if (continueButton)
        {
            continueButton.onClick.AddListener(AdvanceDialogue);
        }
        
        // Initialize visual representation
        UpdateVisualRepresentation();
        
        // Load dialogue database if not assigned
        if (dialogueDatabase == null)
        {
            dialogueDatabase = Resources.Load<ChronaDialogueDatabase>("ChronaDialogues");
        }
    }
    
    public void ActivateHologram()
    {
        if (hologramContainer)
        {
            hologramContainer.SetActive(true);
        }
        
        // Play activation animation
        if (hologramAnimator)
        {
            hologramAnimator.SetTrigger("Activate");
        }
        
        // Start particle effects
        if (hologramParticles)
        {
            hologramParticles.Play();
        }
        
        // Greeting based on current personality
        TriggerDialogue("greeting");
    }
    
    public void TriggerDialogue(string dialogueId)
    {
        if (dialogueDatabase == null) return;
        
        var dialogueSet = dialogueDatabase.GetDialogue(dialogueId, personality);
        
        if (dialogueSet != null && dialogueSet.Count > 0)
        {
            // Clear current queue and add new dialogue
            currentDialogueQueue.Clear();
            
            foreach (var entry in dialogueSet)
            {
                currentDialogueQueue.Enqueue(entry);
            }
            
            StartCoroutine(PlayDialogueSequence());
        }
    }
    
    private IEnumerator PlayDialogueSequence()
    {
        isActivelyTalking = true;
        
        while (currentDialogueQueue.Count > 0)
        {
            var currentEntry = currentDialogueQueue.Dequeue();
            
            // Display text
            if (dialogueText)
            {
                yield return StartCoroutine(TypewriterEffect(currentEntry.text));
            }
            
            // Play voice clip
            PlayVoiceClip(currentEntry.emotionalTone);
            
            // Update visual effects based on content
            UpdateHologramForDialogue(currentEntry);
            
            // Wait for player input or auto-advance
            if (currentEntry.waitForInput)
            {
                if (continueButton) continueButton.gameObject.SetActive(true);
                yield return new WaitUntil(() => Input.GetKeyDown(KeyCode.Space) || !isActivelyTalking);
                if (continueButton) continueButton.gameObject.SetActive(false);
            }
            else
            {
                yield return new WaitForSeconds(currentEntry.displayDuration);
            }
        }
        
        isActivelyTalking = false;
        OnDialogueComplete?.Invoke("dialogue_finished");
    }
    
    private IEnumerator TypewriterEffect(string text)
    {
        if (dialogueText == null) yield break;
        
        dialogueText.text = "";
        
        foreach (char c in text)
        {
            dialogueText.text += c;
            yield return new WaitForSeconds(0.03f);
        }
    }
    
    private void PlayVoiceClip(EmotionalTone tone)
    {
        if (voiceSource == null) return;
        
        List<AudioClip> clipSet = null;
        
        if (personality.empathyLevel > personality.logicalCore)
        {
            clipSet = empathyVoiceClips;
        }
        else
        {
            clipSet = logicVoiceClips;
        }
        
        if (clipSet != null && clipSet.Count > 0)
        {
            var randomClip = clipSet[Random.Range(0, clipSet.Count)];
            voiceSource.clip = randomClip;
            voiceSource.pitch = tone == EmotionalTone.Logical ? 1.1f : 0.9f;
            voiceSource.Play();
        }
    }
    
    private void UpdateHologramForDialogue(DialogueEntry entry)
    {
        if (hologramAnimator)
        {
            string animTrigger = entry.emotionalTone == EmotionalTone.Empathetic ? "EmpathyGesture" : "LogicGesture";
            hologramAnimator.SetTrigger(animTrigger);
        }
    }
    
    public void ProcessMissionChoices(List<PlayerChoice> choices)
    {
        foreach (var choice in choices)
        {
            bool isEmpathetic = choice.choiceType.Contains("empathetic") || 
                               choice.choiceType.Contains("compassionate") ||
                               choice.choiceType.Contains("emotional");
            
            personality.UpdatePersonality(isEmpathetic);
        }
        
        UpdateVisualRepresentation();
        OnPersonalityChange?.Invoke(personality.empathyLevel, personality.logicalCore);
    }
    
    public void OnMissionStarted(string missionId)
    {
        currentMissionContext = missionId;
        TriggerDialogue($"mission_briefing_{missionId}");
    }
    
    public void TriggerMissionReflection(MissionResults results)
    {
        // Generate contextual reflection based on player performance and choices
        string reflectionId = GenerateReflectionId(results);
        TriggerDialogue(reflectionId);
    }
    
    private string GenerateReflectionId(MissionResults results)
    {
        // Logic to determine which reflection dialogue to use
        if (results.playerChoices.Count > 0)
        {
            var lastChoice = results.playerChoices[results.playerChoices.Count - 1];
            
            if (lastChoice.choiceType.Contains("empathetic"))
            {
                return "reflection_empathy_growth";
            }
            else if (lastChoice.choiceType.Contains("logical"))
            {
                return "reflection_logic_efficiency";
            }
        }
        
        return "reflection_general_success";
    }
    
    private void UpdateVisualRepresentation()
    {
        // Update UI sliders
        if (empathySlider)
        {
            empathySlider.value = personality.empathyLevel;
        }
        
        if (logicSlider)
        {
            logicSlider.value = personality.logicalCore;
        }
        
        // Update hologram color based on dominant trait
        if (hologramVisual)
        {
            float empathyRatio = personality.empathyLevel / (personality.empathyLevel + personality.logicalCore);
            hologramVisual.color = Color.Lerp(logicColor, empathyColor, empathyRatio);
        }
        
        // Update particle system
        if (hologramParticles)
        {
            var main = hologramParticles.main;
            main.startColor = hologramVisual.color;
        }
    }
    
    public void AdvanceDialogue()
    {
        // Called by continue button
        isActivelyTalking = false;
    }
    
    // API for external systems to trigger specific behaviors
    public void ExpressEmotion(EmotionalTone emotion)
    {
        if (hologramAnimator)
        {
            string trigger = emotion == EmotionalTone.Empathetic ? "ShowEmpathy" : "ShowLogic";
            hologramAnimator.SetTrigger(trigger);
        }
    }
    
    public void ReactToArtifact(ArtifactData artifact)
    {
        string reactionDialogue = $"artifact_reaction_{artifact.type.ToLower()}";
        TriggerDialogue(reactionDialogue);
    }
    
    public ChronaPersonalityState GetPersonalityState()
    {
        return personality;
    }
    
    private void OnDestroy()
    {
        if (continueButton)
        {
            continueButton.onClick.RemoveAllListeners();
        }
    }
}

/// <summary>
/// Chrona's personality state that evolves based on player interactions
/// </summary>
[System.Serializable]
public class ChronaPersonalityState 
{
    [Header("Core Traits")]
    public float logicalCore = 1.0f;
    public float empathyLevel = 0.1f;
    
    [Header("Development Tracking")]
    public int totalInteractions = 0;
    public float curiosityLevel = 0.5f;
    public float trustLevel = 0.3f;
    
    public void UpdatePersonality(bool empatheticAction) 
    {
        totalInteractions++;
        
        if (empatheticAction) 
        {
            empathyLevel += 0.1f;
            trustLevel += 0.05f;
        }
        else 
        {
            logicalCore += 0.05f;
        }
        
        // Increase curiosity based on variety of interactions
        curiosityLevel += 0.02f;
        
        // Cap values
        empathyLevel = Mathf.Clamp(empathyLevel, 0f, 2.0f);
        logicalCore = Mathf.Clamp(logicalCore, 0f, 2.0f);
        curiosityLevel = Mathf.Clamp01(curiosityLevel);
        trustLevel = Mathf.Clamp01(trustLevel);
    }
    
    public bool IsEmpathyDominant()
    {
        return empathyLevel > logicalCore;
    }
    
    public float GetPersonalityBalance()
    {
        return empathyLevel / (empathyLevel + logicalCore);
    }
}

/// <summary>
/// Dialogue database for Chrona's responses
/// </summary>
[CreateAssetMenu(fileName = "ChronaDialogueDatabase", menuName = "Curious City/Chrona Dialogue Database")]
public class ChronaDialogueDatabase : ScriptableObject
{
    public List<DialogueSet> dialogueSets;
    
    public List<DialogueEntry> GetDialogue(string id, ChronaPersonalityState personality)
    {
        var set = dialogueSets.Find(s => s.id == id);
        
        if (set != null)
        {
            // Choose variant based on personality
            if (personality.IsEmpathyDominant() && set.empathyVariant.Count > 0)
            {
                return set.empathyVariant;
            }
            else if (set.logicVariant.Count > 0)
            {
                return set.logicVariant;
            }
            else
            {
                return set.defaultDialogue;
            }
        }
        
        return new List<DialogueEntry>();
    }
}

[System.Serializable]
public class DialogueSet
{
    public string id;
    public List<DialogueEntry> defaultDialogue;
    public List<DialogueEntry> empathyVariant;
    public List<DialogueEntry> logicVariant;
}

[System.Serializable]
public class DialogueEntry
{
    [TextArea(3, 5)]
    public string text;
    public EmotionalTone emotionalTone;
    public bool waitForInput = true;
    public float displayDuration = 3f;
}

public enum EmotionalTone
{
    Neutral,
    Empathetic,
    Logical,
    Curious,
    Concerned,
    Excited
}