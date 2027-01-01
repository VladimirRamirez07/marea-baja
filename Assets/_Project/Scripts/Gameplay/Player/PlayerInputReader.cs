using MareaBaja.Core;
using UnityEngine;
using UnityEngine.InputSystem;

namespace MareaBaja.Gameplay
{
    /// <summary>Translates devices into player intentions. It is the only player script that reads input.</summary>
    [DefaultExecutionOrder(-100)]
    public sealed class PlayerInputReader : MonoBehaviour
    {
        [SerializeField] InputActionAsset actions;
        [SerializeField] PlayerMotor motor;
        [SerializeField] PlayerLook look;
        [SerializeField] Interactor interactor;
        [SerializeField] PlayerInventory inventory;
        [SerializeField] Light flashlight;
        [SerializeField, Tooltip("Degrees per pixel.")] float mouseSensitivity = 0.09f;
        [SerializeField, Tooltip("Degrees per second.")] float stickSensitivity = 160f;

        readonly InputAction[] slots = new InputAction[Hotbar.Size];
        InputActionMap map;
        InputAction move, lookPointer, lookStick, sprint, jump, crouch, interact, use, drop, toggleLight, pause, next, previous, scroll;

        public bool IsPaused { get; private set; }

        void Awake()
        {
            map = actions.FindActionMap("Player", true);
            move = map.FindAction("Move", true);
            lookPointer = map.FindAction("LookPointer", true);
            lookStick = map.FindAction("LookStick", true);
            sprint = map.FindAction("Sprint", true);
            jump = map.FindAction("Jump", true);
            crouch = map.FindAction("Crouch", true);
            interact = map.FindAction("Interact", true);
            use = map.FindAction("Use", true);
            drop = map.FindAction("Drop", true);
            toggleLight = map.FindAction("Flashlight", true);
            pause = map.FindAction("Pause", true);
            next = map.FindAction("NextSlot", true);
            previous = map.FindAction("PreviousSlot", true);
            scroll = map.FindAction("SlotScroll", true);
            for (int i = 0; i < slots.Length; i++) slots[i] = map.FindAction("Slot" + (i + 1), true);
        }

        void OnEnable()
        {
            map.Enable();
            SetPaused(false);
        }

        void OnDisable()
        {
            map.Disable();
            motor.Input = default;
            Time.timeScale = 1f;
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
        }

        void Update()
        {
            if (pause.WasPressedThisFrame() || (IsPaused && use.WasPressedThisFrame()))
            {
                SetPaused(!IsPaused);
                return;
            }
            if (IsPaused) return;

            motor.Input = new MotorInput
            {
                Move = move.ReadValue<Vector2>(),
                Sprint = sprint.IsPressed(),
                Crouch = crouch.IsPressed(),
                JumpPressed = jump.WasPressedThisFrame()
            };

            look.Rotate(lookPointer.ReadValue<Vector2>() * mouseSensitivity
                + lookStick.ReadValue<Vector2>() * (stickSensitivity * Time.deltaTime));

            if (interact.WasPressedThisFrame()) interactor.TryInteract();
            if (drop.WasPressedThisFrame()) inventory.DropSelected();
            if (toggleLight.WasPressedThisFrame()) flashlight.enabled = !flashlight.enabled;
            ReadSlots();
        }

        void ReadSlots()
        {
            for (int i = 0; i < slots.Length; i++)
            {
                if (slots[i].WasPressedThisFrame()) inventory.Hotbar.Select(i);
            }

            float wheel = scroll.ReadValue<float>();
            if (wheel < -0.01f || next.WasPressedThisFrame()) inventory.Hotbar.Cycle(1);
            else if (wheel > 0.01f || previous.WasPressedThisFrame()) inventory.Hotbar.Cycle(-1);
        }

        void SetPaused(bool paused)
        {
            IsPaused = paused;
            if (paused) motor.Input = default;
            Time.timeScale = paused ? 0f : 1f;
            Cursor.lockState = paused ? CursorLockMode.None : CursorLockMode.Locked;
            Cursor.visible = paused;
        }
    }
}
