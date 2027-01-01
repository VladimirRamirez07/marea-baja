using UnityEngine;

namespace MareaBaja.Gameplay
{
    /// <summary>The player's phone: pending orders and contacts.</summary>
    public sealed class Phone : MonoBehaviour, IPlayerModal
    {
        [SerializeField] TownDirectory town;

        public TownDirectory Town => town;
        public bool UsesCursor => true;

        public void Tick(ModalInput input) { }

        public void OnClosed() { }
    }
}
