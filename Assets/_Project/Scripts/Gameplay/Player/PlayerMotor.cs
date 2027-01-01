using UnityEngine;

namespace MareaBaja.Gameplay
{
    public struct MotorInput
    {
        public Vector2 Move;
        public bool Sprint;
        public bool Crouch;
        public bool JumpPressed;
    }

    /// <summary>First-person body: walking, sprinting, crouching and jumping. It knows nothing about devices.</summary>
    [RequireComponent(typeof(CharacterController))]
    public sealed class PlayerMotor : MonoBehaviour
    {
        const float GroundStick = 2f;

        [SerializeField] MovementSettings settings;
        [SerializeField] Transform head;
        [SerializeField] LayerMask obstacleMask = ~0;

        CharacterController controller;
        Vector3 planarVelocity;
        float verticalVelocity;
        float lastGroundedTime = float.NegativeInfinity;
        float jumpPressedTime = float.NegativeInfinity;

        public MotorInput Input { get; set; }
        public bool IsGrounded => controller.isGrounded;
        public bool IsCrouching { get; private set; }
        public bool IsSprinting { get; private set; }
        public float PlanarSpeed => planarVelocity.magnitude;
        public float Height => controller.height;

        void Awake()
        {
            controller = GetComponent<CharacterController>();
            SetHeight(settings.standingHeight);
        }

        void Update()
        {
            float dt = Time.deltaTime;
            if (dt <= 0f || !controller.enabled) return;

            if (Input.JumpPressed) jumpPressedTime = Time.time;
            if (controller.isGrounded) lastGroundedTime = Time.time;

            UpdateStance(dt);
            UpdatePlanarVelocity(dt);
            UpdateVerticalVelocity(dt);

            var flags = controller.Move((planarVelocity + Vector3.up * verticalVelocity) * dt);
            if ((flags & CollisionFlags.Above) != 0 && verticalVelocity > 0f) verticalVelocity = 0f;
        }

        /// <summary>Places the body somewhere without collisions, such as inside a hiding spot. Teleport brings it back.</summary>
        public void Freeze(Vector3 position)
        {
            controller.enabled = false;
            transform.position = position;
            planarVelocity = Vector3.zero;
            verticalVelocity = 0f;
            IsSprinting = false;
        }

        public void Teleport(Vector3 position, float yaw)
        {
            controller.enabled = false;
            transform.SetPositionAndRotation(position, Quaternion.Euler(0f, yaw, 0f));
            controller.enabled = true;
            planarVelocity = Vector3.zero;
            verticalVelocity = 0f;
        }

        void UpdateStance(float dt)
        {
            IsCrouching = Input.Crouch || (IsCrouching && !CanStandUp());
            float target = IsCrouching ? settings.crouchingHeight : settings.standingHeight;
            SetHeight(Mathf.MoveTowards(controller.height, target, settings.crouchTransitionSpeed * dt));
        }

        void UpdatePlanarVelocity(float dt)
        {
            var move = Vector2.ClampMagnitude(Input.Move, 1f);
            IsSprinting = Input.Sprint && !IsCrouching && move.y > 0.1f;

            float speed = IsCrouching ? settings.crouchSpeed : IsSprinting ? settings.sprintSpeed : settings.walkSpeed;
            var wish = transform.TransformDirection(new Vector3(move.x, 0f, move.y)) * speed;
            float acceleration = controller.isGrounded ? settings.groundAcceleration : settings.airAcceleration;
            planarVelocity = Vector3.MoveTowards(planarVelocity, wish, acceleration * dt);
        }

        void UpdateVerticalVelocity(float dt)
        {
            if (controller.isGrounded && verticalVelocity < 0f) verticalVelocity = -GroundStick;

            bool wantsJump = Time.time - jumpPressedTime <= settings.jumpBuffer;
            bool canJump = Time.time - lastGroundedTime <= settings.coyoteTime && !IsCrouching;
            if (wantsJump && canJump)
            {
                verticalVelocity = settings.JumpSpeed;
                if (IsSprinting) planarVelocity *= settings.sprintJumpBoost;
                jumpPressedTime = float.NegativeInfinity;
                lastGroundedTime = float.NegativeInfinity;
            }

            verticalVelocity -= settings.gravity * dt;
        }

        bool CanStandUp()
        {
            float radius = controller.radius * 0.95f;
            var origin = transform.position + Vector3.up * (controller.height - radius);
            float distance = settings.standingHeight - controller.height + 0.05f;
            return !Physics.SphereCast(origin, radius, Vector3.up, out _, distance, obstacleMask, QueryTriggerInteraction.Ignore);
        }

        void SetHeight(float height)
        {
            controller.height = height;
            controller.center = Vector3.up * (height * 0.5f);
            head.localPosition = Vector3.up * (height - settings.eyeOffset);
        }
    }
}
