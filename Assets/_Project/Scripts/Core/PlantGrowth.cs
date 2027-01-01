using System;

namespace MareaBaja.Core
{
    /// <summary>One plant in a pot. It only grows while it has water, also when nobody is looking.</summary>
    public sealed class PlantGrowth
    {
        public const double GrowMinutes = 480d;
        public const double WaterMinutes = 300d;
        public const double BoostProgress = 0.5d;
        public const int Harvest = 3;
        public const int CareBonus = 1;

        double waterUntil;
        double updatedAt;
        double growMinutes = GrowMinutes;
        bool wentDry;

        public bool IsPlanted { get; private set; }

        /// <summary>From 0 to 1.</summary>
        public double Progress { get; private set; }

        public bool IsFertilized { get; private set; }
        public bool IsBoosted { get; private set; }

        /// <summary>The pot waters itself. It stays after the harvest.</summary>
        public bool HasSprinkler { get; private set; }

        public bool IsRipe => IsPlanted && Progress >= 1d;

        /// <summary>Fertilizer makes better leaves, the booster makes them worse.</summary>
        public Quality Quality => (Quality)Math.Clamp((int)Quality.Good + (IsFertilized ? 1 : 0) - (IsBoosted ? 1 : 0), (int)Quality.Low, (int)Quality.Excellent);

        public bool CanFertilize => IsPlanted && !IsRipe && !IsFertilized;
        public bool CanBoost => IsPlanted && !IsRipe && !IsBoosted;

        public bool IsDry(double now) => IsPlanted && !IsRipe && !HasSprinkler && now >= waterUntil;

        public void Plant(double now, double minutes = GrowMinutes)
        {
            IsPlanted = true;
            IsFertilized = false;
            IsBoosted = false;
            growMinutes = minutes;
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

        public void Fertilize()
        {
            if (CanFertilize) IsFertilized = true;
        }

        /// <summary>Half of the way at once.</summary>
        public void Boost(double now)
        {
            if (!CanBoost) return;
            Advance(now);
            IsBoosted = true;
            Progress = Math.Min(1d, Progress + BoostProgress);
        }

        public void InstallSprinkler(double now)
        {
            Advance(now);
            HasSprinkler = true;
        }

        public void Advance(double now)
        {
            if (!IsPlanted || IsRipe || now <= updatedAt) return;
            double wet = HasSprinkler ? now - updatedAt : Math.Max(0d, Math.Min(now, waterUntil) - updatedAt);
            Progress = Math.Min(1d, Progress + wet / growMinutes);
            // A new seed waits for its first water without any harm.
            if (!HasSprinkler && !IsRipe && Progress > 0d && now > waterUntil + 30d) wentDry = true;
            updatedAt = now;
        }

        public SavedPlant Capture(string key, string seed = "") => new SavedPlant
        {
            key = key, seed = seed, planted = IsPlanted, progress = Progress, growMinutes = growMinutes, waterUntil = waterUntil, updatedAt = updatedAt,
            wentDry = wentDry, fertilized = IsFertilized, boosted = IsBoosted, sprinkler = HasSprinkler
        };

        public void Restore(SavedPlant saved)
        {
            IsPlanted = saved.planted;
            Progress = saved.progress;
            // Games saved before there were other plants do not have it.
            growMinutes = saved.growMinutes > 0d ? saved.growMinutes : GrowMinutes;
            waterUntil = saved.waterUntil;
            updatedAt = saved.updatedAt;
            wentDry = saved.wentDry;
            IsFertilized = saved.fertilized;
            IsBoosted = saved.boosted;
            HasSprinkler = saved.sprinkler;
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
