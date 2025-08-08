using UnityEngine;
using CuriousCityAutomated.Characters;  // For FirstPersonController

namespace CuriousCityAutomated.Gameplay.Interactions
{
    public interface IInteractable
    {
        void Interact(FirstPersonController player);
        string GetInteractionPrompt();
        string GetInteractionType();
        bool CanInteract();
    }
}