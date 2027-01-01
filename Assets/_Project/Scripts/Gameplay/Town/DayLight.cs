using UnityEngine;

namespace MareaBaja.Gameplay
{
    /// <summary>Moves the sun with the clock and turns the street lamps on at night.</summary>
    public sealed class DayLight : MonoBehaviour
    {
        const float Sunrise = 5.5f;
        const float Sunset = 18.5f;

        const float LampDistance = 46f;

        [SerializeField] TownDirectory town;
        [SerializeField, Tooltip("Lamps far from here stay off to save work.")] Transform viewer;
        [SerializeField] Light sun;
        [SerializeField] Light moon;
        [SerializeField] Light[] lamps;
        [SerializeField] Material sky;

        static readonly int TopColor = Shader.PropertyToID("_TopColor");
        static readonly int HorizonColor = Shader.PropertyToID("_HorizonColor");
        static readonly int GroundColor = Shader.PropertyToID("_GroundColor");
        static readonly int DiscColor = Shader.PropertyToID("_DiscColor");
        static readonly int DiscDirection = Shader.PropertyToID("_DiscDirection");
        static readonly int DiscSize = Shader.PropertyToID("_DiscSize");
        static readonly int Stars = Shader.PropertyToID("_Stars");

        Material runtimeSky;

        static readonly Color Noon = new Color(1f, 0.95f, 0.84f);
        static readonly Color Dusk = new Color(1f, 0.58f, 0.34f);

        public void Configure(TownDirectory directory, Transform camera, Light sunLight, Light moonLight, Light[] streetLamps, Material skyMaterial)
        {
            town = directory;
            viewer = camera;
            sun = sunLight;
            moon = moonLight;
            lamps = streetLamps;
            sky = skyMaterial;
        }

        void Awake()
        {
            // A copy, so playing does not change the asset.
            runtimeSky = new Material(sky);
            RenderSettings.skybox = runtimeSky;
        }

        void OnDestroy() => Destroy(runtimeSky);

        void Update() => Apply(town.Clock.Hour, town.Rain);

        public void Apply(float hour, float rain)
        {
            float progress = Mathf.InverseLerp(Sunrise, Sunset, hour);
            bool isDay = hour > Sunrise && hour < Sunset;
            float height = isDay ? Mathf.Sin(progress * Mathf.PI) : 0f;
            float strength = Mathf.Clamp01(height * 2.2f);

            sun.transform.rotation = Quaternion.Euler(isDay ? Mathf.Lerp(3f, 177f, progress) : -12f, -50f, 0f);
            sun.intensity = 1.6f * strength * (1f - 0.82f * rain);
            sun.color = Color.Lerp(Dusk, Noon, Mathf.Clamp01(height * 1.6f));
            sun.enabled = isDay;
            moon.enabled = !isDay;

            RenderSettings.ambientSkyColor = Color.Lerp(new Color(0.13f, 0.18f, 0.32f), new Color(0.52f, 0.66f, 0.78f), strength);
            RenderSettings.ambientEquatorColor = Color.Lerp(new Color(0.12f, 0.15f, 0.25f), new Color(0.50f, 0.50f, 0.47f), strength);
            RenderSettings.ambientGroundColor = Color.Lerp(new Color(0.07f, 0.08f, 0.13f), new Color(0.30f, 0.26f, 0.22f), strength);

            RenderSettings.reflectionIntensity = Mathf.Lerp(0.12f, 1f - 0.3f * rain, strength);

            ApplySky(runtimeSky != null ? runtimeSky : sky, isDay, strength, Mathf.Clamp01(height * 1.6f), rain);

            bool lampsOn = hour > 17.8f || hour < 6.2f || rain > 0.5f;
            foreach (var lamp in lamps)
            {
                lamp.enabled = lampsOn && (viewer == null || (lamp.transform.position - viewer.position).sqrMagnitude < LampDistance * LampDistance);
            }
        }

        void ApplySky(Material target, bool isDay, float strength, float noon, float rain)
        {
            var dayHorizon = Color.Lerp(new Color(1f, 0.56f, 0.34f), new Color(0.78f, 0.90f, 0.95f), noon);
            var horizon = Color.Lerp(new Color(0.10f, 0.15f, 0.28f), dayHorizon, strength);
            var top = Color.Lerp(new Color(0.02f, 0.03f, 0.10f), new Color(0.22f, 0.47f, 0.80f), strength);
            horizon = Color.Lerp(horizon, Color.Lerp(new Color(0.07f, 0.09f, 0.14f), new Color(0.56f, 0.62f, 0.66f), strength), rain);
            top = Color.Lerp(top, horizon * 0.72f, rain);
            RenderSettings.fogColor = horizon;
            RenderSettings.fogStartDistance = Mathf.Lerp(70f, 8f, rain);
            RenderSettings.fogEndDistance = Mathf.Lerp(320f, 110f, rain);
            target.SetColor(TopColor, top);
            target.SetColor(HorizonColor, horizon);
            target.SetColor(GroundColor, horizon * 0.75f);
            var disc = isDay ? Color.Lerp(new Color(1f, 0.62f, 0.34f), new Color(1f, 0.97f, 0.86f), noon) : new Color(0.86f, 0.90f, 1f);
            target.SetColor(DiscColor, Color.Lerp(disc, horizon, rain));
            target.SetVector(DiscDirection, isDay ? -sun.transform.forward : -moon.transform.forward);
            target.SetFloat(DiscSize, isDay ? 0.045f : 0.035f);
            target.SetFloat(Stars, (1f - strength) * (1f - rain));
        }
    }
}
