using System;
using UnityEngine;

namespace MareaBaja.Gameplay
{
    /// <summary>Every sound of the game. Each name matches the audio files, which may have a number for variations.</summary>
    public enum Sound
    {
        // Loops
        Sea, River, Rain, RainRoof, Wind, Night, Birds, LampHum, NeonBuzz, Fridge, Fan, Bubbles, Siren,
        // Steps
        StepStone, StepWood, StepSand, StepGrass, StepWet, Land,
        // Things
        DoorOpen, DoorClose, Shutter, Switch, Pickup, Drop, Select, Click, CashIn, CashOut, Message, PhoneOpen, PhoneClose,
        Press, MixGood, MixBad, Sleep, Morning, Owned, Plant, Water, Harvest, ChestOpen, ChestClose, Bus,
        // Town
        Whistle, Noticed, Bell, Cuffs, Gull, Dog, Thunder, CarPass, Rooster, Effect, Voice,
        // Music
        MusicDay, MusicNight, MusicChase, RadioCumbia, RadioNeon
    }

    /// <summary>The audio files of every sound. The sandbox builder fills it.</summary>
    public sealed class SoundBank : ScriptableObject
    {
        [Serializable]
        struct Entry
        {
            public Sound sound;
            public AudioClip[] clips;
        }

        [SerializeField] Entry[] entries = Array.Empty<Entry>();

        public void Fill(Func<Sound, AudioClip[]> find)
        {
            var sounds = (Sound[])Enum.GetValues(typeof(Sound));
            entries = Array.ConvertAll(sounds, sound => new Entry { sound = sound, clips = find(sound) });
        }

        public AudioClip Pick(Sound sound)
        {
            var clips = entries[(int)sound].clips;
            return clips[UnityEngine.Random.Range(0, clips.Length)];
        }
    }
}
