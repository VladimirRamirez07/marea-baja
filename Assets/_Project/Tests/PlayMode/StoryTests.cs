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
    public class StoryTests
    {
        Interactor player;
        StoryDirector story;
        Enterprise enterprise;
        TownDirectory town;
        Wallet wallet;
        StorageBox chest;

        [UnitySetUp]
        public IEnumerator SetUp()
        {
            Time.captureDeltaTime = 1f / 30f;
            GameSession.Prepare(SessionMode.Practice);
            yield return SceneManager.LoadSceneAsync(SceneNames.Sandbox);
            player = Object.FindAnyObjectByType<Interactor>();
            player.GetComponent<PlayerInputReader>().enabled = false;
            story = player.Story;
            enterprise = player.Enterprise;
            town = player.Law.Town;
            wallet = player.Wallet.Wallet;
            chest = GameObject.Find("Rented Room").GetComponentInChildren<StorageBox>();
            yield return null;
            yield return null;
        }

        [TearDown]
        public void TearDown() => Time.captureDeltaTime = 0f;

        [UnityTest]
        public IEnumerator TheStoryCanBeFinishedHelpingThePolice()
        {
            yield return ReachDecision();
            var obando = player.Law.Officers.Single(o => o.IsSergeant);
            obando.Interact(player);
            Choose("Entregarle los cuadernos");
            Assert.AreEqual(StoryStage.Finished, story.Stage);
            Assert.IsTrue(story.SidedWithPolice);
            Assert.IsTrue(enterprise.IsUnlocked(Unlock.Trueno | Unlock.FishShop));
            Assert.IsNull(Object.FindAnyObjectByType<StoryCharacter>(), "Tenaza leaves");
            Assert.AreEqual(3, enterprise.ProductsOnSale().Length);
        }

        [UnityTest]
        public IEnumerator TheStoryCanBeFinishedWithATruce()
        {
            yield return ReachDecision();
            int cash = wallet.Cash;
            Object.FindAnyObjectByType<StoryCharacter>().Interact(player);
            Choose("Aceptar");
            Assert.AreEqual(StoryStage.Finished, story.Stage);
            Assert.AreEqual(cash + StoryDirector.GangOffer, wallet.Cash);
            Assert.IsFalse(enterprise.IsUnlocked(Unlock.FishShop));
        }

        IEnumerator ReachDecision()
        {
            var chispa = town.Neighbors.Single(n => n.Profile.displayName == "Chispa");
            Talk(chispa, "¿Qué era tan urgente?");
            Assert.AreEqual(StoryStage.Debt, story.Stage);

            var tenaza = Object.FindAnyObjectByType<StoryCharacter>();
            tenaza.Interact(player);
            Assert.IsFalse(((IDialogue)player.Input.Modal).Options[0].Enabled, "Not enough money yet");
            player.Input.CloseModal();
            wallet.Earn(1000);
            story.RegisterSale(new Vector3(0f, 0f, 46f));
            Assert.AreEqual(100, story.Influence, "Nothing counts before paying the debt");
            tenaza.Interact(player);
            Choose("Pagar");
            Assert.AreEqual(StoryStage.Posters, story.Stage);
            player.Input.CloseModal();

            var posters = Object.FindObjectsByType<GangPoster>(FindObjectsSortMode.None);
            Assert.AreEqual(5, posters.Length);
            foreach (var poster in posters)
            {
                Assert.IsTrue(poster.CanInteract(player));
                poster.Interact(player);
            }
            Assert.AreEqual(50, story.Influence);
            story.RegisterSale(new Vector3(0f, 0f, 0f));
            Assert.AreEqual(50, story.Influence, "Sales far from the sea do not count");
            story.RegisterSale(new Vector3(0f, 0f, 46f));
            story.RegisterSale(new Vector3(0f, 0f, 46f));
            Assert.AreEqual(StoryStage.Growth, story.Stage);
            Assert.IsTrue(enterprise.IsUnlocked(Unlock.Coral));

            enterprise.Bank.ReceiveIncome(300);
            var laundry = Object.FindObjectsByType<Front>(FindObjectsSortMode.None).Single(f => f.BusinessName.Contains("Espuma"));
            Assert.IsTrue(laundry.CanInteract(player));
            laundry.Interact(player);
            Assert.IsTrue(laundry.IsOwned);
            Assert.IsTrue(enterprise.Hire(enterprise.Employees[0]));
            Talk(chispa, "Ya tenemos negocio");
            Assert.AreEqual(StoryStage.Ledgers, story.Stage);

            yield return null;
            foreach (var ledger in Object.FindObjectsByType<Ledger>(FindObjectsSortMode.None)) ledger.Interact(player);
            Assert.AreEqual(StoryStage.Decision, story.Stage);
        }

        [UnityTest]
        public IEnumerator LateDebtGrowsInsteadOfEndingTheGame()
        {
            Talk(town.Neighbors.Single(n => n.Profile.displayName == "Chispa"), "¿Qué era tan urgente?");
            town.Clock.Advance(GameClock.MinutesPerDay * 3);
            yield return null;
            Assert.Greater(story.Debt, StoryDirector.DebtAmount);
            Assert.AreEqual(StoryStage.Debt, story.Stage);
        }

        [UnityTest]
        public IEnumerator EmployeesWorkWhileThePlayerSleeps()
        {
            var line = enterprise.Products[0];
            var bags = Object.FindObjectsByType<ItemPickup>(FindObjectsSortMode.None).First(p => p.Item.Kind == ItemKind.Supply).Item;
            wallet.Earn(500);
            foreach (var employee in enterprise.Employees) Assert.IsTrue(enterprise.Hire(employee));
            chest.Contents.Add(line.ingredient, 3);
            chest.Contents.Add(bags, 10);
            int earned = wallet.TotalEarned;

            town.SkipTime(8 * 60);
            yield return null;
            Assert.AreEqual(0, chest.Contents.CountOf(line.ingredient));
            Assert.AreEqual(4, chest.Contents.CountOf(bags));
            Assert.Greater(wallet.TotalEarned, earned, "The dealer sold something");
            int left = chest.Contents.CountOf(line.packed);
            Assert.AreEqual(6, left + (wallet.TotalEarned - earned) / 10, "Every bag is sold or stored");
        }

        [UnityTest]
        public IEnumerator UnpaidEmployeesRest()
        {
            wallet.Receive(60);
            Assert.IsTrue(enterprise.Hire(enterprise.Employees[0]));
            wallet.TrySpend(wallet.Cash);
            town.SkipTime(town.Clock.MinutesUntil(7.5f));
            yield return null;
            Assert.IsFalse(enterprise.Employees[0].IsWorking);
            wallet.Receive(100);
            town.SkipTime(town.Clock.MinutesUntil(7.4f));
            yield return null;
            Assert.IsTrue(enterprise.Employees[0].IsWorking);
            Assert.AreEqual(80, wallet.Cash);
        }

        [UnityTest]
        public IEnumerator PierIsWalkableAroundTheCrates()
        {
            var path = new UnityEngine.AI.NavMeshPath();
            UnityEngine.AI.NavMesh.SamplePosition(new Vector3(0f, 0f, 45f), out var from, 2f, -1);
            UnityEngine.AI.NavMesh.SamplePosition(new Vector3(0f, 0f, 80f), out var to, 2f, -1);
            UnityEngine.AI.NavMesh.CalculatePath(from.position, to.position, -1, path);
            Assert.AreEqual(UnityEngine.AI.NavMeshPathStatus.PathComplete, path.status);
            yield return null;
        }

        void Talk(Customer neighbor, string answer)
        {
            player.Input.OpenModal(new Conversation(neighbor, player));
            Choose(answer);
            player.Input.CloseModal();
        }

        void Choose(string label)
        {
            var dialogue = (IDialogue)player.Input.Modal;
            int index = dialogue.Options.ToList().FindIndex(o => o.Label.StartsWith(label));
            Assert.IsTrue(index >= 0 && dialogue.Options[index].Enabled, label);
            dialogue.Choose(index);
        }
    }
}
