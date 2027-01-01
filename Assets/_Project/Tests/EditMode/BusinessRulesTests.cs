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

        [Test]
        public void ClockCountsDaysAndTimeLeft()
        {
            var clock = new GameClock(8f);
            Assert.AreEqual("08:00", clock.TimeText);
            Assert.AreEqual(180d, clock.MinutesUntil(11f), 0.01d);
            Assert.AreEqual(23d * 60d, clock.MinutesUntil(7f), 0.01d);
            clock.Advance(clock.MinutesUntil(7f));
            Assert.AreEqual(2, clock.Day);
            Assert.AreEqual(7f, clock.Hour, 0.01f);
        }

        [Test]
        public void RoutineWrapsAroundMidnight()
        {
            var profile = ScriptableObject.CreateInstance<NeighborProfile>();
            profile.routine = new[] { new RoutineStop { hour = 7, placeId = "a" }, new RoutineStop { hour = 21, placeId = "b" } };
            Assert.AreEqual("b", profile.PlaceAt(3f));
            Assert.AreEqual("a", profile.PlaceAt(7f));
            Assert.AreEqual("a", profile.PlaceAt(20.9f));
            Assert.AreEqual("b", profile.PlaceAt(21f));
        }

        [Test]
        public void TrustStaysBetweenZeroAndMax()
        {
            var relationship = new Relationship();
            relationship.Meet();
            relationship.Change(-500);
            Assert.AreEqual(0, relationship.Trust);
            relationship.Change(500);
            Assert.AreEqual(Relationship.Max, relationship.Trust);
            Assert.AreEqual(1.2f, relationship.PriceFactor, 0.001f);
        }

        [Test]
        public void CurfewCoversMidnight()
        {
            Assert.IsTrue(LawRules.IsCurfew(21f));
            Assert.IsTrue(LawRules.IsCurfew(2f));
            Assert.IsFalse(LawRules.IsCurfew(5f));
            Assert.IsFalse(LawRules.IsCurfew(20.9f));
        }

        [Test]
        public void SuspicionCoolsDownWithoutAReason()
        {
            Assert.Less(LawRules.SuspicionRate(false, false, false, false, 3f), 0f);
            Assert.Less(LawRules.SuspicionRate(false, false, true, false, 12f), 0f, "Running far away is fine");
            Assert.Greater(LawRules.SuspicionRate(false, false, true, false, 4f), 0f);
            Assert.Greater(LawRules.SuspicionRate(true, false, false, false, 4f), LawRules.SuspicionRate(true, false, false, false, 14f));
        }

        [Test]
        public void FinesNeverTakeMoreThanHalf()
        {
            Assert.AreEqual(3, LawRules.ArrestFine(7));
            Assert.AreEqual(6, LawRules.SearchFine(12));
            Assert.AreEqual(25, LawRules.ArrestFine(50));
            Assert.AreEqual(300, LawRules.ArrestFine(1000));
            Assert.AreEqual(0, LawRules.SearchFine(0));
        }

        [Test]
        public void BankRespectsTheDailyLimit()
        {
            var bank = new BankAccount();
            var wallet = new Wallet(500);
            Assert.AreEqual(BankAccount.BaseDailyLimit, bank.Deposit(wallet, 300));
            Assert.AreEqual(0, bank.Deposit(wallet, 50));
            bank.RaiseLimit(150);
            Assert.AreEqual(150, bank.Deposit(wallet, 999));
            Assert.AreEqual(250, wallet.Cash);
            Assert.AreEqual(250, bank.Balance);
            bank.StartDay();
            Assert.AreEqual(250, bank.LimitLeft);
            Assert.IsFalse(bank.TryPay(251));
            Assert.IsTrue(bank.TryPay(250));
        }

        [Test]
        public void WithdrawingIsNotAnEarning()
        {
            var bank = new BankAccount();
            var wallet = new Wallet(0);
            wallet.Earn(80);
            bank.Deposit(wallet, 80);
            bank.Withdraw(wallet, 80);
            Assert.AreEqual(80, wallet.Cash);
            Assert.AreEqual(80, wallet.TotalEarned);
        }

        [Test]
        public void RainStartsDryAndFadesInAndOut()
        {
            Assert.AreEqual(0f, WeatherRules.RainAt(8 * 60));
            Assert.AreEqual(0f, WeatherRules.RainAt(15 * 60));
            Assert.AreEqual(0.5f, WeatherRules.RainAt(15 * 60 + 7.5), 0.01f);
            Assert.AreEqual(1f, WeatherRules.RainAt(16 * 60));
            Assert.AreEqual(0f, WeatherRules.RainAt(19 * 60));
        }

        [Test]
        public void ItRainsSometimesButNotAlways()
        {
            int wet = 0;
            for (int hour = 24; hour < 24 * 61; hour++) wet += WeatherRules.RainAt(hour * 60 + 30) > 0.5f ? 1 : 0;
            Assert.That(wet / (24f * 60f), Is.InRange(0.12f, 0.36f));
        }

        [Test]
        public void OfficersSeeLessInTheRain() =>
            Assert.Less(LawRules.VisibleRange(false, false, false, 1f), LawRules.VisibleRange(false, false, false));

        static void StopAt(MixingSession session, float target)
        {
            while (Math.Abs(session.Needle - target) > 0.02f) session.Advance(0.005f);
            session.Stop();
        }
    }
}
