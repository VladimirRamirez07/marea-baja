using System.Collections;
using System.Linq;
using MareaBaja.Core;
using MareaBaja.Gameplay;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace MareaBaja.Tests
{
    public class TownTests
    {
        Interactor player;
        TownDirectory town;

        [UnitySetUp]
        public IEnumerator SetUp()
        {
            Time.captureDeltaTime = 1f / 30f;
            GameSession.Prepare(SessionMode.Practice);
            yield return SceneManager.LoadSceneAsync(SceneNames.Sandbox);
            player = Object.FindAnyObjectByType<Interactor>();
            player.GetComponent<PlayerInputReader>().enabled = false;
            town = player.Law.Town;
            yield return null;
            yield return null;
        }

        [TearDown]
        public void TearDown() => Time.captureDeltaTime = 0f;

        [UnityTest]
        public IEnumerator EveryPlaceCanBeReachedOnFoot()
        {
            NavMesh.SamplePosition(town.FindPlace("pulperia").transform.position, out var start, 2f, NavMesh.AllAreas);
            var path = new NavMeshPath();
            foreach (var place in Object.FindObjectsByType<Place>(FindObjectsSortMode.None))
            {
                Assert.IsTrue(NavMesh.SamplePosition(place.transform.position, out var end, 1f, NavMesh.AllAreas), place.Id);
                NavMesh.CalculatePath(start.position, end.position, NavMesh.AllAreas, path);
                Assert.AreEqual(NavMeshPathStatus.PathComplete, path.status, place.Id);
            }
            yield return null;
        }

        [UnityTest]
        public IEnumerator BirdsFlyAwayAndComeBack()
        {
            var flock = Object.FindObjectsByType<Flock>(FindObjectsSortMode.None).Single(f => f.name == "Pigeons");
            var bird = flock.transform.GetChild(0);
            float ground = bird.position.y;
            player.Input.Motor.Teleport(bird.position + new Vector3(1.2f, 0.1f, 0.6f), 0f);
            yield return new WaitForSeconds(4f);
            Assert.IsTrue(flock.IsFlying);
            Assert.Greater(bird.position.y, ground + 4f);

            player.Input.Motor.Teleport(new Vector3(0f, 0.2f, -15f), 0f);
            yield return new WaitForSeconds(11f);
            Assert.IsFalse(flock.IsFlying);
            Assert.AreEqual(ground, bird.position.y, 0.05f);
        }

        [UnityTest]
        public IEnumerator BoatsMoveWithTheWaves()
        {
            var boats = Object.FindObjectsByType<Floating>(FindObjectsSortMode.None);
            Assert.AreEqual(4, boats.Length);
            var before = boats.Select(boat => boat.transform.position.y).ToArray();
            yield return new WaitForSeconds(0.8f);
            for (int i = 0; i < boats.Length; i++)
            {
                Assert.AreNotEqual(before[i], boats[i].transform.position.y);
                Assert.Less(Mathf.Abs(boats[i].transform.position.y - before[i]), 0.2f);
            }
        }

        [UnityTest]
        public IEnumerator EveryNeighborHasADoorAndEveryRoutineStopExists()
        {
            var doors = Object.FindObjectsByType<HomeDoor>(FindObjectsSortMode.None);
            Assert.AreEqual(18, town.Neighbors.Count);
            foreach (var neighbor in town.Neighbors)
            {
                Assert.AreEqual(1, doors.Count(d => d.Resident == neighbor), neighbor.Profile.displayName);
                foreach (var stop in neighbor.Profile.routine) Assert.IsNotNull(town.FindPlace(stop.placeId), stop.placeId);
            }
            yield return null;
        }

        [UnityTest]
        public IEnumerator ThePlayerClimbsTheStairsToTheViewpoint()
        {
            var motor = player.Input.Motor;
            motor.Teleport(new Vector3(-41f, 0.2f, 24f), -90f);
            motor.Input = new MotorInput { Move = Vector2.up };
            for (int i = 0; i < 150; i++) yield return null;
            Assert.Greater(motor.transform.position.y, 3.4f);
        }

        [UnityTest]
        public IEnumerator TheBusTakesThePlayerForAFare()
        {
            var stops = Object.FindObjectsByType<BusStop>(FindObjectsSortMode.None);
            Assert.AreEqual(5, stops.Length);
            int cash = player.Wallet.Wallet.Cash;
            var from = stops.Single(s => s.StopName == "Calle Central");
            Assert.IsTrue(from.CanInteract(player));
            from.Interact(player);
            var dialogue = (IDialogue)player.Input.Modal;
            dialogue.Choose(dialogue.Options.ToList().FindIndex(o => o.Label.StartsWith("El Mirador")));
            yield return null;
            Assert.IsNull(player.Input.Modal);
            Assert.AreEqual(cash - BusStop.Fare, player.Wallet.Wallet.Cash);
            Assert.AreEqual("El Mirador", TownMap.DistrictAt(player.transform.position));

            town.SkipTime(town.Clock.MinutesUntil(22f));
            Assert.IsFalse(from.CanInteract(player), "No bus during the curfew");
        }

        [UnityTest]
        public IEnumerator TheStoreInLadrillalSells()
        {
            var store = Object.FindObjectsByType<Shop>(FindObjectsSortMode.None).Single(s => s.Keeper == "Yuli");
            Assert.AreEqual(TownMap.Ladrillal, TownMap.At(store.transform.position));
            var path = new NavMeshPath();
            Assert.IsTrue(NavMesh.SamplePosition(store.transform.position + store.transform.forward * 2.4f, out var counter, 1f, NavMesh.AllAreas));
            NavMesh.CalculatePath(new Vector3(160f, 0f, -27f), counter.position, NavMesh.AllAreas, path);
            Assert.AreEqual(NavMeshPathStatus.PathComplete, path.status, "The entrance is open");

            int cash = player.Wallet.Wallet.Cash;
            store.Interact(player);
            Assert.IsTrue(store.Buy(1));
            Assert.AreEqual(cash - 7, player.Wallet.Wallet.Cash);
            store.Close();
            yield return null;
        }

        [UnityTest]
        public IEnumerator TheGrowRoomGivesLeavesForANewProduct()
        {
            var room = Object.FindObjectsByType<Property>(FindObjectsSortMode.None).Single(p => p.PlaceName == "Cuarto de cultivo");
            Assert.IsFalse(room.CanInteract(player), "Not enough money in the bank");
            player.Enterprise.Bank.ReceiveIncome(room.Price);
            Assert.IsTrue(room.CanInteract(player));
            room.Interact(player);
            Assert.AreEqual(0, player.Enterprise.Bank.Balance);
            Assert.IsTrue(room.IsOwned);

            player.Input.Motor.Teleport(room.Inside.center + Vector3.down, 0f);
            yield return null;
            Assert.IsTrue(player.Law.IsHome, "The police cannot look inside");

            var store = Object.FindObjectsByType<Shop>(FindObjectsSortMode.None).Single(s => s.Keeper == "Yuli");
            store.Interact(player);
            int seeds = store.Offers.ToList().FindIndex(o => o.item.Kind == ItemKind.Seed);
            Assert.IsTrue(store.Buy(seeds));
            store.Close();

            var pot = Object.FindObjectsByType<Planter>(FindObjectsSortMode.None)[0];
            Assert.IsTrue(pot.CanInteract(player));
            pot.Interact(player);
            for (int i = 0; i < 2; i++)
            {
                Assert.IsTrue(pot.CanInteract(player), "It is thirsty");
                pot.Interact(player);
                Assert.IsFalse(pot.CanInteract(player));
                town.SkipTime(PlantGrowth.WaterMinutes);
                yield return null;
            }
            Assert.IsTrue(pot.Plant.IsRipe);
            Assert.IsTrue(pot.CanInteract(player));
            pot.Interact(player);
            Assert.GreaterOrEqual(player.Inventory.Hotbar.CountWhere(key => key.Item.DisplayName == "Hoja lunar"), PlantGrowth.Harvest);
        }

        [UnityTest]
        public IEnumerator TheWarehouseMixesMoreAtOnce()
        {
            var warehouse = Object.FindObjectsByType<Property>(FindObjectsSortMode.None).Single(p => p.PlaceName.StartsWith("Bodega"));
            warehouse.GiveTo(player);
            warehouse.Interact(player);
            var station = Object.FindObjectsByType<MixingStation>(FindObjectsSortMode.None).Single(s => warehouse.Inside.Contains(s.transform.position + Vector3.up));
            var line = player.Enterprise.Products[0];
            player.Inventory.Give(line.ingredient, 3);
            Assert.IsTrue(station.CanInteract(player));
            station.Interact(player);
            player.Input.CloseModal();
            yield return null;
            Assert.AreEqual(0, player.Inventory.Hotbar.CountOf(line.ingredient));
            Assert.AreEqual(6, player.Inventory.Hotbar.CountOf(line.loose));

            var motor = player.Input.Motor;
            motor.Teleport(new Vector3(118f, 0.2f, -6.3f), -90f);
            for (int i = 0; i < 100; i++) yield return null;
            motor.Input = new MotorInput { Move = Vector2.up };
            for (int i = 0; i < 120; i++) yield return null;
            Assert.Less(motor.transform.position.x, 114.5f, "The shutter is open");
        }

        [UnityTest]
        public IEnumerator PatrolCarsFlashAtNight()
        {
            player.Input.Motor.Teleport(new Vector3(176f, 0.2f, -24f), 180f);
            yield return null;
            var cars = Object.FindObjectsByType<PoliceLights>(FindObjectsSortMode.None);
            Assert.AreEqual(2, cars.Length);
            Assert.IsTrue(cars.All(c => !c.IsOn));
            town.SkipTime(town.Clock.MinutesUntil(19.5f));
            yield return null;
            yield return null;
            Assert.IsTrue(cars.All(c => c.IsOn));
        }

        [UnityTest]
        public IEnumerator TheBridgeJoinsBothTowns()
        {
            var path = new NavMeshPath();
            Assert.IsTrue(NavMesh.SamplePosition(new Vector3(0f, 0f, -27f), out var plaza, 2f, NavMesh.AllAreas));
            Assert.IsTrue(NavMesh.SamplePosition(new Vector3(212f, 0f, 7f), out var cottages, 2f, NavMesh.AllAreas));
            NavMesh.CalculatePath(plaza.position, cottages.position, NavMesh.AllAreas, path);
            Assert.AreEqual(NavMeshPathStatus.PathComplete, path.status);

            var motor = player.Input.Motor;
            motor.Teleport(new Vector3(70f, 0.2f, -27f), 90f);
            Assert.AreEqual("Puente del Río Viejo", TownMap.DistrictAt(motor.transform.position));
            motor.Input = new MotorInput { Move = Vector2.up, Sprint = true };
            float limit = Time.time + 20f;
            while (motor.transform.position.x < 112f && Time.time < limit) yield return null;
            Assert.Greater(motor.transform.position.x, 111f);
            Assert.Greater(motor.transform.position.y, -0.2f);
            Assert.AreEqual(TownMap.Ladrillal, TownMap.At(motor.transform.position));
        }

        [UnityTest]
        public IEnumerator RainRaisesPricesAndOpensUmbrellas()
        {
            var nico = town.Neighbors.Single(n => n.Profile.displayName == "Nico");
            var bag = new ItemKey(nico.Product);
            int dry = nico.OfferFor(bag);
            Assert.IsFalse(nico.transform.Find("Body/Umbrella").gameObject.activeSelf);
            town.SkipTime(town.Clock.MinutesUntil(16f));
            yield return null;
            yield return null;
            Assert.IsTrue(town.IsRaining);
            Assert.Greater(nico.OfferFor(bag), dry);
            Assert.IsTrue(nico.transform.Find("Body/Umbrella").gameObject.activeSelf);
        }
    }
}
