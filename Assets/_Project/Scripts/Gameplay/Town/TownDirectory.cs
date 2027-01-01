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

        float? stagedHour, stagedRain;

        public GameClock Clock => clock.Clock;
        public Transform Player => player;
        public bool IsCurfew => LawRules.IsCurfew(Clock.Hour);
        public float Rain => stagedRain ?? WeatherRules.RainAt(Clock.TotalMinutes);

        /// <summary>Hour that the sky shows. A cinematic can have another one than the clock.</summary>
        public float SkyHour => stagedHour ?? Clock.Hour;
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

        /// <summary>Changes the light and the weather without moving the time. Null goes back to the real ones.</summary>
        public void StageSky(float? hour, float? rain)
        {
            stagedHour = hour;
            stagedRain = rain;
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
