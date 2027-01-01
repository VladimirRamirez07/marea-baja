using MareaBaja.Core;
using UnityEngine;

namespace MareaBaja.Gameplay
{
    /// <summary>Skips the night, or the rest of the day for those who prefer to work after dark.</summary>
    public sealed class Bed : MonoBehaviour, IInteractable
    {
        const float WakeUpHour = 7f;
        const float EarliestBedtime = 20f;
        const float EarliestNap = 8f;
        const float Dusk = 18.5f;

        [SerializeField] TownDirectory town;

        public string Prompt => IsBedtime ? Words.Of("Dormir hasta las 7:00") : IsNapTime ? Words.Of("Descansar hasta que anochezca (18:30)") : Words.Of("Podrás dormir desde las 20:00");

        bool IsBedtime => town.Clock.Hour >= EarliestBedtime || town.Clock.Hour < WakeUpHour - 1f;
        bool IsNapTime => town.Clock.Hour >= EarliestNap && town.Clock.Hour < Dusk - 0.5f;

        public bool CanInteract(Interactor interactor) => IsBedtime || IsNapTime;

        public void Interact(Interactor interactor)
        {
            bool nap = !IsBedtime;
            TownAudio.Play(nap ? Sound.Sleep : Sound.Morning, 0.7f);
            town.SkipTime(town.Clock.MinutesUntil(nap ? Dusk : WakeUpHour));
            interactor.Messages.Post(nap ? Words.Of("Ya anocheció") : Words.Say($"Día {town.Clock.Day}"));
        }
    }
}
