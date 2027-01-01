using MareaBaja.Core;
using UnityEngine;

namespace MareaBaja.Gameplay
{
    /// <summary>Table where loose product goes into bags, one per press.</summary>
    public sealed class PackingStation : MonoBehaviour, IInteractable
    {
        const float SecondsPerBag = 0.3f;

        [SerializeField] ItemDefinition looseProduct;
        [SerializeField] ItemDefinition bag;
        [SerializeField] ItemDefinition packedProduct;
        [SerializeField] Transform press;

        float readyAt;
        float restHeight;
        string prompt = string.Empty;

        public string Prompt => prompt;

        public void Configure(ItemDefinition loose, ItemDefinition bagItem, ItemDefinition packed, Transform pressHead)
        {
            looseProduct = loose;
            bag = bagItem;
            packedProduct = packed;
            press = pressHead;
        }

        void Awake() => restHeight = press.localPosition.y;

        public bool CanInteract(Interactor interactor)
        {
            var hotbar = interactor.Inventory.Hotbar;
            int loose = hotbar.CountOf(looseProduct);
            if (loose == 0)
            {
                prompt = $"Necesitas {looseProduct.DisplayName} para empacar";
                return false;
            }
            if (hotbar.CountOf(bag) == 0)
            {
                prompt = "Necesitas bolsas vacías";
                return false;
            }

            prompt = $"Empacar {looseProduct.DisplayName} ({loose})";
            return true;
        }

        public void Interact(Interactor interactor)
        {
            if (Time.time < readyAt) return;
            readyAt = Time.time + SecondsPerBag;

            var hotbar = interactor.Inventory.Hotbar;
            var contents = hotbar.TakeOne(looseProduct);
            hotbar.TakeOne(bag);
            interactor.Inventory.Give(contents.As(packedProduct), 1);
        }

        void Update()
        {
            float left = Mathf.Clamp01((readyAt - Time.time) / SecondsPerBag);
            var position = press.localPosition;
            position.y = restHeight - Mathf.Sin(left * Mathf.PI) * 0.16f;
            press.localPosition = position;
        }
    }
}
