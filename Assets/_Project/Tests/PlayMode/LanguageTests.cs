using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using MareaBaja.Core;
using MareaBaja.Gameplay;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UIElements;

namespace MareaBaja.Tests
{
    /// <summary>The other tests read the game in Spanish, whatever the player chose in the menu.</summary>
    [SetUpFixture]
    public class SpanishByDefault
    {
        [OneTimeSetUp]
        public void Before()
        {
            GameSettings.ForcedLanguage = Language.Spanish;
            Words.Use(Language.Spanish);
        }

        [OneTimeTearDown]
        public void After() => GameSettings.ForcedLanguage = null;
    }

    public class LanguageTests
    {
        [TearDown]
        public void TearDown()
        {
            GameSettings.ForcedLanguage = Language.Spanish;
            Words.Use(Language.Spanish);
        }

        static IEnumerator Open()
        {
            GameSession.Prepare(SessionMode.Practice);
            yield return SceneManager.LoadSceneAsync(SceneNames.Sandbox);
            yield return null;
            yield return null;
        }

        static T[] All<T>() where T : Object => Object.FindObjectsByType<T>(FindObjectsInactive.Include, FindObjectsSortMode.None);

        [UnityTest]
        public IEnumerator EveryNameOfTheTownIsTranslated()
        {
            yield return Open();
            var player = Object.FindAnyObjectByType<Interactor>();
            var names = new List<string>();
            names.AddRange(All<Place>().Select(place => place.Label));
            names.AddRange(All<Property>().Select(place => place.PlaceName));
            names.AddRange(All<Front>().Select(front => front.BusinessName));
            names.AddRange(All<HidingSpot>().Select(spot => spot.Prompt));
            names.AddRange(player.Law.Officers.Select(officer => officer.DisplayName));
            names.AddRange(player.Enterprise.Employees.Select(employee => employee.description));
            foreach (var area in new[] { TownMap.PuertoCalma, TownMap.Ladrillal }) names.AddRange(area.Districts.Select(district => district.Item1));
            for (int x = -60; x < 230; x += 9) for (int z = -90; z < 80; z += 9) names.Add(TownMap.DistrictAt(new Vector3(x, 0f, z)));
            foreach (var type in new[] { typeof(StreetLife), typeof(StreetDealer) })
            {
                foreach (var field in type.GetFields(BindingFlags.NonPublic | BindingFlags.Static).Where(f => f.FieldType == typeof(string[]))) names.AddRange((string[])field.GetValue(null));
            }
            // The name of the other town is the same in both languages.
            Assert.IsEmpty(names.Distinct().Where(name => name != "Ladrillal" && !Words.IsTranslated(name)).ToArray());
        }

        [UnityTest]
        public IEnumerator TheWholeGameChangesItsLanguage()
        {
            GameSettings.ForcedLanguage = Language.English;
            yield return Open();
            var root = Object.FindAnyObjectByType<HudView>().GetComponent<UIDocument>().rootVisualElement;
            Assert.AreEqual("Close (Esc)", root.Q<Button>("shop-close").text);
            StringAssert.StartsWith("Main Street   Day 1", root.Q<Label>("clock").text);
            StringAssert.Contains("Talk to Chispa in the alley", root.Q<Label>("objective").text);
            var chest = GameObject.Find("Rented Room").GetComponentInChildren<StorageBox>();
            chest.CanInteract(Object.FindAnyObjectByType<Interactor>());
            Assert.AreEqual("Open chest", chest.Prompt);

            GameSettings.ForcedLanguage = Language.Spanish;
            Words.Use(Language.Spanish);
            yield return null;
            Assert.AreEqual("Cerrar (Esc)", root.Q<Button>("shop-close").text);
            StringAssert.StartsWith("Calle Central   Día 1", root.Q<Label>("clock").text);
        }
    }
}
