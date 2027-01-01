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
    public class StreetTests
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

        Customer Find(string name) => town.Neighbors.Single(n => n.Profile.displayName == name);

        static IEnumerator Until(System.Func<bool> condition, float seconds, string message)
        {
            float limit = Time.time + seconds;
            while (!condition() && Time.time < limit) yield return null;
            Assert.IsTrue(condition(), message);
        }

        static void Put(Customer person, Vector3 at)
        {
            person.GetComponent<NavMeshAgent>().Warp(at);
            person.Visit(at);
        }

        [UnityTest]
        public IEnumerator PeopleCrossWhereTheStreetIsPainted()
        {
            var agent = Find("Nico").GetComponent<NavMeshAgent>();
            foreach (var middle in new[] { new Vector3(0f, 0f, 20f), new Vector3(20f, 0f, -27f), new Vector3(36f, 0f, 0f), new Vector3(140f, 0f, -27f) })
            {
                Assert.IsTrue(NavMesh.SamplePosition(middle, out var street, 0.5f, NavMesh.AllAreas));
                Assert.AreEqual(1 << Streets.Road, street.mask, $"{middle} is a street");
            }
            foreach (var walker in town.Neighbors.Where(n => n.gameObject.activeInHierarchy)) Assert.Greater(walker.GetComponent<NavMeshAgent>().GetAreaCost(Streets.Road), 1f, $"{walker.Profile.displayName} takes care of the traffic");
            foreach (var (from, to) in new[] { ("callejon", "pulperia"), ("esquina", "casa-flor"), ("tienda24", "parque"), ("empeno", "parada-ladrillal"), ("casa-sami", "casa-ivo"), ("casa-cuca", "casa-sami"), ("casa-chispa", "casa-nico") })
            {
                agent.Warp(town.FindPlace(from).transform.position);
                var path = new NavMeshPath();
                NavMesh.SamplePosition(town.FindPlace(to).transform.position, out var end, 1f, NavMesh.AllAreas);
                Streets.Go(agent, end.position, calm: true);
                Assert.IsTrue(agent.CalculatePath(end.position, path), to);
                float onRoad = 0f;
                for (int i = 1; i < path.corners.Length; i++)
                {
                    float length = Vector3.Distance(path.corners[i - 1], path.corners[i]);
                    for (float at = 0f; at < length; at += 0.25f)
                    {
                        var point = Vector3.Lerp(path.corners[i - 1], path.corners[i], at / length);
                        if (NavMesh.SamplePosition(point, out var hit, 0.5f, NavMesh.AllAreas) && hit.mask == 1 << Streets.Road && !NavMesh.SamplePosition(point, out _, 0.2f, 1 << Streets.Crossing)) onRoad += 0.25f;
                    }
                }
                Assert.Less(onRoad, 2.5f, $"{from} to {to}: {string.Join(" ", path.corners)}");
            }
            yield return null;
        }

        [UnityTest]
        public IEnumerator NeighborsTalkToEachOther()
        {
            player.Input.Motor.Teleport(new Vector3(-5.2f, 0.2f, 22f), 0f);
            string said = null;
            System.Action<CharacterAnimator, string> listen = (_, line) => said = line;
            CharacterAnimator.Said += listen;
            Put(Find("Nico"), new Vector3(-5.2f, 0.15f, 28f));
            Put(Find("Flor"), new Vector3(-5.2f, 0.15f, 29.5f));
            yield return Until(() => Find("Nico").Life.IsChatting && said != null, 60f, "They should greet each other");
            CharacterAnimator.Said -= listen;
            var (nico, flor) = (Find("Nico").transform, Find("Flor").transform);
            yield return new WaitForSeconds(1f);
            Assert.Less(Vector3.Angle(nico.forward, flor.position - nico.position), 40f, "They look at each other");
        }

        [UnityTest]
        public IEnumerator AChaseScaresStrangers()
        {
            player.Input.Motor.Teleport(new Vector3(-5.2f, 0.2f, 24f), 0f);
            var flor = Find("Flor");
            Put(flor, new Vector3(-5.2f, 0.15f, 28f));
            yield return null;
            player.Law.Officers.First(officer => officer.IsOnDuty).StartChase();
            yield return Until(() => flor.Life.IsRunning, 3f, "She runs away");
            yield return Until(() => !flor.Life.IsRunning, 12f, "And calms down");
        }

        [UnityTest]
        public IEnumerator UmbrellasCloseUnderARoof()
        {
            town.Clock.Advance(town.Clock.MinutesUntil(16.3f));
            player.Input.Motor.Teleport(new Vector3(3f, 0.2f, -2f), 0f);
            yield return null;
            Assert.IsTrue(town.IsRaining);
            var nico = Find("Nico");
            Put(nico, new Vector3(8f, 0.15f, 3f));
            yield return new WaitForSeconds(1f);
            Assert.IsTrue(nico.Life.IsUnderRoof, "Inside the shop");
            Assert.IsFalse(nico.GetComponentsInChildren<UmbrellaGrip>(true)[0].gameObject.activeSelf);
            Put(nico, new Vector3(-5.2f, 0.15f, 28f));
            nico.Visit(new Vector3(-5.2f, 0.15f, 31f));
            yield return new WaitForSeconds(0.6f);
            Assert.IsTrue(nico.GetComponentsInChildren<UmbrellaGrip>(true)[0].gameObject.activeSelf, "In the street");
        }

        [UnityTest]
        public IEnumerator TheDealerWalksToTheCustomer()
        {
            player.Wallet.Wallet.Earn(200);
            player.Enterprise.Hire(player.Enterprise.Employees.First(e => e.job == Job.Dealer));
            var dealer = Object.FindAnyObjectByType<StreetDealer>();
            var flor = Find("Flor");
            Put(flor, new Vector3(-5.2f, 0.15f, 24f));
            bool? sold = null;
            dealer.Deliver(flor, result => sold = result);
            yield return Until(() => sold.HasValue, 30f, "He arrives");
            Assert.IsTrue(sold.Value);
            Assert.Less(Vector3.Distance(dealer.transform.position, flor.transform.position), 2.2f);
        }
    }
}
