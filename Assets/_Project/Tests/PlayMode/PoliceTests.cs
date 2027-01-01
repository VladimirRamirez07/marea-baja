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
    public class PoliceTests
    {
        static readonly Vector3 Post = new Vector3(0f, 0.05f, 10f);

        LawSystem law;
        Officer obando;
        PlayerMotor motor;
        Interactor interactor;
        Hotbar hotbar;
        ItemDefinition product;

        [UnitySetUp]
        public IEnumerator SetUp()
        {
            Time.captureDeltaTime = 1f / 30f;
            GameSession.Prepare(SessionMode.Practice);
            yield return SceneManager.LoadSceneAsync(SceneNames.Sandbox);
            law = Object.FindAnyObjectByType<LawSystem>();
            interactor = law.Player;
            motor = law.Motor;
            motor.GetComponent<PlayerInputReader>().enabled = false;
            hotbar = interactor.Inventory.Hotbar;
            product = law.Town.Neighbors[0].Product;
            obando = law.Officers.Single(o => o.DisplayName.Contains("Obando"));
            yield return null;
            yield return null;
        }

        [TearDown]
        public void TearDown() => Time.captureDeltaTime = 0f;

        [UnityTest]
        public IEnumerator SeesInFrontButNotBehindNorThroughWalls()
        {
            yield return PlaceOfficer(Post, 180f);
            motor.Teleport(new Vector3(0f, 0.1f, 2f), 0f);
            Physics.SyncTransforms();
            Assert.IsTrue(law.CanSee(obando), "In front");
            motor.Teleport(new Vector3(0f, 0.1f, 18f), 0f);
            Physics.SyncTransforms();
            Assert.IsFalse(law.CanSee(obando), "Behind");
            motor.Teleport(new Vector3(-9f, 0.2f, 0f), 0f);
            Assert.IsFalse(law.CanSee(obando), "At home");
            motor.Teleport(new Vector3(-10f, 0.1f, -6f), 0f);
            Physics.SyncTransforms();
            Assert.IsFalse(law.CanSee(obando), "Behind the house");
        }

        [UnityTest]
        public IEnumerator DealingInFrontOfAnOfficerEndsInArrest()
        {
            yield return PlaceOfficer(Post, 180f);
            motor.Teleport(new Vector3(0f, 0.1f, 2f), 0f);
            hotbar.Add(new ItemKey(product), 4);
            hotbar.Select(5);
            interactor.Wallet.Wallet.Earn(80);
            Physics.SyncTransforms();
            law.ReportDeal();
            Assert.AreEqual(OfficerState.Chasing, obando.State);

            yield return Until(() => interactor.Input.Modal is ArrestDialogue, 10f);
            Assert.AreEqual(0, hotbar.CountOf(product));
            Assert.AreEqual(70, interactor.Wallet.Wallet.Cash, "30% of 100");
            double before = law.Town.Clock.TotalMinutes;
            interactor.Input.CloseModal();
            Assert.IsTrue(law.IsHome);
            Assert.Greater(law.Town.Clock.TotalMinutes, before + 170d);
            Assert.AreEqual(OfficerState.Patrol, obando.State);
        }

        [UnityTest]
        public IEnumerator HidingUnseenMakesTheOfficerGiveUp()
        {
            yield return PlaceOfficer(Post, 180f);
            motor.Teleport(new Vector3(0f, 0.1f, 0f), 0f);
            Physics.SyncTransforms();
            law.ReportDeal();
            var spot = Object.FindObjectsByType<HidingSpot>(FindObjectsSortMode.None).OrderBy(s => s.transform.position.z).Last();
            motor.Teleport(new Vector3(-7.5f, 0.1f, 41f), 0f);
            yield return Wait(1.2f);
            spot.Interact(interactor);
            Assert.IsFalse(law.WasSeenHiding);

            yield return Until(() => obando.State == OfficerState.Patrol, LawRules.EscapeSeconds + 5f);
            Assert.AreSame(spot, law.HiddenIn);
            interactor.Input.CloseModal();
            Assert.IsNull(law.HiddenIn);
            Assert.AreEqual(-7.5f, motor.transform.position.x, 0.1f);
        }

        [UnityTest]
        public IEnumerator StayingAtHomeForAMinuteEndsTheSearch()
        {
            yield return PlaceOfficer(Post, 180f);
            motor.Teleport(new Vector3(0f, 0.1f, 2f), 0f);
            Physics.SyncTransforms();
            law.ReportDeal();
            yield return null;
            yield return null;
            Assert.IsFalse(law.IsEscaping, "They still see the player");
            motor.Teleport(new Vector3(-9f, 0.2f, 0f), 0f);
            yield return Wait(20f);
            Assert.IsTrue(law.IsHome);
            Assert.AreEqual(OfficerState.Searching, obando.State);
            Assert.AreEqual(LawRules.EscapeSeconds - 20f, law.EscapeLeft, 1.5f);

            // Somebody sees the player outside, so the minute starts again.
            yield return PlaceOfficer(Post, 180f);
            motor.Teleport(new Vector3(0f, 0.1f, 2f), 0f);
            yield return Until(() => obando.State == OfficerState.Chasing, 2f);
            yield return null;
            Assert.AreEqual(LawRules.EscapeSeconds, law.EscapeLeft, 0.1f);

            motor.Teleport(new Vector3(-9f, 0.2f, 0f), 0f);
            yield return Wait(LawRules.EscapeSeconds - 5f);
            Assert.IsTrue(law.IsWanted, "Not yet");
            yield return Until(() => !law.IsWanted, 8f);
            Assert.AreEqual(OfficerState.Patrol, obando.State);
            Assert.AreEqual(0f, law.Suspicion);
        }

        [UnityTest]
        public IEnumerator HidingInFrontOfTheOfficerDoesNotWork()
        {
            var spot = Object.FindObjectsByType<HidingSpot>(FindObjectsSortMode.None).OrderBy(s => s.transform.position.z).Last();
            yield return PlaceOfficer(new Vector3(0f, 0.05f, 41f), -90f);
            motor.Teleport(new Vector3(-7.3f, 0.1f, 41f), 0f);
            Physics.SyncTransforms();
            law.ReportDeal();
            Assert.AreEqual(OfficerState.Chasing, obando.State);
            spot.Interact(interactor);
            Assert.IsTrue(law.WasSeenHiding);
            yield return Until(() => interactor.Input.Modal is ArrestDialogue, 10f);
            interactor.Input.CloseModal();
            Assert.IsTrue(law.IsHome);
            Assert.IsNull(law.HiddenIn);
        }

        [UnityTest]
        public IEnumerator CarryingProductInHandLeadsToASearch()
        {
            yield return PlaceOfficer(Post, 180f);
            motor.Teleport(new Vector3(0f, 0.1f, 4f), 0f);
            hotbar.Add(new ItemKey(product), 3);
            yield return Until(() => interactor.Input.Modal is SearchDialogue, 15f);

            var search = (SearchDialogue)interactor.Input.Modal;
            search.Choose(0);
            Assert.AreEqual(0, hotbar.CountOf(product));
            Assert.AreEqual(10, interactor.Wallet.Wallet.Cash, "Never more than half");
            search.Choose(0);
            Assert.IsNull(interactor.Input.Modal);
            Assert.AreEqual(OfficerState.Patrol, obando.State);
            yield return Wait(1f);
            Assert.AreEqual(0f, law.Suspicion);
        }

        [UnityTest]
        public IEnumerator WalkingCleanByDayIsNotSuspicious()
        {
            yield return PlaceOfficer(Post, 180f);
            motor.Teleport(new Vector3(0f, 0.1f, 4f), 0f);
            yield return Wait(2f);
            Assert.AreEqual(0f, law.Suspicion);
            Assert.AreEqual(OfficerState.Patrol, obando.State);
        }

        [UnityTest]
        public IEnumerator PuttingProductAwayAvoidsSuspicion()
        {
            yield return PlaceOfficer(Post, 180f);
            motor.Teleport(new Vector3(0f, 0.1f, 4f), 0f);
            hotbar.Add(new ItemKey(product), 3);
            hotbar.Press(0);
            yield return Wait(2f);
            Assert.AreEqual(0f, law.Suspicion);
        }

        [UnityTest]
        public IEnumerator CurfewBringsSuspicionAndASecondOfficer()
        {
            var rojas = law.Officers.Single(o => o.DisplayName.Contains("Rojas"));
            Assert.IsFalse(rojas.IsOnDuty);
            law.Town.SkipTime(law.Town.Clock.MinutesUntil(22f));
            yield return Wait(0.2f);
            Assert.IsTrue(rojas.IsOnDuty);

            yield return PlaceOfficer(Post, 180f);
            motor.Teleport(new Vector3(0f, 0.1f, 4f), 0f);
            yield return Until(() => interactor.Input.Modal is SearchDialogue, 15f);
            Assert.Pass();
        }

        [UnityTest]
        public IEnumerator KnockingAtNightPaysMore()
        {
            var nico = law.Town.Neighbors.Single(n => n.Profile.displayName == "Nico");
            int dayPrice = nico.OfferFor(new ItemKey(product));
            law.Town.SkipTime(law.Town.Clock.MinutesUntil(22f));
            yield return null;
            Assert.IsTrue(nico.IsIndoors);
            Assert.AreEqual(dayPrice * 1.5f, nico.OfferFor(new ItemKey(product)), 1f);

            var door = Object.FindObjectsByType<HomeDoor>(FindObjectsSortMode.None).Single(d => d.Resident == nico);
            Assert.IsTrue(door.CanInteract(interactor));
            door.Interact(interactor);
            Assert.IsInstanceOf<Conversation>(interactor.Input.Modal);
            Assert.IsFalse(nico.IsIndoors);
            interactor.Input.CloseModal();
            yield return Until(() => nico.IsIndoors, 5f);
        }

        IEnumerator PlaceOfficer(Vector3 position, float yaw)
        {
            obando.GetComponent<NavMeshAgent>().Warp(position);
            obando.transform.rotation = Quaternion.Euler(0f, yaw, 0f);
            // The next stop of the patrol is straight ahead, so the officer keeps looking that way.
            obando.GetComponent<NavMeshAgent>().velocity = Vector3.zero;
            Physics.SyncTransforms();
            yield break;
        }

        static IEnumerator Until(System.Func<bool> condition, float seconds)
        {
            float limit = Time.time + seconds;
            while (!condition() && Time.time < limit) yield return null;
            Assert.IsTrue(condition(), "Timed out");
        }

        static IEnumerator Wait(float seconds)
        {
            float end = Time.time + seconds;
            while (Time.time < end) yield return null;
        }
    }
}
