using MareaBaja.Core;
using NUnit.Framework;

namespace MareaBaja.Tests
{
    public class PlantGrowthTests
    {
        [Test]
        public void ItOnlyGrowsWithWater()
        {
            var plant = new PlantGrowth();
            plant.Plant(0d);
            plant.Advance(600d);
            Assert.AreEqual(0d, plant.Progress);
            plant.Water(600d);
            plant.Advance(600d + PlantGrowth.GrowMinutes);
            Assert.AreEqual(PlantGrowth.WaterMinutes / PlantGrowth.GrowMinutes, plant.Progress, 0.001d);
            Assert.IsTrue(plant.IsDry(600d + PlantGrowth.GrowMinutes));
        }

        [Test]
        public void CareGivesMoreLeaves()
        {
            Assert.AreEqual(PlantGrowth.Harvest + PlantGrowth.CareBonus, Grow(pause: 0d));
            Assert.AreEqual(PlantGrowth.Harvest, Grow(pause: 200d));
        }

        static int Grow(double pause)
        {
            var plant = new PlantGrowth();
            plant.Plant(0d);
            plant.Water(0d);
            double second = PlantGrowth.WaterMinutes + pause;
            plant.Water(second);
            plant.Advance(second + PlantGrowth.WaterMinutes);
            Assert.IsTrue(plant.IsRipe);
            int amount = plant.Collect();
            Assert.IsFalse(plant.IsPlanted);
            return amount;
        }
    }
}
