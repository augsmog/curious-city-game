using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using System;
using System.Linq;
using CuriousCityAutomated.Gameplay.Puzzles; // For PuzzleResults
using CuriousCityAutomated.Data; // For other data structures

namespace CuriousCityAutomated.Analytics
{
    /// <summary>
    /// Core learning analytics system that tracks and analyzes player behavior patterns
    /// to identify learning styles and generate educational insights.
    /// </summary>
    public class LearningStyleTracker : MonoBehaviour
    {
        [Header("Analytics Configuration")]
        public bool enableAnalytics = true;
        public bool enableDetailedTracking = true;
        public bool debugMode = false;
        public float dataCollectionInterval = 1f;
        
        [Header("Learning Style Weights")]
        [Range(0, 1)] public float visualSpatialWeight = 0f;
        [Range(0, 1)] public float verbalLinguisticWeight = 0f;
        [Range(0, 1)] public float logicalMathematicalWeight = 0f;
        [Range(0, 1)] public float kinestheticWeight = 0f;
        [Range(0, 1)] public float musicalWeight = 0f;
        [Range(0, 1)] public float interpersonalWeight = 0f;
        [Range(0, 1)] public float intrapersonalWeight = 0f;
        [Range(0, 1)] public float naturalistWeight = 0f;
        
        // Events
        public static event Action<LearningInsight> OnInsightGenerated;
        public static event Action<LearningStyleProfile> OnProfileUpdated;
        public static event Action<string, Dictionary<string, object>> OnEventLogged;
        public static event Action<RealTimeMetrics> OnRealTimeMetricsUpdated;
        
        // Public properties
        public float sessionStartTime { get; private set; }
        
        // Singleton instance
        private static LearningStyleTracker instance;
        public static LearningStyleTracker Instance
        {
            get
            {
                if (instance == null)
                {
                    instance = FindFirstObjectByType<LearningStyleTracker>();
                }
                return instance;
            }
        }
        
        // Data structures
        private List<AnalyticsEvent> eventHistory;
        private Dictionary<string, List<UIInteractionData>> uiInteractionHistory;
        private Dictionary<string, DecisionData> decisionHistory;
        private LearningStyleProfile currentProfile;
        
        // Analytics state
        private Dictionary<string, float> behaviorMetrics;
        private Dictionary<string, int> eventCounts;
        private List<TimeStampedData> timeSeriesData;
        private Dictionary<string, float> sessionMetrics;
        private RealTimeMetrics currentRealTimeMetrics;
        
        private void Awake()
        {
            if (instance != null && instance != this)
            {
                Destroy(gameObject);
                return;
            }
            
            instance = this;
            DontDestroyOnLoad(gameObject);
            InitializeTracker();
        }
        
        private void InitializeTracker()
        {
            eventHistory = new List<AnalyticsEvent>();
            uiInteractionHistory = new Dictionary<string, List<UIInteractionData>>();
            decisionHistory = new Dictionary<string, DecisionData>();
            behaviorMetrics = new Dictionary<string, float>();
            eventCounts = new Dictionary<string, int>();
            timeSeriesData = new List<TimeStampedData>();
            sessionMetrics = new Dictionary<string, float>();
            currentRealTimeMetrics = new RealTimeMetrics();
            
            currentProfile = new LearningStyleProfile();
            sessionStartTime = Time.time;
            
            // Initialize default session metrics
            sessionMetrics["total_interactions"] = 0;
            sessionMetrics["puzzle_completion_rate"] = 0;
            sessionMetrics["puzzles_completed"] = 0;
            sessionMetrics["puzzles_attempted"] = 0;
            sessionMetrics["exploration_rate"] = 0;
            sessionMetrics["areas_explored"] = 0;
            sessionMetrics["engagement_level"] = 0.5f;
            sessionMetrics["confidence_level"] = 0.5f;
            sessionMetrics["curiosity_level"] = 0.5f;
            sessionMetrics["frustration_level"] = 0f;
            sessionMetrics["focus_level"] = 0.5f;
            sessionMetrics["persistence_factor"] = 0.5f;
            sessionMetrics["help_seeking_behavior"] = 0.5f;
            sessionMetrics["exploration_tendency"] = 0.5f;
            
            if (enableAnalytics)
            {
                StartCoroutine(AnalyticsUpdateLoop());
            }
        }
        
        #region Public Methods
        
        public void LogInteractionPattern(string pattern, float value)
        {
            if (!enableAnalytics) return;
            
            LogDetailedEvent("interaction_pattern", $"Pattern: {pattern}", "interaction",
                new Dictionary<string, object> { ["pattern"] = pattern, ["value"] = value });
                
            sessionMetrics["total_interactions"]++;
        }
        
        public void LogMovementBehavior(Vector3 movement, float speed, string movementType)
        {
            if (!enableAnalytics) return;
            
            LogDetailedEvent("movement_behavior", $"Movement: {movementType}", "movement",
                new Dictionary<string, object> 
                { 
                    ["movement"] = movement, 
                    ["speed"] = speed, 
                    ["type"] = movementType 
                });
                
            if (speed > 5f)
            {
                kinestheticWeight += 0.001f;
            }
            
            NormalizeWeights();
        }
        
        public void LogCameraBehavior(Vector3 direction, float deltaTime, string target)
        {
            if (!enableAnalytics) return;
            
            behaviorMetrics["camera_movement"] = 
                (behaviorMetrics.GetValueOrDefault("camera_movement", 0f) * 0.9f) + (deltaTime * 0.1f);
                
            if (target.Contains("visual"))
            {
                visualSpatialWeight += 0.001f;
                NormalizeWeights();
            }
        }
        
        public void LogExplorationEvent(string zoneName, string zoneType)
        {
            if (!enableAnalytics) return;
            
            LogDetailedEvent("exploration", $"Explored {zoneName}", zoneType,
                new Dictionary<string, object> 
                { 
                    ["zone"] = zoneName, 
                    ["type"] = zoneType 
                });
                
            sessionMetrics["areas_explored"]++;
            sessionMetrics["exploration_rate"] = sessionMetrics["areas_explored"] / (Time.time - sessionStartTime);
            sessionMetrics["exploration_tendency"] = Mathf.Clamp01(sessionMetrics["exploration_tendency"] + 0.05f);
        }
        
        public void LogPuzzleStarted(string puzzleType)
        {
            if (!enableAnalytics) return;
            
            LogDetailedEvent("puzzle_started", $"Started {puzzleType}", "puzzle",
                new Dictionary<string, object> { ["puzzle_type"] = puzzleType });
                
            sessionMetrics["puzzles_attempted"]++;
        }
        
        public void LogPuzzleCompleted(string puzzleType, PuzzleResults results)
        {
            if (!enableAnalytics) return;
            
            LogDetailedEvent("puzzle_completed", $"Completed {puzzleType}", "puzzle",
                new Dictionary<string, object> 
                { 
                    ["puzzle_type"] = puzzleType,
                    ["success"] = results.wasSolved,
                    ["time"] = results.completionTime,
                    ["hints_used"] = results.hintsUsed
                });
                
            if (results.wasSolved)
            {
                sessionMetrics["puzzles_completed"]++;
                sessionMetrics["confidence_level"] = Mathf.Clamp01(sessionMetrics["confidence_level"] + 0.1f);
            }
            
            sessionMetrics["puzzle_completion_rate"] = 
                sessionMetrics["puzzles_completed"] / Mathf.Max(1, sessionMetrics["puzzles_attempted"]);
                
            if (results.wasSolved && results.hintsUsed == 0)
            {
                logicalMathematicalWeight += 0.02f;
                NormalizeWeights();
            }
        }
        
        public void LogPuzzleAttempt(string puzzleType, bool success, float time, Dictionary<string, object> data)
        {
            if (!enableAnalytics) return;
            
            LogDetailedEvent("puzzle_attempt", $"Attempted {puzzleType}", "puzzle",
                new Dictionary<string, object> 
                { 
                    ["puzzle_type"] = puzzleType,
                    ["success"] = success,
                    ["time"] = time,
                    ["additional_data"] = data
                });
        }
        
        public void LogHintUsed(string puzzleType, string hintType, float timeSinceStart)
        {
            if (!enableAnalytics) return;
            
            LogDetailedEvent("hint_used", $"Used hint for {puzzleType}", "puzzle",
                new Dictionary<string, object> 
                { 
                    ["puzzle_type"] = puzzleType,
                    ["hint_type"] = hintType,
                    ["time_since_start"] = timeSinceStart
                });
                
            sessionMetrics["help_seeking_behavior"] = Mathf.Clamp01(sessionMetrics["help_seeking_behavior"] + 0.1f);
        }
        
        public void LogUIInteraction(string elementId, string interactionType, float duration = 0f)
        {
            if (!enableAnalytics) return;
            
            var interaction = new UIInteractionData
            {
                elementId = elementId,
                interactionType = interactionType,
                timestamp = Time.time,
                duration = duration,
                sessionTime = Time.time - sessionStartTime
            };
            
            if (!uiInteractionHistory.ContainsKey(elementId))
            {
                uiInteractionHistory[elementId] = new List<UIInteractionData>();
            }
            
            uiInteractionHistory[elementId].Add(interaction);
            AnalyzeUIInteraction(interaction);
            
            if (debugMode)
            {
                Debug.Log($"[LearningTracker] UI Interaction: {elementId} - {interactionType}");
            }
        }
        
        public void LogDetailedEvent(string eventType, string description, string context, 
            Dictionary<string, object> additionalData = null)
        {
            if (!enableAnalytics) return;
            
            var analyticsEvent = new AnalyticsEvent
            {
                eventType = eventType,
                description = description,
                context = context,
                timestamp = Time.time,
                additionalData = additionalData ?? new Dictionary<string, object>()
            };
            
            eventHistory.Add(analyticsEvent);
            
            if (!eventCounts.ContainsKey(eventType))
            {
                eventCounts[eventType] = 0;
            }
            eventCounts[eventType]++;
            
            AnalyzeEvent(analyticsEvent);
            OnEventLogged?.Invoke(eventType, analyticsEvent.additionalData);
            
            if (debugMode)
            {
                Debug.Log($"[LearningTracker] Event: {eventType} - {description} ({context})");
            }
        }
        
        public void LogDecision(string decisionId, string chosenOption, float decisionTime, 
            List<string> availableOptions = null)
        {
            if (!enableAnalytics) return;
            
            var decision = new DecisionData
            {
                decisionId = decisionId,
                chosenOption = chosenOption,
                decisionTime = decisionTime,
                timestamp = Time.time,
                availableOptions = availableOptions ?? new List<string>()
            };
            
            decisionHistory[decisionId] = decision;
            AnalyzeDecision(decision);
            
            if (debugMode)
            {
                Debug.Log($"[LearningTracker] Decision: {decisionId} - Chose: {chosenOption} in {decisionTime}s");
            }
        }
        
        public void LogMouseMovement(Vector2 movement, float speed)
        {
            if (!enableAnalytics) return;
            
            behaviorMetrics["mouse_movement_average"] = 
                (behaviorMetrics.GetValueOrDefault("mouse_movement_average", 0f) * 0.9f) + (speed * 0.1f);
        }
        
        public void LogGazeFocus(string targetObject, float duration)
        {
            if (!enableAnalytics) return;
            
            LogDetailedEvent("gaze_focus", $"Focused on {targetObject}", "attention",
                new Dictionary<string, object> { ["duration"] = duration, ["target"] = targetObject });
        }
        
        public Dictionary<string, float> GetSessionMetrics()
        {
            return new Dictionary<string, float>(sessionMetrics);
        }
        
        public DetailedLearningReport GenerateDetailedReport()
        {
            var report = new DetailedLearningReport
            {
                reportId = Guid.NewGuid().ToString(),
                generatedDate = DateTime.Now,
                profile = GetCurrentProfile(),
                behavioralMetrics = new Dictionary<string, float>(behaviorMetrics),
                keyInsights = GenerateKeyInsights(),
                recommendations = GenerateRecommendations(),
                sessionDuration = Time.time - sessionStartTime,
                decisionMakingAnalysis = AnalyzeDecisionMaking(),
                movementAnalysis = AnalyzeMovement(),
                cognitiveAnalysis = AnalyzeCognitive()
            };
            
            return report;
        }
        
        public string GenerateSessionInsight()
        {
            string dominantStyle = GetDominantStyle();
            float engagementLevel = sessionMetrics.GetValueOrDefault("engagement_level", 0.5f);
            
            if (engagementLevel > 0.7f)
            {
                return $"Highly engaged session showing strong {dominantStyle} learning preferences.";
            }
            else if (engagementLevel > 0.4f)
            {
                return $"Moderate engagement with {dominantStyle} tendencies. Consider varying activities.";
            }
            else
            {
                return $"Low engagement detected. Try activities that match {dominantStyle} learning style.";
            }
        }
        
        public LearningStyleProfile GenerateLearningProfile()
        {
            var profile = GetCurrentProfile();
            
            profile.dominantLearningStyles = GetTopLearningStyles(3);
            profile.learningStyleStrengths = new Dictionary<string, float>
            {
                ["Visual-Spatial"] = visualSpatialWeight,
                ["Verbal-Linguistic"] = verbalLinguisticWeight,
                ["Logical-Mathematical"] = logicalMathematicalWeight,
                ["Kinesthetic"] = kinestheticWeight,
                ["Musical"] = musicalWeight,
                ["Interpersonal"] = interpersonalWeight,
                ["Intrapersonal"] = intrapersonalWeight,
                ["Naturalist"] = naturalistWeight
            };
            
            return profile;
        }
        
        public void EndSession()
        {
            if (!enableAnalytics) return;
            
            var finalReport = GenerateDetailedReport();
            
            LogDetailedEvent("session_ended", "Session ended", "session",
                new Dictionary<string, object> 
                { 
                    ["duration"] = Time.time - sessionStartTime,
                    ["total_events"] = eventHistory.Count,
                    ["dominant_style"] = GetDominantStyle()
                });
                
            SaveSessionData(finalReport);
        }
        
        public LearningStyleProfile GetCurrentProfile()
        {
            currentProfile.visualSpatial = visualSpatialWeight;
            currentProfile.verbalLinguistic = verbalLinguisticWeight;
            currentProfile.logicalMathematical = logicalMathematicalWeight;
            currentProfile.kinesthetic = kinestheticWeight;
            currentProfile.musical = musicalWeight;
            currentProfile.interpersonal = interpersonalWeight;
            currentProfile.intrapersonal = intrapersonalWeight;
            currentProfile.naturalist = naturalistWeight;
            currentProfile.lastUpdated = DateTime.Now;
            
            return currentProfile;
        }
        
        #endregion
        
        #region Private Methods
        
        private List<string> GetTopLearningStyles(int count)
        {
            var styles = new Dictionary<string, float>
            {
                ["Visual-Spatial"] = visualSpatialWeight,
                ["Verbal-Linguistic"] = verbalLinguisticWeight,
                ["Logical-Mathematical"] = logicalMathematicalWeight,
                ["Kinesthetic"] = kinestheticWeight,
                ["Musical"] = musicalWeight,
                ["Interpersonal"] = interpersonalWeight,
                ["Intrapersonal"] = intrapersonalWeight,
                ["Naturalist"] = naturalistWeight
            };
            
            return styles.OrderByDescending(kvp => kvp.Value)
                        .Take(count)
                        .Select(kvp => kvp.Key)
                        .ToList();
        }
        
        private List<string> GenerateKeyInsights()
        {
            var insights = new List<string>();
            
            if (kinestheticWeight > 0.3f)
                insights.Add("Learner shows preference for hands-on activities");
                
            if (logicalMathematicalWeight > 0.3f)
                insights.Add("Strong problem-solving and analytical thinking observed");
                
            if (visualSpatialWeight > 0.3f)
                insights.Add("Visual learning preference detected - responds well to diagrams and spatial tasks");
                
            if (sessionMetrics["persistence_factor"] > 0.7f)
                insights.Add("High persistence shown when facing challenges");
                
            return insights;
        }
        
        private Dictionary<string, object> AnalyzeDecisionMaking()
        {
            return new Dictionary<string, object>
            {
                ["average_decision_time"] = decisionHistory.Values.Average(d => d.decisionTime),
                ["quick_decisions"] = decisionHistory.Values.Count(d => d.decisionTime < 2f),
                ["deliberate_decisions"] = decisionHistory.Values.Count(d => d.decisionTime > 5f)
            };
        }
        
        private Dictionary<string, object> AnalyzeMovement()
        {
            return new Dictionary<string, object>
            {
                ["movement_frequency"] = eventCounts.GetValueOrDefault("movement_behavior", 0),
                ["exploration_tendency"] = sessionMetrics.GetValueOrDefault("exploration_tendency", 0.5f),
                ["kinesthetic_preference"] = kinestheticWeight
            };
        }
        
        private Dictionary<string, object> AnalyzeCognitive()
        {
            return new Dictionary<string, object>
            {
                ["problem_solving_efficiency"] = sessionMetrics.GetValueOrDefault("puzzle_completion_rate", 0f),
                ["learning_speed"] = CalculateLearningSpeed(),
                ["focus_consistency"] = sessionMetrics.GetValueOrDefault("focus_level", 0.5f)
            };
        }
        
        private float CalculateLearningSpeed()
        {
            if (sessionMetrics["puzzles_attempted"] > 0)
            {
                return sessionMetrics["puzzles_completed"] / sessionMetrics["puzzles_attempted"];
            }
            return 0.5f;
        }
        
        private void SaveSessionData(DetailedLearningReport report)
        {
            if (debugMode)
            {
                Debug.Log($"Session data saved: {report.reportId}");
            }
        }
        
        private void AnalyzeUIInteraction(UIInteractionData interaction)
        {
            if (interaction.duration < 0.5f && interaction.duration > 0)
            {
                kinestheticWeight += 0.01f;
            }
            
            if (IsSystematicNavigation(interaction.elementId))
            {
                logicalMathematicalWeight += 0.01f;
            }
            
            NormalizeWeights();
        }
        
        private void AnalyzeEvent(AnalyticsEvent evt)
        {
            switch (evt.context)
            {
                case "exploration":
                    kinestheticWeight += 0.005f;
                    if (evt.additionalData.ContainsKey("is_systematic") && 
                        (bool)evt.additionalData["is_systematic"])
                    {
                        logicalMathematicalWeight += 0.01f;
                    }
                    break;
                    
                case "visual_focus":
                    visualSpatialWeight += 0.01f;
                    break;
                    
                case "text_interaction":
                    verbalLinguisticWeight += 0.01f;
                    break;
                    
                case "social_interaction":
                    interpersonalWeight += 0.01f;
                    break;
            }
            
            NormalizeWeights();
        }
        
        private void AnalyzeDecision(DecisionData decision)
        {
            if (decision.decisionTime < 2f)
            {
                kinestheticWeight += 0.01f;
            }
            else if (decision.decisionTime > 5f)
            {
                logicalMathematicalWeight += 0.01f;
                intrapersonalWeight += 0.005f;
            }
            
            NormalizeWeights();
        }
        
        private bool IsSystematicNavigation(string elementId)
        {
            var recentInteractions = uiInteractionHistory.Values
                .SelectMany(list => list)
                .OrderByDescending(i => i.timestamp)
                .Take(10)
                .ToList();
                
            return recentInteractions.Count >= 3 && 
                   IsSequential(recentInteractions.Select(i => i.elementId).ToList());
        }
        
        private bool IsSequential(List<string> elements)
        {
            for (int i = 1; i < elements.Count; i++)
            {
                if (string.Compare(elements[i], elements[i-1]) < 0)
                    return false;
            }
            return true;
        }
        
        private void NormalizeWeights()
        {
            float totalWeight = visualSpatialWeight + verbalLinguisticWeight + 
                              logicalMathematicalWeight + kinestheticWeight + 
                              musicalWeight + interpersonalWeight + 
                              intrapersonalWeight + naturalistWeight;
            
            if (totalWeight > 0)
            {
                visualSpatialWeight /= totalWeight;
                verbalLinguisticWeight /= totalWeight;
                logicalMathematicalWeight /= totalWeight;
                kinestheticWeight /= totalWeight;
                musicalWeight /= totalWeight;
                interpersonalWeight /= totalWeight;
                intrapersonalWeight /= totalWeight;
                naturalistWeight /= totalWeight;
            }
        }
        
        private IEnumerator AnalyticsUpdateLoop()
        {
            while (enableAnalytics)
            {
                yield return new WaitForSeconds(dataCollectionInterval);
                
                UpdateRealTimeMetrics();
                
                var profile = GetCurrentProfile();
                OnProfileUpdated?.Invoke(profile);
                
                if (Time.time - sessionStartTime > 60f)
                {
                    GenerateInsights();
                }
            }
        }
        
        private void UpdateRealTimeMetrics()
        {
            currentRealTimeMetrics.engagementLevel = sessionMetrics.GetValueOrDefault("engagement_level", 0.5f);
            currentRealTimeMetrics.frustrationLevel = sessionMetrics.GetValueOrDefault("frustration_level", 0f);
            currentRealTimeMetrics.confidenceLevel = sessionMetrics.GetValueOrDefault("confidence_level", 0.5f);
            currentRealTimeMetrics.curiosityLevel = sessionMetrics.GetValueOrDefault("curiosity_level", 0.5f);
            currentRealTimeMetrics.focusLevel = sessionMetrics.GetValueOrDefault("focus_level", 0.5f);
            currentRealTimeMetrics.timestamp = Time.time;
            
            OnRealTimeMetricsUpdated?.Invoke(currentRealTimeMetrics);
        }
        
        private void GenerateInsights()
        {
            var insight = new LearningInsight
            {
                timestamp = DateTime.Now,
                dominantStyle = GetDominantStyle(),
                confidence = CalculateConfidence(),
                recommendations = GenerateRecommendations(),
                summary = GenerateSessionInsight()
            };
            
            OnInsightGenerated?.Invoke(insight);
        }
        
        private string GetDominantStyle()
        {
            float maxWeight = Mathf.Max(visualSpatialWeight, verbalLinguisticWeight,
                logicalMathematicalWeight, kinestheticWeight, musicalWeight,
                interpersonalWeight, intrapersonalWeight, naturalistWeight);
                
            if (maxWeight == visualSpatialWeight) return "Visual-Spatial";
            if (maxWeight == verbalLinguisticWeight) return "Verbal-Linguistic";
            if (maxWeight == logicalMathematicalWeight) return "Logical-Mathematical";
            if (maxWeight == kinestheticWeight) return "Kinesthetic";
            if (maxWeight == musicalWeight) return "Musical";
            if (maxWeight == interpersonalWeight) return "Interpersonal";
            if (maxWeight == intrapersonalWeight) return "Intrapersonal";
            return "Naturalist";
        }
        
        private float CalculateConfidence()
        {
            int totalEvents = eventHistory.Count;
            return Mathf.Clamp01(totalEvents / 100f);
        }
        
        private List<string> GenerateRecommendations()
        {
            var recommendations = new List<string>();
            string dominant = GetDominantStyle();
            
            switch (dominant)
            {
                case "Visual-Spatial":
                    recommendations.Add("Use visual diagrams and maps to enhance learning");
                    recommendations.Add("Color-code information for better retention");
                    break;
                case "Kinesthetic":
                    recommendations.Add("Incorporate hands-on activities and movement");
                    recommendations.Add("Take frequent breaks for physical activity");
                    break;
                case "Logical-Mathematical":
                    recommendations.Add("Present information in logical sequences");
                    recommendations.Add("Use puzzles and problem-solving activities");
                    break;
                case "Verbal-Linguistic":
                    recommendations.Add("Use word games and storytelling");
                    recommendations.Add("Encourage reading and writing activities");
                    break;
                case "Interpersonal":
                    recommendations.Add("Include group activities and discussions");
                    recommendations.Add("Use collaborative learning approaches");
                    break;
                case "Intrapersonal":
                    recommendations.Add("Provide time for reflection and self-paced learning");
                    recommendations.Add("Use journaling and personal goal-setting");
                    break;
                case "Musical":
                    recommendations.Add("Incorporate rhythm and music into learning");
                    recommendations.Add("Use songs and rhymes to remember information");
                    break;
                case "Naturalist":
                    recommendations.Add("Connect learning to nature and patterns");
                    recommendations.Add("Use categorization and classification activities");
                    break;
            }
            
            return recommendations;
        }
        
        #endregion
    }
    
    // Supporting data structures
    [Serializable]
    public class AnalyticsEvent
    {
        public string eventType;
        public string description;
        public string context;
        public float timestamp;
        public Dictionary<string, object> additionalData;
    }
    
    [Serializable]
    public class UIInteractionData
    {
        public string elementId;
        public string interactionType;
        public float timestamp;
        public float duration;
        public float sessionTime;
    }
    
    [Serializable]
    public class DecisionData
    {
        public string decisionId;
        public string chosenOption;
        public float decisionTime;
        public float timestamp;
        public List<string> availableOptions;
    }
    
    [Serializable]
    public class TimeStampedData
    {
        public float timestamp;
        public Dictionary<string, float> metrics;
    }
    
    [Serializable]
    public class LearningStyleProfile
    {
        public float visualSpatial;
        public float verbalLinguistic;
        public float logicalMathematical;
        public float kinesthetic;
        public float musical;
        public float interpersonal;
        public float intrapersonal;
        public float naturalist;
        public DateTime lastUpdated;
        
        public List<string> dominantLearningStyles;
        public Dictionary<string, float> learningStyleStrengths;
        
        public string GetDominantStyle()
        {
            float max = Mathf.Max(visualSpatial, verbalLinguistic, logicalMathematical,
                kinesthetic, musical, interpersonal, intrapersonal, naturalist);
                
            if (max == visualSpatial) return "Visual-Spatial";
            if (max == verbalLinguistic) return "Verbal-Linguistic";
            if (max == logicalMathematical) return "Logical-Mathematical";
            if (max == kinesthetic) return "Kinesthetic";
            if (max == musical) return "Musical";
            if (max == interpersonal) return "Interpersonal";
            if (max == intrapersonal) return "Intrapersonal";
            return "Naturalist";
        }
    }
    
    [Serializable]
    public class LearningInsight
    {
        public DateTime timestamp;
        public string dominantStyle;
        public float confidence;
        public List<string> recommendations;
        public Dictionary<string, float> styleBreakdown;
        public string summary;
    }
    
    [Serializable]
    public class DetailedLearningReport
    {
        public string reportId;
        public DateTime generatedDate;
        public LearningStyleProfile profile;
        public Dictionary<string, float> behavioralMetrics;
        public List<string> keyInsights;
        public List<string> recommendations;
        public float sessionDuration;
        public Dictionary<string, object> decisionMakingAnalysis;
        public Dictionary<string, object> movementAnalysis;
        public Dictionary<string, object> cognitiveAnalysis;
    }
    
    [Serializable]
    public class SessionMetrics : Dictionary<string, float>
    {
        // Type alias for Dictionary<string, float>
    }
}