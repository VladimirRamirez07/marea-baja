using System;

namespace MareaBaja.Core
{
    /// <summary>Clean money. Deposits have a daily limit, because nobody explains where the cash comes from.</summary>
    public sealed class BankAccount
    {
        public const int BaseDailyLimit = 100;

        public int Balance { get; private set; }
        public int ExtraLimit { get; private set; }
        public int DepositedToday { get; private set; }
        public int DailyLimit => BaseDailyLimit + ExtraLimit;
        public int LimitLeft => Math.Max(0, DailyLimit - DepositedToday);

        /// <summary>Deposits as much as the cash and the limit allow. Returns the amount.</summary>
        public int Deposit(Wallet wallet, int amount)
        {
            int accepted = Math.Min(Math.Min(amount, wallet.Cash), LimitLeft);
            if (accepted <= 0) return 0;
            wallet.TrySpend(accepted);
            Balance += accepted;
            DepositedToday += accepted;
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

        public void RaiseLimit(int amount) => ExtraLimit += Math.Max(0, amount);

        public void StartDay() => DepositedToday = 0;

        public void Restore(int balance, int extraLimit, int depositedToday)
        {
            Balance = Math.Max(0, balance);
            ExtraLimit = Math.Max(0, extraLimit);
            DepositedToday = Math.Max(0, depositedToday);
        }
    }
}
