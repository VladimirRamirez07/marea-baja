using System;

namespace MareaBaja.Core
{
    /// <summary>Cash in hand. It never goes below zero.</summary>
    public sealed class Wallet
    {
        public event Action Changed;

        public int Cash { get; private set; }

        public Wallet(int cash = 0) => Cash = Math.Max(0, cash);

        public void Earn(int amount)
        {
            if (amount <= 0) return;
            Cash += amount;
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
