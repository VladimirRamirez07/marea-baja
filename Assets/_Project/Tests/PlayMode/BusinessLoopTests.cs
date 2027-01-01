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
    public class BusinessLoopTests
    {
        Interactor interactor;
        PlayerMotor motor;
        Hotbar hotbar;
        Wallet wallet;

        [UnitySetUp]
        public IEnumerator SetUp()
        {
            Time.captureDeltaTime = 1f / 60f;
            GameSession.Prepare(SessionMode.Practice);
            yield return SceneManager.LoadSceneAsync(SceneNames.Sandbox);
            motor = Object.FindAnyObjectByType<PlayerMotor>();
            interactor = motor.GetComponent<Interactor>();
            motor.GetComponent<PlayerInputReader>().enabled = false;
            hotbar = interactor.Inventory.Hotbar;
            wallet = interactor.Wallet.Wallet;
            yield return null;
        }

        [TearDown]
        public void TearDown() => Time.captureDeltaTime = 0f;

        [UnityTest]
        public IEnumerator BuyMixPackAndSellEarnsMoney()
        {
            var shop = Object.FindObjectsByType<Shop>(FindObjectsSortMode.None).Single(s => s.Keeper == "Doña Mirna");
            yield return Face(new Vector3(8.2f, 0.2f, 0f), shop.transform.position + Vector3.up * 1.2f);
            Assert.AreSame(shop, interactor.Current);
            Assert.IsTrue(interactor.TryInteract());
            Assert.IsTrue(shop.Buy(0));
            Assert.IsTrue(shop.Buy(1));
            Assert.IsTrue(shop.Buy(2));
            Assert.IsFalse(shop.Buy(4), "The big pot is too expensive at the start");
            shop.Close();
            int cashAfterShopping = wallet.Cash;
            Assert.AreEqual(10, cashAfterShopping);

            var mixing = GameObject.Find("Rented Room").GetComponentInChildren<MixingStation>();
            hotbar.Select(2);
            yield return Face(new Vector3(-9.5f, 0.2f, -1.6f), mixing.transform.position + Vector3.up * 1.1f);
            Assert.AreSame(mixing, interactor.Current);
            Assert.IsTrue(interactor.TryInteract());
            Assert.AreSame(mixing, interactor.Input.Modal);
            while (mixing.Session != null)
            {
                mixing.Tick(new ModalInput { Confirm = Mathf.Abs(mixing.Session.Needle - mixing.Session.ZoneCenter) < 0.03f });
                yield return null;
            }

            var packing = GameObject.Find("Rented Room").GetComponentInChildren<PackingStation>();
            yield return Face(new Vector3(-9.5f, 0.2f, 1.6f), packing.transform.position + Vector3.up * 1.1f);
            Assert.AreSame(packing, interactor.Current);
            Assert.IsTrue(interactor.TryInteract());
            yield return Wait(0.35f);
            Assert.IsTrue(interactor.TryInteract());
            yield return Wait(0.35f);
            Assert.IsFalse(interactor.TryInteract(), "Nothing left to pack");

            var nico = Object.FindAnyObjectByType<TownDirectory>().Neighbors.Single(n => n.Profile.displayName == "Nico");
            int trust = nico.Relationship.Trust;
            var talk = new Conversation(nico, interactor);
            int offer = nico.OfferFor(hotbar.Peek(nico.Product));
            Assert.AreEqual(23, offer, "Excellent, with the additive he likes and a little trust");
            Choose(talk, "Vender");
            Assert.AreEqual(cashAfterShopping + offer, wallet.Cash);
            Assert.AreEqual(trust + 5, nico.Relationship.Trust);
            Assert.IsFalse(talk.Options.Single(o => o.Label.StartsWith("Vender")).Enabled, "He has enough for now");
            yield return null;
            Assert.IsTrue(nico.IsUnderEffect);
        }

        static void Choose(Conversation talk, string label)
        {
            int index = talk.Options.ToList().FindIndex(o => o.Label.StartsWith(label));
            Assert.IsTrue(index >= 0 && talk.Options[index].Enabled, label);
            talk.Choose(index);
        }

        [UnityTest]
        public IEnumerator BigPotIsBoughtOnceAndYieldsMore()
        {
            var shop = Object.FindObjectsByType<Shop>(FindObjectsSortMode.None).Single(s => s.Keeper == "Doña Mirna");
            wallet.Earn(300);
            shop.Interact(interactor);
            Assert.IsTrue(shop.Buy(4));
            Assert.IsFalse(shop.Buy(4));
            Assert.IsTrue(shop.Buy(0));
            shop.Close();

            var mixing = GameObject.Find("Rented Room").GetComponentInChildren<MixingStation>();
            Assert.IsTrue(mixing.CanInteract(interactor));
            mixing.Interact(interactor);
            interactor.Input.CloseModal();
            yield return null;
            Assert.AreEqual(3, Enumerable.Range(0, Hotbar.Size).Where(i => hotbar[i].Count > 0 && hotbar[i].Item.IsProduct).Sum(i => hotbar[i].Count));
        }

        [UnityTest]
        public IEnumerator ShopHelpsAPlayerWithNothing()
        {
            var shop = Object.FindObjectsByType<Shop>(FindObjectsSortMode.None).Single(s => s.Keeper == "Doña Mirna");
            wallet.TrySpend(wallet.Cash);
            shop.Interact(interactor);
            shop.Close();
            Assert.AreEqual(1, hotbar[0].Count);
            shop.Interact(interactor);
            shop.Close();
            Assert.AreEqual(1, hotbar[0].Count, "The help is not repeated while the player has algae");
            yield return null;
        }

        IEnumerator Face(Vector3 position, Vector3 target)
        {
            motor.Teleport(position, 0f);
            yield return Wait(0.3f);
            var angles = Quaternion.LookRotation(target - Camera.main.transform.position).eulerAngles;
            motor.transform.rotation = Quaternion.Euler(0f, angles.y, 0f);
            motor.GetComponent<PlayerLook>().SetPitch(Mathf.DeltaAngle(0f, angles.x));
            yield return Wait(0.1f);
        }

        static IEnumerator Wait(float seconds)
        {
            float end = Time.time + seconds;
            while (Time.time < end) yield return null;
        }
    }
}
