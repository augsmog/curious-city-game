using UnityEngine;
using System.Collections.Generic;
using CuriousCityAutomated.Characters;  // For FirstPersonController
using CuriousCityAutomated.Gameplay.Puzzles;  // For HistoricalMissionSceneManager
using CuriousCityAutomated.Analytics;

namespace CuriousCityAutomated.Gameplay.Interactions
{
/// <summary>
/// Interactable object that triggers puzzle sequences in historical missions.
/// Tracks completion status and communicates with the mission manager.
/// </summary>
public class PuzzleTriggerInteractable : InteractableObject
{
    [Header("Puzzle Configuration")]
    public string puzzleType = "ChronoCircuits";
    public bool puzzleCompleted = false;
    public bool requiresPrerequisites = false;
    public List<string> prerequisitePuzzles = new List<string>();
    
    [Header("Visual Feedback")]
    public GameObject completedVisual;
    public ParticleSystem completionParticles;
    public Material completedMaterial;
    
    [Header("Analytics")]
    public bool trackDetailedInteraction = true;
    public float puzzleDifficulty = 1f;
    
    // References
    private HistoricalMissionSceneManager missionManager;
    private LearningStyleTracker learningTracker;
    private Renderer[] renderers;
    
    // State tracking
    private int interactionCount = 0;
    private float firstInteractionTime = 0f;
    
    protected override void Awake()
    {
        base.Awake();
        
        // Find managers
        missionManager = FindFirstObjectByType<HistoricalMissionSceneManager>();
        learningTracker = FindFirstObjectByType<LearningStyleTracker>();
        
        // Cache renderers for material swapping
        renderers = GetComponentsInChildren<Renderer>();
        
        // Set interaction type for analytics
        interactionType = "puzzle_trigger";
        
        // Update prompt based on puzzle type
        UpdateInteractionPrompt();
        
        // Show completed state if already done
        if (puzzleCompleted)
        {
            ShowCompletedState();
        }
    }
    
    private void Start()
    {
        // Register with mission manager if available
        if (missionManager != null)
        {
            // Mission manager can track all puzzle triggers in the scene
            // Note: RegisterPuzzleTrigger method needs to be added to HistoricalMissionSceneManager
        }
    }
    
    protected override void PerformInteraction(FirstPersonController player)
    {
        if (puzzleCompleted) return;
        
        // Track interaction attempt
        interactionCount++;
        if (firstInteractionTime == 0f)
        {
            firstInteractionTime = Time.time;
        }
        
        // Check prerequisites
        if (requiresPrerequisites && !CheckPrerequisites())
        {
            ShowPrerequisiteMessage();
            return;
        }
        
        // Log detailed analytics
        if (trackDetailedInteraction && learningTracker != null)
        {
            learningTracker.LogDetailedEvent("puzzle_trigger_activated", 
                $"Triggered {puzzleType} puzzle", "puzzle_interaction",
                new Dictionary<string, object>
                {
                    {"puzzle_type", puzzleType},
                    {"puzzle_difficulty", puzzleDifficulty},
                    {"interaction_count", interactionCount},
                    {"time_to_first_interaction", firstInteractionTime > 0 ? Time.time - firstInteractionTime : 0f},
                    {"player_position", player.transform.position}
                });
        }
        
        // Trigger the puzzle through mission manager
        if (missionManager != null)
        {
            missionManager.OnPuzzleTriggered(puzzleType, transform.position);
        }
        else
        {
            Debug.LogWarning($"No HistoricalMissionSceneManager found to trigger puzzle: {puzzleType}");
        }
    }
    
    public override bool CanInteract()
    {
        return base.CanInteract() && !puzzleCompleted;
    }
    
    public override string GetInteractionPrompt()
    {
        if (puzzleCompleted)
        {
            return "Puzzle already completed";
        }
        
        if (requiresPrerequisites && !CheckPrerequisites())
        {
            int remaining = GetRemainingPrerequisites();
            return $"Complete {remaining} more puzzle{(remaining != 1 ? "s" : "")} first";
        }
        
        return interactionPrompt;
    }
    
    /// <summary>
    /// Marks this puzzle as completed
    /// </summary>
    public void MarkCompleted()
    {
        if (puzzleCompleted) return;
        
        puzzleCompleted = true;
        isEnabled = false;
        
        // Log completion analytics
        if (learningTracker != null)
        {
            float totalTime = firstInteractionTime > 0 ? Time.time - firstInteractionTime : 0f;
            
            learningTracker.LogDetailedEvent("puzzle_completed", 
                $"Completed {puzzleType} puzzle", "achievement",
                new Dictionary<string, object>
                {
                    {"puzzle_type", puzzleType},
                    {"completion_time", totalTime},
                    {"attempt_count", interactionCount},
                    {"puzzle_difficulty", puzzleDifficulty}
                });
        }
        
        // Show visual completion state
        ShowCompletedState();
        
        // Play completion effects
        PlayCompletionEffects();
    }
    
    private void UpdateInteractionPrompt()
    {
        switch (puzzleType.ToLower())
        {
            case "chronocircuits":
                interactionPrompt = "Press E to activate Chrono Circuits";
                break;
            case "scrollofsecrets":
                interactionPrompt = "Press E to examine ancient scroll";
                break;
            case "pyramidrebuilder":
                interactionPrompt = "Press E to reconstruct pyramid";
                break;
            default:
                interactionPrompt = $"Press E to start {puzzleType} puzzle";
                break;
        }
    }
    
    private bool CheckPrerequisites()
    {
        if (!requiresPrerequisites || prerequisitePuzzles.Count == 0)
            return true;
        
        if (missionManager == null)
            return false;
        
        foreach (string prereq in prerequisitePuzzles)
        {
            if (!missionManager.IsPuzzleCompleted(prereq))
                return false;
        }
        
        return true;
    }
    
    private int GetRemainingPrerequisites()
    {
        if (!requiresPrerequisites || missionManager == null)
            return 0;
        
        int remaining = 0;
        foreach (string prereq in prerequisitePuzzles)
        {
            if (!missionManager.IsPuzzleCompleted(prereq))
                remaining++;
        }
        
        return remaining;
    }
    
    private void ShowPrerequisiteMessage()
    {
        // Could show a UI message or play a sound
        Debug.Log($"Cannot start {puzzleType} - prerequisites not met");
        
        if (audioSource != null)
        {
            // Play a "locked" sound effect
            audioSource.pitch = 0.8f;
            audioSource.PlayOneShot(interactionSound);
            audioSource.pitch = 1f;
        }
    }
    
    private void ShowCompletedState()
    {
        // Enable completed visual indicator
        if (completedVisual != null)
        {
            completedVisual.SetActive(true);
        }
        
        // Swap to completed material
        if (completedMaterial != null && renderers != null)
        {
            foreach (var renderer in renderers)
            {
                var materials = renderer.materials;
                for (int i = 0; i < materials.Length; i++)
                {
                    materials[i] = completedMaterial;
                }
                renderer.materials = materials;
            }
        }
        
        // Make the object semi-transparent to indicate it's completed
        foreach (var renderer in renderers)
        {
            var materials = renderer.materials;
            foreach (var material in materials)
            {
                if (material.HasProperty("_Color"))
                {
                    var color = material.color;
                    color.a = 0.5f;
                    material.color = color;
                }
                
                // Enable transparency
                material.SetFloat("_Mode", 3);
                material.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.SrcAlpha);
                material.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
                material.SetInt("_ZWrite", 0);
                material.DisableKeyword("_ALPHATEST_ON");
                material.EnableKeyword("_ALPHABLEND_ON");
                material.DisableKeyword("_ALPHAPREMULTIPLY_ON");
                material.renderQueue = 3000;
            }
        }
    }
    
    private void PlayCompletionEffects()
    {
        // Play particle effect
        if (completionParticles != null)
        {
            completionParticles.Play();
        }
        
        // Play completion sound
        if (audioSource != null && missionManager != null && missionManager.puzzleCompleteSound != null)
        {
            audioSource.PlayOneShot(missionManager.puzzleCompleteSound);
        }
    }
    
    /// <summary>
    /// Reset the puzzle trigger (useful for testing or replay)
    /// </summary>
    public void ResetPuzzle()
    {
        puzzleCompleted = false;
        isEnabled = true;
        interactionCount = 0;
        firstInteractionTime = 0f;
        
        // Hide completed visual
        if (completedVisual != null)
        {
            completedVisual.SetActive(false);
        }
        
        // Reset transparency
        foreach (var renderer in renderers)
        {
            var materials = renderer.materials;
            foreach (var material in materials)
            {
                if (material.HasProperty("_Color"))
                {
                    var color = material.color;
                    color.a = 1f;
                    material.color = color;
                }
            }
        }
    }
    
    private void OnDrawGizmosSelected()
    {
        // Draw puzzle type label in scene view
        Gizmos.color = puzzleCompleted ? Color.green : Color.yellow;
        Gizmos.DrawWireSphere(transform.position, 0.5f);
        
        #if UNITY_EDITOR
        UnityEditor.Handles.Label(transform.position + Vector3.up * 2f, 
            $"Puzzle: {puzzleType}\nCompleted: {puzzleCompleted}");
        #endif
    }
}
}