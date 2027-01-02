using System.Text;
using MareaBaja.Core;
using UnityEngine;

namespace MareaBaja.Gameplay
{
    /// <summary>Recorded lines, one file per voice, text and language in Resources/Voices. Tools/make_voices.py writes them.</summary>
    public static class Speech
    {
        const string Folder = "Voices";

        /// <summary>The recording of a text as it is read on the screen, or null. Whoever has no recording talks in syllables.</summary>
        public static AudioClip Find(string voice, string text) => Resources.Load<AudioClip>($"{Folder}/{Words.Language}/{NameOf(voice, text)}");

        /// <summary>The name depends on the text, so a line that changes never plays an old recording.</summary>
        public static string NameOf(string voice, string text)
        {
            uint hash = 2166136261;
            foreach (byte part in Encoding.UTF8.GetBytes(voice + "|" + text)) hash = (hash ^ part) * 16777619;
            return hash.ToString("x8");
        }
    }
}
