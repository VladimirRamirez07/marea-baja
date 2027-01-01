using System;

namespace MareaBaja.Core
{
    /// <summary>
    /// The stirring game: a needle swings along a bar and the player has to stop it inside the sweet spot.
    /// Three rounds, each one faster. The average precision decides the quality.
    /// </summary>
    public sealed class MixingSession
    {
        public const int Rounds = 3;
        public const float HalfZone = 0.1f;

        const float BaseSpeed = 0.85f;
        const float SpeedPerRound = 0.25f;

        readonly Random random;
        float travel;
        float total;

        public MixingSession(int seed)
        {
            random = new Random(seed);
            PlaceZone();
        }

        public int Round { get; private set; }
        public float Needle { get; private set; }
        public float ZoneCenter { get; private set; }
        public float LastScore { get; private set; } = -1f;
        public bool IsFinished => Round >= Rounds;

        public Quality Quality
        {
            get
            {
                float average = total / Rounds;
                return average >= 0.85f ? Quality.Excellent : average >= 0.5f ? Quality.Good : Quality.Low;
            }
        }

        /// <summary>Better or worse ingredients move the quality of the work one step.</summary>
        public Quality QualityWith(float ingredients)
        {
            int shift = (int)Math.Round(ingredients - (float)Quality.Good, MidpointRounding.AwayFromZero);
            return (Quality)Math.Clamp((int)Quality + shift, (int)Quality.Low, (int)Quality.Excellent);
        }

        public void Advance(float seconds)
        {
            if (IsFinished) return;
            travel += (BaseSpeed + SpeedPerRound * Round) * seconds;
            float cycle = travel % 2f;
            Needle = cycle <= 1f ? cycle : 2f - cycle;
        }

        public void Stop()
        {
            if (IsFinished) return;
            LastScore = Score(Math.Abs(Needle - ZoneCenter));
            total += LastScore;
            Round++;
            travel = 0f;
            Needle = 0f;
            if (!IsFinished) PlaceZone();
        }

        /// <summary>Walking away counts the remaining rounds as misses.</summary>
        public void Abandon() => Round = Rounds;

        public static float Score(float distance)
        {
            if (distance <= HalfZone * 0.4f) return 1f;
            if (distance <= HalfZone) return 0.75f;
            return distance <= HalfZone * 2f ? 0.25f : 0f;
        }

        void PlaceZone() => ZoneCenter = 0.3f + (float)random.NextDouble() * 0.5f;
    }
}
