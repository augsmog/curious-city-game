using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using System.IO;
using System;
using CuriousCityAutomated.Data;  // For MissionResults, ArtifactData
using CuriousCityAutomated.Gameplay.Puzzles;  // For PuzzleResults

/// <summary>
/// Manages save/load functionality and persistent game data.
/// Handles player progress, learning analytics, and ark system states.
/// Essential for educational tracking and player progression.
/// </summary>
public class GameDataManager : MonoBehaviour
{
    [Header("Save Configuration")]
    public bool autoSave = true;
    public float autoSaveInterval = 60f; // Auto-save every minute
    public bool encryptSaveData = false;
    public int maxSaveSlots = 3;
    
    [Header("Learning Data")]
    public bool saveAnalytics = true;
    public bool exportAnalytics = true;
    public int maxSessionsToKeep = 100;
    public List<MissionResults> completedMissions = new List<MissionResults>();
    public List<PuzzleResults> puzzleHistory = new List<PuzzleResults>();
    public int totalPuzzlesAttempted = 0;
    public int totalPuzzlesSolved = 0;
    public int totalHintsUsed = 0;
    public float averagePuzzleTime = 0f;
    
    // Singleton instance
    public static GameDataManager Instance { get; private set; }
    
    // Current game data
    private GameSaveData currentSaveData;
    private string saveDirectoryPath;
    private string analyticsDirectoryPath;
    private Coroutine autoSaveCoroutine;
    
    // Events
    public static event System.Action<GameSaveData> OnDataLoaded;
    public static event System.Action<GameSaveData> OnDataSaved;
    public static event System.Action<string> OnSaveError;
    
    // Add these methods to your existing GameDataManager class:
    public void SaveMissionResults(MissionResults results)
    {
        // Add to the completedMissions list that already exists in your class
        if (completedMissions == null)
            completedMissions = new List<MissionResults>();
        
        completedMissions.Add(results);
        
        // Also update the save data
        if (currentSaveData != null && currentSaveData.missionProgress != null)
        {
            currentSaveData.missionProgress.completedMissions.Add(results.missionId);
        }
        
        // Trigger a save
        SaveGameData(0);
        
        Debug.Log($"Saved mission results for: {results.missionName}");
    }

    public void SavePuzzleResults(PuzzleResults results)
    {
        // Add to the puzzleHistory list that already exists in your class
        if (puzzleHistory == null)
            puzzleHistory = new List<PuzzleResults>();
        
        puzzleHistory.Add(results);
        
        // Update statistics that already exist in your class
        totalPuzzlesAttempted++;
        if (results.wasSolved)
        {
            totalPuzzlesSolved++;
            
            // Update average time
            if (totalPuzzlesSolved == 1)
            {
                averagePuzzleTime = results.completionTime;
            }
            else
            {
                averagePuzzleTime = 
                    (averagePuzzleTime * (totalPuzzlesSolved - 1) + results.completionTime) 
                    / totalPuzzlesSolved;
            }
        }
        
        totalHintsUsed += results.hintsUsed;
        
        // Trigger a save
        SaveGameData(0);
        
        Debug.Log($"Saved puzzle results for: {results.puzzleType}");
    }
    
    private void Awake()
    {
        // Singleton pattern
        if (Instance == null)
        {
            Instance = this;
            DontDestroyOnLoad(gameObject);
            InitializeDataManager();
        }
        else
        {
            Destroy(gameObject);
        }
    }
    
    private void InitializeDataManager()
    {
        // Set up save directory paths
        saveDirectoryPath = Path.Combine(Application.persistentDataPath, "SaveData");
        analyticsDirectoryPath = Path.Combine(Application.persistentDataPath, "Analytics");
        
        // Create directories if they don't exist
        if (!Directory.Exists(saveDirectoryPath))
        {
            Directory.CreateDirectory(saveDirectoryPath);
        }
        
        if (!Directory.Exists(analyticsDirectoryPath))
        {
            Directory.CreateDirectory(analyticsDirectoryPath);
        }
        
        // Initialize current save data
        currentSaveData = new GameSaveData();
        
        // Start auto-save if enabled
        if (autoSave)
        {
            autoSaveCoroutine = StartCoroutine(AutoSaveRoutine());
        }
        
        // Load existing data
        LoadGameData(0); // Load default save slot
    }
    
    public void SaveGameData(int saveSlot = 0)
    {
        try
        {
            // Update current save data with latest information
            UpdateCurrentSaveData();
            
            // Generate save file path
            string saveFilePath = GetSaveFilePath(saveSlot);
            
            // Serialize data to JSON
            string jsonData = JsonUtility.ToJson(currentSaveData, true);
            
            // Encrypt if enabled
            if (encryptSaveData)
            {
                jsonData = EncryptData(jsonData);
            }
            
            // Write to file
            File.WriteAllText(saveFilePath, jsonData);
            
            // Update save metadata
            currentSaveData.lastSaveTime = DateTime.Now;
            
            // Trigger save event
            OnDataSaved?.Invoke(currentSaveData);
            
            Debug.Log($"Game data saved successfully to slot {saveSlot}");
        }
        catch (System.Exception e)
        {
            Debug.LogError($"Failed to save game data: {e.Message}");
            OnSaveError?.Invoke(e.Message);
        }
    }
    
    public void LoadGameData(int saveSlot = 0)
    {
        try
        {
            string saveFilePath = GetSaveFilePath(saveSlot);
            
            if (File.Exists(saveFilePath))
            {
                // Read file
                string jsonData = File.ReadAllText(saveFilePath);
                
                // Decrypt if needed
                if (encryptSaveData && !string.IsNullOrEmpty(jsonData))
                {
                    jsonData = DecryptData(jsonData);
                }
                
                // Deserialize
                currentSaveData = JsonUtility.FromJson<GameSaveData>(jsonData);
                
                // Apply loaded data
                ApplyLoadedData(currentSaveData);
                
                // Trigger load event
                OnDataLoaded?.Invoke(currentSaveData);
                
                Debug.Log($"Game data loaded successfully from slot {saveSlot}");
            }
            else
            {
                Debug.Log($"No save file found for slot {saveSlot}. Creating new save data.");
                currentSaveData = new GameSaveData();
            }
        }
        catch (System.Exception e)
        {
            Debug.LogError($"Failed to load game data: {e.Message}");
            OnSaveError?.Invoke(e.Message);
            currentSaveData = new GameSaveData(); // Create new data on error
        }
    }
    
    private void UpdateCurrentSaveData()
    {
        if (currentSaveData == null) currentSaveData = new GameSaveData();
        
        // Update player progress
        currentSaveData.playerProgress.totalMissionsCompleted = completedMissions?.Count ?? 0;
        currentSaveData.playerProgress.lastPlayDate = DateTime.Now;
        
        // Update learning data
        currentSaveData.learningData.totalPuzzlesAttempted = totalPuzzlesAttempted;
        currentSaveData.learningData.totalPuzzlesSolved = totalPuzzlesSolved;
        currentSaveData.learningData.totalHintsUsed = totalHintsUsed;
        currentSaveData.learningData.averagePuzzleTime = averagePuzzleTime;
        
        // Update mission progress
        if (completedMissions != null)
        {
            currentSaveData.missionProgress.completedMissions.Clear();
            foreach (var mission in completedMissions)
            {
                currentSaveData.missionProgress.completedMissions.Add(mission.missionId);
            }
        }
    }
    
    private void ApplyLoadedData(GameSaveData loadedData)
    {
        if (loadedData == null) return;
        
        // Apply learning data
        totalPuzzlesAttempted = loadedData.learningData.totalPuzzlesAttempted;
        totalPuzzlesSolved = loadedData.learningData.totalPuzzlesSolved;
        totalHintsUsed = loadedData.learningData.totalHintsUsed;
        averagePuzzleTime = loadedData.learningData.averagePuzzleTime;
        
        // Note: Full mission and puzzle history would need to be stored and loaded
        // This is a simplified version
    }
    
    private string GetSaveFilePath(int saveSlot)
    {
        return Path.Combine(saveDirectoryPath, $"SaveSlot_{saveSlot}.json");
    }
    
    private IEnumerator AutoSaveRoutine()
    {
        while (autoSave)
        {
            yield return new WaitForSeconds(autoSaveInterval);
            SaveGameData(0); // Auto-save to default slot
        }
    }
    
    public void DeleteSaveData(int saveSlot)
    {
        string saveFilePath = GetSaveFilePath(saveSlot);
        if (File.Exists(saveFilePath))
        {
            File.Delete(saveFilePath);
            Debug.Log($"Save data in slot {saveSlot} deleted successfully");
        }
    }
    
    public bool SaveExists(int saveSlot)
    {
        return File.Exists(GetSaveFilePath(saveSlot));
    }
    
    public GameSaveData GetCurrentSaveData()
    {
        return currentSaveData;
    }
    
    private string EncryptData(string data)
    {
        // Simple XOR encryption for demo purposes
        // In production, use proper encryption
        char[] chars = data.ToCharArray();
        const string key = "CuriousCity2025";
        
        for (int i = 0; i < chars.Length; i++)
        {
            chars[i] = (char)(chars[i] ^ key[i % key.Length]);
        }
        
        return new string(chars);
    }
    
    private string DecryptData(string encryptedData)
    {
        // XOR decryption (same as encryption for XOR)
        return EncryptData(encryptedData);
    }
    
    private void OnApplicationPause(bool pauseStatus)
    {
        if (pauseStatus && currentSaveData != null)
        {
            SaveGameData(0); // Save when app is paused
        }
    }
    
    private void OnApplicationQuit()
    {
        if (currentSaveData != null)
        {
            SaveGameData(0); // Save when app is closing
        }
    }
    
    private void OnDestroy()
    {
        if (autoSaveCoroutine != null)
        {
            StopCoroutine(autoSaveCoroutine);
        }
    }
}

/// <summary>
/// Complete game save data structure
/// </summary>
[System.Serializable]
public class GameSaveData
{
    public DateTime lastSaveTime;
    public int saveSlot;
    public string gameVersion;
    
    public PlayerProgressData playerProgress;
    public ArkSystemsSaveData arkSystemsData;
    public ChronaSaveData chronaData;
    public LearningDataSave learningData;
    public MissionProgressData missionProgress;
    
    public GameSaveData()
    {
        lastSaveTime = DateTime.Now;
        gameVersion = Application.version;
        
        playerProgress = new PlayerProgressData();
        arkSystemsData = new ArkSystemsSaveData();
        chronaData = new ChronaSaveData();
        learningData = new LearningDataSave();
        missionProgress = new MissionProgressData();
    }
}

[System.Serializable]
public class PlayerProgressData
{
    public int totalMissionsCompleted;
    public float totalPlayTime;
    public bool isFirstTime = true;
    public DateTime firstPlayDate;
    public DateTime lastPlayDate;
    
    public PlayerProgressData()
    {
        firstPlayDate = DateTime.Now;
        lastPlayDate = DateTime.Now;
    }
}

[System.Serializable]
public class ArkSystemsSaveData
{
    public float currentMorale;
    public float currentPower;
    public int currentPopulation;
    public List<string> unlockedFeatures;
    public Dictionary<string, bool> systemStates;
    
    public ArkSystemsSaveData()
    {
        unlockedFeatures = new List<string>();
        systemStates = new Dictionary<string, bool>();
    }
}

[System.Serializable]
public class ChronaSaveData
{
    public float empathyLevel;
    public float logicLevel;
    public List<string> unlockedDialogues;
    public string currentPersonality;
    
    public ChronaSaveData()
    {
        unlockedDialogues = new List<string>();
        currentPersonality = "balanced";
    }
}

[System.Serializable]
public class LearningDataSave
{
    public int totalPuzzlesAttempted;
    public int totalPuzzlesSolved;
    public int totalHintsUsed;
    public float averagePuzzleTime;
    public Dictionary<string, float> learningStyleScores;
    
    public LearningDataSave()
    {
        learningStyleScores = new Dictionary<string, float>();
    }
}

[System.Serializable]
public class MissionProgressData
{
    public List<string> completedMissions;
    public string currentMissionId;
    public float currentMissionProgress;
    public List<string> unlockedMissions;
    
    public MissionProgressData()
    {
        completedMissions = new List<string>();
        unlockedMissions = new List<string>();
    }
}