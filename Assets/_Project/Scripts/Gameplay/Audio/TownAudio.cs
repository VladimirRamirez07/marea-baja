using System;
using UnityEngine;
using Random = UnityEngine.Random;

namespace MareaBaja.Gameplay
{
    /// <summary>Plays the sounds of the game. Anyone can ask for one; without this object in the scene nothing happens.</summary>
    [DefaultExecutionOrder(-200)]
    public sealed class TownAudio : MonoBehaviour
    {
        const int Voices = 16;

        [SerializeField] SoundBank bank;
        [SerializeField, Tooltip("The ears of the player.")] Transform listener;

        static TownAudio current;

        readonly AudioSource[] voices = new AudioSource[Voices];
        AudioSource buttons, speech;
        int next;

        /// <summary>Tells every short sound that starts.</summary>
        public static event Action<Sound> Played;

        /// <summary>Where the player listens from.</summary>
        public static Transform Ears => current != null ? current.listener : null;

        public void Configure(SoundBank sounds, Transform ears)
        {
            bank = sounds;
            listener = ears;
        }

        void Awake()
        {
            current = this;
            for (int i = 0; i < Voices; i++) voices[i] = NewSource(transform, "Voice " + i);
            // The buttons of the pause menu are heard while everything else is quiet.
            buttons = NewSource(transform, "Buttons");
            buttons.ignoreListenerPause = true;
            SetRange(buttons, 0f);
            speech = NewSource(transform, "Speech");
            SetRange(speech, 0f);
        }

        void OnDestroy()
        {
            if (current == this) current = null;
        }

        /// <summary>A sound of the player or the interface, without a place.</summary>
        public static void Play(Sound sound, float volume = 1f, float pitch = 1f)
        {
            if (current != null) current.Begin(sound, null, volume, pitch, 0f);
        }

        /// <summary>A recorded line. A new one cuts the one before.</summary>
        public static void Speak(AudioClip line, float volume = 1f)
        {
            if (current == null) return;
            current.speech.Stop();
            current.speech.clip = line;
            current.speech.volume = volume * GameSettings.VoiceVolume;
            current.speech.Play();
        }

        public static void StopSpeaking()
        {
            if (current != null) current.speech.Stop();
        }

        /// <summary>The recorded line that is heard now, or null.</summary>
        public static AudioClip Speaking => current != null && current.speech.isPlaying ? current.speech.clip : null;

        public static void PlayButton(float volume = 0.6f)
        {
            if (current != null) current.buttons.PlayOneShot(current.bank.Pick(Sound.Click), volume);
        }

        /// <summary>A sound that comes from somewhere. Nobody hears it farther than the range.</summary>
        public static void PlayAt(Sound sound, Vector3 position, float volume = 1f, float range = 18f, float pitch = 1f)
        {
            if (current != null && (current.listener.position - position).sqrMagnitude < range * range) current.Begin(sound, position, volume, pitch, range);
        }

        /// <summary>A sound that repeats until its source stops. Without a range it is heard everywhere.</summary>
        public static AudioSource Loop(Sound sound, Transform parent, float volume, float range = 0f)
        {
            if (current == null) return null;
            var source = NewSource(parent, "Sound " + sound);
            source.clip = current.bank.Pick(sound);
            source.loop = true;
            source.volume = volume;
            SetRange(source, range);
            // Two equal sources should not start together.
            source.time = Random.Range(0f, source.clip.length * 0.9f);
            source.Play();
            return source;
        }

        public static AudioClip Clip(Sound sound) => current != null ? current.bank.Pick(sound) : null;

        void Begin(Sound sound, Vector3? position, float volume, float pitch, float range)
        {
            var source = voices[next];
            next = (next + 1) % Voices;
            source.Stop();
            source.transform.position = position ?? listener.position;
            SetRange(source, range);
            source.clip = bank.Pick(sound);
            source.volume = sound == Sound.Voice ? volume * GameSettings.VoiceVolume : volume;
            source.pitch = pitch;
            source.Play();
            Played?.Invoke(sound);
        }

        static AudioSource NewSource(Transform parent, string label)
        {
            var source = new GameObject(label).AddComponent<AudioSource>();
            source.transform.SetParent(parent, false);
            source.playOnAwake = false;
            source.dopplerLevel = 0f;
            source.rolloffMode = AudioRolloffMode.Custom;
            // Falls quickly at first and reaches silence at the range.
            source.SetCustomCurve(AudioSourceCurveType.CustomRolloff, new AnimationCurve(new Keyframe(0f, 1f, 0f, -2.2f), new Keyframe(0.35f, 0.38f, -0.95f, -0.95f), new Keyframe(1f, 0f, -0.25f, 0f)));
            return source;
        }

        static void SetRange(AudioSource source, float range)
        {
            source.spatialBlend = range > 0f ? 1f : 0f;
            source.maxDistance = Mathf.Max(1f, range);
            source.spread = 60f;
        }
    }
}
