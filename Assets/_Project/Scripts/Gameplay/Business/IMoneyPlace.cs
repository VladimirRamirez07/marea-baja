namespace MareaBaja.Gameplay
{
    /// <summary>Somewhere to leave cash: the bank or a chest.</summary>
    public interface IMoneyPlace
    {
        /// <summary>What the player carries.</summary>
        int Cash { get; }
        int Saved { get; }
        /// <summary>Both return how much really moved.</summary>
        int PutMoney(int amount);
        int TakeMoney(int amount);
    }
}
