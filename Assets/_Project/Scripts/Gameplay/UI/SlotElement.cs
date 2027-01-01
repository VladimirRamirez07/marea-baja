using MareaBaja.Core;
using UnityEngine;
using UnityEngine.UIElements;

namespace MareaBaja.Gameplay
{
    /// <summary>One inventory slot: item color, a corner mark for the additive, quantity and optional key number.</summary>
    public sealed class SlotElement : VisualElement
    {
        readonly VisualElement swatch = new VisualElement();
        readonly VisualElement additive = new VisualElement();
        readonly Label count = new Label();

        public SlotElement(int number = 0, System.Action onClick = null)
        {
            AddToClassList("slot");
            swatch.AddToClassList("slot__swatch");
            additive.AddToClassList("slot__additive");
            count.AddToClassList("slot__count");
            swatch.pickingMode = additive.pickingMode = count.pickingMode = PickingMode.Ignore;
            swatch.Add(additive);
            Add(swatch);
            if (number > 0)
            {
                var label = new Label(number.ToString()) { pickingMode = PickingMode.Ignore };
                label.AddToClassList("slot__number");
                Add(label);
            }
            Add(count);

            if (onClick == null) pickingMode = PickingMode.Ignore;
            else
            {
                AddToClassList("slot--clickable");
                this.AddManipulator(new Clickable(onClick));
            }
        }

        public void Show(ItemStack stack, bool selected = false)
        {
            EnableInClassList("slot--selected", selected);
            swatch.style.backgroundColor = stack.IsEmpty ? Color.clear : stack.Item.Color;
            bool mixed = !stack.IsEmpty && stack.Key.Additive != null;
            additive.style.display = mixed ? DisplayStyle.Flex : DisplayStyle.None;
            if (mixed) additive.style.backgroundColor = stack.Key.Additive.Color;
            count.text = stack.Count > 1 ? stack.Count.ToString() : string.Empty;
            tooltip = stack.Key.DisplayName;
        }
    }
}
