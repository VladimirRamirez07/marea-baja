using UnityEngine;

namespace MareaBaja.Gameplay
{
    [CreateAssetMenu(menuName = "Marea Baja/Movement Settings", fileName = "MovementSettings")]
    public sealed class MovementSettings : ScriptableObject
    {
        [Header("Speed (m/s)")]
        public float walkSpeed = 4f;
        public float sprintSpeed = 6.5f;
        public float crouchSpeed = 2f;

        [Header("Acceleration (m/s2)")]
        public float groundAcceleration = 45f;
        public float airAcceleration = 8f;

        [Header("Jump")]
        public float jumpHeight = 1f;
        public float gravity = 20f;
        [Tooltip("Horizontal speed multiplier when jumping while sprinting.")]
        public float sprintJumpBoost = 1.15f;
        [Tooltip("Time after leaving a ledge in which a jump is still accepted.")]
        public float coyoteTime = 0.1f;
        [Tooltip("Time before landing in which a jump press is remembered.")]
        public float jumpBuffer = 0.12f;

        [Header("Body")]
        public float standingHeight = 1.8f;
        public float crouchingHeight = 1.1f;
        public float crouchTransitionSpeed = 6f;
        public float eyeOffset = 0.14f;

        public float JumpSpeed => Mathf.Sqrt(2f * gravity * jumpHeight);
    }
}
