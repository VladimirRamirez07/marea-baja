using System;
using System.Collections.Generic;
using MareaBaja.Core;
using UnityEngine;

namespace MareaBaja.Gameplay
{
    [Serializable]
    public struct ShopOffer
    {
        public ItemDefinition item;
        public int count;
        public int price;

        [Tooltip("The bigger pot is bought once and is not an item.")]
        public bool isBigPot;

        public string Label => isBigPot ? "Olla grande: 3 dosis por mezcla" : count > 1 ? $"{item.DisplayName} x{count}" : item.DisplayName;
        public Color Color => isBigPot ? new Color(0.62f, 0.66f, 0.70f) : item.Color;
    }

    /// <summary>A counter that sells supplies. The HUD draws the list and number keys buy.</summary>
    public sealed class Shop : MonoBehaviour, IInteractable, IPlayerModal
    {
        [SerializeField] string keeper = "Doña Mirna";
        [SerializeField] ShopOffer[] offers = Array.Empty<ShopOffer>();
        [SerializeField] ItemDefinition starterIngredient;
        [SerializeField] ItemDefinition bag;
        [SerializeField] ItemDefinition[] sellableGoods = Array.Empty<ItemDefinition>();

        Interactor client;

        public event Action Updated;

        public string Keeper => keeper;
        public IReadOnlyList<ShopOffer> Offers => offers;
        public bool UsesCursor => true;
        public string Prompt => $"Comprar a {keeper}";

        public void Configure(ShopOffer[] stock, ItemDefinition ingredient, ItemDefinition bagItem, ItemDefinition[] goods)
        {
            offers = stock;
            starterIngredient = ingredient;
            bag = bagItem;
            sellableGoods = goods;
        }

        public bool CanInteract(Interactor interactor) => true;

        public void Interact(Interactor interactor)
        {
            client = interactor;
            HelpIfBroke();
            interactor.Input.OpenModal(this);
        }

        public bool IsSoldOut(int index) => offers[index].isBigPot && client != null && client.Wallet.HasBigPot;

        public bool CanBuy(int index) =>
            client != null && index >= 0 && index < offers.Length && !IsSoldOut(index)
            && client.Wallet.Wallet.Cash >= offers[index].price
            && (offers[index].isBigPot || client.Inventory.Hotbar.HasRoomFor(offers[index].item));

        public bool Buy(int index)
        {
            if (!CanBuy(index)) return false;

            var offer = offers[index];
            client.Wallet.Wallet.TrySpend(offer.price);
            if (offer.isBigPot) client.Wallet.UnlockBigPot();
            else client.Inventory.Give(offer.item, offer.count);
            Updated?.Invoke();
            return true;
        }

        public void Tick(ModalInput input)
        {
            if (input.Number > 0) Buy(input.Number - 1);
        }

        public void Close() => client.Input.CloseModal();

        public void OnClosed() { }

        /// <summary>Keeps the player from getting stuck with no money and nothing to sell.</summary>
        void HelpIfBroke()
        {
            var hotbar = client.Inventory.Hotbar;
            if (client.Wallet.Wallet.Cash >= CheapestIngredient() || hotbar.CountOf(starterIngredient) > 0) return;
            foreach (var goods in sellableGoods)
            {
                if (hotbar.CountOf(goods) > 0) return;
            }

            client.Inventory.Give(starterIngredient, 1);
            if (hotbar.CountOf(bag) < 2) client.Inventory.Give(bag, 2);
            client.Messages.Post($"{keeper} te fía un poco para que arranques");
        }

        int CheapestIngredient()
        {
            int cheapest = int.MaxValue;
            foreach (var offer in offers)
            {
                if (!offer.isBigPot && offer.item == starterIngredient) cheapest = Mathf.Min(cheapest, offer.price);
            }
            return cheapest;
        }
    }
}
