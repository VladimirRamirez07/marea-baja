using MareaBaja.Core;
using NUnit.Framework;
using UnityEngine;

namespace MareaBaja.Tests
{
    public class HotbarTests
    {
        static ItemDefinition Item(int maxStack)
        {
            var item = ScriptableObject.CreateInstance<ItemDefinition>();
            item.Configure("Test", maxStack, Color.white, null);
            return item;
        }

        [Test]
        public void AddSplitsIntoStacksAndFillsExistingFirst()
        {
            var hotbar = new Hotbar();
            var item = Item(10);
            Assert.AreEqual(0, hotbar.Add(item, 7));
            Assert.AreEqual(0, hotbar.Add(item, 5));
            Assert.AreEqual(10, hotbar[0].Count);
            Assert.AreEqual(2, hotbar[1].Count);
        }

        [Test]
        public void AddReturnsWhatDoesNotFit()
        {
            var hotbar = new Hotbar();
            var item = Item(1);
            Assert.AreEqual(2, hotbar.Add(item, Hotbar.Size + 2));
            Assert.IsFalse(hotbar.HasRoomFor(item));
            Assert.IsFalse(hotbar.HasRoomFor(Item(5)));
        }

        [Test]
        public void TakingTheLastUnitEmptiesTheSlot()
        {
            var hotbar = new Hotbar();
            var item = Item(5);
            hotbar.Add(item, 1);
            Assert.AreSame(item, hotbar.TakeOneSelected());
            Assert.IsTrue(hotbar.Selected.IsEmpty);
            Assert.IsNull(hotbar.TakeOneSelected());
        }

        [Test]
        public void CycleWrapsAroundBothEnds()
        {
            var hotbar = new Hotbar();
            hotbar.Cycle(-1);
            Assert.AreEqual(Hotbar.Size - 1, hotbar.SelectedIndex);
            hotbar.Cycle(1);
            Assert.AreEqual(0, hotbar.SelectedIndex);
        }

        [Test]
        public void ChangedFiresOnlyWhenSomethingChanges()
        {
            var hotbar = new Hotbar();
            int calls = 0;
            hotbar.Changed += () => calls++;
            hotbar.Select(0);
            hotbar.Select(99);
            Assert.AreEqual(0, calls);
            hotbar.Select(3);
            Assert.AreEqual(1, calls);
        }
    }
}
