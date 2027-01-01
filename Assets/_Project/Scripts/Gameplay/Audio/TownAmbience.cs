using UnityEngine;

namespace MareaBaja.Gameplay
{
    /// <summary>The air of the town: sea, river, rain, birds, crickets and things that sound far away. Under a roof it is muffled.</summary>
    public sealed class TownAmbience : MonoBehaviour
    {
        const float SecondsPerRoofCheck = 0.25f;
        const float RoofDistance = 14f;
        const float RiverMiddle = 82f;
        const float OpenSound = 20000f;
        const float MuffledSound = 850f;

        [SerializeField] TownDirectory town;
        [SerializeField] Transform listener;
        [SerializeField] LayerMask roofs = ~0;

        AudioSource sea, river, rain, roof, wind, night, birds;
        AudioLowPassFilter[] filters;
        float checkAt, covered, indoors;
        float callAt, thunderAt;

        /// <summary>From 0, in the open, to 1, inside a building.</summary>
        public float Indoors => indoors;

        public void Configure(TownDirectory directory, Transform ears, LayerMask solid)
        {
            town = directory;
            listener = ears;
            roofs = solid;
        }

        void Start()
        {
            sea = TownAudio.Loop(Sound.Sea, transform, 0f);
            river = TownAudio.Loop(Sound.River, transform, 0f);
            rain = TownAudio.Loop(Sound.Rain, transform, 0f);
            roof = TownAudio.Loop(Sound.RainRoof, transform, 0f);
            wind = TownAudio.Loop(Sound.Wind, transform, 0f);
            night = TownAudio.Loop(Sound.Night, transform, 0f);
            birds = TownAudio.Loop(Sound.Birds, transform, 0f);
            enabled = sea != null;
            if (!enabled) return;
            filters = System.Array.ConvertAll(new[] { sea, river, rain, wind, night, birds }, source => source.gameObject.AddComponent<AudioLowPassFilter>());
            callAt = Time.time + 8f;
            thunderAt = Time.time + 6f;
        }

        void Update()
        {
            var ears = listener.position;
            if (Time.time >= checkAt)
            {
                checkAt = Time.time + SecondsPerRoofCheck;
                covered = CoverAt(ears);
            }
            indoors = Mathf.MoveTowards(indoors, covered, Time.deltaTime * 2.5f);

            float hour = town.Clock.Hour, pouring = town.Rain, outside = 1f - 0.62f * indoors;
            float day = Mathf.Clamp01(Mathf.Min(hour - 5f, 18.6f - hour));
            sea.volume = 0.5f * outside * SeaAt(ears);
            river.volume = 0.42f * outside * Mathf.InverseLerp(52f, 14f, Mathf.Abs(ears.x - RiverMiddle));
            rain.volume = 0.5f * pouring * outside;
            roof.volume = 0.5f * pouring * indoors;
            wind.volume = (0.13f + 0.2f * pouring) * outside;
            night.volume = 0.34f * (1f - day) * (1f - pouring) * outside;
            birds.volume = 0.26f * day * (1f - pouring) * outside;

            float cut = Mathf.Lerp(OpenSound, MuffledSound, Mathf.Sqrt(indoors));
            foreach (var filter in filters) filter.cutoffFrequency = cut;

            FarAway(ears, hour, day, pouring);
        }

        /// <summary>The sea is north of both towns.</summary>
        static float SeaAt(Vector3 position)
        {
            float shore = position.x > RiverMiddle ? 50f : 44f;
            float near = Mathf.InverseLerp(-45f, shore, position.z);
            return 0.06f + 0.94f * near * near;
        }

        float CoverAt(Vector3 ears)
        {
            int hits = Blocks(ears, Vector3.up) ? 2 : 0;
            for (int i = 0; i < 4; i++)
            {
                if (Blocks(ears, Quaternion.Euler(-35f, 45f + i * 90f, 0f) * Vector3.forward)) hits++;
            }
            return Mathf.InverseLerp(2.5f, 6f, hits);
        }

        bool Blocks(Vector3 from, Vector3 direction) => Physics.Raycast(from, direction, RoofDistance, roofs, QueryTriggerInteraction.Ignore);

        void FarAway(Vector3 ears, float hour, float day, float pouring)
        {
            if (pouring > 0.6f && Time.time >= thunderAt)
            {
                thunderAt = Time.time + Random.Range(18f, 50f);
                TownAudio.Play(Sound.Thunder, Random.Range(0.3f, 0.75f) * (1f - 0.5f * indoors), Random.Range(0.85f, 1.1f));
            }
            if (Time.time < callAt) return;
            callAt = Time.time + Random.Range(9f, 26f);
            var side = Quaternion.Euler(0f, Random.Range(0f, 360f), 0f) * Vector3.forward;
            float quiet = 1f - 0.7f * indoors;
            if (hour > 5f && hour < 7f && Random.value < 0.6f) TownAudio.PlayAt(Sound.Rooster, ears + side * 22f, 0.9f * quiet, 60f);
            else if (day > 0.5f && pouring < 0.3f && Random.value < 0.35f + 0.5f * SeaAt(ears)) TownAudio.PlayAt(Sound.Gull, ears + side * 16f + Vector3.up * 12f, 0.9f * quiet, 60f, Random.Range(0.92f, 1.12f));
            else if (Random.value < 0.5f) TownAudio.PlayAt(Sound.CarPass, ears + side * 20f, 0.7f * quiet, 60f, Random.Range(0.85f, 1.1f));
            else if (day < 0.5f || Random.value < 0.3f) TownAudio.PlayAt(Sound.Dog, ears + side * 24f, 0.9f * quiet, 60f, Random.Range(0.85f, 1.15f));
        }
    }
}
