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
        [SerializeField] Phone phone;
        [SerializeField] Light flashlight;
        [SerializeField, Tooltip("Degrees per pixel.")] float mouseSensitivity = 0.09f;
        [SerializeField, Tooltip("Degrees per second.")] float stickSensitivity = 160f;

        readonly InputAction[] slots = new InputAction[Hotbar.Size];
        InputActionMap map;
        float sensitivity = 1f;
        InputAction move, lookPointer, lookStick, sprint, jump, crouch, interact, use, drop, toggleLight, pause, next, previous, scroll, togglePhone;

        public bool IsPaused { get; private set; }
        public IPlayerModal Modal { get; private set; }
        public PlayerLook Look => look;
        public PlayerMotor Motor => motor;
        public bool IsFlashlightOn => flashlight.enabled;

        /// <summary>Hands the controls to a screen or activity until it closes.</summary>
        public void OpenModal(IPlayerModal modal)
        {
            CloseModal();
            Modal = modal;
            motor.Input = default;
            UpdateCursor();
        }

        public void CloseModal()
        {
            if (Modal == null) return;
            var closing = Modal;
            Modal = null;
            UpdateCursor();
            closing.OnClosed();
        }

        public void Resume() => SetPaused(false);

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
            togglePhone = map.FindAction("Phone", true);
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
            AudioListener.pause = false;
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
        }

        /// <summary>Whoever goes to another window finds the game waiting, with the mouse free.</summary>
        void OnApplicationFocus(bool hasFocus)
        {
            if (!hasFocus && !Application.isEditor && isActiveAndEnabled && Modal == null && !IsPaused) SetPaused(true);
        }

        void Update()
        {
            if (Modal != null)
            {
                bool putAwayPhone = togglePhone.WasPressedThisFrame() && ReferenceEquals(Modal, phone);
                if (pause.WasPressedThisFrame() || putAwayPhone) CloseModal();
                else Modal.Tick(ReadModalInput());
                return;
            }

            if (pause.WasPressedThisFrame())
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

            look.Rotate(ReadLook());

            if (togglePhone.WasPressedThisFrame())
            {
                OpenModal(phone);
                return;
            }
            if (interact.WasPressedThisFrame()) interactor.TryInteract();
            if (drop.WasPressedThisFrame()) inventory.DropSelected();
            if (toggleLight.WasPressedThisFrame()) flashlight.enabled = !flashlight.enabled;
            ReadSlots();
        }

        Vector2 ReadLook() => (lookPointer.ReadValue<Vector2>() * mouseSensitivity
            + lookStick.ReadValue<Vector2>() * (stickSensitivity * Time.deltaTime)) * sensitivity;

        ModalInput ReadModalInput()
        {
            var modalInput = new ModalInput
            {
                Confirm = use.WasPressedThisFrame() || interact.WasPressedThisFrame() || jump.WasPressedThisFrame(),
                Look = ReadLook()
            };
            for (int i = 0; i < slots.Length; i++)
            {
                if (slots[i].WasPressedThisFrame()) modalInput.Number = i + 1;
            }
            return modalInput;
        }

        void ReadSlots()
        {
            for (int i = 0; i < slots.Length; i++)
            {
                if (slots[i].WasPressedThisFrame()) inventory.Hotbar.Press(i);
            }

            float wheel = scroll.ReadValue<float>();
            if (wheel < -0.01f || next.WasPressedThisFrame()) inventory.Hotbar.Cycle(1);
            else if (wheel > 0.01f || previous.WasPressedThisFrame()) inventory.Hotbar.Cycle(-1);
        }

        void SetPaused(bool paused)
        {
            IsPaused = paused;
            sensitivity = GameSettings.Sensitivity;
            if (paused) motor.Input = default;
            Time.timeScale = paused ? 0f : 1f;
            AudioListener.pause = paused;
            UpdateCursor();
        }

        void UpdateCursor()
        {
            bool free = IsPaused || (Modal != null && Modal.UsesCursor);
            Cursor.lockState = free ? CursorLockMode.None : CursorLockMode.Locked;
            Cursor.visible = free;
        }
    }
}
