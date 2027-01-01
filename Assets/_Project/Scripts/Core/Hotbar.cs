using System;

namespace MareaBaja.Core
{
    public readonly struct ItemStack
    {
        public readonly ItemDefinition Item;
        public readonly int Count;

        public ItemStack(ItemDefinition item, int count)
        {
            Item = count > 0 ? item : null;
            Count = item != null && count > 0 ? count : 0;
        }

        public bool IsEmpty => Count == 0;
    }

    /// <summary>Fixed row of slots with one selected. Holds no scene references, so it can be tested alone.</summary>
    public sealed class Hotbar
    {
        public const int Size = 8;

        readonly ItemStack[] slots = new ItemStack[Size];

        public event Action Changed;

        public int SelectedIndex { get; private set; }
        public ItemStack Selected => slots[SelectedIndex];
        public ItemStack this[int index] => slots[index];

        /// <summary>Adds items, filling existing stacks first. Returns how many did not fit.</summary>
        public int Add(ItemDefinition item, int count)
        {
            if (item == null || count <= 0) return 0;

            int remaining = count;
            remaining = Fill(item, remaining, existingStacks: true);
            remaining = Fill(item, remaining, existingStacks: false);
            if (remaining != count) Changed?.Invoke();
            return remaining;
        }

        public bool HasRoomFor(ItemDefinition item)
        {
            foreach (var slot in slots)
            {
                if (slot.IsEmpty || (slot.Item == item && slot.Count < item.MaxStack)) return true;
            }
            return false;
        }

        /// <summary>Takes one unit from the selected slot. Returns null if it is empty.</summary>
        public ItemDefinition TakeOneSelected()
        {
            var stack = Selected;
            if (stack.IsEmpty) return null;

            slots[SelectedIndex] = new ItemStack(stack.Item, stack.Count - 1);
            Changed?.Invoke();
            return stack.Item;
        }

        public void Select(int index)
        {
            if (index < 0 || index >= Size || index == SelectedIndex) return;
            SelectedIndex = index;
            Changed?.Invoke();
        }

        public void Cycle(int step) => Select(((SelectedIndex + step) % Size + Size) % Size);

        int Fill(ItemDefinition item, int remaining, bool existingStacks)
        {
            for (int i = 0; i < Size && remaining > 0; i++)
            {
                var slot = slots[i];
                bool matches = existingStacks ? slot.Item == item : slot.IsEmpty;
                if (!matches) continue;

                int moved = Math.Min(item.MaxStack - slot.Count, remaining);
                if (moved <= 0) continue;
                slots[i] = new ItemStack(item, slot.Count + moved);
                remaining -= moved;
            }
            return remaining;
        }
    }
}
