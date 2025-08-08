using System.Collections.Generic;
using UnityEngine;
using CuriousCityAutomated.Characters;  // For FirstPersonController
using CuriousCityAutomated.Gameplay.Interactions;  // For IInteractable

namespace CuriousCityAutomated.Analytics.Analyzers
{
/// <summary>
/// Analyzes player interaction patterns for behavioral insights
/// </summary>
public class InteractionAnalyzer : MonoBehaviour
{
    [Header("Configuration")]
    public float interactionMemoryDuration = 300f; // 5 minutes
    public float hoverThreshold = 0.5f;
    public float hesitationThreshold = 2f;
    
    private FirstPersonController playerController;
    private IInteractable currentHoveredObject;
    private float currentHoverTime;
    private Dictionary<string, InteractionData> interactionHistory;
    
    [System.Serializable]
    public class InteractionData
    {
        public int interactionCount;
        public float totalHoverTime;
        public float averageHesitation;
        public List<float> hesitationTimes;
        
        public InteractionData()
        {
            hesitationTimes = new List<float>();
        }
    }
    
    void Awake()
    {
        playerController = GetComponent<FirstPersonController>();
        interactionHistory = new Dictionary<string, InteractionData>();
    }
    
    void Update()
    {
        CheckForHoveredObject();
    }
    
    void CheckForHoveredObject()
    {
if (playerController == null || playerController.cameraTransform == null) return;
        
        Ray ray = new Ray(playerController.cameraTransform.position, 
                 playerController.cameraTransform.forward);
        RaycastHit hit;
        
        if (Physics.Raycast(ray, out hit, playerController.interactionRange, 
                           playerController.interactableMask))
        {
            IInteractable interactable = hit.collider.GetComponent<IInteractable>();
            
            if (interactable != null)
            {
                if (currentHoveredObject != interactable)
                {
                    if (currentHoveredObject != null)
                        OnHoverExit();
                    
                    currentHoveredObject = interactable;
                    OnHoverEnter();
                    currentHoverTime = 0f;
                }
                else
                {
                    currentHoverTime += Time.deltaTime;
                }
            }
        }
        else if (currentHoveredObject != null)
        {
            OnHoverExit();
            RecordHoverData();
            currentHoveredObject = null;
            currentHoverTime = 0f;
        }
    }
    
    void OnHoverEnter()
    {
        // Visual feedback handled by the interactable object itself
    }
    
    void OnHoverExit()
    {
        // Visual feedback handled by the interactable object itself
    }
    
    void RecordHoverData()
    {
        if (currentHoveredObject == null || currentHoverTime < hoverThreshold)
            return;
            
        string objectName = (currentHoveredObject as MonoBehaviour)?.gameObject.name ?? "Unknown";
        
        if (!interactionHistory.ContainsKey(objectName))
            interactionHistory[objectName] = new InteractionData();
            
        interactionHistory[objectName].totalHoverTime += currentHoverTime;
        
        if (currentHoverTime > hesitationThreshold)
            interactionHistory[objectName].hesitationTimes.Add(currentHoverTime);
    }
    
    public InteractionData GetInteractionData(string objectName)
    {
        return interactionHistory.ContainsKey(objectName) ? 
               interactionHistory[objectName] : null;
    }
}
}