using MareaBaja.Core;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace MareaBaja.Gameplay
{
    public enum GraphicsLevel
    {
        Low,
        Medium,
        High
    }

    /// <summary>What the player chose in the options. It stays on this computer.</summary>
    public static class GameSettings
    {
        static readonly int NoPicture = Shader.PropertyToID("_TownNoPicture");

        static UniversalRenderPipelineAsset lighter;
        static RenderPipelineAsset original;

        public static float Volume
        {
            get => PlayerPrefs.GetFloat("volume", 0.8f);
            set => Store("volume", value);
        }

        public static float MusicVolume
        {
            get => PlayerPrefs.GetFloat("music", 0.7f);
            set => Store("music", value);
        }

        /// <summary>1 is the normal speed of the mouse.</summary>
        public static float Sensitivity
        {
            get => PlayerPrefs.GetFloat("sensitivity", 1f);
            set => Store("sensitivity", value);
        }

        /// <summary>To try the controls of a phone on a computer.</summary>
        public static bool? ForcedTouch { get; set; }

        /// <summary>The player uses the fingers.</summary>
        public static bool IsTouch => ForcedTouch ?? Application.isMobilePlatform;

        /// <summary>Tests read the texts in Spanish, whatever the player chose.</summary>
        public static Language? ForcedLanguage { get; set; }

        /// <summary>The first time it follows the computer.</summary>
        public static Language Language
        {
            get => ForcedLanguage ?? (Language)PlayerPrefs.GetInt("language", (int)(Application.systemLanguage == SystemLanguage.Spanish ? Language.Spanish : Language.English));
            set
            {
                PlayerPrefs.SetInt("language", (int)value);
                Words.Use(Language);
            }
        }

        public static GraphicsLevel Graphics
        {
            get => (GraphicsLevel)PlayerPrefs.GetInt("graphics", (int)(Application.isMobilePlatform ? GraphicsLevel.Medium : GraphicsLevel.High));
            set
            {
                PlayerPrefs.SetInt("graphics", (int)value);
                Apply();
            }
        }

        /// <summary>The whole screen at its own resolution, or a window that leaves room around it.</summary>
        public static bool FullScreen
        {
            get => Screen.fullScreen;
            set
            {
                var display = Screen.mainWindowDisplayInfo;
                if (value) Screen.SetResolution(display.width, display.height, FullScreenMode.FullScreenWindow);
                else
                {
                    int width = Mathf.RoundToInt(Mathf.Min(display.width, display.height * 16f / 9f) * 0.75f);
                    Screen.SetResolution(width, width * 9 / 16, FullScreenMode.Windowed);
                }
            }
        }

        static void Store(string key, float value)
        {
            PlayerPrefs.SetFloat(key, value);
            Apply();
        }

        public static void Apply()
        {
            Words.Use(Language);
            AudioListener.volume = Volume;
            // Phones ignore vSync and stay at 30 if nobody asks for more.
            if (Application.isMobilePlatform) Application.targetFrameRate = 60;
            else QualitySettings.vSyncCount = 1;
            ApplyGraphics(Graphics);
            if (Application.isMobilePlatform) PhonePace.TuneLook();
        }

        /// <summary>Size of the picture under the interface. The highest level never changes it.</summary>
        public static float PictureScale
        {
            get => lighter != null ? lighter.renderScale : 1f;
            set
            {
                if (lighter == null) return;
                bool isLow = Graphics == GraphicsLevel.Low;
                lighter.renderScale = Mathf.Clamp(value, isLow ? 0.42f : 0.5f, isLow ? 0.7f : 0.9f);
            }
        }

        /// <summary>Lower levels work on a copy, so the settings of the project never change.</summary>
        static void ApplyGraphics(GraphicsLevel level)
        {
            bool isPhone = Application.isMobilePlatform;
            Shader.SetGlobalFloat(NoPicture, isPhone && level != GraphicsLevel.High ? 1f : 0f);
            if (level == GraphicsLevel.High)
            {
                Release();
                return;
            }
            if (lighter == null)
            {
                original = QualitySettings.renderPipeline;
                var source = GraphicsSettings.currentRenderPipeline as UniversalRenderPipelineAsset;
                if (source == null) return;
                lighter = Object.Instantiate(source);
                Application.quitting -= Release;
                Application.quitting += Release;
                QualitySettings.renderPipeline = lighter;
            }
            bool isLow = level == GraphicsLevel.Low;
            lighter.renderScale = isPhone ? (isLow ? 0.55f : 0.7f) : isLow ? 0.65f : 0.82f;
            lighter.shadowDistance = isPhone ? (isLow ? 0f : 16f) : isLow ? 22f : 36f;
            if (!isPhone) return;
            // Only the highest level reads its own picture, for the puddles and the shore. Copying it in the middle of a frame is slow on a phone.
            lighter.supportsCameraOpaqueTexture = false;
            lighter.supportsCameraDepthTexture = false;
        }

        /// <summary>Gives back the settings of the project.</summary>
        static void Release()
        {
            if (lighter == null) return;
            QualitySettings.renderPipeline = original;
            Object.Destroy(lighter);
            lighter = null;
        }
    }
}
