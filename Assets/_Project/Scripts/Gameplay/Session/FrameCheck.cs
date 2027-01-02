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

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Begin()
        {
            var check = new GameObject("Frame check").AddComponent<FrameCheck>();
            DontDestroyOnLoad(check.gameObject);
        }

        IEnumerator Start()
        {
            Application.runInBackground = true;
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
