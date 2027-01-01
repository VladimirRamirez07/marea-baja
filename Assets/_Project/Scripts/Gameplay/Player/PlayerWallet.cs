using MareaBaja.Core;
using UnityEngine;

namespace MareaBaja.Gameplay
{
    /// <summary>The player's cash and the upgrades bought with it.</summary>
    public sealed class PlayerWallet : MonoBehaviour
    {
        [SerializeField, Min(0)] int startingCash = 20;

        Wallet wallet;

        public Wallet Wallet => wallet ??= new Wallet(startingCash);
        public bool HasBigPot { get; private set; }

        public void UnlockBigPot() => HasBigPot = true;

        public void Restore(int cash, int totalEarned, bool bigPot)
        {
            Wallet.Restore(cash, totalEarned);
            HasBigPot = bigPot;
        }
    }
}
