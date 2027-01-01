using MareaBaja.Core;
using UnityEngine;

namespace MareaBaja.Gameplay
{
    /// <summary>A neighbor who buys packed product, reacts to it and wants more after a while.</summary>
    public sealed class Customer : MonoBehaviour, IInteractable
    {
        const float EffectSeconds = 9f;
        const float TurnRange = 5f;

        [SerializeField] string customerName = "Vecino";
        [SerializeField] ItemDefinition product;
        [SerializeField] ItemDefinition likedAdditive;
        [SerializeField, Min(1)] int basePrice = 12;
        [SerializeField, Min(1f)] float restockSeconds = 75f;
        [SerializeField] Transform body;

        Quaternion homeRotation;
        Transform visitor;
        float wantsAt;
        float effectEndsAt;
        string prompt = string.Empty;

        public string CustomerName => customerName;
        public ItemDefinition LikedAdditive => likedAdditive;
        public bool WantsToBuy => Time.time >= wantsAt;
        public bool IsFloating => Time.time < effectEndsAt;
        public string Prompt => prompt;

        public void Configure(string displayName, ItemDefinition wanted, ItemDefinition liked, int price, Transform visual)
        {
            customerName = displayName;
            product = wanted;
            likedAdditive = liked;
            basePrice = price;
            body = visual;
        }

        void Awake() => homeRotation = transform.rotation;

        public bool CanInteract(Interactor interactor)
        {
            visitor = interactor.transform;
            if (!WantsToBuy)
            {
                prompt = $"{customerName} ya tiene suficiente por ahora";
                return false;
            }

            var offered = interactor.Inventory.Hotbar.Peek(product);
            if (offered.IsEmpty)
            {
                prompt = $"{customerName} quiere {product.DisplayName}";
                return false;
            }

            prompt = $"Vender a {customerName} por ${Pricing.Offer(basePrice, offered, likedAdditive)}";
            return true;
        }

        public void Interact(Interactor interactor)
        {
            var sold = interactor.Inventory.Hotbar.TakeOne(product);
            int price = Pricing.Offer(basePrice, sold, likedAdditive);
            interactor.Wallet.Wallet.Earn(price);
            interactor.Messages.Post($"+${price}  {customerName}: {Reaction(sold)}");
            wantsAt = Time.time + restockSeconds;
            effectEndsAt = Time.time + EffectSeconds;
        }

        string Reaction(ItemKey sold)
        {
            if (sold.Quality == Quality.Low) return "esto quedó flojo...";
            if (sold.Additive == likedAdditive) return "justo como me gusta";
            if (sold.Additive != null) return $"bien, pero prefiero con {likedAdditive.DisplayName}";
            return $"con {likedAdditive.DisplayName} estaría mejor";
        }

        void Update()
        {
            float left = Mathf.Max(0f, effectEndsAt - Time.time);
            float strength = Mathf.Min(1f, left, EffectSeconds - left);
            float breath = 1f + Mathf.Sin(Time.time * 2.2f + transform.position.z) * 0.012f;
            body.localPosition = Vector3.up * (strength * (0.55f + Mathf.Sin(Time.time * 2.5f) * 0.12f));
            body.localRotation = Quaternion.Euler(Mathf.Sin(Time.time * 1.7f) * 9f * strength, 0f, Mathf.Cos(Time.time * 1.3f) * 9f * strength);
            body.localScale = new Vector3(1f, breath, 1f);
            FaceVisitor();
        }

        void FaceVisitor()
        {
            var target = homeRotation;
            if (visitor != null)
            {
                var offset = visitor.position - transform.position;
                offset.y = 0f;
                if (offset.magnitude < TurnRange && offset.sqrMagnitude > 0.01f) target = Quaternion.LookRotation(offset);
                else if (offset.magnitude >= TurnRange) visitor = null;
            }
            transform.rotation = Quaternion.RotateTowards(transform.rotation, target, 240f * Time.deltaTime);
        }
    }
}
