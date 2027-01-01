using System;
using MareaBaja.Core;
using NUnit.Framework;
using UnityEngine;

namespace MareaBaja.Tests
{
    public class BusinessRulesTests
    {
        [Test]
        public void WalletNeverGoesBelowZero()
        {
            var wallet = new Wallet(10);
            Assert.IsFalse(wallet.TrySpend(11));
            Assert.IsFalse(wallet.TrySpend(-5));
            Assert.AreEqual(10, wallet.Cash);
            Assert.IsTrue(wallet.TrySpend(10));
            Assert.AreEqual(0, wallet.Cash);
        }

        [Test]
        public void PriceRisesWithQualityAndLikedAdditive()
        {
            var product = ScriptableObject.CreateInstance<ItemDefinition>();
            var mint = ScriptableObject.CreateInstance<ItemDefinition>();
            var syrup = ScriptableObject.CreateInstance<ItemDefinition>();

            Assert.AreEqual(8, Pricing.Offer(12, new ItemKey(product, Quality.Low), mint));
            Assert.AreEqual(12, Pricing.Offer(12, new ItemKey(product, Quality.Good), mint));
            Assert.AreEqual(12, Pricing.Offer(12, new ItemKey(product, Quality.Good, syrup), mint));
            Assert.AreEqual(23, Pricing.Offer(12, new ItemKey(product, Quality.Excellent, mint), mint));
        }

        [Test]
        public void StoppingInTheCenterEveryTimeIsExcellent()
        {
            var session = new MixingSession(7);
            while (!session.IsFinished) StopAt(session, session.ZoneCenter);
            Assert.AreEqual(Quality.Excellent, session.Quality);
        }

        [Test]
        public void MissingEveryTimeIsLow()
        {
            var session = new MixingSession(7);
            while (!session.IsFinished) session.Stop();
            Assert.AreEqual(Quality.Low, session.Quality);
        }

        [Test]
        public void AbandoningAfterOneGoodRoundIsLow()
        {
            var session = new MixingSession(7);
            StopAt(session, session.ZoneCenter);
            session.Abandon();
            Assert.IsTrue(session.IsFinished);
            Assert.AreEqual(Quality.Low, session.Quality);
        }

        [Test]
        public void NeedleStaysInsideTheBar()
        {
            var session = new MixingSession(3);
            for (int i = 0; i < 1000; i++)
            {
                session.Advance(0.017f);
                Assert.That(session.Needle, Is.InRange(0f, 1f));
            }
        }

        static void StopAt(MixingSession session, float target)
        {
            while (Math.Abs(session.Needle - target) > 0.02f) session.Advance(0.005f);
            session.Stop();
        }
    }
}
