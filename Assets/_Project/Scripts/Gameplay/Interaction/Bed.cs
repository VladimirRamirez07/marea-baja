using UnityEngine;

namespace MareaBaja.Gameplay
{
    /// <summary>Skips the night.</summary>
    public sealed class Bed : MonoBehaviour, IInteractable
    {
        const float WakeUpHour = 7f;
        const float EarliestBedtime = 20f;

        [SerializeField] TownDirectory town;

        public string Prompt => IsBedtime ? "Dormir hasta las 7:00" : "Podrás dormir desde las 20:00";

        bool IsBedtime => town.Clock.Hour >= EarliestBedtime || town.Clock.Hour < WakeUpHour - 1f;

        public bool CanInteract(Interactor interactor) => IsBedtime;

        public void Interact(Interactor interactor)
        {
            town.SkipTime(town.Clock.MinutesUntil(WakeUpHour));
            interactor.Messages.Post($"Día {town.Clock.Day}");
        }
    }
}
