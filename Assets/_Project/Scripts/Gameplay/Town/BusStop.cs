using MareaBaja.Core;
using System.Linq;
using UnityEngine;

namespace MareaBaja.Gameplay
{
    /// <summary>Cheap and quick way to cross the town during the day.</summary>
    public sealed class BusStop : MonoBehaviour, IInteractable
    {
        public const int Fare = 2;
        public const float TripMinutes = 10f;

        [SerializeField] string stopName;
        [SerializeField] BusStop[] line;

        public string StopName => stopName;
        public string Prompt { get; private set; } = string.Empty;

        public void Configure(string label, BusStop[] stops)
        {
            stopName = label;
            line = stops;
        }

        public bool CanInteract(Interactor interactor)
        {
            bool closed = interactor.Law.Town.IsCurfew;
            bool wanted = interactor.Law.Officers.Any(officer => officer.IsPursuing);
            Prompt = closed ? Words.Of("No hay bus hasta las 5:00") : wanted ? Words.Of("El chofer no quiere problemas con la policía") : Words.Of("Tomar el bus");
            return !closed && !wanted;
        }

        public void Interact(Interactor interactor)
        {
            var trip = new SimpleDialogue(Words.Say($"Parada {Words.Of(stopName)}"), interactor.Input);
            bool affordable = interactor.Wallet.Wallet.Cash >= Fare;
            var answers = line.Where(stop => stop != this)
                .Select(stop => new DialogueOption($"{Words.Of(stop.stopName)} (${Fare})", affordable, () => Travel(stop, interactor)))
                .Append(trip.Close(Words.Of("Mejor camino")));
            trip.Say(Words.Of("¿A dónde vamos?"), answers.ToArray());
            interactor.Input.OpenModal(trip);
        }

        static void Travel(BusStop stop, Interactor passenger)
        {
            if (!passenger.Wallet.Wallet.TrySpend(Fare)) return;
            passenger.Input.CloseModal();
            TownAudio.Play(Sound.Bus, 0.8f);
            var target = stop.transform;
            passenger.Input.Motor.Teleport(target.position + target.forward * 1.2f + Vector3.up * 0.05f, target.eulerAngles.y);
            passenger.Law.Town.Clock.Advance(TripMinutes);
        }
    }
}
