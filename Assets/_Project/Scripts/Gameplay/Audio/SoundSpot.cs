using UnityEngine;

namespace MareaBaja.Gameplay
{
    /// <summary>Something in the town that hums all the time, such as a fridge, or only while the street lamps are on.</summary>
    public sealed class SoundSpot : MonoBehaviour
    {
        const float SecondsPerCheck = 1f;

        [SerializeField] Sound sound;
        [SerializeField] float volume = 0.3f;
        [SerializeField] float range = 8f;
        [SerializeField] bool onlyWithLamps;

        static readonly int Lamps = Shader.PropertyToID("_TownLamps");

        AudioSource source;
        float checkAt;

        public void Configure(Sound loop, float loudness, float distance, bool withLamps = false)
        {
            sound = loop;
            volume = loudness;
            range = distance;
            onlyWithLamps = withLamps;
        }

        void Start() => source = TownAudio.Loop(sound, transform, volume, range);

        void Update()
        {
            if (!onlyWithLamps || source == null || Time.time < checkAt) return;
            checkAt = Time.time + SecondsPerCheck;
            source.mute = Shader.GetGlobalFloat(Lamps) < 0.5f;
        }
    }
}
