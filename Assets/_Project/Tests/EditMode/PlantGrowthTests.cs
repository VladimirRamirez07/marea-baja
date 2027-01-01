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

        [Test]
        public void ToolsChangeTheQuality()
        {
            var plant = new PlantGrowth();
            plant.Fertilize();
            Assert.IsFalse(plant.IsFertilized, "There is nothing in the pot");
            plant.Plant(0d, 600d);
            Assert.AreEqual(Quality.Good, plant.Quality);
            plant.Fertilize();
            Assert.AreEqual(Quality.Excellent, plant.Quality);
            plant.Boost(0d);
            Assert.AreEqual(Quality.Good, plant.Quality);
            Assert.AreEqual(PlantGrowth.BoostProgress, plant.Progress);
            Assert.IsFalse(plant.CanBoost, "Only once");
            plant.Water(0d);
            plant.Advance(300d);
            Assert.IsTrue(plant.IsRipe);
            plant.Collect();
            plant.Plant(400d);
            Assert.AreEqual(Quality.Good, plant.Quality, "The next plant starts clean");
        }

        [Test]
        public void ASprinklerNeverLetsItDry()
        {
            var plant = new PlantGrowth();
            plant.InstallSprinkler(0d);
            plant.Plant(0d);
            plant.Advance(PlantGrowth.GrowMinutes);
            Assert.IsTrue(plant.IsRipe);
            Assert.AreEqual(PlantGrowth.Harvest + PlantGrowth.CareBonus, plant.Collect());
            Assert.IsTrue(plant.HasSprinkler);

            var copy = new PlantGrowth();
            copy.Restore(plant.Capture("x"));
            Assert.IsTrue(copy.HasSprinkler);
            copy.Restore(new SavedPlant { planted = true });
            copy.Water(0d);
            copy.Advance(PlantGrowth.GrowMinutes / 2d);
            Assert.AreEqual(0.5d, copy.Progress, 0.001d, "Old games do not know the time of the plant");
        }

        [Test]
        public void GoodLeavesMakeABetterProduct()
        {
            var work = new MixingSession(1);
            work.Abandon();
            Assert.AreEqual(Quality.Low, work.Quality);
            Assert.AreEqual(Quality.Good, work.QualityWith((float)Quality.Excellent));
            Assert.AreEqual(Quality.Low, work.QualityWith((float)Quality.Good));
            Assert.AreEqual(Quality.Low, work.QualityWith((float)Quality.Low));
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
