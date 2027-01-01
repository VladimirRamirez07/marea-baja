using System;

namespace MareaBaja.Core
{
    public enum Quality
    {
        Low,
        Good,
        Excellent
    }

    /// <summary>What makes two items stack together: the item, its quality and the additive used.</summary>
    public readonly struct ItemKey : IEquatable<ItemKey>
    {
        public readonly ItemDefinition Item;
        public readonly Quality Quality;
        public readonly ItemDefinition Additive;

        public ItemKey(ItemDefinition item, Quality quality = Quality.Good, ItemDefinition additive = null)
        {
            Item = item;
            Quality = quality;
            Additive = additive;
        }

        public bool IsEmpty => Item == null;

        public string DisplayName
        {
            get
            {
                if (Item == null) return string.Empty;
                // Leaves of the garden only say their quality when it is special.
                if (!Item.IsProduct) return Quality == Quality.Good ? Item.DisplayName : $"{Item.DisplayName} ({QualityName(Quality)})";
                string mix = Additive != null ? Words.Say($" con {Additive.DisplayName}") : string.Empty;
                return $"{Item.DisplayName}{mix} ({QualityName(Quality)})";
            }
        }

        /// <summary>Same contents in another form, such as loose product once it is bagged.</summary>
        public ItemKey As(ItemDefinition other) => new ItemKey(other, Quality, Additive);

        public static string QualityName(Quality quality) => quality switch
        {
            Quality.Low => Words.Of("floja"),
            Quality.Excellent => Words.Of("excelente"),
            _ => Words.Of("buena")
        };

        public static implicit operator ItemKey(ItemDefinition item) => new ItemKey(item);

        public bool Equals(ItemKey other) => Item == other.Item && Quality == other.Quality && Additive == other.Additive;
        public override bool Equals(object obj) => obj is ItemKey other && Equals(other);
        public override int GetHashCode() => HashCode.Combine(Item, Quality, Additive);
    }
}
