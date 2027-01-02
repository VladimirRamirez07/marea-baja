using System.Collections.Generic;
using UnityEngine;

namespace MareaBaja.Gameplay
{
    public enum TouchKey
    {
        Interact,
        Confirm,
        Jump,
        Drop,
        Flashlight,
        Phone,

        /// <summary>Like Esc: closes what is open, or pauses.</summary>
        Back
    }

    /// <summary>What the fingers ask for. PlayerInputReader adds it to the keyboard and the gamepad.</summary>
    public sealed class TouchPad
    {
        readonly HashSet<TouchKey> pressed = new HashSet<TouchKey>();
        Vector2 turn;

        public Vector2 Move { get; set; }
        public bool Sprint { get; set; }
        public bool Crouch { get; set; }

        /// <summary>Pocket touched in this frame, from 0, or -1.</summary>
        public int Slot { get; private set; } = -1;

        public void Press(TouchKey key) => pressed.Add(key);
        public void PressSlot(int index) => Slot = index;
        public void Turn(Vector2 degrees) => turn += degrees;
        public bool Was(TouchKey key) => pressed.Contains(key);

        public Vector2 TakeTurn()
        {
            var taken = turn;
            turn = Vector2.zero;
            return taken;
        }

        /// <summary>Presses last one frame.</summary>
        public void EndFrame()
        {
            pressed.Clear();
            turn = Vector2.zero;
            Slot = -1;
        }

        public void Rest()
        {
            EndFrame();
            Move = Vector2.zero;
            Sprint = false;
        }
    }
}
