using UnityEngine;

namespace MareaBaja.Gameplay
{
    public struct ModalInput
    {
        public bool Confirm;
        /// <summary>Number key pressed this frame, from 1 to 8, or 0.</summary>
        public int Number;
        /// <summary>Camera movement in degrees.</summary>
        public Vector2 Look;
    }

    /// <summary>A screen or activity that takes the controls away from the body, such as a shop.</summary>
    public interface IPlayerModal
    {
        bool UsesCursor { get; }
        void Tick(ModalInput input);
        void OnClosed();
    }
}
