using MareaBaja.Core;
using UnityEngine;

namespace MareaBaja.Gameplay
{
    /// <summary>The door of a place that can be bought or rented. Once it belongs to the player it opens, and the police cannot see inside.</summary>
    public sealed class Property : MonoBehaviour, IInteractable
    {
        [SerializeField] string placeName = "Local";
        [SerializeField] string verb = "Comprar";
        [SerializeField] int price = 100;
        [SerializeField, Tooltip("Big places are paid with clean money from the bank.")] bool paidByBank;
        [SerializeField] Unlock opens;
        [SerializeField] Bounds inside;
        [SerializeField, Tooltip("The door that moves. It has to be interactable.")] MonoBehaviour door;

        string prompt = string.Empty;

        public string PlaceName => placeName;
        public int Price => price;
        public bool IsOwned { get; private set; }
        public Bounds Inside => inside;
        public string Prompt => prompt;

        IInteractable Door => (IInteractable)door;

        public void Configure(string label, string action, int cost, bool bank, Unlock unlock, Bounds area, MonoBehaviour movingDoor)
        {
            placeName = label;
            verb = action;
            price = cost;
            paidByBank = bank;
            opens = unlock;
            inside = area;
            door = movingDoor;
        }

        public bool CanInteract(Interactor interactor)
        {
            if (IsOwned)
            {
                prompt = Door.Prompt;
                return true;
            }
            int money = paidByBank ? interactor.Enterprise.Bank.Balance : interactor.Wallet.Wallet.Cash;
            bool affordable = money >= price;
            string source = paidByBank ? Words.Of(" del banco") : string.Empty;
            prompt = affordable ? Words.Say($"{Words.Of(verb)} {Words.Of(placeName)} por ${price}{source}") : Words.Say($"{Words.Of(placeName)}: ${price}{source} (tienes ${money})");
            return affordable;
        }

        public void Interact(Interactor interactor)
        {
            if (!IsOwned)
            {
                bool paid = paidByBank ? interactor.Enterprise.Bank.TryPay(price) : interactor.Wallet.Wallet.TrySpend(price);
                if (!paid) return;
                GiveTo(interactor);
                TownAudio.Play(Sound.Owned, 0.7f);
                interactor.Messages.Post(Words.Say($"{Words.Of(placeName)}: ya tienes la llave"));
            }
            Door.Interact(interactor);
        }

        public void GiveTo(Interactor interactor)
        {
            if (IsOwned) return;
            IsOwned = true;
            interactor.Enterprise.Open(opens);
            interactor.Law.AddSafePlace(inside);
        }
    }
}
