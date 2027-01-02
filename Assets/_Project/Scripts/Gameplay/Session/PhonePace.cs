using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;

namespace MareaBaja.Gameplay
{
    /// <summary>
    /// Keeps the game fluid on a phone: when the graphics chip cannot finish in time the picture gets a little smaller, and it grows again when there is time left.
    /// The interface always has the whole resolution.
    /// </summary>
    public sealed class PhonePace : MonoBehaviour
    {
        const float SecondsPerStep = 2.5f;
        const float Step = 0.07f;

        // Milliseconds. Between both the picture stays as it is.
        const float TooSlow = 31f;
        const float Comfortable = 19f;

        /// <summary>A longer frame is a load, not the speed of the game.</summary>
        const float LongestFrame = 0.2f;

        readonly FrameTiming[] timings = new FrameTiming[1];
        float time, graphics, processor, endsAt;
        int frames, timed;
        float ceiling = 1f;
        bool hasGrown;

        public static float GraphicsMilliseconds { get; private set; }
        public static float ProcessorMilliseconds { get; private set; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Begin()
        {
            if (!Application.isMobilePlatform) return;
            DontDestroyOnLoad(new GameObject("Phone pace").AddComponent<PhonePace>().gameObject);
            SceneManager.sceneLoaded += (scene, mode) => TuneLook();
        }

        /// <summary>The glow of the neon signs costs less when it starts from a smaller picture.</summary>
        public static void TuneLook()
        {
            foreach (var volume in FindObjectsByType<Volume>(FindObjectsSortMode.None))
            {
                if (!volume.profile.TryGet(out Bloom bloom)) continue;
                bloom.active = GameSettings.Graphics != GraphicsLevel.Low;
                bloom.downscale.Override(BloomDownscaleMode.Quarter);
                bloom.maxIterations.Override(GameSettings.Graphics == GraphicsLevel.High ? 5 : 3);
            }
        }

        void Update()
        {
            float frame = Time.unscaledDeltaTime;
            if (frame > LongestFrame)
            {
                Restart();
                return;
            }
            frames++;
            time += frame;
            FrameTimingManager.CaptureFrameTimings();
            if (FrameTimingManager.GetLatestTimings(1, timings) > 0 && timings[0].gpuFrameTime > 0d)
            {
                timed++;
                graphics += (float)timings[0].gpuFrameTime;
                processor += (float)timings[0].cpuMainThreadFrameTime;
            }
            if (Time.unscaledTime < endsAt) return;

            float whole = time / frames * 1000f;
            GraphicsMilliseconds = timed > 0 ? graphics / timed : 0f;
            ProcessorMilliseconds = timed > 0 ? processor / timed : 0f;
            Decide(timed > 0 ? GraphicsMilliseconds : whole);
            Restart();
        }

        void Decide(float milliseconds)
        {
            float scale = GameSettings.PictureScale;
            if (milliseconds > TooSlow)
            {
                // It was fine before growing: it does not try again.
                if (hasGrown) ceiling = scale - Step * 0.5f;
                hasGrown = false;
                GameSettings.PictureScale = scale - Step;
            }
            else if (milliseconds < Comfortable && scale + Step <= ceiling)
            {
                GameSettings.PictureScale = scale + Step;
                hasGrown = GameSettings.PictureScale > scale;
            }
        }

        void Restart()
        {
            time = graphics = processor = 0f;
            frames = timed = 0;
            endsAt = Time.unscaledTime + SecondsPerStep;
        }
    }
}
