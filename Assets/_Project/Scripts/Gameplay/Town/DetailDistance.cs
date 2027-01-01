using UnityEngine;

namespace MareaBaja.Gameplay
{
    /// <summary>Stops drawing small things that are far away. Big shapes stay visible across the river.</summary>
    [RequireComponent(typeof(Camera))]
    public sealed class DetailDistance : MonoBehaviour
    {
        public const int SmallLayer = 11;
        public const int MediumLayer = 12;

        const float SmallDistance = 65f;
        const float MediumDistance = 110f;

        void Awake()
        {
            var distances = new float[32];
            distances[SmallLayer] = SmallDistance;
            distances[MediumLayer] = MediumDistance;
            var view = GetComponent<Camera>();
            view.layerCullDistances = distances;
            view.layerCullSpherical = true;
        }
    }
}
