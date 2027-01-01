using System;

namespace MareaBaja.Core
{
    /// <summary>Cash in hand. It never goes below zero.</summary>
    public sealed class Wallet
    {
        public event Action Changed;

        public int Cash { get; private set; }

        /// <summary>Everything earned by selling, without counting expenses.</summary>
        public int TotalEarned { get; private set; }

        public Wallet(int cash = 0) => Cash = Math.Max(0, cash);

        public void Earn(int amount)
        {
            if (amount <= 0) return;
            TotalEarned += amount;
            Receive(amount);
        }

        /// <summary>Money that is not profit, such as a bank withdrawal.</summary>
        public void Receive(int amount)
        {
            if (amount <= 0) return;
            Cash += amount;
            Changed?.Invoke();
        }

        public void Restore(int cash, int totalEarned)
        {
            Cash = Math.Max(0, cash);
            TotalEarned = Math.Max(0, totalEarned);
            Changed?.Invoke();
        }

        public bool TrySpend(int amount)
        {
            if (amount < 0 || amount > Cash) return false;
            if (amount == 0) return true;
            Cash -= amount;
            Changed?.Invoke();
            return true;
        }
    }
}
