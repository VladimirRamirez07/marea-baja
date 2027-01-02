#if MAREA_CHECK
using System.Collections;
using System.IO;
using UnityEngine;
using UnityEngine.SceneManagement;
using MareaBaja.Core;

namespace MareaBaja.Gameplay
{
    /// <summary>Only in the check build: measures the frames of every graphics level in a game that is never saved, takes pictures and closes.</summary>
    public sealed class FrameCheck : MonoBehaviour
    {
        const float Warmup = 6f, Measure = 10f;

        static bool IsPhone => System.Array.IndexOf(System.Environment.GetCommandLineArgs(), "-touch") >= 0;

        /// <summary>With -touch it shows the controls of a phone, in a window.</summary>
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Choose()
        {
            if (IsPhone) GameSettings.ForcedTouch = true;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Begin()
        {
            var check = new GameObject("Frame check").AddComponent<FrameCheck>();
            DontDestroyOnLoad(check.gameObject);
        }

        IEnumerator Start()
        {
            Application.runInBackground = true;
            if (IsPhone)
            {
                yield return Tour();
                Application.Quit();
                yield break;
            }
            var before = GameSettings.Graphics;
            Debug.Log($"CHECK screen {Screen.width}x{Screen.height} {Screen.fullScreenMode}, {SystemInfo.graphicsDeviceName}, {SystemInfo.graphicsMemorySize} MB, graphics {before}");
            yield return Count("menu");
            GameSession.Prepare(SessionMode.Practice);
            yield return SceneManager.LoadSceneAsync(SceneNames.Sandbox);
            foreach (GraphicsLevel level in System.Enum.GetValues(typeof(GraphicsLevel)))
            {
                GameSettings.Graphics = level;
                yield return Count("street " + level);
            }
            GameSettings.Graphics = before;
            PlayerPrefs.Save();
            Application.Quit();
        }

        /// <summary>A picture of every screen that a finger touches.</summary>
        static IEnumerator Tour()
        {
            Screen.SetResolution(1600, 720, FullScreenMode.Windowed);
            yield return new WaitForSecondsRealtime(4f);
            yield return Picture("menu");
            GameSession.Prepare(SessionMode.Practice);
            yield return SceneManager.LoadSceneAsync(SceneNames.Sandbox);
            yield return new WaitForSecondsRealtime(3f);
            var player = FindAnyObjectByType<Interactor>();
            var chest = FindAnyObjectByType<StorageBox>();
            player.Input.Motor.Teleport(new Vector3(0f, 0.2f, -20f), 0f);
            yield return new WaitForSecondsRealtime(2f);
            var view = FindAnyObjectByType<TouchView>();
            view.Touch(1, new Vector2(200f, 560f));
            view.Drag(1, new Vector2(230f, 380f));
            yield return new WaitForSecondsRealtime(1f);
            yield return Picture("street");
            view.Release(1);
            player.Input.OpenModal(FindAnyObjectByType<Phone>());
            yield return Picture("phone");
            ((Phone)player.Input.Modal).Tick(new ModalInput { Number = 4 });
            yield return Picture("map");
            player.Input.CloseModal();
            foreach (var shop in FindObjectsByType<Shop>(FindObjectsSortMode.None))
            {
                shop.Interact(player);
                break;
            }
            yield return Picture("shop");
            player.Input.CloseModal();
            chest.Interact(player);
            yield return Picture("chest");
            player.Input.CloseModal();
            FindAnyObjectByType<TownDirectory>().Neighbors[0].Interact(player);
            yield return Picture("talk");
            player.Input.CloseModal();
            FindAnyObjectByType<CinemaDirector>().Play(CinemaScene.Arrival, null);
            yield return new WaitForSecondsRealtime(6f);
            yield return Picture("cinema");
            player.Input.CloseModal();
            yield return new WaitForSecondsRealtime(1f);
            player.Input.Touch.Press(TouchKey.Back);
            yield return Picture("pause");
        }

        static IEnumerator Picture(string name)
        {
            yield return new WaitForSecondsRealtime(0.8f);
            ScreenCapture.CaptureScreenshot(Path.Combine(Path.GetTempPath(), $"mb-touch-{name}.png"));
            yield return new WaitForSecondsRealtime(0.4f);
        }

        static IEnumerator Count(string place)
        {
            yield return new WaitForSecondsRealtime(Warmup);
            float start = Time.realtimeSinceStartup, worst = 0f;
            int frames = 0;
            while (Time.realtimeSinceStartup - start < Measure)
            {
                yield return null;
                frames++;
                worst = Mathf.Max(worst, Time.unscaledDeltaTime);
            }
            Debug.Log($"CHECK {place}: {frames / (Time.realtimeSinceStartup - start):0} fps, longest frame {worst * 1000f:0} ms");
            yield return new WaitForEndOfFrame();
            ScreenCapture.CaptureScreenshot(Path.Combine(Path.GetTempPath(), $"mb-check-{place.Replace(' ', '-')}.png"));
            yield return null;
        }
    }
}
#endif
