using System;

namespace MareaBaja.Core
{
    /// <summary>How much a neighbor trusts the player, from 0 to 100.</summary>
    public sealed class Relationship
    {
        public const int Max = 100;
        public const int TrustToIntroduce = 40;
        const int FirstImpression = 15;

        public bool IsKnown { get; private set; }
        public int Trust { get; private set; }

        /// <summary>A neighbor who trusts the player fully pays 20% more.</summary>
        public float PriceFactor => 1f + Trust / 500f;

        public void Meet()
        {
            if (IsKnown) return;
            IsKnown = true;
            Trust = FirstImpression;
        }

        public void Restore(bool known, int trust)
        {
            IsKnown = known;
            Trust = Math.Clamp(trust, 0, Max);
        }

        public void Change(int amount) => Trust = Math.Clamp(Trust + amount, 0, Max);

        public static int TrustFromSale(ItemKey sold, ItemDefinition liked)
        {
            int change = sold.Quality switch
            {
                Quality.Low => -3,
                Quality.Excellent => 3,
                _ => 2
            };
            return sold.Quality != Quality.Low && liked != null && sold.Additive == liked ? change + 2 : change;
        }
    }
}
