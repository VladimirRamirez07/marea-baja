using System.Linq;
using MareaBaja.Core;
using UnityEngine;

namespace MareaBaja.Gameplay
{
    /// <summary>Creates phone orders from known neighbors and closes the ones that expire.</summary>
    public sealed class OrderBook : MonoBehaviour
    {
        const float OpensAt = 8f;
        const float ClosesAt = 19f;
        const double DeliveryMinutes = 300d;

        [SerializeField] TownDirectory town;
        [SerializeField] Enterprise enterprise;
        [SerializeField] float firstOrderAfter = 50f;
        [SerializeField] Vector2 minutesBetweenOrders = new Vector2(70f, 130f);

        double nextOrderAt;

        void Start() => nextOrderAt = town.Clock.TotalMinutes + firstOrderAfter;

        void Update()
        {
            double now = town.Clock.TotalMinutes;
            foreach (var neighbor in town.Neighbors)
            {
                if (neighbor.Order == null || neighbor.IsTalking || !neighbor.Order.IsExpired(now)) continue;
                neighbor.MissOrder();
                town.Messages.Post(Words.Say($"{neighbor.Profile.displayName} se cansó de esperar su pedido"));
            }

            if (now < nextOrderAt) return;
            nextOrderAt = now + Random.Range(minutesBetweenOrders.x, minutesBetweenOrders.y);
            float hour = town.Clock.Hour;
            if (hour >= OpensAt && hour < ClosesAt) CreateOrder();
        }

        /// <summary>Returns who ordered, or null if everyone already has an order.</summary>
        public Customer CreateOrder()
        {
            var candidates = town.Neighbors.Where(n => n.Relationship.IsKnown && n.Order == null && !n.IsTalking).ToArray();
            if (candidates.Length == 0) return null;

            var neighbor = candidates[Random.Range(0, candidates.Length)];
            int count = Random.Range(1, neighbor.Relationship.Trust >= Relationship.TrustToIntroduce ? 5 : 3);
            var additive = Random.value < 0.7f ? neighbor.Profile.likedAdditive : null;
            var onSale = enterprise.ProductsOnSale();
            var product = onSale[Random.Range(0, onSale.Length)];
            int price = neighbor.OfferFor(new ItemKey(product, Quality.Good, additive));
            neighbor.PlaceOrder(new Order(product, additive, count, Mathf.RoundToInt(price * count * Order.Bonus), town.Clock.TotalMinutes + DeliveryMinutes));
            town.Messages.Post(Words.Say($"Mensaje de {neighbor.Profile.displayName}: quiero {neighbor.Order.Summary}"));
            return neighbor;
        }
    }
}
