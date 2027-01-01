namespace MareaBaja.Gameplay
{
    /// <summary>Anything the player can use by looking at it and pressing the interact key.</summary>
    public interface IInteractable
    {
        string Prompt { get; }
        bool CanInteract(Interactor interactor);
        void Interact(Interactor interactor);
    }
}
