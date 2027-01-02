using UnityEngine;

namespace MareaBaja.Gameplay
{
    /// <summary>Stops drawing small things that are far away. Big shapes stay visible across the river.</summary>
    [RequireComponent(typeof(Camera))]
    public sealed class DetailDistance : MonoBehaviour
    {
        public const int SmallLayer = 11;
        public const int MediumLayer = 12;
        public const int TinyLayer = 13;

        const float TinyDistance = 22f;
        const float SmallDistance = 65f;
        const float MediumDistance = 110f;

        // On a small screen far things are only a few dots.
        const float PhoneShare = 0.6f;
        const float PhoneView = 210f;

        void Awake()
        {
            float share = Application.isMobilePlatform ? PhoneShare : 1f;
            var distances = new float[32];
            distances[TinyLayer] = TinyDistance * share;
            distances[SmallLayer] = SmallDistance * share;
            distances[MediumLayer] = MediumDistance * share;
            var view = GetComponent<Camera>();
            view.layerCullDistances = distances;
            if (Application.isMobilePlatform) view.farClipPlane = PhoneView;
        }
    }
}
