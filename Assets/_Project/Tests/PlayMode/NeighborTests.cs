using System.Collections;
using System.Linq;
using MareaBaja.Core;
using MareaBaja.Gameplay;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace MareaBaja.Tests
{
    public class NeighborTests
    {
        TownDirectory town;
        Interactor interactor;
        Hotbar hotbar;

        [UnitySetUp]
        public IEnumerator SetUp()
        {
            Time.captureDeltaTime = 1f / 30f;
            GameSession.Prepare(SessionMode.Practice);
            yield return SceneManager.LoadSceneAsync(SceneNames.Sandbox);
            town = Object.FindAnyObjectByType<TownDirectory>();
            interactor = Object.FindAnyObjectByType<Interactor>();
            interactor.GetComponent<PlayerInputReader>().enabled = false;
            hotbar = interactor.Inventory.Hotbar;
            yield return null;
            yield return null;
        }

        [TearDown]
        public void TearDown() => Time.captureDeltaTime = 0f;

        Customer Find(string name) => town.Neighbors.Single(n => n.Profile.displayName == name);

        [UnityTest]
        public IEnumerator EveryRoutineUsesPlacesThatExistAndCanBeReached()
        {
            foreach (var neighbor in town.Neighbors)
            {
                foreach (var stop in neighbor.Profile.routine)
                {
                    var place = town.FindPlace(stop.placeId);
                    Assert.IsNotNull(place, $"{neighbor.name}: {stop.placeId}");
                    var path = new UnityEngine.AI.NavMeshPath();
                    Assert.IsTrue(UnityEngine.AI.NavMesh.SamplePosition(place.transform.position, out var hit, 2f, -1), stop.placeId);
                    UnityEngine.AI.NavMesh.CalculatePath(neighbor.transform.position, hit.position, -1, path);
                    Assert.AreEqual(UnityEngine.AI.NavMeshPathStatus.PathComplete, path.status, $"{neighbor.name}: {stop.placeId}");
                }
            }
            yield return null;
        }

        [UnityTest]
        public IEnumerator WalksToTheNextPlaceWhenTheHourChanges()
        {
            var nico = Find("Nico");
            Assert.Less(Vector3.Distance(nico.transform.position, town.FindPlace("muelle").transform.position), 11f);
            town.Clock.Advance(town.Clock.MinutesUntil(11f) + 1d);

            float limit = Time.time + 80f;
            var target = town.FindPlace("pulperia").transform.position;
            while (Time.time < limit && Vector3.Distance(nico.transform.position, target) > 10f) yield return null;
            Assert.Less(Vector3.Distance(nico.transform.position, target), 10f);
        }

        [UnityTest]
        public IEnumerator PeopleDoNotPileUp()
        {
            foreach (var place in Object.FindObjectsByType<Place>(FindObjectsSortMode.None).Where(p => !p.IsIndoors)) Assert.GreaterOrEqual(place.Spots.Count, 5, place.Id);
            // Several days, because the spots are chosen by chance.
            for (int day = 0; day < 6; day++) foreach (float hour in new[] { 8.5f, 10.5f, 12.6f, 15.5f, 18.5f, 19.5f })
            {
                town.SkipTime(town.Clock.MinutesUntil(hour));
                yield return null;
                yield return null;
                var outside = town.Neighbors.Where(n => !n.IsIndoors).ToArray();
                foreach (var one in outside)
                {
                    var near = outside.Where(other => other != one).OrderBy(other => Vector3.Distance(one.transform.position, other.transform.position)).First();
                    Assert.Greater(Vector3.Distance(one.Spot, near.Spot), 2f, $"Spots of {one.name} and {near.name}, day {day} at {hour}");
                    Assert.Greater(Vector3.Distance(one.transform.position, near.transform.position), 1.5f, $"{one.name} and {near.name}, day {day} at {hour}");
                }
            }
        }

        [UnityTest]
        public IEnumerator SleepingMovesTheDayAndPeople()
        {
            town.SkipTime(town.Clock.MinutesUntil(23.5f));
            yield return null;
            Assert.IsTrue(town.Neighbors.All(n => n.IsIndoors), "Everyone is home at night");

            var bed = GameObject.Find("Rented Room").GetComponentInChildren<Bed>();
            Assert.IsTrue(bed.CanInteract(interactor));
            bed.Interact(interactor);
            yield return null;
            Assert.AreEqual(2, town.Clock.Day);
            Assert.AreEqual(7f, town.Clock.Hour, 0.1f);
            Assert.IsFalse(bed.CanInteract(interactor));
            Assert.IsFalse(Find("Flor").IsIndoors);
        }

        [UnityTest]
        public IEnumerator RestingDuringTheDaySkipsToTheEvening()
        {
            var bed = GameObject.Find("Rented Room").GetComponentInChildren<Bed>();
            Assert.IsTrue(bed.CanInteract(interactor));
            bed.Interact(interactor);
            yield return null;
            Assert.AreEqual(1, town.Clock.Day);
            Assert.AreEqual(18.5f, town.Clock.Hour, 0.1f);
        }

        [UnityTest]
        public IEnumerator EveryoneHasAWorkingModel()
        {
            yield return null;
            foreach (var person in Object.FindObjectsByType<CharacterAnimator>(FindObjectsSortMode.None))
            {
                var animator = person.GetComponentInChildren<Animator>(true);
                Assert.IsNotNull(animator.runtimeAnimatorController, person.name);
                foreach (var skin in person.GetComponentsInChildren<SkinnedMeshRenderer>(true))
                {
                    Assert.IsNotNull(skin.sharedMesh, person.name);
                    Assert.IsTrue(skin.bones.All(bone => bone != null), person.name + " " + skin.name);
                }
            }
        }

        [UnityTest]
        public IEnumerator AGoodSampleTurnsAStrangerIntoAContact()
        {
            var flor = Find("Flor");
            Assert.IsFalse(flor.Relationship.IsKnown);
            hotbar.Add(new ItemKey(flor.Product, Quality.Low), 1);
            var talk = new Conversation(flor, interactor);
            talk.Choose(0);
            Assert.IsFalse(flor.Relationship.IsKnown, "A bad sample does not convince her");

            hotbar.Add(new ItemKey(flor.Product, Quality.Good), 1);
            talk = new Conversation(flor, interactor);
            talk.Choose(0);
            Assert.IsTrue(flor.Relationship.IsKnown);
            Assert.AreEqual(0, hotbar.CountOf(flor.Product));
            yield return null;
        }

        [UnityTest]
        public IEnumerator DeliveringAnOrderPaysAndBuildsTrust()
        {
            var chispa = Find("Chispa");
            var liked = chispa.Profile.likedAdditive;
            chispa.PlaceOrder(new Order(chispa.Product, liked, 2, 50, town.Clock.TotalMinutes + 100));
            hotbar.Add(new ItemKey(chispa.Product, Quality.Good), 3);
            hotbar.Add(new ItemKey(chispa.Product, Quality.Good, liked), 1);

            var talk = new Conversation(chispa, interactor);
            Assert.IsFalse(talk.Options[0].Enabled, "Only one bag matches");
            hotbar.Add(new ItemKey(chispa.Product, Quality.Excellent, liked), 1);
            talk = new Conversation(chispa, interactor);
            int cash = interactor.Wallet.Wallet.Cash;
            int trust = chispa.Relationship.Trust;
            talk.Choose(0);
            Assert.AreEqual(cash + 50, interactor.Wallet.Wallet.Cash);
            Assert.AreEqual(trust + Order.TrustOnTime, chispa.Relationship.Trust);
            Assert.AreEqual(3, hotbar.CountOf(chispa.Product), "The other bags stay");
            Assert.IsNull(chispa.Order);
            yield return null;
        }

        [UnityTest]
        public IEnumerator AMissedOrderCostsTrust()
        {
            var nico = Find("Nico");
            int trust = nico.Relationship.Trust;
            nico.PlaceOrder(new Order(nico.Product, null, 1, 20, town.Clock.TotalMinutes + 1));
            town.Clock.Advance(2);
            yield return null;
            Assert.IsNull(nico.Order);
            Assert.AreEqual(trust + Order.TrustMissed, nico.Relationship.Trust);
        }

        [UnityTest]
        public IEnumerator TrustedNeighborsIntroduceAFriend()
        {
            var nico = Find("Nico");
            var beto = Find("Beto");
            nico.Relationship.Change(60);
            hotbar.Add(new ItemKey(nico.Product), 1);
            var talk = new Conversation(nico, interactor);
            talk.Choose(0);
            Assert.IsTrue(beto.Relationship.IsKnown);
            yield return null;
        }

        [UnityTest]
        public IEnumerator ChestKeepsWhatIsStored()
        {
            var box = GameObject.Find("Rented Room").GetComponentInChildren<StorageBox>();
            var product = Find("Nico").Product;
            hotbar.Add(new ItemKey(product), 5);
            box.Interact(interactor);
            box.Store(0);
            Assert.AreEqual(0, hotbar.CountOf(product));
            Assert.AreEqual(5, box.Contents.CountOf(product));
            box.Retrieve(0);
            Assert.AreEqual(5, hotbar.CountOf(product));
            box.Close();
            yield return null;
        }
    }
}
