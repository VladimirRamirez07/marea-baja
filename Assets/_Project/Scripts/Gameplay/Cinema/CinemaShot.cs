using System;
using UnityEngine;

namespace MareaBaja.Gameplay
{
    public enum CinemaScene
    {
        Arrival,
        Warning,
        Ledgers,
        PoliceEnding,
        PartnersEnding
    }

    /// <summary>Something said in a cinematic. Without an actor it is a thought or a voice on the phone.</summary>
    public sealed class CinemaLine
    {
        public readonly string Speaker, Text;
        public readonly CinemaActor Actor;

        /// <summary>Name that gives the voice, the same in both languages.</summary>
        public readonly string Voice;

        public CinemaLine(string voice, string speaker, string text, CinemaActor actor = null)
        {
            Voice = voice;
            Speaker = speaker;
            Text = text;
            Actor = actor;
            Recording = Speech.Find(voice, text);
        }

        /// <summary>Null if nobody recorded this line in this language.</summary>
        public readonly AudioClip Recording;

        /// <summary>Time to hear it, or to read it without hurry.</summary>
        public float Seconds => Recording != null ? Mathf.Max(Recording.length + 0.35f, 1.6f) : Mathf.Clamp(Text.Length * 0.062f + 1.2f, 2.1f, 6.5f);
    }

    /// <summary>One camera position, from the cut before to the cut after.</summary>
    public sealed class CinemaShot
    {
        const float Silence = 0.45f;

        public Vector3 From, To, LookFrom, LookTo;
        public float FieldOfView = 42f;

        /// <summary>It can last longer, until everybody finishes talking.</summary>
        public float ShortestSeconds = 3.5f;

        /// <summary>Faces: the background is out of focus.</summary>
        public bool IsClose;

        public bool FadesIn, FadesOut, ShowsLogo;
        public string Title, Subtitle;
        public CinemaLine[] Lines = Array.Empty<CinemaLine>();

        /// <summary>Puts the actors in place.</summary>
        public Action Begin;

        /// <summary>Called every frame with the seconds since the shot started.</summary>
        public Action<float> During;

        /// <summary>People of the town inside this circle are not drawn, so nobody walks through the actors.</summary>
        public Vector3 Stage;
        public float StageRadius;

        public float Seconds
        {
            get
            {
                float talk = Silence;
                foreach (var line in Lines) talk += line.Seconds + Silence;
                return Mathf.Max(ShortestSeconds, Lines.Length == 0 ? 0f : talk);
            }
        }

        /// <summary>The line of this moment, or null in a silence.</summary>
        public CinemaLine LineAt(float time)
        {
            float start = Silence;
            foreach (var line in Lines)
            {
                if (time >= start && time < start + line.Seconds) return line;
                start += line.Seconds + Silence;
            }
            return null;
        }
    }
}
