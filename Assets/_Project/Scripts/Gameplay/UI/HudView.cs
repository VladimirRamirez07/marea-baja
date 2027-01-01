using MareaBaja.Core;
using UnityEngine;
using UnityEngine.UIElements;

namespace MareaBaja.Gameplay
{
    /// <summary>Draws the crosshair, the interaction prompt, the hotbar and the pause screen.</summary>
    [RequireComponent(typeof(UIDocument))]
    public sealed class HudView : MonoBehaviour
    {
        [SerializeField] PlayerInputReader input;
        [SerializeField] PlayerInventory inventory;
        [SerializeField] Interactor interactor;

        struct SlotView
        {
            public VisualElement Root;
            public VisualElement Swatch;
            public Label Count;
        }

        readonly SlotView[] slots = new SlotView[Hotbar.Size];
        VisualElement crosshair, prompt, pause;
        Label promptText, itemName;

        void OnEnable()
        {
            var root = GetComponent<UIDocument>().rootVisualElement;
            crosshair = root.Q("crosshair");
            prompt = root.Q("prompt");
            promptText = root.Q<Label>("prompt-text");
            itemName = root.Q<Label>("item-name");
            pause = root.Q("pause");
            BuildSlots(root.Q("hotbar"));
            inventory.Hotbar.Changed += RefreshHotbar;
            RefreshHotbar();
        }

        void OnDisable() => inventory.Hotbar.Changed -= RefreshHotbar;

        void Update()
        {
            var current = input.IsPaused ? null : interactor.Current;
            bool usable = current != null && current.CanInteract(interactor);
            prompt.EnableInClassList("hidden", current == null);
            prompt.EnableInClassList("prompt--blocked", current != null && !usable);
            crosshair.EnableInClassList("crosshair--active", usable);
            if (current != null) promptText.text = current.Prompt;
            pause.EnableInClassList("hidden", !input.IsPaused);
        }

        void BuildSlots(VisualElement container)
        {
            container.Clear();
            for (int i = 0; i < slots.Length; i++)
            {
                var root = new VisualElement();
                root.AddToClassList("slot");
                var number = new Label((i + 1).ToString());
                number.AddToClassList("slot__number");
                var swatch = new VisualElement();
                swatch.AddToClassList("slot__swatch");
                var count = new Label();
                count.AddToClassList("slot__count");
                root.Add(swatch);
                root.Add(number);
                root.Add(count);
                container.Add(root);
                slots[i] = new SlotView { Root = root, Swatch = swatch, Count = count };
            }
        }

        void RefreshHotbar()
        {
            var hotbar = inventory.Hotbar;
            for (int i = 0; i < slots.Length; i++)
            {
                var stack = hotbar[i];
                slots[i].Root.EnableInClassList("slot--selected", i == hotbar.SelectedIndex);
                slots[i].Swatch.style.backgroundColor = stack.IsEmpty ? Color.clear : stack.Item.Color;
                slots[i].Count.text = stack.Count > 1 ? stack.Count.ToString() : string.Empty;
            }
            itemName.text = hotbar.Selected.IsEmpty ? string.Empty : hotbar.Selected.Item.DisplayName;
        }
    }
}
