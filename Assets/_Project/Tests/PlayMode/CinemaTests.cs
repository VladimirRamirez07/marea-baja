using System;
using System.Collections;
using System.IO;
using System.Linq;
using MareaBaja.Core;
using MareaBaja.Gameplay;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UIElements;
using Object = UnityEngine.Object;

namespace MareaBaja.Tests
{
    public class CinemaTests
    {
        string folder;
        Interactor player;
        CinemaDirector cinema;
        TownDirectory town;
        Camera view;

        [SetUp]
        public void SetUp()
        {
            Time.captureDeltaTime = 1f / 15f;
            folder = SaveFile.Folder;
            SaveFile.Folder = Path.Combine(Path.GetTempPath(), "marea-baja-cinema-" + Guid.NewGuid());
        }

        [TearDown]
        public void TearDown()
        {
            Time.captureDeltaTime = 0f;
            if (Directory.Exists(SaveFile.Folder)) Directory.Delete(SaveFile.Folder, true);
            SaveFile.Folder = folder;
            GameSession.Prepare(SessionMode.Practice);
        }

        IEnumerator Open(SessionMode mode)
        {
            GameSession.Prepare(mode);
            yield return SceneManager.LoadSceneAsync(SceneNames.Sandbox);
            player = Object.FindAnyObjectByType<Interactor>();
            player.GetComponent<PlayerInputReader>().enabled = false;
            cinema = Object.FindAnyObjectByType<CinemaDirector>();
            town = player.Law.Town;
            view = Camera.main;
            yield return null;
            yield return null;
        }

        [UnityTest]
        public IEnumerator ANewGameStartsWithTheArrival()
        {
            yield return Open(SessionMode.NewGame);
            Assert.IsTrue(cinema.IsPlaying);
            Assert.AreEqual(CinemaScene.Arrival, cinema.Scene);
            string told = null;
            player.Messages.Posted += text => told = text;
            double minutes = town.Clock.TotalMinutes;
            yield return new WaitForSeconds(2f);
            Assert.AreEqual(minutes, town.Clock.TotalMinutes, 0.001d, "The time waits");

            player.Input.CloseModal();
            Assert.IsFalse(cinema.IsPlaying, "It can be skipped");
            StringAssert.Contains("callejón", told);
            yield return null;
            yield return null;
            Assert.Less((view.transform.position - player.transform.position).magnitude, 2f, "The eyes go back to the body");
            Assert.AreEqual(70f, view.fieldOfView, 0.1f);
            Assert.IsNull(player.Input.Modal);
        }

        [UnityTest]
        public IEnumerator EveryCinematicPlaysToTheEndAndLeavesNothingBehind()
        {
            yield return Open(SessionMode.Practice);
            var body = player.transform.position;
            foreach (CinemaScene scene in Enum.GetValues(typeof(CinemaScene)))
            {
                bool ended = false;
                float length = cinema.Write(scene).Sum(shot => shot.Seconds);
                Assert.That(length, Is.InRange(14f, 60f), scene.ToString());
                cinema.Play(scene, () => ended = true);
                for (float time = 0f; !ended && time < length + 3f; time += Time.deltaTime)
                {
                    yield return null;
                    if (cinema.IsPlaying && cinema.Line?.Actor != null) Assert.IsTrue(cinema.Line.Actor.gameObject.activeInHierarchy, $"{cinema.Line.Speaker} is in {scene}");
                }
                Assert.IsTrue(ended, $"{scene} ends");
                yield return null;
                Assert.IsNull(Object.FindAnyObjectByType<CinemaActor>(), "The actors leave");
                Assert.IsNull(GameObject.Find("Bus"));
                Assert.AreEqual(town.Clock.Hour, town.SkyHour, 0.001f);
                Assert.IsFalse(Object.FindObjectsByType<CharacterAnimator>(FindObjectsInactive.Include, FindObjectsSortMode.None).SelectMany(person => person.GetComponentsInChildren<Renderer>(true)).Any(part => part.forceRenderingOff), "Everybody is visible again");
            }
            Assert.Less(Vector3.Distance(body, player.transform.position), 0.5f, "The player did not move");
        }

        [UnityTest]
        public IEnumerator EveryLineOfTheCinematicsIsRecordedInBothLanguages()
        {
            yield return Open(SessionMode.Practice);
            var before = Words.Language;
            try
            {
                foreach (Language language in Enum.GetValues(typeof(Language)))
                {
                    Words.Use(language);
                    foreach (CinemaScene scene in Enum.GetValues(typeof(CinemaScene)))
                        foreach (var line in cinema.Write(scene).SelectMany(shot => shot.Lines))
                        {
                            Assert.IsNotNull(line.Recording, $"{language}, {line.Voice}: {line.Text}");
                            Assert.That(line.Recording.length, Is.InRange(0.5f, 9f), line.Text);
                            Assert.GreaterOrEqual(line.Seconds, line.Recording.length, "Nobody is interrupted");
                        }
                }
            }
            finally
            {
                Words.Use(before);
            }
        }

        [Test]
        public void ALineThatChangesLosesItsRecording()
        {
            Assert.AreEqual("33160217", Speech.NameOf("Teo", "¿Y qué le pasó?"), "The same name as Tools/make_voices.py");
            Assert.AreNotEqual(Speech.NameOf("Teo", "Hola"), Speech.NameOf("Tenaza", "Hola"));
            Assert.IsNull(Speech.Find("Teo", "Nobody recorded this"));
        }

        [UnityTest]
        public IEnumerator PayingTheDebtBringsTheWarning()
        {
            yield return Open(SessionMode.NewGame);
            player.Input.CloseModal();
            yield return null;
            var chispa = town.Neighbors.Single(n => n.Profile.displayName == "Chispa");
            chispa.Interact(player);
            Choose("¿Qué era tan urgente?");
            player.Input.CloseModal();
            player.Wallet.Wallet.Earn(500);
            Object.FindAnyObjectByType<StoryCharacter>().Interact(player);
            Choose("Pagar");
            yield return null;
            Assert.IsFalse(cinema.IsPlaying, "It waits for the end of the talk");
            player.Input.CloseModal();
            yield return null;
            yield return null;
            Assert.IsTrue(cinema.IsPlaying);
            Assert.AreEqual(CinemaScene.Warning, cinema.Scene);
            var hud = Object.FindAnyObjectByType<HudView>().GetComponent<UIDocument>().rootVisualElement;
            Assert.AreEqual(DisplayStyle.None, hud.Q("hud").style.display.value);
        }

        void Choose(string label)
        {
            var talk = (IDialogue)player.Input.Modal;
            for (int i = 0; i < talk.Options.Count; i++)
            {
                if (!talk.Options[i].Label.Contains(label)) continue;
                talk.Choose(i);
                return;
            }
            Assert.Fail("No answer: " + label);
        }
    }
}
