using System;
using UnityEngine;
using UnityEngine.UIElements;

namespace MareaBaja.Gameplay
{
    /// <summary>A number to write, with a button on each side. It never leaves its limits.</summary>
    public sealed class AmountField : VisualElement
    {
        readonly TextField field = new TextField { maxLength = 7, selectAllOnFocus = true, selectAllOnMouseUp = false };
        int value, max;

        public AmountField(int step)
        {
            AddToClassList("amount");
            field.AddToClassList("amount__field");
            Add(StepButton("-", -step));
            Add(field);
            Add(StepButton("+", step));
            field.RegisterValueChangedCallback(change => Read(change.newValue));
            field.RegisterCallback<FocusOutEvent>(_ => Write());
            field.RegisterCallback<KeyDownEvent>(OnKey, TrickleDown.TrickleDown);
        }

        public event Action Changed;

        /// <summary>Enter was pressed.</summary>
        public event Action Confirmed;

        public int Value => value;
        public bool IsTyping { get; private set; }

        Button StepButton(string text, int change)
        {
            var button = new Button(() => Set(value + change)) { text = text, focusable = false };
            button.AddToClassList("amount__step");
            return button;
        }

        void OnKey(KeyDownEvent key)
        {
            if (key.keyCode != KeyCode.Return && key.keyCode != KeyCode.KeypadEnter) return;
            key.StopPropagation();
            Confirmed?.Invoke();
        }

        void Read(string text)
        {
            int written = 0;
            foreach (char letter in text)
            {
                if (letter >= '0' && letter <= '9') written = Mathf.Min(written * 10 + (letter - '0'), 9999999);
            }
            value = Mathf.Min(written, max);
            // While somebody writes, an empty box is fine.
            if (text.Length > 0 && text != value.ToString()) Write();
            Changed?.Invoke();
        }

        void Write() => field.SetValueWithoutNotify(value.ToString());

        public void SetMax(int limit)
        {
            max = Mathf.Max(0, limit);
            if (value > max) Set(max);
        }

        public void Set(int amount)
        {
            value = Mathf.Clamp(amount, 0, max);
            Write();
            Changed?.Invoke();
        }

        /// <summary>Ready to write. It waits a moment, so the key that opened it is not written too.</summary>
        public void StartTyping() => schedule.Execute(() => field.Focus()).ExecuteLater(60);

        /// <summary>Call it every frame that the field is on screen.</summary>
        public void Refresh() => IsTyping = field.panel != null && field.panel.focusController.focusedElement is VisualElement focused && (focused == field || field.Contains(focused));
    }
}
