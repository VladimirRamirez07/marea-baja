using System;

namespace MareaBaja.Core
{
    /// <summary>Things the story opens up over time.</summary>
    [Flags]
    public enum Unlock
    {
        None = 0,
        Coral = 1,
        Trueno = 2,
        FishShop = 4,
        Garden = 8,
        Bruma = 16,
        Espuma = 32,
        Brasa = 64,
        Globo = 128
    }

    /// <summary>One product from ingredient to bag.</summary>
    [Serializable]
    public struct ProductLine
    {
        public ItemDefinition ingredient;
        public ItemDefinition loose;
        public ItemDefinition packed;
        public Unlock unlock;
    }
}
