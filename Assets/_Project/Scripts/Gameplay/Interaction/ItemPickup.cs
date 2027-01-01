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

        bool hasRoom = true;

        public Transform Visual => visual;
        public ItemDefinition Item => item;

        public string Prompt
        {
            get
            {
                if (!hasRoom) return "Inventario lleno";
                return count > 1 ? $"Recoger {item.DisplayName} x{count}" : $"Recoger {item.DisplayName}";
            }
        }

        public void SetCount(int value) => count = Mathf.Max(1, value);

        public bool CanInteract(Interactor interactor)
        {
            hasRoom = interactor.Inventory.Hotbar.HasRoomFor(item);
            return hasRoom;
        }

        public void Interact(Interactor interactor)
        {
            int left = interactor.Inventory.Hotbar.Add(item, count);
            if (left > 0) count = left;
            else Destroy(gameObject);
        }
    }
}
