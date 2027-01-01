using System;

namespace MareaBaja.Core
{
    /// <summary>One plant in a pot. It only grows while it has water, also when nobody is looking.</summary>
    public sealed class PlantGrowth
    {
        public const double GrowMinutes = 480d;
        public const double WaterMinutes = 300d;
        public const int Harvest = 3;
        public const int CareBonus = 1;

        double waterUntil;
        double updatedAt;
        bool wentDry;

        public bool IsPlanted { get; private set; }

        /// <summary>From 0 to 1.</summary>
        public double Progress { get; private set; }

        public bool IsRipe => IsPlanted && Progress >= 1d;

        public bool IsDry(double now) => IsPlanted && !IsRipe && now >= waterUntil;

        public void Plant(double now)
        {
            IsPlanted = true;
            Progress = 0d;
            waterUntil = now;
            updatedAt = now;
            wentDry = false;
        }

        public void Water(double now)
        {
            if (!IsPlanted) return;
            Advance(now);
            waterUntil = now + WaterMinutes;
        }

        public void Advance(double now)
        {
            if (!IsPlanted || IsRipe || now <= updatedAt) return;
            double wet = Math.Max(0d, Math.Min(now, waterUntil) - updatedAt);
            Progress = Math.Min(1d, Progress + wet / GrowMinutes);
            // A new seed waits for its first water without any harm.
            if (!IsRipe && Progress > 0d && now > waterUntil + 30d) wentDry = true;
            updatedAt = now;
        }

        public SavedPlant Capture(string key) => new SavedPlant
        {
            key = key, planted = IsPlanted, progress = Progress, waterUntil = waterUntil, updatedAt = updatedAt, wentDry = wentDry
        };

        public void Restore(SavedPlant saved)
        {
            IsPlanted = saved.planted;
            Progress = saved.progress;
            waterUntil = saved.waterUntil;
            updatedAt = saved.updatedAt;
            wentDry = saved.wentDry;
        }

        /// <summary>Empties the pot and returns how many leaves came out. A plant that never went dry gives more.</summary>
        public int Collect()
        {
            if (!IsRipe) return 0;
            IsPlanted = false;
            Progress = 0d;
            return wentDry ? Harvest : Harvest + CareBonus;
        }
    }
}
