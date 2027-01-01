using MareaBaja.Core;
using UnityEngine;

namespace MareaBaja.Gameplay
{
    public sealed class CashMachine : MonoBehaviour, IInteractable
    {
        public string Prompt => "Usar el cajero";

        public bool CanInteract(Interactor interactor) => true;

        public void Interact(Interactor interactor)
        {
            var dialogue = new SimpleDialogue("Cajero Banco Litoral", interactor.Input);
            Show(dialogue, interactor, string.Empty);
            interactor.Input.OpenModal(dialogue);
        }

        static void Show(SimpleDialogue dialogue, Interactor client, string result)
        {
            var bank = client.Enterprise.Bank;
            var wallet = client.Wallet.Wallet;
            int all = Mathf.Min(wallet.Cash, bank.LimitLeft);
            int some = Mathf.Min(50, all);

            DialogueOption Deposit(int amount, string label) => new DialogueOption(label, amount > 0, () =>
                Show(dialogue, client, $"Depositaste ${bank.Deposit(wallet, amount)}. "));
            DialogueOption Withdraw(int amount, string label) => new DialogueOption(label, amount > 0, () =>
                Show(dialogue, client, $"Retiraste ${bank.Withdraw(wallet, amount)}. "));

            dialogue.Say($"{result}Saldo: ${bank.Balance}. Hoy puedes depositar ${bank.LimitLeft} más sin que pregunten.",
                Deposit(some, $"Depositar ${some}"),
                Deposit(all, $"Depositar todo lo posible (${all})"),
                Withdraw(Mathf.Min(50, bank.Balance), $"Retirar ${Mathf.Min(50, bank.Balance)}"),
                Withdraw(bank.Balance, $"Retirar todo (${bank.Balance})"),
                dialogue.Close("Salir"));
        }
    }
}
