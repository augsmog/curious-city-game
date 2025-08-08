// PuzzleTrackingExtensions.cs
using UnityEngine;
using UnityEngine.UI;
using CuriousCityAutomated.Core;

namespace CuriousCityAutomated.Extensions
{
    /// <summary>
    /// Extension methods to add tracking to existing puzzle components
    /// </summary>
    public static class PuzzleTrackingExtensions
    {
        /// <summary>
        /// Adds hint tracking to a button
        /// </summary>
        public static void AddHintTracking(this Button hintButton)
        {
            var helper = Object.FindFirstObjectByType<MissionIntegrationHelper>();
            if (helper != null)
            {
                hintButton.onClick.AddListener(() => helper.OnHintUsed());
            }
        }

        /// <summary>
        /// Adds mistake tracking to puzzle interactions
        /// </summary>
        public static void TrackMistake(this MonoBehaviour puzzle)
        {
            var helper = Object.FindFirstObjectByType<MissionIntegrationHelper>();
            if (helper != null)
            {
                helper.OnPuzzleMistake();
            }
        }
    }
}