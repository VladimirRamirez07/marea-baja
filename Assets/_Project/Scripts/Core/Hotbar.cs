using System;

namespace MareaBaja.Core
{
    public readonly struct ItemStack
    {
        public readonly ItemKey Key;
        public readonly int Count;

        public ItemStack(ItemKey key, int count)
        {
            Key = count > 0 ? key : default;
            Count = !key.IsEmpty && count > 0 ? count : 0;
        }

        public ItemDefinition Item => Key.Item;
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
        public int Add(ItemKey key, int count)
        {
            if (key.IsEmpty || count <= 0) return 0;

            int remaining = count;
            remaining = Fill(key, remaining, existingStacks: true);
            remaining = Fill(key, remaining, existingStacks: false);
            if (remaining != count) Changed?.Invoke();
            return remaining;
        }

        public bool HasRoomFor(ItemKey key)
        {
            foreach (var slot in slots)
            {
                if (slot.IsEmpty || (slot.Key.Equals(key) && slot.Count < key.Item.MaxStack)) return true;
            }
            return false;
        }

        /// <summary>Total units of an item, whatever their quality.</summary>
        public int CountOf(ItemDefinition item)
        {
            int total = 0;
            foreach (var slot in slots)
            {
                if (!slot.IsEmpty && slot.Item == item) total += slot.Count;
            }
            return total;
        }

        /// <summary>Takes one unit of an item, from the selected slot if it holds it. Returns an empty key if there is none.</summary>
        public ItemKey TakeOne(ItemDefinition item)
        {
            int index = IndexOf(item);
            return index >= 0 ? TakeAt(index) : default;
        }

        /// <summary>What TakeOne would return, without taking it.</summary>
        public ItemKey Peek(ItemDefinition item)
        {
            int index = IndexOf(item);
            return index >= 0 ? slots[index].Key : default;
        }

        /// <summary>Takes one unit from the selected slot. Returns an empty key if it is empty.</summary>
        public ItemKey TakeOneSelected() => Selected.IsEmpty ? default : TakeAt(SelectedIndex);

        public void Select(int index)
        {
            if (index < 0 || index >= Size || index == SelectedIndex) return;
            SelectedIndex = index;
            Changed?.Invoke();
        }

        public void Cycle(int step) => Select(((SelectedIndex + step) % Size + Size) % Size);

        int IndexOf(ItemDefinition item)
        {
            if (item == null) return -1;
            if (!Selected.IsEmpty && Selected.Item == item) return SelectedIndex;
            return Array.FindIndex(slots, slot => !slot.IsEmpty && slot.Item == item);
        }

        ItemKey TakeAt(int index)
        {
            var stack = slots[index];
            slots[index] = new ItemStack(stack.Key, stack.Count - 1);
            Changed?.Invoke();
            return stack.Key;
        }

        int Fill(ItemKey key, int remaining, bool existingStacks)
        {
            for (int i = 0; i < Size && remaining > 0; i++)
            {
                var slot = slots[i];
                bool matches = existingStacks ? !slot.IsEmpty && slot.Key.Equals(key) : slot.IsEmpty;
                if (!matches) continue;

                int moved = Math.Min(key.Item.MaxStack - slot.Count, remaining);
                if (moved <= 0) continue;
                slots[i] = new ItemStack(key, slot.Count + moved);
                remaining -= moved;
            }
            return remaining;
        }
    }
}
