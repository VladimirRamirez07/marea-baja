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
    public class PlayerTests
    {
        static readonly Vector3 Street = new Vector3(0f, 0.1f, 0f);

        PlayerMotor motor;
        PlayerLook look;
        Interactor interactor;

        [UnitySetUp]
        public IEnumerator SetUp()
        {
            Time.captureDeltaTime = 1f / 60f;
            GameSession.Prepare(SessionMode.Practice);
            yield return SceneManager.LoadSceneAsync(SceneNames.Sandbox);
            motor = Object.FindAnyObjectByType<PlayerMotor>();
            look = motor.GetComponent<PlayerLook>();
            interactor = motor.GetComponent<Interactor>();
            motor.GetComponent<PlayerInputReader>().enabled = false;
            yield return null;
        }

        [TearDown]
        public void TearDown() => Time.captureDeltaTime = 0f;

        [UnityTest]
        public IEnumerator WalksAndSprintsAtTheConfiguredSpeed()
        {
            yield return StandAt(Street);
            motor.Input = new MotorInput { Move = Vector2.up };
            yield return Wait(0.5f);
            Assert.AreEqual(4f, motor.PlanarSpeed, 0.05f);

            motor.Input = new MotorInput { Move = Vector2.up, Sprint = true };
            yield return Wait(0.5f);
            Assert.AreEqual(6.5f, motor.PlanarSpeed, 0.05f);
            Assert.Greater(motor.transform.position.z, 4f);
        }

        [UnityTest]
        public IEnumerator JumpReachesAboutOneMeterAndLands()
        {
            yield return StandAt(Street);
            float floor = motor.transform.position.y;
            motor.Input = new MotorInput { JumpPressed = true };
            yield return null;
            motor.Input = default;

            float peak = 0f;
            for (int i = 0; i < 90; i++)
            {
                peak = Mathf.Max(peak, motor.transform.position.y - floor);
                yield return null;
            }
            Assert.That(peak, Is.InRange(0.85f, 1.05f));
            Assert.IsTrue(motor.IsGrounded);
        }

        [UnityTest]
        public IEnumerator StepsOntoTheSidewalkWithoutJumping()
        {
            yield return StandAt(Street, yaw: 90f);
            motor.Input = new MotorInput { Move = Vector2.up };
            yield return Wait(1.3f);
            Assert.Greater(motor.transform.position.x, 4.3f);
            Assert.Greater(motor.transform.position.y, 0.1f);
        }

        [UnityTest]
        public IEnumerator StaysCrouchedUnderALowPipe()
        {
            yield return StandAt(new Vector3(-7f, 0.1f, 6.2f), yaw: -90f);
            motor.Input = new MotorInput { Move = Vector2.up };
            yield return Wait(0.8f);
            Assert.Greater(motor.transform.position.x, -7.8f, "Standing, the pipe must block the way");

            motor.Input = new MotorInput { Crouch = true };
            yield return Wait(0.3f);
            motor.Input = new MotorInput { Crouch = true, Move = Vector2.up };
            while (motor.transform.position.x > -7.9f) yield return null;
            motor.Input = default;
            yield return Wait(0.4f);
            Assert.IsTrue(motor.IsCrouching, "There is no headroom to stand up");

            motor.Input = new MotorInput { Crouch = true, Move = Vector2.up };
            yield return Wait(0.6f);
            motor.Input = default;
            yield return Wait(0.4f);
            Assert.IsFalse(motor.IsCrouching);
        }

        [UnityTest]
        public IEnumerator DoorBlocksUntilOpened()
        {
            yield return StandAt(new Vector3(-8f, 0.2f, 0f), yaw: 90f);
            motor.Input = new MotorInput { Move = Vector2.up };
            yield return Wait(0.8f);
            Assert.Less(motor.transform.position.x, -6.6f);

            motor.Input = default;
            Assert.IsInstanceOf<Door>(interactor.Current);
            Assert.IsTrue(interactor.TryInteract());
            yield return Wait(0.5f);
            motor.Input = new MotorInput { Move = Vector2.up };
            yield return Wait(1f);
            Assert.Greater(motor.transform.position.x, -5.5f);
        }

        [UnityTest]
        public IEnumerator PicksUpAndDropsAnItem()
        {
            var bags = Object.FindObjectsByType<ItemPickup>(FindObjectsSortMode.None).First(p => p.Item.DisplayName == "Bolsas vacías");
            yield return StandAt(new Vector3(-11.2f, 0.2f, bags.transform.position.z), yaw: -90f);
            LookAt(bags.transform.position);
            yield return null;
            Assert.AreSame(bags, interactor.Current);
            Assert.IsTrue(interactor.TryInteract());
            yield return null;

            var hotbar = interactor.Inventory.Hotbar;
            Assert.AreEqual(10, hotbar.Selected.Count);
            Assert.IsTrue(bags == null);

            interactor.Inventory.DropSelected();
            yield return Wait(0.5f);
            Assert.AreEqual(9, hotbar.Selected.Count);
            Assert.AreEqual(1, Object.FindObjectsByType<ItemPickup>(FindObjectsSortMode.None).Count(p => p.Item.DisplayName == "Bolsas vacías"));
        }

        void LookAt(Vector3 target)
        {
            var offset = target - Camera.main.transform.position;
            var angles = Quaternion.LookRotation(offset).eulerAngles;
            motor.transform.rotation = Quaternion.Euler(0f, angles.y, 0f);
            look.SetPitch(Mathf.DeltaAngle(0f, angles.x));
        }

        IEnumerator StandAt(Vector3 position, float yaw = 0f)
        {
            motor.Input = default;
            motor.Teleport(position, yaw);
            look.SetPitch(0f);
            yield return Wait(0.3f);
            Assert.IsTrue(motor.IsGrounded);
        }

        static IEnumerator Wait(float seconds)
        {
            float end = Time.time + seconds;
            while (Time.time < end) yield return null;
        }
    }
}
