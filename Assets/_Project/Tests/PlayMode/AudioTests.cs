using System.Collections;
using System.Collections.Generic;
using System.Linq;
using MareaBaja.Core;
using MareaBaja.Gameplay;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace MareaBaja.Tests
{
    public class AudioTests
    {
        readonly List<Sound> heard = new List<Sound>();
        Interactor player;
        TownDirectory town;

        [UnitySetUp]
        public IEnumerator SetUp()
        {
            Time.captureDeltaTime = 1f / 30f;
            yield return SceneManager.LoadSceneAsync(SceneNames.Sandbox);
            player = Object.FindAnyObjectByType<Interactor>();
            player.GetComponent<PlayerInputReader>().enabled = false;
            town = player.Law.Town;
            yield return Wait(3);
            heard.Clear();
            TownAudio.Played += heard.Add;
        }

        [TearDown]
        public void TearDown()
        {
            TownAudio.Played -= heard.Add;
            Time.captureDeltaTime = 0f;
        }

        static IEnumerator Wait(int frames)
        {
            for (int i = 0; i < frames; i++) yield return null;
        }

        IEnumerator Walk(Vector3 from, float yaw)
        {
            var motor = player.Input.Motor;
            motor.Teleport(from, yaw);
            yield return Wait(15);
            heard.Clear();
            motor.Input = new MotorInput { Move = Vector2.up };
            yield return Wait(40);
            motor.Input = default;
        }

        [UnityTest]
        public IEnumerator StepsFollowTheGround()
        {
            yield return Walk(new Vector3(0f, 0.2f, 20f), 180f);
            Assert.GreaterOrEqual(heard.Count(s => s == Sound.StepStone), 2, "Street");
            yield return Walk(new Vector3(170f, 0.2f, 44f), 90f);
            Assert.GreaterOrEqual(heard.Count(s => s == Sound.StepSand), 2, "Beach");
        }

        [UnityTest]
        public IEnumerator MoneyAndScreensHaveASound()
        {
            player.Wallet.Wallet.Earn(10);
            CollectionAssert.Contains(heard, Sound.CashIn);
            player.Wallet.Wallet.TrySpend(5);
            CollectionAssert.Contains(heard, Sound.CashOut);
            player.Input.OpenModal(Object.FindAnyObjectByType<Phone>());
            yield return Wait(2);
            CollectionAssert.Contains(heard, Sound.PhoneOpen);
            player.Input.CloseModal();
            yield return Wait(2);
            CollectionAssert.Contains(heard, Sound.PhoneClose);
        }

        [UnityTest]
        public IEnumerator AChaseHasItsOwnMusic()
        {
            var music = Object.FindAnyObjectByType<TownMusic>();
            yield return Wait(2);
            Assert.IsFalse(music.IsChase);
            player.Input.Motor.Teleport(new Vector3(0f, 0.2f, 10f), 0f);
            player.Law.Officers.First(officer => officer.IsOnDuty).StartChase();
            yield return Wait(3);
            Assert.IsTrue(music.IsChase);
        }

        [UnityTest]
        public IEnumerator ARoofMufflesTheTown()
        {
            var air = Object.FindAnyObjectByType<TownAmbience>();
            yield return Wait(40);
            Assert.Greater(air.Indoors, 0.8f, "The rented room");
            player.Input.Motor.Teleport(new Vector3(0f, 0.2f, 10f), 0f);
            yield return Wait(40);
            Assert.Less(air.Indoors, 0.2f, "The street");
        }

        [UnityTest]
        public IEnumerator RadiosTurnOff()
        {
            var radio = Object.FindObjectsByType<Radio>(FindObjectsSortMode.None).First(r => r.IsOn);
            Assert.Greater(Radio.NearnessTo(radio.transform.position), 0.9f);
            radio.Interact(player);
            Assert.IsFalse(radio.IsOn);
            Assert.Less(Radio.NearnessTo(radio.transform.position), 0.9f);
            yield return null;
        }
    }
}
