using UnityEngine;
using UnityEngine.AI;

namespace MareaBaja.Gameplay
{
    /// <summary>Kinds of ground for people on foot. They prefer sidewalks and cross where the street is painted.</summary>
    public static class Streets
    {
        // Where two kinds of ground touch, Unity keeps the highest number. The road has sand below, so it must win.
        public const int Rough = 3;
        public const int Crossing = 4;
        public const int Road = 5;

        const float RoadCost = 6f;
        const float RoughCost = 1.8f;

        /// <summary>Everything except the middle of the street.</summary>
        public const int SafeMask = NavMesh.AllAreas & ~(1 << Road);

        /// <summary>
        /// A calm person takes care of the traffic. Somebody who runs takes the shortest way.
        /// The costs go with every destination because Unity forgets them after a Warp or when the agent is made again.
        /// </summary>
        public static void Go(NavMeshAgent agent, Vector3 target, bool calm)
        {
            agent.SetAreaCost(Road, calm ? RoadCost : 1f);
            agent.SetAreaCost(Rough, calm ? RoughCost : 1f);
            agent.SetDestination(target);
        }
    }
}
