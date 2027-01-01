using UnityEngine;

namespace MareaBaja.Gameplay
{
    /// <summary>Moves the sun with the clock and turns the street lamps on at night.</summary>
    public sealed class DayLight : MonoBehaviour
    {
        const float Sunrise = 5.5f;
        const float Sunset = 18.5f;

        [SerializeField] TownClock clock;
        [SerializeField] Light sun;
        [SerializeField] Light moon;
        [SerializeField] Light[] lamps;

        static readonly Color Noon = new Color(1f, 0.95f, 0.84f);
        static readonly Color Dusk = new Color(1f, 0.58f, 0.34f);

        public void Configure(TownClock townClock, Light sunLight, Light moonLight, Light[] streetLamps)
        {
            clock = townClock;
            sun = sunLight;
            moon = moonLight;
            lamps = streetLamps;
        }

        void Update() => Apply(clock.Clock.Hour);

        public void Apply(float hour)
        {
            float progress = Mathf.InverseLerp(Sunrise, Sunset, hour);
            bool isDay = hour > Sunrise && hour < Sunset;
            float height = isDay ? Mathf.Sin(progress * Mathf.PI) : 0f;
            float strength = Mathf.Clamp01(height * 2.2f);

            sun.transform.rotation = Quaternion.Euler(isDay ? Mathf.Lerp(3f, 177f, progress) : -12f, -50f, 0f);
            sun.intensity = 1.6f * strength;
            sun.color = Color.Lerp(Dusk, Noon, Mathf.Clamp01(height * 1.6f));
            sun.enabled = isDay;
            moon.enabled = !isDay;

            RenderSettings.ambientSkyColor = Color.Lerp(new Color(0.13f, 0.18f, 0.32f), new Color(0.52f, 0.66f, 0.78f), strength);
            RenderSettings.ambientEquatorColor = Color.Lerp(new Color(0.12f, 0.15f, 0.25f), new Color(0.50f, 0.50f, 0.47f), strength);
            RenderSettings.ambientGroundColor = Color.Lerp(new Color(0.07f, 0.08f, 0.13f), new Color(0.30f, 0.26f, 0.22f), strength);

            bool lampsOn = hour > 17.8f || hour < 6.2f;
            foreach (var lamp in lamps) lamp.enabled = lampsOn;
        }
    }
}
