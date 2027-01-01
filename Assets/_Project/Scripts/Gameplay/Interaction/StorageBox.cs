using MareaBaja.Core;
using UnityEngine;

namespace MareaBaja.Gameplay
{
    /// <summary>Chest to leave what does not fit in the pockets.</summary>
    public sealed class StorageBox : MonoBehaviour, IInteractable, IPlayerModal
    {
        public const int Size = 16;
        public const int BigSize = 32;

        [SerializeField] Transform lid;
        [SerializeField, Tooltip("Shown once the chest is extended.")] GameObject extension;

        Interactor owner;

        public ItemContainer Contents { get; } = new ItemContainer(Size);
        public ItemContainer Pockets => owner.Inventory.Hotbar;
        public bool UsesCursor => true;
        public string Prompt => prompt;
        public bool IsExtended => Contents.Length > Size;

        string prompt = "Abrir baúl";

        bool WillExtend(Interactor interactor) => !IsExtended && interactor.Inventory.Hotbar.Held.Item != null && interactor.Inventory.Hotbar.Held.Item.Tool == ToolUse.ChestExtension;

        public bool CanInteract(Interactor interactor)
        {
            prompt = WillExtend(interactor) ? "Ampliar baúl al doble" : "Abrir baúl";
            return true;
        }

        public void Extend()
        {
            Contents.Grow(BigSize);
            extension.SetActive(true);
        }

        public void Interact(Interactor interactor)
        {
            if (WillExtend(interactor))
            {
                interactor.Inventory.Hotbar.TakeOne(interactor.Inventory.Hotbar.Held.Item);
                Extend();
                TownAudio.PlayAt(Sound.Press, transform.position);
                interactor.Messages.Post($"Ahora caben {BigSize} cosas distintas");
                return;
            }
            owner = interactor;
            interactor.Input.OpenModal(this);
        }

        public void Tick(ModalInput input)
        {
            if (input.Number > 0) Store(input.Number - 1);
        }

        public void Store(int pocketIndex) => Pockets.MoveTo(Contents, pocketIndex);

        public void Retrieve(int index) => Contents.MoveTo(Pockets, index);

        public void Close() => owner.Input.CloseModal();

        public void OnClosed() { }

        void Update()
        {
            bool open = owner != null && ReferenceEquals(owner.Input.Modal, this);
            lid.localRotation = Quaternion.RotateTowards(lid.localRotation, Quaternion.Euler(0f, 0f, open ? 70f : 0f), 300f * Time.deltaTime);
        }
    }
}
