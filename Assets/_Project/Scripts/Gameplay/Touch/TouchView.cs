using System.Collections.Generic;
using System.Linq;
using MareaBaja.Core;
using UnityEngine;
using UnityEngine.InputSystem.EnhancedTouch;
using UnityEngine.UIElements;
using Finger = UnityEngine.InputSystem.EnhancedTouch.Touch;
using Phase = UnityEngine.InputSystem.TouchPhase;

namespace MareaBaja.Gameplay
{
    /// <summary>
    /// The controls of a phone: a stick under the left thumb, the view under the right one and buttons that only appear when they are useful.
    /// It reads the fingers by itself, because both thumbs work at the same time.
    /// </summary>
    [DefaultExecutionOrder(-150)]
    [RequireComponent(typeof(UIDocument))]
    public sealed class TouchView : MonoBehaviour
    {
        /// <summary>Height of the interface on a phone. Smaller than on a monitor, so everything looks bigger.</summary>
        const int PhoneHeight = 800;

        const float MenuMargin = 80f;
        const float MenuWidth = 700f;
        const float StickReach = 95f;
        const float SprintReach = 150f;
        const float DegreesPerPoint = 0.17f;
        const float StickSide = 0.4f;
        const float StickTop = 0.28f;

        enum Job
        {
            Nothing,
            Move,
            Look
        }

        sealed class Hold
        {
            public Job Job;
            public Vector2 Start, Last;
            public TouchButton Button;
        }

        readonly Dictionary<int, Hold> holds = new Dictionary<int, Hold>();
        readonly List<TouchButton> buttons = new List<TouchButton>();
        PlayerInputReader input;
        PlayerInventory inventory;
        Interactor interactor;
        VisualElement root, layer, stick, knob, prompt;
        VisualElement[] slots;
        TouchButton use, jump, crouch, drop, flashlight, phone, pause, close;
        Rect safe;

        TouchPad Pad => input.Touch;

        /// <summary>Adds the controls to the interface of a phone. On a computer it does nothing.</summary>
        public static void AddTo(UIDocument document, PlayerInputReader reader, PlayerInventory pockets, Interactor hands)
        {
            if (!GameSettings.IsTouch || document.GetComponent<TouchView>() != null) return;
            document.gameObject.AddComponent<TouchView>().Begin(document, reader, pockets, hands);
        }

        void Begin(UIDocument document, PlayerInputReader reader, PlayerInventory pockets, Interactor hands)
        {
            input = reader;
            inventory = pockets;
            interactor = hands;
            root = document.rootVisualElement;
            root.AddToClassList("touch");
            // In the editor this would change the file of the project.
            if (!Application.isEditor) document.panelSettings.referenceResolution = new Vector2Int(PhoneHeight * 16 / 9, PhoneHeight);

            prompt = root.Q("prompt");
            slots = root.Q("hotbar").Children().ToArray();
            layer = Part("touch-layer");
            stick = Part("touch-stick");
            knob = Part("touch-stick__knob");
            stick.Add(knob);
            layer.Add(stick);
            use = Add(TouchKey.Interact, TouchIcon.Hand, "touch-button--use");
            jump = Add(TouchKey.Jump, TouchIcon.Jump, "touch-button--jump");
            crouch = Add(TouchKey.Jump, TouchIcon.Crouch, "touch-button--crouch");
            drop = Add(TouchKey.Drop, TouchIcon.Drop, "touch-button--drop");
            flashlight = Add(TouchKey.Flashlight, TouchIcon.Flashlight, "touch-button--flashlight");
            phone = Add(TouchKey.Phone, TouchIcon.Phone, "touch-button--phone");
            pause = Add(TouchKey.Back, TouchIcon.Pause, "touch-button--pause");
            close = Add(TouchKey.Back, TouchIcon.Close, "touch-button--close");
            root.Insert(root.IndexOf(root.Q("menu")), layer);
        }

        void OnEnable() => EnhancedTouchSupport.Enable();

        void OnDisable()
        {
            EnhancedTouchSupport.Disable();
            holds.Clear();
        }

        void Update()
        {
            FitScreen();
            Refresh();
            foreach (var finger in Finger.activeTouches)
            {
                var point = RuntimePanelUtils.ScreenToPanel(root.panel, new Vector2(finger.screenPosition.x, Screen.height - finger.screenPosition.y));
                switch (finger.phase)
                {
                    case Phase.Began: Touch(finger.touchId, point); break;
                    case Phase.Moved: Drag(finger.touchId, point); break;
                    case Phase.Ended:
                    case Phase.Canceled: Release(finger.touchId); break;
                }
            }
        }

        bool IsPlaying => GameSession.Mode != SessionMode.Menu && !input.IsPaused && input.Modal == null;
        bool TurnsHead => IsPlaying || input.Modal is HidingSpot;

        /// <summary>Shows what is useful now.</summary>
        void Refresh()
        {
            bool playing = IsPlaying;
            bool inGame = GameSession.Mode != SessionMode.Menu && !input.IsPaused;
            var hands = inventory.Hotbar;
            layer.EnableInClassList("hidden", !inGame);
            use.Show(playing ? interactor.Current != null && interactor.Current.CanInteract(interactor) : input.Modal is HidingSpot);
            jump.Show(playing);
            crouch.Show(playing);
            drop.Show(playing && !hands.IsPutAway && !hands.Held.IsEmpty);
            flashlight.Show(playing);
            phone.Show(playing);
            pause.Show(playing);
            close.Show(inGame && input.Modal != null && !(input.Modal is HidingSpot));
            crouch.EnableInClassList("touch-button--on", Pad.Crouch);
            flashlight.EnableInClassList("touch-button--on", input.IsFlashlightOn);
            stick.EnableInClassList("hidden", !playing);
            if (!playing) Let(Job.Move);
            if (!TurnsHead) Let(Job.Look);
        }

        public void Touch(int id, Vector2 point)
        {
            var hold = holds[id] = new Hold { Start = point, Last = point };
            if (layer.ClassListContains("hidden")) return;

            hold.Button = buttons.FirstOrDefault(button => button.Contains(point));
            if (hold.Button != null)
            {
                hold.Button.AddToClassList("touch-button--pressed");
                Press(hold.Button);
                return;
            }
            if (input.Modal is MixingStation)
            {
                Pad.Press(TouchKey.Confirm);
                return;
            }
            if (!TurnsHead) return;
            if (IsPlaying)
            {
                int slot = System.Array.FindIndex(slots, place => place.worldBound.Contains(point));
                if (slot >= 0)
                {
                    Pad.PressSlot(slot);
                    return;
                }
                if (use.IsShown && prompt.Children().Any(part => part.worldBound.Contains(point)))
                {
                    Pad.Press(TouchKey.Interact);
                    return;
                }
                var size = layer.worldBound;
                if (point.x < size.xMin + size.width * StickSide && point.y > size.yMin + size.height * StickTop && !IsBusy(Job.Move))
                {
                    hold.Job = Job.Move;
                    PlaceStick(point);
                    return;
                }
            }
            if (!IsBusy(Job.Look)) hold.Job = Job.Look;
        }

        void Press(TouchButton button)
        {
            if (button == crouch)
            {
                Pad.Crouch = !Pad.Crouch;
                return;
            }
            if (button == jump && Pad.Crouch)
            {
                Pad.Crouch = false;
                return;
            }
            Pad.Press(button == use && input.Modal != null ? TouchKey.Confirm : button.Key);
        }

        public void Drag(int id, Vector2 point)
        {
            if (!holds.TryGetValue(id, out var hold)) return;
            var step = point - hold.Last;
            hold.Last = point;
            if (hold.Job == Job.Look) Pad.Turn(new Vector2(step.x, -step.y) * DegreesPerPoint);
            if (hold.Job != Job.Move) return;
            var push = point - hold.Start;
            Pad.Move = Vector2.ClampMagnitude(new Vector2(push.x, -push.y) / StickReach, 1f);
            Pad.Sprint = push.magnitude > SprintReach && -push.y > Mathf.Abs(push.x) * 0.5f;
            stick.EnableInClassList("touch-stick--sprint", Pad.Sprint);
            var shown = Vector2.ClampMagnitude(push, StickReach);
            knob.style.translate = new Translate(shown.x, shown.y);
        }

        public void Release(int id)
        {
            if (!holds.Remove(id, out var hold)) return;
            hold.Button?.RemoveFromClassList("touch-button--pressed");
            if (hold.Job == Job.Move) RestStick();
        }

        bool IsBusy(Job job) => holds.Values.Any(hold => hold.Job == job);

        /// <summary>The fingers that are still on the glass do nothing until they touch again.</summary>
        void Let(Job job)
        {
            foreach (var hold in holds.Values)
            {
                if (hold.Job != job) continue;
                hold.Job = Job.Nothing;
                if (job == Job.Move) RestStick();
            }
        }

        void PlaceStick(Vector2 point)
        {
            var local = layer.WorldToLocal(point);
            stick.style.left = local.x - stick.resolvedStyle.width * 0.5f;
            stick.style.top = local.y - stick.resolvedStyle.height * 0.5f;
            stick.style.bottom = StyleKeyword.Auto;
            stick.AddToClassList("touch-stick--held");
        }

        void RestStick()
        {
            Pad.Move = Vector2.zero;
            Pad.Sprint = false;
            stick.RemoveFromClassList("touch-stick--held");
            stick.RemoveFromClassList("touch-stick--sprint");
            stick.style.left = stick.style.top = stick.style.bottom = StyleKeyword.Null;
            knob.style.translate = StyleKeyword.Null;
        }

        /// <summary>Nothing important goes under the camera of the phone or the round corners.</summary>
        void FitScreen()
        {
            if (Screen.safeArea == safe || Screen.width == 0) return;
            safe = Screen.safeArea;
            float scale = PhoneHeight / (float)Screen.height;
            // The same on both sides: the crosshair has to stay in the middle of the picture.
            float side = Mathf.Max(safe.xMin, Screen.width - safe.xMax) * scale;
            foreach (var part in new[] { root.Q("hud"), layer }) part.style.marginLeft = part.style.marginRight = side;
            var menu = root.Q(className: "menu__side");
            menu.style.paddingLeft = MenuMargin + side;
            menu.style.width = MenuWidth + side;
        }

        TouchButton Add(TouchKey key, TouchIcon icon, string style)
        {
            var button = new TouchButton(key, icon, style);
            buttons.Add(button);
            layer.Add(button);
            return button;
        }

        static VisualElement Part(string style)
        {
            var part = new VisualElement { pickingMode = PickingMode.Ignore };
            part.AddToClassList(style);
            return part;
        }
    }
}
