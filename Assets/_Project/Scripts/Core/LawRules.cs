using System;

namespace MareaBaja.Core
{
    /// <summary>Numbers of the police system, kept together so they are easy to balance.</summary>
    public static class LawRules
    {
        public const float CurfewStart = 21f;
        public const float CurfewEnd = 5f;
        public const float NightPriceBonus = 1.5f;
        public const int CurfewFine = 10;
        public const float BribeChance = 0.6f;

        /// <summary>Seconds out of sight until the police stop looking for the player.</summary>
        public const float EscapeSeconds = 60f;

        const float ViewRange = 15f;

        public static bool IsCurfew(float hour) => hour >= CurfewStart || hour < CurfewEnd;

        /// <summary>How far an officer notices the player.</summary>
        public static float VisibleRange(bool crouching, bool dark, bool flashlight, float rain = 0f)
        {
            float range = ViewRange;
            if (crouching) range *= 0.65f;
            if (dark) range *= flashlight ? 1.3f : 0.7f;
            return range * (1f + (WeatherRules.SightFactor - 1f) * rain);
        }

        /// <summary>Suspicion per second while an officer watches. Negative means it cools down.</summary>
        public static float SuspicionRate(bool curfew, bool illegalInHand, bool running, bool sneaking, float distance)
        {
            float rate = 0f;
            if (curfew) rate += 60f;
            if (illegalInHand) rate += 40f;
            if (distance < 10f)
            {
                if (running) rate += 22f;
                if (sneaking) rate += 15f;
            }
            if (rate <= 0f) return -12f;
            float closeness = 1f - Math.Clamp(distance / ViewRange, 0f, 1f);
            return rate * (0.6f + 0.7f * closeness);
        }

        /// <summary>Fines never take more than half of the cash, so a bad day does not end the game.</summary>
        public static int SearchFine(int cash) => Math.Min(cash / 2, Math.Max(15, cash / 5));

        public static int ArrestFine(int cash) => Math.Min(cash / 2, Math.Max(25, cash * 3 / 10));

        public static int Bribe(int illegalItems) => 25 + illegalItems * 5;
    }
}
