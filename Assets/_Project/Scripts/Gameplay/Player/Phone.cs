using UnityEngine;

namespace MareaBaja.Gameplay
{
    /// <summary>The player's phone: orders, contacts, business and map.</summary>
    public sealed class Phone : MonoBehaviour, IPlayerModal
    {
        [SerializeField] TownDirectory town;
        [SerializeField] Interactor owner;

        public TownDirectory Town => town;
        public Interactor Owner => owner;
        public bool UsesCursor => true;

        /// <summary>Page asked with a number key, or -1.</summary>
        public int PageRequest { get; private set; } = -1;

        public int TakePageRequest()
        {
            int page = PageRequest;
            PageRequest = -1;
            return page;
        }

        public void Tick(ModalInput input)
        {
            if (input.Number >= 1 && input.Number <= 4) PageRequest = input.Number - 1;
        }

        public void OnClosed() => PageRequest = -1;
    }
}
