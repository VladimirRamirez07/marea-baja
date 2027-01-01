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
            Assert.AreSame(item, hotbar.TakeOneSelected().Item);
            Assert.IsTrue(hotbar.Selected.IsEmpty);
            Assert.IsTrue(hotbar.TakeOneSelected().IsEmpty);
        }

        [Test]
        public void DifferentQualitiesDoNotStackButCountTogether()
        {
            var hotbar = new Hotbar();
            var item = Item(10);
            hotbar.Add(new ItemKey(item, Quality.Low), 2);
            hotbar.Add(new ItemKey(item, Quality.Excellent), 3);
            Assert.AreEqual(2, hotbar[0].Count);
            Assert.AreEqual(3, hotbar[1].Count);
            Assert.AreEqual(5, hotbar.CountOf(item));
        }

        [Test]
        public void TakeOnePrefersTheSelectedSlot()
        {
            var hotbar = new Hotbar();
            var item = Item(10);
            hotbar.Add(new ItemKey(item, Quality.Low), 1);
            hotbar.Add(new ItemKey(item, Quality.Excellent), 1);
            hotbar.Select(1);
            Assert.AreEqual(Quality.Excellent, hotbar.Peek(item).Quality);
            Assert.AreEqual(Quality.Excellent, hotbar.TakeOne(item).Quality);
            Assert.AreEqual(Quality.Low, hotbar.TakeOne(item).Quality);
            Assert.IsTrue(hotbar.TakeOne(item).IsEmpty);
        }

        [Test]
        public void PressingTheSameNumberPutsTheItemAway()
        {
            var hotbar = new Hotbar();
            hotbar.Add(Item(5), 1);
            hotbar.Press(0);
            Assert.IsTrue(hotbar.Held.IsEmpty);
            Assert.IsFalse(hotbar.Selected.IsEmpty);
            hotbar.Press(0);
            Assert.IsFalse(hotbar.Held.IsEmpty);
            hotbar.Press(0);
            hotbar.Press(3);
            Assert.IsFalse(hotbar.IsPutAway);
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
