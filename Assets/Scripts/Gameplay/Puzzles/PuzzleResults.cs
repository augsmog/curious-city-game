using System;
using System.Collections.Generic;
using UnityEngine;

namespace CuriousCityAutomated.Gameplay.Puzzles  // ← CORRECT NAMESPACE
{
    [Serializable]
    public class PuzzleResults
    {
        public string puzzleType;
        public bool wasSolved;
        public float completionTime;
        public int hintsUsed;
        public int attempts;
        public int mistakesMade;  // ← ADD THIS FIELD
        public string solutionPath;
    
        public List<string> learningStyleTags;
        public Dictionary<string, float> interactionMetrics;
        
        public PuzzleResults()
        {
            learningStyleTags = new List<string>();
            interactionMetrics = new Dictionary<string, float>();
        }
    }
}