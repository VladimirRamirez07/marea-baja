using System.Collections.Generic;
using System.Linq;
using MareaBaja.Core;
using UnityEngine;
using UnityEngine.AI;

namespace MareaBaja.Gameplay
{
    /// <summary>A spot of the neighborhood where people spend time. Everybody gets a piece of ground of their own, so they do not pile up.</summary>
    public sealed class Place : MonoBehaviour
    {
        public const float Spacing = 2.3f;
        const float Radius = 10f;
        const int Choices = 4;
        const float MaxLoneliness = 6f;

        [SerializeField] string id;
        [SerializeField] string label;
        [SerializeField, Tooltip("People disappear inside when they arrive.")] bool indoors;

        static readonly List<Place> Open = new List<Place>();

        List<Vector3> spots;
        readonly Dictionary<Object, Vector3> taken = new Dictionary<Object, Vector3>();

        public string Id => id;
        public string Label => Words.Of(label);
        public bool IsIndoors => indoors;
        public IReadOnlyList<Vector3> Spots => spots ??= FindSpots();

        void OnEnable() => Open.Add(this);

        void OnDisable() => Open.Remove(this);

        public void Configure(string placeId, string placeLabel, bool isIndoors)
        {
            id = placeId;
            label = placeLabel;
            indoors = isIndoors;
        }

        /// <summary>A free spot, better far from the others, also from the ones of the places next door. Asking again gives a different one.</summary>
        public Vector3 Take(Object who)
        {
            if (indoors) return Spots[0];
            taken.TryGetValue(who, out var old);
            bool moves = taken.Remove(who);
            var others = Open.Where(place => !place.indoors).SelectMany(place => place.taken.Values).ToArray();
            float Loneliness(Vector3 spot) => others.Length == 0 ? MaxLoneliness : Mathf.Min(MaxLoneliness, others.Min(other => Vector3.Distance(other, spot)));
            var free = Spots.Where(spot => (!moves || spot != old) && Loneliness(spot) >= Spacing - 0.01f).OrderBy(_ => Random.value).Take(Choices).ToArray();
            var chosen = free.Length > 0 ? free.OrderByDescending(Loneliness).First() : moves ? old : Spots.OrderByDescending(Loneliness).First();
            taken[who] = chosen;
            return chosen;
        }

        public void Leave(Object who) => taken.Remove(who);

        /// <summary>Ground around the place where a person can stand: not in the street and without walls in between.</summary>
        List<Vector3> FindSpots()
        {
            var found = new List<Vector3>();
            var center = NavMesh.SamplePosition(transform.position, out var start, 2f, NavMesh.AllAreas) ? start.position : transform.position;
            if (indoors)
            {
                found.Add(center);
                return found;
            }
            const int standing = NavMesh.AllAreas & ~(1 << Streets.Road) & ~(1 << Streets.Crossing);
            var path = new NavMeshPath();
            for (int i = 0; i < 170; i++)
            {
                float distance = Radius * Mathf.Sqrt(i / 170f);
                var target = center + Quaternion.Euler(0f, i * 137.5f, 0f) * Vector3.forward * distance;
                if (!NavMesh.SamplePosition(target, out var hit, 0.5f, standing)) continue;
                if (found.Exists(other => (other - hit.position).sqrMagnitude < Spacing * Spacing)) continue;
                // Nobody stands with the nose against a wall or on the very edge of the sidewalk.
                if (NavMesh.FindClosestEdge(hit.position, out var edge, NavMesh.AllAreas) && edge.distance < 0.15f) continue;
                if (!NavMesh.CalculatePath(center, hit.position, NavMesh.AllAreas, path) || path.status != NavMeshPathStatus.PathComplete) continue;
                float walk = 0f;
                for (int k = 1; k < path.corners.Length; k++) walk += Vector3.Distance(path.corners[k - 1], path.corners[k]);
                if (walk > distance * 1.5f + 1.5f) continue;
                found.Add(hit.position);
            }
            if (found.Count == 0) found.Add(center);
            return found;
        }
    }
}
