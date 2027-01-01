using System;

namespace MareaBaja.Core
{
    /// <summary>Tropical rain in blocks of three hours. The same minute always gives the same weather.</summary>
    public static class WeatherRules
    {
        public const double BlockMinutes = 180d;
        public const float SightFactor = 0.65f;
        public const float PriceBonus = 1.2f;

        const double FadeMinutes = 15d;
        const int FirstRainBlock = 5;
        const int FirstRandomBlock = 8;
        const int RainChancePercent = 24;

        /// <summary>From 0, dry, to 1, pouring. It comes and goes gradually.</summary>
        public static float RainAt(double totalMinutes)
        {
            int block = (int)(totalMinutes / BlockMinutes);
            if (!IsRainy(block)) return 0f;
            double inside = totalMinutes - block * BlockMinutes;
            double start = IsRainy(block - 1) ? 1d : inside / FadeMinutes;
            double end = IsRainy(block + 1) ? 1d : (BlockMinutes - inside) / FadeMinutes;
            return (float)Math.Clamp(Math.Min(start, end), 0d, 1d);
        }

        /// <summary>The first afternoon always rains, so the player meets the rain early.</summary>
        static bool IsRainy(int block)
        {
            if (block < FirstRandomBlock) return block == FirstRainBlock;
            uint hash = (uint)block * 2654435761u;
            hash ^= hash >> 15;
            hash *= 2246822519u;
            hash ^= hash >> 13;
            return hash % 100 < RainChancePercent;
        }
    }
}
