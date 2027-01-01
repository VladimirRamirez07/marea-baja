using MareaBaja.Core;
using UnityEngine;

namespace MareaBaja.Gameplay
{
    /// <summary>Deposits and withdrawals of any amount. The HUD draws the screen.</summary>
    public sealed class CashMachine : MonoBehaviour, IInteractable, IPlayerModal, IMoneyPlace
    {
        Interactor client;

        public string Prompt => Words.Of("Usar el cajero");
        public bool UsesCursor => true;
        public int Cash => client.Wallet.Wallet.Cash;
        public int Saved => client.Enterprise.Bank.Balance;

        public bool CanInteract(Interactor interactor) => true;

        public void Interact(Interactor interactor)
        {
            client = interactor;
            interactor.Input.OpenModal(this);
        }

        public int PutMoney(int amount) => client.Enterprise.Bank.Deposit(client.Wallet.Wallet, amount);

        public int TakeMoney(int amount) => client.Enterprise.Bank.Withdraw(client.Wallet.Wallet, amount);

        public void Close() => client.Input.CloseModal();

        public void Tick(ModalInput input) { }

        public void OnClosed() { }
    }
}
