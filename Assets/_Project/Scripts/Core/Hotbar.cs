using System;

namespace MareaBaja.Core
{
    /// <summary>What the player carries: a row of slots with one selected. The selected slot is used first.</summary>
    public sealed class Hotbar : ItemContainer
    {
        public const int Size = 8;

        public Hotbar() : base(Size) { }

        public int SelectedIndex { get; private set; }
        public ItemStack Selected => this[SelectedIndex];

        /// <summary>The player put the item away, so nobody sees it.</summary>
        public bool IsPutAway { get; private set; }

        /// <summary>What is visible in the hand.</summary>
        public ItemStack Held => IsPutAway ? default : Selected;

        /// <summary>Takes one unit from the selected slot. Returns an empty key if it is empty.</summary>
        public ItemKey TakeOneSelected() => Selected.IsEmpty ? default : TakeAt(SelectedIndex);

        /// <summary>Number keys: choose a slot, or put the item away by pressing the same number again.</summary>
        public void Press(int index)
        {
            if (index != SelectedIndex)
            {
                Select(index);
                return;
            }
            IsPutAway = !IsPutAway;
            NotifyChanged();
        }

        public void Select(int index)
        {
            if (index < 0 || index >= Size || index == SelectedIndex) return;
            SelectedIndex = index;
            IsPutAway = false;
            NotifyChanged();
        }

        public void Cycle(int step) => Select(((SelectedIndex + step) % Size + Size) % Size);

        protected override int IndexOf(Predicate<ItemKey> match) =>
            !Selected.IsEmpty && match(Selected.Key) ? SelectedIndex : base.IndexOf(match);
    }
}
