using System.Collections;
using System.IO;
using System.Linq;
using MareaBaja.Core;
using MareaBaja.Gameplay;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace MareaBaja.Tests
{
    public class SessionTests
    {
        Interactor player;
        TownDirectory town;

        [SetUp]
        public void SetUp()
        {
            Time.captureDeltaTime = 1f / 30f;
            // A folder of its own: a test must never touch the real game of the player.
            SaveFile.Folder = Path.Combine(Path.GetTempPath(), "marea-baja-tests");
            if (Directory.Exists(SaveFile.Folder)) Directory.Delete(SaveFile.Folder, true);
        }

        [TearDown]
        public void TearDown()
        {
            GameSession.Prepare(SessionMode.Practice);
            if (Directory.Exists(SaveFile.Folder)) Directory.Delete(SaveFile.Folder, true);
            SaveFile.Folder = null;
            Time.captureDeltaTime = 0f;
        }

        IEnumerator Open(SessionMode mode)
        {
            GameSession.Prepare(mode);
            yield return SceneManager.LoadSceneAsync(SceneNames.Sandbox);
            player = Object.FindAnyObjectByType<Interactor>();
            player.GetComponent<PlayerInputReader>().enabled = false;
            town = player.Law.Town;
            yield return null;
            yield return null;
            // The arrival of a new game is skipped.
            if (mode == SessionMode.NewGame) player.Input.CloseModal();
        }

        static SaveSystem Saves => Object.FindAnyObjectByType<SaveSystem>();

        [UnityTest]
        public IEnumerator EverythingComesBackAsItWas()
        {
            yield return Open(SessionMode.NewGame);
            var enterprise = player.Enterprise;
            var line = enterprise.Products[0];
            var packed = new ItemKey(line.packed, Quality.Excellent, Object.FindObjectsByType<Customer>(FindObjectsSortMode.None).First(c => c.Profile.likedAdditive != null).Profile.likedAdditive);
            player.Wallet.Wallet.Earn(500);
            player.Wallet.UnlockBigPot();
            player.Inventory.Give(packed, 4);
            var chest = GameObject.Find("Rented Room").GetComponentInChildren<StorageBox>();
            chest.Contents.Add(line.packed, 7);
            enterprise.Bank.ReceiveIncome(1500);
            var front = Object.FindObjectsByType<Front>(FindObjectsSortMode.None).First(f => f.CanInteract(player));
            Assert.IsTrue(enterprise.Buy(front));
            Assert.IsTrue(enterprise.Hire(enterprise.Employees[0]));
            var garden = Object.FindObjectsByType<Property>(FindObjectsSortMode.None).First(p => p.PlaceName == "Cuarto de cultivo");
            garden.GiveTo(player);
            var pot = Object.FindObjectsByType<Planter>(FindObjectsSortMode.None)[0];
            var potPlace = pot.transform.position;
            pot.Plant.Plant(town.Clock.TotalMinutes);
            pot.Plant.Water(town.Clock.TotalMinutes);
            town.SkipTime(200d);
            yield return null;
            var friend = town.Neighbors.First(n => !n.Relationship.IsKnown);
            string friendName = friend.Profile.displayName;
            friend.Relationship.Meet();
            friend.Relationship.Change(30);
            friend.PlaceOrder(new Order(line.packed, null, 3, 77, town.Clock.TotalMinutes + 200d));
            player.Input.Motor.Teleport(new Vector3(0f, 0.2f, 12f), 90f);
            yield return null;

            int cash = player.Wallet.Wallet.Cash, bank = enterprise.Bank.Balance, trust = friend.Relationship.Trust;
            // The new employee already sold some of the bags.
            int stored = chest.Contents.CountOf(line.packed);
            Assert.Greater(stored, 0);
            double minutes = town.Clock.TotalMinutes, progress = pot.Plant.Progress;
            Assert.IsTrue(Saves.Save());

            yield return Open(SessionMode.Continue);
            Assert.AreEqual(cash, player.Wallet.Wallet.Cash);
            Assert.IsTrue(player.Wallet.HasBigPot);
            Assert.AreEqual(4, player.Inventory.Hotbar.CountWhere(key => key.Equals(packed)));
            Assert.AreEqual(stored, GameObject.Find("Rented Room").GetComponentInChildren<StorageBox>().Contents.CountOf(line.packed));
            Assert.AreEqual(bank, player.Enterprise.Bank.Balance);
            Assert.AreEqual(1, player.Enterprise.Fronts.Count);
            Assert.IsTrue(player.Enterprise.Employees[0].IsHired);
            Assert.AreEqual(minutes, town.Clock.TotalMinutes, 2d);
            Assert.Less(Vector3.Distance(player.transform.position, new Vector3(0f, 0f, 12f)), 0.6f);
            Assert.IsTrue(Object.FindObjectsByType<Property>(FindObjectsSortMode.None).First(p => p.PlaceName == "Cuarto de cultivo").IsOwned);
            var samePot = Object.FindObjectsByType<Planter>(FindObjectsSortMode.None).First(p => Vector3.Distance(p.transform.position, potPlace) < 0.1f);
            Assert.AreEqual(progress, samePot.Plant.Progress, 0.02d);
            var same = town.Neighbors.First(n => n.Profile.displayName == friendName);
            Assert.AreEqual(trust, same.Relationship.Trust);
            Assert.AreEqual(77, same.Order.Reward);
        }

        [UnityTest]
        public IEnumerator TheGameSavesByItself()
        {
            yield return Open(SessionMode.NewGame);
            Assert.IsNull(SaveFile.Read());
            player.Wallet.Wallet.Earn(33);
            for (int i = 0; i < 260; i++) yield return null;
            Assert.AreEqual(player.Wallet.Wallet.Cash, SaveFile.Read().cash);
        }

        [UnityTest]
        public IEnumerator ABrokenFileFallsBackToTheCopy()
        {
            Assert.IsTrue(SaveFile.Write(new SaveData { cash = 10 }));
            Assert.IsTrue(SaveFile.Write(new SaveData { cash = 20 }));
            Assert.AreEqual(20, SaveFile.Read().cash);
            File.WriteAllText(Path.Combine(SaveFile.Folder, "partida.json"), "{ broken");
            LogAssert.ignoreFailingMessages = true;
            Assert.AreEqual(10, SaveFile.Read().cash);
            LogAssert.ignoreFailingMessages = false;
            yield return null;
        }

        [UnityTest]
        public IEnumerator TheMenuHasMusicAndStopsTheClock()
        {
            yield return Open(SessionMode.Menu);
            double before = town.Clock.TotalMinutes;
            for (int i = 0; i < 60; i++) yield return null;
            Assert.AreEqual(before, town.Clock.TotalMinutes);
            Assert.IsTrue(Object.FindObjectsByType<AudioSource>(FindObjectsSortMode.None).Any(source => source.clip == TownAudio.Clip(Sound.MusicNight) && source.volume > 0f));
            Assert.IsNull(SaveFile.Read(), "The menu does not save");
        }

        [UnityTest]
        public IEnumerator SalesOfTheTeamAreAnnounced()
        {
            yield return Open(SessionMode.Practice);
            player.Wallet.Wallet.Earn(200);
            player.Enterprise.Hire(player.Enterprise.Employees.First(e => e.job == Job.Dealer));
            GameObject.Find("Rented Room").GetComponentInChildren<StorageBox>().Contents.Add(player.Enterprise.Products[0].packed, 5);
            Sale? heard = null;
            player.Enterprise.Sold += sale => heard = sale;
            for (int i = 0; i < 4200 && heard == null; i++) yield return null;
            Assert.IsNotNull(heard);
            Assert.Greater(heard.Value.Price, 0);
            Assert.AreEqual("Toño", heard.Value.Seller);
        }

        [UnityTest]
        public IEnumerator UmbrellasStayInTheHand()
        {
            yield return Open(SessionMode.Practice);
            foreach (var grip in Object.FindObjectsByType<UmbrellaGrip>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                if (!grip.transform.parent.gameObject.activeInHierarchy) continue;
                grip.gameObject.SetActive(true);
                grip.Hold();
                var hand = grip.transform.parent.GetComponentsInChildren<Transform>().First(t => t.name == "Wrist.R");
                Assert.Less(Vector3.Distance(hand.position, grip.transform.position), 0.19f, grip.transform.parent.parent.name);
                Assert.Greater(grip.transform.position.y - grip.transform.parent.position.y, 0.95f);
            }
        }
    }
}
