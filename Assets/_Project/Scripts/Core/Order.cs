namespace MareaBaja.Core
{
    /// <summary>A request by phone: some bags, maybe with an additive, before a certain time.</summary>
    public sealed class Order
    {
        public const float Bonus = 1.25f;
        public const int TrustOnTime = 8;
        public const int TrustMissed = -8;

        public Order(ItemDefinition product, ItemDefinition additive, int count, int reward, double deadline)
        {
            Product = product;
            Additive = additive;
            Count = count;
            Reward = reward;
            Deadline = deadline;
        }

        public ItemDefinition Product { get; }
        public ItemDefinition Additive { get; }
        public int Count { get; }
        public int Reward { get; }
        public double Deadline { get; }

        public string Summary => Additive != null ? Words.Say($"{Count} {Product.ProductName} con {Additive.DisplayName}") : Words.Say($"{Count} {Product.ProductName}, como sea");

        public bool Accepts(ItemKey key) =>
            key.Item == Product && key.Quality != Quality.Low && (Additive == null || key.Additive == Additive);

        public bool IsExpired(double now) => now > Deadline;
    }
}
