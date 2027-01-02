using System.Collections;
using System.IO;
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
    public class GardenTests
    {
        Interactor player;
        TownDirectory town;
        Shop vilma;

        [UnitySetUp]
        public IEnumerator SetUp()
        {
            SaveFile.Folder = Path.Combine(Path.GetTempPath(), "marea-baja-garden-tests");
            if (Directory.Exists(SaveFile.Folder)) Directory.Delete(SaveFile.Folder, true);
            yield return Open(SessionMode.NewGame);
        }

        [TearDown]
        public void TearDown()
        {
            Time.captureDeltaTime = 0f;
            if (Directory.Exists(SaveFile.Folder)) Directory.Delete(SaveFile.Folder, true);
            SaveFile.Folder = null;
            GameSession.Prepare(SessionMode.Practice);
        }

        IEnumerator Open(SessionMode mode)
        {
            Time.captureDeltaTime = 1f / 30f;
            GameSession.Prepare(mode);
            yield return SceneManager.LoadSceneAsync(SceneNames.Sandbox);
            player = Object.FindAnyObjectByType<Interactor>();
            player.GetComponent<PlayerInputReader>().enabled = false;
            town = player.Law.Town;
            vilma = Object.FindObjectsByType<Shop>(FindObjectsSortMode.None).Single(s => s.Keeper == "Vilma");
            yield return null;
            yield return null;
            // The arrival of a new game is skipped.
            if (mode == SessionMode.NewGame) player.Input.CloseModal();
        }

        Hotbar Pockets => player.Inventory.Hotbar;

        ItemDefinition Sold(ToolUse tool) => vilma.Offers.Select(o => o.item).First(i => i.Tool == tool);

        static Planter[] Pots => Object.FindObjectsByType<Planter>(FindObjectsSortMode.None).OrderBy(p => p.transform.position.x).ToArray();

        void Hold(ItemDefinition item, int count = 1)
        {
            Pockets.Restore(new ItemStack[Pockets.Length]);
            Pockets.Add(item, count);
            Pockets.Select(0);
        }

        void Use(IInteractable thing)
        {
            Assert.IsTrue(thing.CanInteract(player), thing.Prompt);
            thing.Interact(player);
        }

        [UnityTest]
        public IEnumerator VilmaSellsToolsAndNewSeedsLittleByLittle()
        {
            player.Wallet.Wallet.Earn(500);
            vilma.Interact(player);
            int second = vilma.Offers.ToList().FindIndex(o => o.item.DisplayName == "Semilla burbuja");
            Assert.IsTrue(vilma.IsLocked(second));
            player.Enterprise.Open(Unlock.Bruma);
            Assert.IsTrue(vilma.Buy(second));
            Assert.IsTrue(vilma.Buy(vilma.Offers.ToList().FindIndex(o => o.item.Tool == ToolUse.Rack)));
            vilma.Close();
            Assert.AreEqual(1, Pockets.CountOf(Sold(ToolUse.Rack)));

            // There is still room to walk in front of the stand.
            var path = new NavMeshPath();
            Assert.IsTrue(NavMesh.CalculatePath(new Vector3(130f, 0.15f, -22.6f), new Vector3(140f, 0.15f, -22.6f), Streets.SafeMask, path));
            Assert.AreEqual(NavMeshPathStatus.PathComplete, path.status);
            yield return null;
        }

        [UnityTest]
        public IEnumerator EveryPlantGrowsAndOpensItsProduct()
        {
            var pot = Pots[0];
            foreach (var offer in vilma.Offers.Where(o => o.item.Kind == ItemKind.Seed).ToArray())
            {
                int before = player.Enterprise.ProductsOnSale().Length;
                Hold(offer.item);
                Use(pot);
                Hold(Sold(ToolUse.Fertilizer));
                Use(pot);
                Assert.IsFalse(pot.Prompt.Contains("Abonar") && !pot.CanInteract(player));
                Hold(Sold(ToolUse.Booster));
                Use(pot);
                Assert.AreEqual(PlantGrowth.BoostProgress, pot.Plant.Progress, 0.01d);
                for (int i = 0; i < 2 && !pot.Plant.IsRipe; i++)
                {
                    Use(pot);
                    town.SkipTime(PlantGrowth.WaterMinutes);
                    yield return null;
                }
                Assert.IsTrue(pot.Plant.IsRipe, offer.item.DisplayName);
                Use(pot);
                Assert.AreEqual(before + 1, player.Enterprise.ProductsOnSale().Length, offer.item.DisplayName);
            }
        }

        [UnityTest]
        public IEnumerator GoodLeavesReachTheBag()
        {
            var line = player.Enterprise.Products[4];
            var pot = Object.FindObjectsByType<MixingStation>(FindObjectsSortMode.None).First();
            Pockets.Restore(new ItemStack[Pockets.Length]);
            Pockets.Add(new ItemKey(line.ingredient, Quality.Excellent), 1);
            Use(pot);
            player.Input.CloseModal();
            Assert.AreEqual(Quality.Good, Pockets.Peek(line.loose).Quality, "Bad work with excellent leaves");
            yield return null;
        }

        [UnityTest]
        public IEnumerator ToolsAreStillThereAfterLoading()
        {
            var rack = Object.FindAnyObjectByType<DryingRack>();
            Assert.IsFalse(rack.CanInteract(player));
            Hold(Sold(ToolUse.Rack));
            Use(rack);
            var leaf = player.Enterprise.Products[3].ingredient;
            Hold(leaf, 5);
            Use(rack);
            Assert.AreEqual(5, rack.Count);
            Assert.AreEqual(0, Pockets.CountOf(leaf));
            Assert.IsFalse(rack.CanInteract(player), "It takes some hours");

            var pot = Pots[2];
            var place = pot.transform.position;
            Hold(Sold(ToolUse.Sprinkler));
            Use(pot);
            Hold(vilma.Offers.Last(o => o.item.Kind == ItemKind.Seed).item);
            Use(pot);
            pot.CanInteract(player);
            StringAssert.Contains("Calabaza globo", pot.Prompt);

            var chest = GameObject.Find("Rented Room").GetComponentInChildren<StorageBox>();
            Hold(Sold(ToolUse.ChestExtension));
            Use(chest);
            Assert.AreEqual(StorageBox.BigSize, chest.Contents.Length);
            Assert.IsNull(player.Input.Modal, "The boards are used before the chest opens");
            var full = new ItemStack[StorageBox.BigSize];
            full[30] = new ItemStack(leaf, 7);
            chest.Contents.Restore(full);

            Assert.IsTrue(Object.FindAnyObjectByType<SaveSystem>().Save());
            yield return Open(SessionMode.Continue);

            chest = GameObject.Find("Rented Room").GetComponentInChildren<StorageBox>();
            Assert.IsTrue(chest.IsExtended);
            Assert.AreEqual(7, chest.Contents.CountOf(leaf));
            pot = Pots.First(p => Vector3.Distance(p.transform.position, place) < 0.1f);
            Assert.IsTrue(pot.Plant.HasSprinkler);
            pot.CanInteract(player);
            StringAssert.Contains("Calabaza globo", pot.Prompt);

            rack = Object.FindAnyObjectByType<DryingRack>();
            Assert.IsTrue(rack.IsInstalled);
            Assert.AreEqual(5, rack.Count);
            town.SkipTime(DryingRack.DryMinutes);
            yield return null;
            Use(rack);
            Assert.AreEqual(5, Pockets.CountWhere(key => key.Item == leaf && key.Quality == Quality.Excellent));
        }

        [UnityTest]
        public IEnumerator TheNewEffectsEndByThemselves()
        {
            var nico = town.Neighbors.Single(n => n.Profile.displayName == "Nico").GetComponent<CharacterAnimator>();
            var head = nico.Body.GetComponentsInChildren<Transform>(true).First(bone => bone.name == "Head");
            var size = head.localScale;
            nico.StartEffect(ProductEffect.Inflate);
            yield return new WaitForSeconds(3f);
            Assert.Greater(head.localScale.x, size.x * 1.5f);
            yield return new WaitForSeconds(9f);
            Assert.AreEqual(size.x, head.localScale.x, size.x * 0.01f);
            foreach (var effect in new[] { ProductEffect.Bubbles, ProductEffect.Ember })
            {
                nico.StartEffect(effect);
                yield return new WaitForSeconds(2f);
                Assert.IsTrue(nico.IsUnderEffect);
            }
        }
    }
}
