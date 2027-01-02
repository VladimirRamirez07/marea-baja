using System.Collections;
using MareaBaja.Core;
using MareaBaja.Gameplay;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UIElements;

namespace MareaBaja.Tests
{
    public class TouchTests
    {
        PlayerInputReader input;
        TouchView view;
        VisualElement root;

        [TearDown]
        public void TearDown() => GameSettings.ForcedTouch = null;

        IEnumerator Open(bool fingers)
        {
            GameSettings.ForcedTouch = fingers;
            GameSession.Prepare(SessionMode.Practice);
            yield return SceneManager.LoadSceneAsync(SceneNames.Sandbox);
            for (int i = 0; i < 5; i++) yield return null;
            input = Object.FindAnyObjectByType<PlayerInputReader>();
            view = Object.FindAnyObjectByType<TouchView>();
            root = Object.FindAnyObjectByType<HudView>().GetComponent<UIDocument>().rootVisualElement;
        }

        Vector2 Middle(string style) => root.Q(className: style).worldBound.center;

        IEnumerator Tap(Vector2 point)
        {
            view.Touch(9, point);
            yield return null;
            view.Release(9);
            yield return null;
        }

        [UnityTest]
        public IEnumerator AComputerHasNoButtonsOnTheScreen()
        {
            yield return Open(false);
            Assert.IsNull(view);
            Assert.IsNull(root.Q(className: "touch-layer"));
        }

        [UnityTest]
        public IEnumerator BothThumbsWorkAtTheSameTime()
        {
            yield return Open(true);
            var body = input.transform;
            var screen = root.worldBound;
            var left = new Vector2(screen.width * 0.15f, screen.height * 0.8f);
            var right = new Vector2(screen.width * 0.7f, screen.height * 0.45f);
            float before = body.eulerAngles.y;
            view.Touch(1, left);
            view.Touch(2, right);
            view.Drag(1, left + Vector2.up * -60f);
            Assert.Greater(input.Touch.Move.y, 0.5f, "Up is forward");
            Assert.IsFalse(input.Touch.Sprint);
            view.Drag(2, right + Vector2.right * 100f);
            yield return null;
            yield return null;
            Assert.Greater(Mathf.DeltaAngle(before, body.eulerAngles.y), 5f, "It turns to the right");
            view.Drag(1, left + Vector2.up * -200f);
            Assert.IsTrue(input.Touch.Sprint, "Further means running");
            view.Release(1);
            Assert.AreEqual(Vector2.zero, input.Touch.Move);
        }

        [UnityTest]
        public IEnumerator TheButtonsDoWhatTheyShow()
        {
            yield return Open(true);
            yield return Tap(Middle("touch-button--flashlight"));
            Assert.IsTrue(input.IsFlashlightOn);
            yield return Tap(Middle("touch-button--crouch"));
            for (int i = 0; i < 10; i++) yield return null;
            Assert.IsTrue(input.Motor.IsCrouching);
            yield return Tap(Middle("touch-button--jump"));
            Assert.IsFalse(input.Touch.Crouch, "Jumping stands up first");

            yield return Tap(Middle("touch-button--phone"));
            Assert.IsInstanceOf<Phone>(input.Modal);
            yield return null;
            yield return Tap(Middle("touch-button--close"));
            Assert.IsNull(input.Modal);
            yield return null;

            yield return Tap(Middle("touch-button--pause"));
            Assert.IsTrue(input.IsPaused);
            yield return null;
            Assert.IsTrue(root.Q(className: "touch-layer").ClassListContains("hidden"), "The menu has its own buttons");
        }

        [UnityTest]
        public IEnumerator TheThumbStopsWhenSomethingOpens()
        {
            yield return Open(true);
            var left = new Vector2(root.worldBound.width * 0.15f, root.worldBound.height * 0.8f);
            view.Touch(1, left);
            view.Drag(1, left + Vector2.up * -60f);
            yield return null;
            input.OpenModal(Object.FindAnyObjectByType<Phone>());
            yield return null;
            view.Drag(1, left + Vector2.up * -90f);
            Assert.AreEqual(Vector2.zero, input.Touch.Move);
        }

        [UnityTest]
        public IEnumerator APocketIsTouchedDirectly()
        {
            yield return Open(true);
            var slots = root.Q("hotbar");
            yield return Tap(slots[3].worldBound.center);
            Assert.AreEqual(3, Object.FindAnyObjectByType<PlayerInventory>().Hotbar.SelectedIndex);
        }

        [UnityTest]
        public IEnumerator TheTextsDoNotTalkAboutKeys()
        {
            yield return Open(true);
            root.Query<TextElement>().ForEach(label =>
            {
                StringAssert.DoesNotContain("(Esc)", label.text);
                StringAssert.DoesNotContain("Clic", label.text);
            });
        }
    }
}
