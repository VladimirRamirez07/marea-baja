using System;

namespace MareaBaja.Core
{
    /// <summary>How much a customer pays for one bag.</summary>
    public static class Pricing
    {
        public const float LikedAdditiveBonus = 1.4f;

        public static float QualityFactor(Quality quality) => quality switch
        {
            Quality.Low => 0.7f,
            Quality.Excellent => 1.35f,
            _ => 1f
        };

        public static int Offer(int basePrice, ItemKey product, ItemDefinition likedAdditive, float trustFactor = 1f)
        {
            bool liked = product.Additive != null && product.Additive == likedAdditive;
            double price = basePrice * (product.Item != null ? product.Item.Value : 1f) * QualityFactor(product.Quality) * (liked ? LikedAdditiveBonus : 1f) * trustFactor;
            return Math.Max(1, (int)Math.Round(price, MidpointRounding.AwayFromZero));
        }
    }
}
