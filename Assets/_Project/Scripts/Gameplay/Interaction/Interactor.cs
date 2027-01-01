using UnityEngine;

namespace MareaBaja.Gameplay
{
    /// <summary>Finds what the player is looking at and lets them use it.</summary>
    public sealed class Interactor : MonoBehaviour
    {
        [SerializeField] Transform view;
        [SerializeField] PlayerInventory inventory;
        [SerializeField] PlayerWallet wallet;
        [SerializeField] PlayerMessages messages;
        [SerializeField] PlayerInputReader input;
        [SerializeField] LawSystem law;
        [SerializeField] Enterprise enterprise;
        [SerializeField] StoryDirector story;
        [SerializeField] LayerMask mask = ~0;
        [SerializeField] float range = 2.4f;
        [SerializeField, Tooltip("Forgiveness for small objects.")] float assistRadius = 0.12f;

        public IInteractable Current { get; private set; }
        public PlayerInventory Inventory => inventory;
        public PlayerWallet Wallet => wallet;
        public PlayerMessages Messages => messages;
        public PlayerInputReader Input => input;
        public LawSystem Law => law;
        public Enterprise Enterprise => enterprise;
        public StoryDirector Story => story;

        void Update() => Current = Find();

        public bool TryInteract()
        {
            Current = Find();
            if (Current == null || !Current.CanInteract(this)) return false;
            Current.Interact(this);
            return true;
        }

        IInteractable Find()
        {
            float reach = range;
            if (Physics.Raycast(view.position, view.forward, out var hit, range, mask, QueryTriggerInteraction.Ignore))
            {
                var direct = hit.collider.GetComponentInParent<IInteractable>();
                if (direct != null) return direct;
                reach = hit.distance;
            }

            return Physics.SphereCast(view.position, assistRadius, view.forward, out hit, reach, mask, QueryTriggerInteraction.Ignore)
                ? hit.collider.GetComponentInParent<IInteractable>()
                : null;
        }
    }
}
