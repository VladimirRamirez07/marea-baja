using MareaBaja.Core;
using UnityEngine;

namespace MareaBaja.Gameplay
{
    /// <summary>Owns the hotbar and moves items between it, the hand and the world.</summary>
    public sealed class PlayerInventory : MonoBehaviour
    {
        [SerializeField] Transform view;
        [SerializeField] Transform hand;
        [SerializeField] LayerMask obstacleMask = ~0;
        [SerializeField] float dropDistance = 0.9f;
        [SerializeField] float dropSpeed = 2f;

        ItemDefinition heldItem;
        GameObject heldVisual;

        public Hotbar Hotbar { get; } = new Hotbar();

        void OnEnable() => Hotbar.Changed += RefreshHand;
        void OnDisable() => Hotbar.Changed -= RefreshHand;

        public void DropSelected()
        {
            if (!Hotbar.Selected.IsEmpty) TownAudio.Play(Sound.Drop, 0.6f);
            SpawnInFront(Hotbar.TakeOneSelected(), 1);
        }

        /// <summary>Puts items in the hotbar. Whatever does not fit falls in front of the player.</summary>
        public void Give(ItemKey key, int count)
        {
            int left = Hotbar.Add(key, count);
            if (left > 0) SpawnInFront(key, left);
        }

        void SpawnInFront(ItemKey key, int count)
        {
            if (key.IsEmpty || key.Item.WorldPrefab == null) return;

            float distance = dropDistance;
            if (Physics.SphereCast(view.position, 0.15f, view.forward, out var hit, dropDistance, obstacleMask, QueryTriggerInteraction.Ignore))
            {
                distance = Mathf.Max(0f, hit.distance - 0.1f);
            }

            var dropped = Instantiate(key.Item.WorldPrefab, view.position + view.forward * distance, Quaternion.Euler(0f, view.eulerAngles.y, 0f));
            if (dropped.TryGetComponent<ItemPickup>(out var pickup)) pickup.SetContents(key, count);
            if (dropped.TryGetComponent<Rigidbody>(out var body)) body.linearVelocity = view.forward * dropSpeed;
        }

        void RefreshHand()
        {
            var item = Hotbar.Held.Item;
            if (item == heldItem) return;

            heldItem = item;
            if (heldVisual != null) Destroy(heldVisual);
            if (item == null || item.WorldPrefab == null) return;
            if (!item.WorldPrefab.TryGetComponent<ItemPickup>(out var pickup)) return;

            heldVisual = Instantiate(pickup.Visual.gameObject, hand);
            heldVisual.transform.SetLocalPositionAndRotation(Vector3.zero, Quaternion.identity);
        }
    }
}
