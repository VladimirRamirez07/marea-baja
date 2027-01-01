using System;

namespace MareaBaja.Core
{
    /// <summary>Time of the town, in minutes since the first midnight.</summary>
    public sealed class GameClock
    {
        public const int MinutesPerDay = 24 * 60;

        public GameClock(float startHour) => TotalMinutes = startHour * 60f;

        public double TotalMinutes { get; private set; }
        public int Day => (int)(TotalMinutes / MinutesPerDay) + 1;
        public float Hour => (float)(TotalMinutes % MinutesPerDay / 60d);
        public string TimeText => Format(TotalMinutes);

        /// <summary>Puts the clock at the moment of a saved game.</summary>
        public void Set(double totalMinutes) => TotalMinutes = Math.Max(0d, totalMinutes);

        public void Advance(double minutes)
        {
            if (minutes > 0d) TotalMinutes += minutes;
        }

        /// <summary>Minutes left until the next time the clock shows that hour.</summary>
        public double MinutesUntil(float hour)
        {
            double left = hour * 60d - TotalMinutes % MinutesPerDay;
            return left > 0d ? left : left + MinutesPerDay;
        }

        public static string Format(double totalMinutes)
        {
            int minutes = (int)(totalMinutes % MinutesPerDay);
            return $"{minutes / 60:00}:{minutes % 60:00}";
        }
    }
}
