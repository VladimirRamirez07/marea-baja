using MareaBaja.Core;
using UnityEngine;

namespace MareaBaja.Gameplay
{
    /// <summary>A neighbor's front door. At night it is the only way to sell, at a better price.</summary>
    public sealed class HomeDoor : MonoBehaviour, IInteractable
    {
        [SerializeField] Customer resident;

        string prompt = string.Empty;

        public Customer Resident => resident;
        public string Prompt => prompt;

        public void Configure(Customer owner) => resident = owner;

        public bool CanInteract(Interactor interactor)
        {
            if (!resident.Relationship.IsKnown)
            {
                prompt = Words.Of("No conoces a quien vive aquí");
                return false;
            }
            prompt = resident.IsIndoors ? Words.Say($"Tocar la puerta de {resident.Profile.displayName}") : Words.Say($"{resident.Profile.displayName} no está en casa");
            return resident.IsIndoors;
        }

        public void Interact(Interactor interactor)
        {
            resident.AnswerDoor();
            resident.Interact(interactor);
        }
    }
}
