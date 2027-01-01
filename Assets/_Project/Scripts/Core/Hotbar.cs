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

        /// <summary>Takes one unit from the selected slot. Returns an empty key if it is empty.</summary>
        public ItemKey TakeOneSelected() => Selected.IsEmpty ? default : TakeAt(SelectedIndex);

        public void Select(int index)
        {
            if (index < 0 || index >= Size || index == SelectedIndex) return;
            SelectedIndex = index;
            NotifyChanged();
        }

        public void Cycle(int step) => Select(((SelectedIndex + step) % Size + Size) % Size);

        protected override int IndexOf(Predicate<ItemKey> match) =>
            !Selected.IsEmpty && match(Selected.Key) ? SelectedIndex : base.IndexOf(match);
    }
}
