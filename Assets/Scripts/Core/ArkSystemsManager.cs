using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using CuriousCityAutomated.Data;  // For MissionResults and ArtifactData

/// <summary>
/// Manages all Ark ship systems including morale, power, population, and colony progress.
/// Responds to mission outcomes and artifact integration to create a living city simulation.
/// </summary>
public class ArkSystemsManager : MonoBehaviour
{
    [Header("Core Systems")]
    public ArkSystemState currentSystems;
    
    [Header("System Degradation")]
    public float powerDecayRate = 0.01f;
    public float moraleDecayRate = 0.005f;
    public float systemUpdateInterval = 1f;
    
    [Header("Critical Thresholds")]
    public float criticalPowerLevel = 0.2f;
    public float criticalMoraleLevel = 0.3f;
    public float dangerPopulationLevel = 0.4f;
    
    [Header("Mission Impact Multipliers")]
    public float successfulMissionMoraleBoost = 0.1f;
    public float failedMissionMoralePenalty = 0.15f;
    public float artifactSystemBoostBase = 0.2f;
    
    // Events
    public static event System.Action<ArkSystemState> OnSystemUpdate;
    public static event System.Action<string> OnCriticalAlert;
    public static event System.Action<ArtifactData> OnArtifactIntegrated;
    
    // Internal state
    private Dictionary<string, ArkSubsystem> subsystems;
    private List<IntegratedArtifact> integratedArtifacts;
    private bool systemsInitialized = false;
    
    private void Start()
    {
        InitializeSystems();
        StartCoroutine(SystemUpdateLoop());
    }
    
    private void InitializeSystems()
    {
        // Initialize default system states if not set
        if (currentSystems == null)
        {
            currentSystems = new ArkSystemState();
        }
        
        // Initialize subsystems
        subsystems = new Dictionary<string, ArkSubsystem>
        {
            ["Life Support"] = new ArkSubsystem("Life Support", 0.8f, true),
            ["Power Grid"] = new ArkSubsystem("Power Grid", 0.7f, true),
            ["Hydroponics"] = new ArkSubsystem("Hydroponics", 0.6f, false),
            ["Recreation"] = new ArkSubsystem("Recreation", 0.4f, false),
            ["Research Lab"] = new ArkSubsystem("Research Lab", 0.3f, false),
            ["Cultural Archive"] = new ArkSubsystem("Cultural Archive", 0.2f, false),
            ["Diplomatic Suite"] = new ArkSubsystem("Diplomatic Suite", 0.1f, false),
            ["Engineering Bay"] = new ArkSubsystem("Engineering Bay", 0.5f, true)
        };
        
        integratedArtifacts = new List<IntegratedArtifact>();
        systemsInitialized = true;
        
        OnSystemUpdate?.Invoke(currentSystems);
    }
    
    private IEnumerator SystemUpdateLoop()
    {
        while (true)
        {
            yield return new WaitForSeconds(systemUpdateInterval);
            
            if (systemsInitialized)
            {
                UpdateSystems();
            }
        }
    }
    
    private void UpdateSystems()
    {
        // Natural system degradation over time (space is harsh!)
        currentSystems.power = Mathf.Max(0f, currentSystems.power - powerDecayRate * Time.deltaTime);
        currentSystems.morale = Mathf.Max(0f, currentSystems.morale - moraleDecayRate * Time.deltaTime);
        
        // Population stability depends on life support and morale
        float populationStability = (GetSubsystemStatus("Life Support") + currentSystems.morale) / 2f;
        currentSystems.population = Mathf.Lerp(currentSystems.population, populationStability, Time.deltaTime * 0.1f);
        
        // Colony progress is based on overall system health and artifacts
        UpdateColonyProgress();
        
        // Check for critical conditions
        CheckCriticalSystems();
        
        // Notify listeners
        OnSystemUpdate?.Invoke(currentSystems);
    }
    
    private void UpdateColonyProgress()
    {
        // Colony progress depends on integrated artifacts and system stability
        float baseProgress = (currentSystems.power + currentSystems.morale + currentSystems.population) / 3f;
        
        // Bonus from integrated artifacts
        float artifactBonus = integratedArtifacts.Count * 0.1f;
        
        // Bonus from critical subsystems being operational
        float subsystemBonus = 0f;
        foreach (var system in subsystems.Values)
        {
            if (system.isOperational && system.isCritical)
            {
                subsystemBonus += 0.05f;
            }
        }
        
        float targetProgress = Mathf.Clamp01(baseProgress + artifactBonus + subsystemBonus);
        currentSystems.colonyProgress = Mathf.Lerp(currentSystems.colonyProgress, targetProgress, Time.deltaTime * 0.2f);
    }
    
    private void CheckCriticalSystems()
    {
        // Power critical
        if (currentSystems.power <= criticalPowerLevel)
        {
            OnCriticalAlert?.Invoke("CRITICAL: Power systems failing. Immediate action required.");
        }
        
        // Morale critical
        if (currentSystems.morale <= criticalMoraleLevel)
        {
            OnCriticalAlert?.Invoke("WARNING: Crew morale dangerously low. Social unrest possible.");
        }
        
        // Population danger
        if (currentSystems.population <= dangerPopulationLevel)
        {
            OnCriticalAlert?.Invoke("ALERT: Population stability compromised. Life support systems stressed.");
        }
    }
    
    public void ProcessMissionResults(MissionResults results)
    {
        if (results.success)
        {
            // Successful mission boosts morale
            currentSystems.morale = Mathf.Min(1f, currentSystems.morale + successfulMissionMoraleBoost);
            
            // Slight power boost from successful resource acquisition
            currentSystems.power = Mathf.Min(1f, currentSystems.power + 0.05f);
        }
        else
        {
            // Failed mission damages morale
            currentSystems.morale = Mathf.Max(0f, currentSystems.morale - failedMissionMoralePenalty);
        }
        
        // Process artifact if recovered
        if (results.artifactRecovered && results.artifact != null)
        {
            IntegrateArtifact(results.artifact);
        }
        
        OnSystemUpdate?.Invoke(currentSystems);
    }
    
    public void IntegrateArtifact(ArtifactData artifact)
    {
        var integration = new IntegratedArtifact
        {
            artifact = artifact,
            integrationDate = System.DateTime.Now,
            systemImpact = CalculateArtifactImpact(artifact)
        };
        
        integratedArtifacts.Add(integration);
        
        // Apply immediate system benefits
        ApplyArtifactBenefits(artifact);
        
        // Activate related subsystems
        ActivateRelatedSubsystems(artifact);
        
        OnArtifactIntegrated?.Invoke(artifact);
    }
    
    private float CalculateArtifactImpact(ArtifactData artifact)
    {
        // Calculate impact based on artifact type and current system needs
        float baseImpact = artifactSystemBoostBase;
        
        switch (artifact.artifactType)
        {
            case ArtifactType.Power:
                baseImpact *= (1f - currentSystems.power) + 0.5f; // More impact if power is low
                break;
            case ArtifactType.Cultural:
                baseImpact *= (1f - currentSystems.morale) + 0.5f;
                break;
            case ArtifactType.Technology:
                baseImpact *= 1.2f; // Tech artifacts have consistent high impact
                break;
            case ArtifactType.Population:
                baseImpact *= (1f - currentSystems.population) + 0.5f;
                break;
        }
        
        return Mathf.Clamp(baseImpact, 0.1f, 0.5f);
    }
    
    private void ApplyArtifactBenefits(ArtifactData artifact)
    {
        float impact = CalculateArtifactImpact(artifact);
        
        // Use the artifact's built-in bonuses
        currentSystems.morale = Mathf.Min(1f, currentSystems.morale + artifact.moraleBonus);
        currentSystems.power = Mathf.Min(1f, currentSystems.power + artifact.powerBonus);
        currentSystems.population = Mathf.Min(1f, currentSystems.population + artifact.populationBonus);
        currentSystems.colonyProgress = Mathf.Min(1f, currentSystems.colonyProgress + artifact.colonyProgressBonus);
        
        // Additional impact based on artifact type
        switch (artifact.artifactType)
        {
            case ArtifactType.Power:
                currentSystems.power = Mathf.Min(1f, currentSystems.power + impact);
                break;
            case ArtifactType.Cultural:
                currentSystems.morale = Mathf.Min(1f, currentSystems.morale + impact);
                break;
            case ArtifactType.Technology:
                // Tech artifacts boost multiple systems slightly
                currentSystems.power = Mathf.Min(1f, currentSystems.power + impact * 0.5f);
                currentSystems.population = Mathf.Min(1f, currentSystems.population + impact * 0.3f);
                break;
            case ArtifactType.Population:
                currentSystems.population = Mathf.Min(1f, currentSystems.population + impact);
                currentSystems.morale = Mathf.Min(1f, currentSystems.morale + impact * 0.3f);
                break;
            case ArtifactType.Scientific:
                // Science artifacts accelerate colony progress
                currentSystems.colonyProgress = Mathf.Min(1f, currentSystems.colonyProgress + impact * 0.7f);
                break;
        }
    }
    
    private void ActivateRelatedSubsystems(ArtifactData artifact)
    {
        switch (artifact.artifactType)
        {
            case ArtifactType.Power:
                UpgradeSubsystem("Power Grid", 0.2f);
                break;
            case ArtifactType.Cultural:
                ActivateSubsystem("Cultural Archive");
                UpgradeSubsystem("Recreation", 0.15f);
                break;
            case ArtifactType.Technology:
            case ArtifactType.Scientific:
                ActivateSubsystem("Research Lab");
                UpgradeSubsystem("Engineering Bay", 0.1f);
                break;
            case ArtifactType.Population:
                ActivateSubsystem("Diplomatic Suite");
                break;
            case ArtifactType.Agricultural:
                UpgradeSubsystem("Hydroponics", 0.25f);
                break;
        }
    }
    
    private void ActivateSubsystem(string subsystemName)
    {
        if (subsystems.ContainsKey(subsystemName))
        {
            subsystems[subsystemName].isOperational = true;
            subsystems[subsystemName].efficiency = Mathf.Max(0.5f, subsystems[subsystemName].efficiency);
        }
    }
    
    private void UpgradeSubsystem(string subsystemName, float upgrade)
    {
        if (subsystems.ContainsKey(subsystemName))
        {
            subsystems[subsystemName].efficiency = Mathf.Min(1f, subsystems[subsystemName].efficiency + upgrade);
            subsystems[subsystemName].isOperational = true;
        }
    }
    
    public float GetSubsystemStatus(string subsystemName)
    {
        if (subsystems.ContainsKey(subsystemName))
        {
            return subsystems[subsystemName].isOperational ? subsystems[subsystemName].efficiency : 0f;
        }
        return 0f;
    }
    
    public ArkSystemState GetSystemStates()
    {
        return currentSystems;
    }
    
    public List<ArkSubsystem> GetAllSubsystems()
    {
        return new List<ArkSubsystem>(subsystems.Values);
    }
    
    public List<IntegratedArtifact> GetIntegratedArtifacts()
    {
        return new List<IntegratedArtifact>(integratedArtifacts);
    }
    
    // Emergency system controls for critical situations
    public void EmergencyPowerBoost(float amount)
    {
        currentSystems.power = Mathf.Min(1f, currentSystems.power + amount);
        OnSystemUpdate?.Invoke(currentSystems);
    }
    
    public void CrewMoraleEvent(float impact, string reason)
    {
        currentSystems.morale = Mathf.Clamp01(currentSystems.morale + impact);
        OnSystemUpdate?.Invoke(currentSystems);
    }
}

/// <summary>
/// Current state of all Ark systems
/// </summary>
[System.Serializable]
public class ArkSystemState
{
    [Range(0f, 1f)]
    public float morale = 0.7f;
    
    [Range(0f, 1f)]
    public float power = 0.6f;
    
    [Range(0f, 1f)]
    public float population = 0.8f;
    
    [Range(0f, 1f)]
    public float colonyProgress = 0.1f;
    
    public ArkSystemState()
    {
        // Default starting values for new Ark
        morale = 0.7f;
        power = 0.6f;
        population = 0.8f;
        colonyProgress = 0.1f;
    }
}

/// <summary>
/// Individual subsystem within the Ark
/// </summary>
[System.Serializable]
public class ArkSubsystem
{
    public string name;
    public float efficiency;
    public bool isOperational;
    public bool isCritical;
    public System.DateTime lastUpdate;
    
    public ArkSubsystem(string systemName, float initialEfficiency, bool critical)
    {
        name = systemName;
        efficiency = initialEfficiency;
        isOperational = initialEfficiency > 0.3f;
        isCritical = critical;
        lastUpdate = System.DateTime.Now;
    }
}

/// <summary>
/// Artifact integration record
/// </summary>
[System.Serializable]
public class IntegratedArtifact
{
    public ArtifactData artifact;
    public System.DateTime integrationDate;
    public float systemImpact;
    public List<string> affectedSubsystems;
}

// REMOVED duplicate ArtifactData - now using CuriousCityAutomated.Data.ArtifactData