using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using CuriousCityAutomated.Data;  // Add this to access ArtifactData

/// <summary>
/// Manages Ark ship upgrades and artifact integration ceremonies.
/// Provides visual feedback for player progress and system improvements.
/// </summary>
public class ArkUpgradeManager : MonoBehaviour
{
    [Header("Upgrade Stations")]
    public Transform upgradeStationsContainer;
    public GameObject upgradeStationPrefab;
    
    [Header("Artifact Integration")]
    public Transform artifactIntegrationBay;
    public GameObject artifactSlotPrefab;
    public ParticleSystem integrationParticles;
    public AudioSource integrationAudioSource;
    public AudioClip integrationStartSound;
    public AudioClip integrationCompleteSound;
    
    [Header("UI Elements")]
    public Transform upgradeListContainer;
    public GameObject upgradeCardPrefab;
    public TextMeshProUGUI upgradeStatusText;
    public Slider overallProgressSlider;
    public Button upgradeAllButton;
    
    [Header("Visual Effects")]
    public Light[] roomLights;
    public Color unlockedRoomColor = Color.green;
    public Color lockedRoomColor = Color.red;
    public float lightTransitionDuration = 2f;
    
    [Header("Room Management")]
    public List<ArkRoom> arkRooms;
    
    // State
    private Dictionary<string, UpgradeStation> upgradeStations;
    private List<ArtifactSlot> artifactSlots;
    private Dictionary<string, float> upgradeProgress;
    private List<GameObject> upgradeUICards;
    
    // Events
    public static event System.Action<string> OnRoomUnlocked;
    public static event System.Action<ArtifactData> OnArtifactIntegrated;
    public static event System.Action<string, float> OnUpgradeProgress;
    
    private void Start()
    {
        InitializeUpgradeSystem();
    }
    
    private void InitializeUpgradeSystem()
    {
        upgradeStations = new Dictionary<string, UpgradeStation>();
        artifactSlots = new List<ArtifactSlot>();
        upgradeProgress = new Dictionary<string, float>();
        upgradeUICards = new List<GameObject>();
        
        // Initialize upgrade stations
        CreateUpgradeStations();
        
        // Initialize artifact slots
        CreateArtifactSlots();
        
        // Initialize room states
        InitializeRoomStates();
        
        // Set up UI
        if (upgradeAllButton)
        {
            upgradeAllButton.onClick.AddListener(UpgradeAllAvailable);
        }
        
        RefreshUpgradeOptions();
    }
    
    private void CreateUpgradeStations()
    {
        if (upgradeStationsContainer == null || upgradeStationPrefab == null) return;
        
        // Create upgrade stations for each major ship system
        var systemNames = new string[] 
        {
            "Life Support", "Power Grid", "Hydroponics", "Recreation",
            "Research Lab", "Cultural Archive", "Diplomatic Suite", "Engineering Bay"
        };
        
        foreach (var systemName in systemNames)
        {
            CreateUpgradeStation(systemName);
        }
    }
    
    private void CreateUpgradeStation(string systemName)
    {
        var stationInstance = Instantiate(upgradeStationPrefab, upgradeStationsContainer);
        stationInstance.name = $"{systemName}_Station";
        
        var station = new UpgradeStation
        {
            systemName = systemName,
            stationObject = stationInstance,
            isUnlocked = IsSystemCritical(systemName),
            currentLevel = 0,
            maxLevel = 5
        };
        
        upgradeStations[systemName] = station;
        upgradeProgress[systemName] = 0f;
        
        // Set up station visuals
        SetupStationVisuals(station);
    }
    
    private void SetupStationVisuals(UpgradeStation station)
    {
        var nameText = station.stationObject.transform.Find("SystemName")?.GetComponent<TextMeshProUGUI>();
        if (nameText) nameText.text = station.systemName;
        
        var levelText = station.stationObject.transform.Find("Level")?.GetComponent<TextMeshProUGUI>();
        if (levelText) levelText.text = $"Level {station.currentLevel}";
        
        var progressBar = station.stationObject.transform.Find("ProgressBar")?.GetComponent<Slider>();
        if (progressBar) progressBar.value = upgradeProgress[station.systemName];
        
        var upgradeButton = station.stationObject.GetComponent<Button>();
        if (upgradeButton)
        {
            upgradeButton.onClick.AddListener(() => InitiateUpgrade(station.systemName));
            upgradeButton.interactable = station.isUnlocked;
        }
        
        // Visual state based on unlock status
        UpdateStationVisual(station);
    }
    
    private void UpdateStationVisual(UpgradeStation station)
    {
        var stationImage = station.stationObject.GetComponent<Image>();
        if (stationImage)
        {
            stationImage.color = station.isUnlocked ? Color.white : Color.gray;
        }
        
        var lockIcon = station.stationObject.transform.Find("LockIcon");
        if (lockIcon)
        {
            lockIcon.gameObject.SetActive(!station.isUnlocked);
        }
    }
    
    private bool IsSystemCritical(string systemName)
    {
        // Critical systems start unlocked
        return systemName == "Life Support" || systemName == "Power Grid" || systemName == "Engineering Bay";
    }
    
    private void CreateArtifactSlots()
    {
        if (artifactIntegrationBay == null || artifactSlotPrefab == null) return;
        
        // Create slots for artifact integration
        for (int i = 0; i < 12; i++) // Start with 12 slots for demo
        {
            var slotInstance = Instantiate(artifactSlotPrefab, artifactIntegrationBay);
            slotInstance.name = $"ArtifactSlot_{i:00}";
            
            var slot = new ArtifactSlot
            {
                slotId = i,
                slotObject = slotInstance,
                isEmpty = true,
                integratedArtifact = null
            };
            
            artifactSlots.Add(slot);
            SetupArtifactSlot(slot);
        }
    }
    
    private void SetupArtifactSlot(ArtifactSlot slot)
    {
        var slotImage = slot.slotObject.GetComponent<Image>();
        if (slotImage)
        {
            slotImage.color = slot.isEmpty ? Color.gray : Color.white;
        }
        
        var artifactIcon = slot.slotObject.transform.Find("ArtifactIcon")?.GetComponent<Image>();
        if (artifactIcon)
        {
            artifactIcon.gameObject.SetActive(!slot.isEmpty);
        }
    }
    
    private void InitializeRoomStates()
    {
        foreach (var room in arkRooms)
        {
            room.isUnlocked = room.isStartingRoom;
            UpdateRoomVisuals(room);
        }
    }
    
    public void IntegrateArtifact(ArtifactData artifact)
    {
        StartCoroutine(ArtifactIntegrationSequence(artifact));
    }
    
    private IEnumerator ArtifactIntegrationSequence(ArtifactData artifact)
    {
        // Find empty slot
        var emptySlot = artifactSlots.Find(s => s.isEmpty);
        if (emptySlot == null)
        {
            Debug.LogWarning("No empty artifact slots available!");
            yield break;
        }
        
        // Visual ceremony begins
        if (upgradeStatusText)
        {
            upgradeStatusText.text = $"Integrating {artifact.name}...";
        }
        
        // Play integration start sound
        if (integrationAudioSource && integrationStartSound)
        {
            integrationAudioSource.PlayOneShot(integrationStartSound);
        }
        
        // Particle effects
        if (integrationParticles)
        {
            integrationParticles.Play();
        }
        
        yield return new WaitForSeconds(1f);
        
        // Integrate artifact into slot
        IntegrateArtifactIntoSlot(artifact, emptySlot);
        
        yield return new WaitForSeconds(1f);
        
        // Apply system benefits
        ApplyArtifactSystemBenefits(artifact);
        
        yield return new WaitForSeconds(0.5f);
        
        // Unlock related rooms/systems
        UnlockRelatedSystems(artifact);
        
        // Play completion sound
        if (integrationAudioSource && integrationCompleteSound)
        {
            integrationAudioSource.PlayOneShot(integrationCompleteSound);
        }
        
        // Update status
        if (upgradeStatusText)
        {
            upgradeStatusText.text = $"{artifact.name} successfully integrated! {artifact.systemBenefit}";
        }
        
        // Stop particles
        if (integrationParticles)
        {
            integrationParticles.Stop();
        }
        
        OnArtifactIntegrated?.Invoke(artifact);
        
        yield return new WaitForSeconds(2f);
        
        // Clear status
        if (upgradeStatusText)
        {
            upgradeStatusText.text = "Integration complete. Systems optimized.";
        }
        
        RefreshUpgradeOptions();
    }
    
    private void IntegrateArtifactIntoSlot(ArtifactData artifact, ArtifactSlot slot)
    {
        slot.isEmpty = false;
        slot.integratedArtifact = artifact;
        
        // Update slot visuals
        var slotImage = slot.slotObject.GetComponent<Image>();
        if (slotImage)
        {
            slotImage.color = Color.white;
        }
        
        var artifactIcon = slot.slotObject.transform.Find("ArtifactIcon")?.GetComponent<Image>();
        if (artifactIcon && artifact.icon)
        {
            artifactIcon.sprite = artifact.icon;
            artifactIcon.gameObject.SetActive(true);
        }
        
        // Add glow effect
        StartCoroutine(SlotGlowEffect(slot));
    }
    
    private IEnumerator SlotGlowEffect(ArtifactSlot slot)
    {
        var slotImage = slot.slotObject.GetComponent<Image>();
        if (slotImage == null) yield break;
        
        var originalColor = slotImage.color;
        var glowColor = Color.cyan;
        
        // Glow in
        float time = 0f;
        while (time < 1f)
        {
            time += Time.deltaTime * 2f;
            slotImage.color = Color.Lerp(originalColor, glowColor, Mathf.Sin(time * Mathf.PI));
            yield return null;
        }
        
        slotImage.color = originalColor;
    }
    
    private void ApplyArtifactSystemBenefits(ArtifactData artifact)
    {
        // Apply upgrades based on artifact type
        switch (artifact.type.ToLower())
        {
            case "energy":
                AdvanceUpgrade("Power Grid", 0.3f);
                break;
            case "cultural":
                AdvanceUpgrade("Cultural Archive", 0.4f);
                AdvanceUpgrade("Recreation", 0.2f);
                break;
            case "technological":
                AdvanceUpgrade("Research Lab", 0.3f);
                AdvanceUpgrade("Engineering Bay", 0.2f);
                break;
            case "diplomatic":
                AdvanceUpgrade("Diplomatic Suite", 0.5f);
                break;
            case "agricultural":
                AdvanceUpgrade("Hydroponics", 0.4f);
                break;
            case "scientific":
                AdvanceUpgrade("Research Lab", 0.4f);
                break;
        }
    }
    
    private void AdvanceUpgrade(string systemName, float progress)
    {
        if (upgradeProgress.ContainsKey(systemName))
        {
            upgradeProgress[systemName] = Mathf.Min(1f, upgradeProgress[systemName] + progress);
            
            // Check if upgrade level increased
            if (upgradeStations.ContainsKey(systemName))
            {
                var station = upgradeStations[systemName];
                int newLevel = Mathf.FloorToInt(upgradeProgress[systemName] * station.maxLevel);
                
                if (newLevel > station.currentLevel)
                {
                    station.currentLevel = newLevel;
                    StartCoroutine(UpgradeLevelEffect(station));
                }
                
                UpdateStationProgressDisplay(station);
            }
            
            OnUpgradeProgress?.Invoke(systemName, upgradeProgress[systemName]);
        }
    }
    
    private IEnumerator UpgradeLevelEffect(UpgradeStation station)
    {
        // Visual effect when station levels up
        var stationImage = station.stationObject.GetComponent<Image>();
        if (stationImage)
        {
            var originalColor = stationImage.color;
            
            // Flash effect
            for (int i = 0; i < 3; i++)
            {
                stationImage.color = Color.yellow;
                yield return new WaitForSeconds(0.2f);
                stationImage.color = originalColor;
                yield return new WaitForSeconds(0.2f);
            }
        }
        
        // Update level display
        var levelText = station.stationObject.transform.Find("Level")?.GetComponent<TextMeshProUGUI>();
        if (levelText)
        {
            levelText.text = $"Level {station.currentLevel}";
        }
    }
    
    private void UpdateStationProgressDisplay(UpgradeStation station)
    {
        var progressBar = station.stationObject.transform.Find("ProgressBar")?.GetComponent<Slider>();
        if (progressBar)
        {
            progressBar.value = upgradeProgress[station.systemName];
        }
    }
    
    private void UnlockRelatedSystems(ArtifactData artifact)
    {
        // Unlock upgrade stations based on artifact type
        switch (artifact.type.ToLower())
        {
            case "cultural":
                UnlockUpgradeStation("Cultural Archive");
                UnlockUpgradeStation("Recreation");
                UnlockRoom("Cultural Archive");
                break;
            case "technological":
                UnlockUpgradeStation("Research Lab");
                UnlockRoom("Research Lab");
                break;
            case "diplomatic":
                UnlockUpgradeStation("Diplomatic Suite");
                UnlockRoom("Diplomatic Suite");
                break;
            case "agricultural":
                UnlockUpgradeStation("Hydroponics");
                UnlockRoom("Hydroponics Bay");
                break;
        }
    }
    
    private void UnlockUpgradeStation(string systemName)
    {
        if (upgradeStations.ContainsKey(systemName))
        {
            var station = upgradeStations[systemName];
            if (!station.isUnlocked)
            {
                station.isUnlocked = true;
                UpdateStationVisual(station);
                
                var upgradeButton = station.stationObject.GetComponent<Button>();
                if (upgradeButton)
                {
                    upgradeButton.interactable = true;
                }
                
                StartCoroutine(StationUnlockEffect(station));
            }
        }
    }
    
    private IEnumerator StationUnlockEffect(UpgradeStation station)
    {
        // Unlock animation
        var lockIcon = station.stationObject.transform.Find("LockIcon");
        if (lockIcon)
        {
            // Fade out lock icon
            var lockImage = lockIcon.GetComponent<Image>();
            if (lockImage)
            {
                float alpha = 1f;
                while (alpha > 0f)
                {
                    alpha -= Time.deltaTime * 2f;
                    var color = lockImage.color;
                    color.a = alpha;
                    lockImage.color = color;
                    yield return null;
                }
                lockIcon.gameObject.SetActive(false);
            }
        }
        
        // Brighten station
        var stationImage = station.stationObject.GetComponent<Image>();
        if (stationImage)
        {
            stationImage.color = Color.white;
        }
    }
    
    private void UnlockRoom(string roomName)
    {
        var room = arkRooms.Find(r => r.roomName == roomName);
        if (room != null && !room.isUnlocked)
        {
            room.isUnlocked = true;
            UpdateRoomVisuals(room);
            OnRoomUnlocked?.Invoke(roomName);
        }
    }
    
    private void UpdateRoomVisuals(ArkRoom room)
    {
        if (room.roomLights != null && room.roomLights.Length > 0)
        {
            StartCoroutine(RoomLightTransition(room));
        }
        
        // Enable room objects
        if (room.roomObjects != null)
        {
            foreach (var obj in room.roomObjects)
            {
                if (obj != null)
                {
                    obj.SetActive(room.isUnlocked);
                }
            }
        }
    }
    
    private IEnumerator RoomLightTransition(ArkRoom room)
    {
        var targetColor = room.isUnlocked ? unlockedRoomColor : lockedRoomColor;
        var startTime = Time.time;
        
        while (Time.time - startTime < lightTransitionDuration)
        {
            float t = (Time.time - startTime) / lightTransitionDuration;
            
            foreach (var light in room.roomLights)
            {
                if (light != null)
                {
                    light.color = Color.Lerp(light.color, targetColor, t);
                    light.intensity = room.isUnlocked ? 1f : 0.3f;
                }
            }
            
            yield return null;
        }
    }
    
    public void InitiateUpgrade(string systemName)
    {
        if (!upgradeStations.ContainsKey(systemName)) return;
        
        var station = upgradeStations[systemName];
        if (!station.isUnlocked) return;
        
        // Start upgrade process
        StartCoroutine(UpgradeProcess(station));
    }
    
    private IEnumerator UpgradeProcess(UpgradeStation station)
    {
        if (upgradeStatusText)
        {
            upgradeStatusText.text = $"Upgrading {station.systemName}...";
        }
        
        // Upgrade takes time
        float upgradeTime = 2f;
        float startTime = Time.time;
        
        while (Time.time - startTime < upgradeTime)
        {
            float progress = (Time.time - startTime) / upgradeTime;
            // Could show progress visualization
            yield return null;
        }
        
        // Apply upgrade
        AdvanceUpgrade(station.systemName, 0.2f);
        
        if (upgradeStatusText)
        {
            upgradeStatusText.text = $"{station.systemName} upgrade complete!";
        }
        
        yield return new WaitForSeconds(1f);
        
        if (upgradeStatusText)
        {
            upgradeStatusText.text = "Ready for next upgrade.";
        }
    }
    
    private void UpgradeAllAvailable()
    {
        StartCoroutine(UpgradeAllSequence());
    }
    
    private IEnumerator UpgradeAllSequence()
    {
        foreach (var station in upgradeStations.Values)
        {
            if (station.isUnlocked && upgradeProgress[station.systemName] < 1f)
            {
                yield return StartCoroutine(UpgradeProcess(station));
                yield return new WaitForSeconds(0.5f);
            }
        }
    }
    
    public void RefreshUpgradeOptions()
    {
        // Clear existing UI cards
        foreach (var card in upgradeUICards)
        {
            if (card != null) Destroy(card);
        }
        upgradeUICards.Clear();
        
        // Create new upgrade cards
        CreateUpgradeCards();
        
        // Update overall progress
        UpdateOverallProgress();
    }
    
    private void CreateUpgradeCards()
    {
        if (upgradeListContainer == null || upgradeCardPrefab == null) return;
        
        foreach (var station in upgradeStations.Values)
        {
            if (station.isUnlocked)
            {
                CreateUpgradeCard(station);
            }
        }
    }
    
    private void CreateUpgradeCard(UpgradeStation station)
    {
        var cardInstance = Instantiate(upgradeCardPrefab, upgradeListContainer);
        upgradeUICards.Add(cardInstance);
        
        // Set up card data
        var titleText = cardInstance.transform.Find("Title")?.GetComponent<TextMeshProUGUI>();
        if (titleText) titleText.text = station.systemName;
        
        var levelText = cardInstance.transform.Find("Level")?.GetComponent<TextMeshProUGUI>();
        if (levelText) levelText.text = $"Level {station.currentLevel}/{station.maxLevel}";
        
        var progressBar = cardInstance.transform.Find("ProgressBar")?.GetComponent<Slider>();
        if (progressBar) progressBar.value = upgradeProgress[station.systemName];
        
        var upgradeButton = cardInstance.transform.Find("UpgradeButton")?.GetComponent<Button>();
        if (upgradeButton)
        {
            upgradeButton.onClick.AddListener(() => InitiateUpgrade(station.systemName));
            upgradeButton.interactable = upgradeProgress[station.systemName] < 1f;
        }
    }
    
    private void UpdateOverallProgress()
    {
        if (overallProgressSlider == null) return;
        
        float totalProgress = 0f;
        int unlockedCount = 0;
        
        foreach (var station in upgradeStations.Values)
        {
            if (station.isUnlocked)
            {
                totalProgress += upgradeProgress[station.systemName];
                unlockedCount++;
            }
        }
        
        overallProgressSlider.value = unlockedCount > 0 ? totalProgress / unlockedCount : 0f;
    }
    
    public List<ArtifactSlot> GetArtifactSlots()
    {
        return new List<ArtifactSlot>(artifactSlots);
    }
    
    public List<UpgradeStation> GetUpgradeStations()
    {
        return new List<UpgradeStation>(upgradeStations.Values);
    }
    
    private void OnDestroy()
    {
        if (upgradeAllButton)
        {
            upgradeAllButton.onClick.RemoveAllListeners();
        }
    }
}

/// <summary>
/// Upgrade station data structure
/// </summary>
[System.Serializable]
public class UpgradeStation
{
    public string systemName;
    public GameObject stationObject;
    public bool isUnlocked;
    public int currentLevel;
    public int maxLevel;
    public List<string> requiredArtifactTypes;
}

/// <summary>
/// Artifact integration slot
/// </summary>
[System.Serializable]
public class ArtifactSlot
{
    public int slotId;
    public GameObject slotObject;
    public bool isEmpty;
    public ArtifactData integratedArtifact;
}

/// <summary>
/// Ark room configuration
/// </summary>
[System.Serializable]
public class ArkRoom
{
    public string roomName;
    public bool isStartingRoom;
    public bool isUnlocked;
    public Light[] roomLights;
    public GameObject[] roomObjects;
    public List<string> unlockRequirements;
}