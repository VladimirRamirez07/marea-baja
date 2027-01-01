using MareaBaja.Core;
using UnityEngine;

namespace MareaBaja.Gameplay
{
    /// <summary>Chest to leave what does not fit in the pockets.</summary>
    public sealed class StorageBox : MonoBehaviour, IInteractable, IPlayerModal
    {
        public const int Size = 16;

        [SerializeField] Transform lid;

        Interactor owner;

        public ItemContainer Contents { get; } = new ItemContainer(Size);
        public ItemContainer Pockets => owner.Inventory.Hotbar;
        public bool UsesCursor => true;
        public string Prompt => "Abrir baúl";

        public bool CanInteract(Interactor interactor) => true;

        public void Interact(Interactor interactor)
        {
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
