using System;

namespace MareaBaja.Core
{
    /// <summary>Clean money. The police cannot touch it and it pays for the big things.</summary>
    public sealed class BankAccount
    {
        public int Balance { get; private set; }

        /// <summary>Deposits as much as the cash allows. Returns the amount.</summary>
        public int Deposit(Wallet wallet, int amount)
        {
            int accepted = Math.Min(amount, wallet.Cash);
            if (accepted <= 0) return 0;
            wallet.TrySpend(accepted);
            Balance += accepted;
            return accepted;
        }

        public int Withdraw(Wallet wallet, int amount)
        {
            int accepted = Math.Min(amount, Balance);
            if (accepted <= 0) return 0;
            Balance -= accepted;
            wallet.Receive(accepted);
            return accepted;
        }

        public bool TryPay(int amount)
        {
            if (amount < 0 || amount > Balance) return false;
            Balance -= amount;
            return true;
        }

        public void ReceiveIncome(int amount) => Balance += Math.Max(0, amount);

        public void Restore(int balance) => Balance = Math.Max(0, balance);
    }
}
