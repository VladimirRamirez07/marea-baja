using MareaBaja.Core;
using UnityEngine;

namespace MareaBaja.Gameplay
{
    /// <summary>An item lying in the world that the player can put in the hotbar.</summary>
    public sealed class ItemPickup : MonoBehaviour, IInteractable
    {
        [SerializeField] ItemDefinition item;
        [SerializeField, Min(1)] int count = 1;
        [SerializeField] Transform visual;

        ItemKey contents;
        bool hasRoom = true;

        public Transform Visual => visual;
        public ItemDefinition Item => item;
        public ItemKey Contents => contents.IsEmpty ? item : contents;

        public string Prompt
        {
            get
            {
                if (!hasRoom) return Words.Of("Inventario lleno");
                return count > 1 ? Words.Say($"Recoger {Contents.DisplayName} x{count}") : Words.Say($"Recoger {Contents.DisplayName}");
            }
        }

        public int Count => count;

        public void SetCount(int value) => count = Mathf.Max(1, value);

        public void SetContents(ItemKey key, int value)
        {
            contents = key;
            SetCount(value);
        }

        public bool CanInteract(Interactor interactor)
        {
            hasRoom = interactor.Inventory.Hotbar.HasRoomFor(Contents);
            return hasRoom;
        }

        public void Interact(Interactor interactor)
        {
            TownAudio.Play(Sound.Pickup, 0.6f);
            int left = interactor.Inventory.Hotbar.Add(Contents, count);
            if (left > 0) count = left;
            else Destroy(gameObject);
        }
    }
}
