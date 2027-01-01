using System.Collections.Generic;
using MareaBaja.Core;
using UnityEngine;

namespace MareaBaja.Gameplay
{
    /// <summary>Who lives in the neighborhood and where things are.</summary>
    [DefaultExecutionOrder(-150)]
    public sealed class TownDirectory : MonoBehaviour
    {
        [SerializeField] TownClock clock;
        [SerializeField] Transform player;
        [SerializeField] PlayerMessages messages;
        [SerializeField] Place[] places;
        [SerializeField] Customer[] neighbors;

        public GameClock Clock => clock.Clock;
        public Transform Player => player;
        public bool IsCurfew => LawRules.IsCurfew(Clock.Hour);
        public float Rain => WeatherRules.RainAt(Clock.TotalMinutes);
        public bool IsRaining => Rain > 0.25f;
        public PlayerMessages Messages => messages;
        public IReadOnlyList<Customer> Neighbors => neighbors;

        public void Configure(TownClock townClock, Transform playerBody, PlayerMessages playerMessages, Place[] allPlaces, Customer[] allNeighbors)
        {
            clock = townClock;
            player = playerBody;
            messages = playerMessages;
            places = allPlaces;
            neighbors = allNeighbors;
        }

        public Place FindPlace(string id) => System.Array.Find(places, place => place.Id == id);

        public Customer Find(NeighborProfile profile) => System.Array.Find(neighbors, neighbor => neighbor.Profile == profile);

        /// <summary>Jumps ahead, for example while sleeping. Neighbors appear where they should be by then.</summary>
        public void SkipTime(double minutes)
        {
            Clock.Advance(minutes);
            foreach (var neighbor in neighbors) neighbor.CatchUpWithRoutine();
        }
    }
}
