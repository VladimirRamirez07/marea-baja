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

    /// <summary>Fixed number of slots with stacks. Holds no scene references, so it can be tested alone.</summary>
    public class ItemContainer
    {
        ItemStack[] slots;

        public event Action Changed;

        public ItemContainer(int size) => slots = new ItemStack[size];

        public int Length => slots.Length;
        public ItemStack this[int index] => slots[index];

        /// <summary>Makes room for more stacks. Nothing moves.</summary>
        public void Grow(int size)
        {
            if (size <= slots.Length) return;
            Array.Resize(ref slots, size);
            NotifyChanged();
        }

        /// <summary>Adds items, filling existing stacks first. Returns how many did not fit.</summary>
        public int Add(ItemKey key, int count)
        {
            if (key.IsEmpty || count <= 0) return 0;

            int remaining = count;
            remaining = Fill(key, remaining, existingStacks: true);
            remaining = Fill(key, remaining, existingStacks: false);
            if (remaining != count) NotifyChanged();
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
        public int CountOf(ItemDefinition item) => CountWhere(key => key.Item == item);

        public int CountWhere(Predicate<ItemKey> match)
        {
            int total = 0;
            foreach (var slot in slots)
            {
                if (!slot.IsEmpty && match(slot.Key)) total += slot.Count;
            }
            return total;
        }

        /// <summary>Takes one unit of an item. Returns an empty key if there is none.</summary>
        public ItemKey TakeOne(ItemDefinition item) => TakeOneWhere(key => key.Item == item);

        public ItemKey TakeOneWhere(Predicate<ItemKey> match)
        {
            int index = IndexOf(match);
            return index >= 0 ? TakeAt(index) : default;
        }

        /// <summary>What TakeOne would return, without taking it.</summary>
        public ItemKey Peek(ItemDefinition item) => PeekWhere(key => key.Item == item);

        public ItemKey PeekWhere(Predicate<ItemKey> match)
        {
            int index = IndexOf(match);
            return index >= 0 ? slots[index].Key : default;
        }

        /// <summary>Moves a whole stack, or some units of it, as far as they fit into another container. Returns how many moved.</summary>
        public int MoveTo(ItemContainer other, int index, int count = int.MaxValue)
        {
            if (index < 0 || index >= slots.Length || slots[index].IsEmpty || count <= 0) return 0;

            var stack = slots[index];
            int wanted = Math.Min(count, stack.Count);
            int moved = wanted - other.Add(stack.Key, wanted);
            if (moved == 0) return 0;
            slots[index] = new ItemStack(stack.Key, stack.Count - moved);
            NotifyChanged();
            return moved;
        }

        /// <summary>Empties every matching slot. Returns how many units were removed.</summary>
        public int RemoveWhere(Predicate<ItemKey> match)
        {
            int removed = CountWhere(match);
            if (removed == 0) return 0;
            for (int i = 0; i < slots.Length; i++)
            {
                if (!slots[i].IsEmpty && match(slots[i].Key)) slots[i] = default;
            }
            NotifyChanged();
            return removed;
        }

        /// <summary>Puts back the slots of a saved game.</summary>
        public void Restore(ItemStack[] saved)
        {
            Array.Copy(saved, slots, Math.Min(saved.Length, slots.Length));
            NotifyChanged();
        }

        protected ItemKey TakeAt(int index)
        {
            var stack = slots[index];
            slots[index] = new ItemStack(stack.Key, stack.Count - 1);
            NotifyChanged();
            return stack.Key;
        }

        protected virtual int IndexOf(Predicate<ItemKey> match) => Array.FindIndex(slots, slot => !slot.IsEmpty && match(slot.Key));

        protected void NotifyChanged() => Changed?.Invoke();

        int Fill(ItemKey key, int remaining, bool existingStacks)
        {
            for (int i = 0; i < slots.Length && remaining > 0; i++)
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
