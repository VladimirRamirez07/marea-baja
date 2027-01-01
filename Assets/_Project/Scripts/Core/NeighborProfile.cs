using System;
using UnityEngine;

namespace MareaBaja.Core
{
    [Serializable]
    public struct RoutineStop
    {
        [Range(0, 23)] public int hour;
        public string placeId;
    }

    /// <summary>Everything that makes a neighbor who they are: tastes, daily routine and way of talking.</summary>
    [CreateAssetMenu(menuName = "Marea Baja/Neighbor", fileName = "Neighbor")]
    public sealed class NeighborProfile : ScriptableObject
    {
        public string displayName = "Vecino";
        public ItemDefinition likedAdditive;
        [Min(1)] public int basePrice = 12;
        public bool knownFromStart;
        public NeighborProfile introduces;

        [Tooltip("Sorted by hour. Before the first stop, the last one of the previous day applies.")]
        public RoutineStop[] routine = Array.Empty<RoutineStop>();

        [TextArea] public string strangerLine = "¿Te conozco?";
        [TextArea] public string greeting = "¿Qué hay?";
        [TextArea] public string friendGreeting = "¡Mi gente!";
        [TextArea] public string[] smallTalk = Array.Empty<string>();

        public string PlaceAt(float hour)
        {
            if (routine.Length == 0) return string.Empty;

            string place = routine[routine.Length - 1].placeId;
            foreach (var stop in routine)
            {
                if (hour < stop.hour) break;
                place = stop.placeId;
            }
            return place;
        }
    }
}
