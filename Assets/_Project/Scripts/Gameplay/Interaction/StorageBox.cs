using MareaBaja.Core;
using UnityEngine;

namespace MareaBaja.Gameplay
{
    /// <summary>Chest to leave what does not fit in the pockets.</summary>
    public sealed class StorageBox : MonoBehaviour, IInteractable, IPlayerModal, IMoneyPlace
    {
        public const int Size = 16;
        public const int BigSize = 32;

        [SerializeField] Transform lid;
        [SerializeField, Tooltip("Shown once the chest is extended.")] GameObject extension;

        Interactor owner;

        /// <summary>A number key chose one of the pockets.</summary>
        public event System.Action<int> PocketChosen;

        /// <summary>The player writes an amount, so the number keys are not for the pockets.</summary>
        public bool IsTyping { get; set; }

        public int Cash => owner.Wallet.Wallet.Cash;
        public int Saved { get; private set; }

        public ItemContainer Contents { get; } = new ItemContainer(Size);
        public ItemContainer Pockets => owner.Inventory.Hotbar;
        public bool UsesCursor => true;
        public string Prompt => prompt;
        public bool IsExtended => Contents.Length > Size;

        string prompt = string.Empty;

        bool WillExtend(Interactor interactor) => !IsExtended && interactor.Inventory.Hotbar.Held.Item != null && interactor.Inventory.Hotbar.Held.Item.Tool == ToolUse.ChestExtension;

        public bool CanInteract(Interactor interactor)
        {
            prompt = WillExtend(interactor) ? Words.Of("Ampliar baúl al doble") : Words.Of("Abrir baúl");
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
                interactor.Messages.Post(Words.Say($"Ahora caben {BigSize} cosas distintas"));
                return;
            }
            owner = interactor;
            interactor.Input.OpenModal(this);
        }

        public void Tick(ModalInput input)
        {
            if (input.Number > 0 && !IsTyping) PocketChosen?.Invoke(input.Number - 1);
        }

        public void Store(int pocketIndex, int count = int.MaxValue) => Pockets.MoveTo(Contents, pocketIndex, count);

        public void Retrieve(int index, int count = int.MaxValue) => Contents.MoveTo(Pockets, index, count);

        public int PutMoney(int amount)
        {
            int moved = Mathf.Clamp(amount, 0, Cash);
            if (!owner.Wallet.Wallet.TrySpend(moved)) return 0;
            Saved += moved;
            return moved;
        }

        public int TakeMoney(int amount)
        {
            int moved = Mathf.Clamp(amount, 0, Saved);
            Saved -= moved;
            owner.Wallet.Wallet.Receive(moved);
            return moved;
        }

        /// <summary>Puts back the money of a saved game.</summary>
        public void RestoreMoney(int amount) => Saved = Mathf.Max(0, amount);

        public void Close() => owner.Input.CloseModal();

        public void OnClosed() { }

        void Update()
        {
            bool open = owner != null && ReferenceEquals(owner.Input.Modal, this);
            lid.localRotation = Quaternion.RotateTowards(lid.localRotation, Quaternion.Euler(0f, 0f, open ? 70f : 0f), 300f * Time.deltaTime);
        }
    }
}
