using System.Collections.Generic;
using UnityEngine;

namespace MareaBaja.Gameplay
{
    /// <summary>Shows the rain: drops around the player, wet ground and open umbrellas.</summary>
    public sealed class RainView : MonoBehaviour
    {
        const float DropsPerSecond = 900f;
        const float Height = 11f;
        const float WetSmoothness = 0.86f;
        const float DrySeconds = 25f;

        [SerializeField] TownDirectory town;
        [SerializeField] Transform viewer;
        [SerializeField] ParticleSystem drops;
        [SerializeField] Renderer[] ground;
        [SerializeField] GameObject[] umbrellas;

        static readonly int Smoothness = Shader.PropertyToID("_Smoothness");
        static readonly int BaseColor = Shader.PropertyToID("_BaseColor");

        readonly List<(Material material, float smoothness, Color color)> surfaces = new List<(Material, float, Color)>();
        float wetness;
        float shownWetness = -1f;

        public void Configure(TownDirectory directory, Transform camera, ParticleSystem rain, Renderer[] wetGround, GameObject[] covers)
        {
            town = directory;
            viewer = camera;
            drops = rain;
            ground = wetGround;
            umbrellas = covers;
        }

        void Awake()
        {
            // Copies, so playing does not change the assets.
            var copies = new Dictionary<Material, Material>();
            foreach (var surface in ground)
            {
                var original = surface.sharedMaterial;
                if (!copies.TryGetValue(original, out var copy))
                {
                    copy = new Material(original);
                    copies.Add(original, copy);
                    surfaces.Add((copy, original.GetFloat(Smoothness), original.GetColor(BaseColor)));
                }
                surface.sharedMaterial = copy;
            }
        }

        void OnDestroy()
        {
            foreach (var surface in surfaces) Destroy(surface.material);
        }

        void LateUpdate()
        {
            float rain = town.Rain;
            drops.transform.position = viewer.position + Vector3.up * Height;
            var emission = drops.emission;
            emission.rateOverTime = DropsPerSecond * rain;

            bool cover = rain > 0.25f;
            foreach (var umbrella in umbrellas)
            {
                if (umbrella.activeSelf != cover) umbrella.SetActive(cover);
            }

            wetness = rain > wetness ? rain : Mathf.MoveTowards(wetness, rain, Time.deltaTime / DrySeconds);
            if (Mathf.Abs(wetness - shownWetness) < 0.01f) return;
            shownWetness = wetness;
            foreach (var (material, smoothness, color) in surfaces)
            {
                material.SetFloat(Smoothness, Mathf.Lerp(smoothness, WetSmoothness, wetness));
                var wetColor = color * 0.62f;
                wetColor.a = color.a;
                material.SetColor(BaseColor, Color.Lerp(color, wetColor, wetness));
            }
        }
    }
}
