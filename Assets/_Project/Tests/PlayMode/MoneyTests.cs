using System.Collections;
using System.IO;
using MareaBaja.Core;
using MareaBaja.Gameplay;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UIElements;

namespace MareaBaja.Tests
{
    public class MoneyTests
    {
        Interactor player;
        StorageBox chest;
        VisualElement root;

        [UnitySetUp]
        public IEnumerator SetUp()
        {
            SaveFile.Folder = Path.Combine(Path.GetTempPath(), "marea-baja-money-tests");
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
            chest = GameObject.Find("Rented Room").GetComponentInChildren<StorageBox>();
            root = Object.FindAnyObjectByType<HudView>().GetComponent<UIDocument>().rootVisualElement;
            yield return null;
            yield return null;
            // The arrival of a new game is skipped.
            if (mode == SessionMode.NewGame) player.Input.CloseModal();
        }

        int Cash => player.Wallet.Wallet.Cash;

        [UnityTest]
        public IEnumerator TheChestKeepsCashAndPartOfAStack()
        {
            player.Wallet.Wallet.Earn(230);
            int all = Cash;
            var bag = player.Enterprise.Products[0].packed;
            var pockets = player.Inventory.Hotbar;
            pockets.Restore(new ItemStack[pockets.Length]);
            pockets.Add(bag, 5);
            chest.Interact(player);
            Assert.AreEqual(135, chest.PutMoney(135));
            Assert.AreEqual(all - 135, Cash);
            Assert.AreEqual(35, chest.TakeMoney(35));

            chest.Store(0);
            chest.Retrieve(0, 2);
            Assert.AreEqual(2, pockets.CountOf(bag));
            Assert.AreEqual(3, chest.Contents.CountOf(bag));
            chest.Close();
            yield return null;

            Assert.IsTrue(Object.FindAnyObjectByType<SaveSystem>().Save());
            yield return Open(SessionMode.Continue);
            Assert.AreEqual(100, chest.Saved);
            Assert.AreEqual(3, chest.Contents.CountOf(bag));
            chest.Interact(player);
            chest.TakeMoney(9999);
            Assert.AreEqual(all, Cash, "Nothing is lost on the way");
        }

        [UnityTest]
        public IEnumerator ANumberKeyAsksHowMany()
        {
            var bag = player.Enterprise.Products[0].packed;
            var pockets = player.Inventory.Hotbar;
            pockets.Restore(new ItemStack[pockets.Length]);
            pockets.Add(bag, 5);
            chest.Interact(player);
            yield return null;
            var picker = root.Q("storage-picker");
            Assert.IsTrue(picker.ClassListContains("hidden"));
            chest.Tick(new ModalInput { Number = 1 });
            yield return null;
            Assert.IsFalse(picker.ClassListContains("hidden"));
            Assert.IsTrue(chest.IsTyping);
            picker.Q<TextField>().value = "3x";
            yield return null;
            Assert.AreEqual("3", picker.Q<TextField>().value);
            StringAssert.Contains("3 de 5", root.Q<Button>("picker-move").text);
            picker.Q<TextField>().value = "88";
            yield return null;
            StringAssert.Contains("5 de 5", root.Q<Button>("picker-move").text);
            chest.Tick(new ModalInput { Number = 2 });
            chest.Close();
            yield return null;
            Assert.AreEqual(5, pockets.CountOf(bag), "Closing moves nothing");
            Assert.IsFalse(chest.IsTyping);
        }

        [UnityTest]
        public IEnumerator TheCashMachineTakesEverything()
        {
            player.Wallet.Wallet.Earn(1234);
            int all = Cash;
            var machine = Object.FindAnyObjectByType<CashMachine>();
            machine.Interact(player);
            yield return null;
            Assert.IsFalse(root.Q("bank").ClassListContains("hidden"));
            Assert.AreEqual(all, machine.PutMoney(all));
            Assert.AreEqual(0, Cash);
            Assert.AreEqual(77, machine.TakeMoney(77));
            Assert.AreEqual(all - 77, player.Enterprise.Bank.Balance);
            machine.Close();
            yield return null;
            Assert.IsTrue(root.Q("bank").ClassListContains("hidden"));
        }
    }
}
