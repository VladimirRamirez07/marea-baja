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
            get => (GraphicsLevel)PlayerPrefs.GetInt("graphics", (int)GraphicsLevel.High);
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
            QualitySettings.vSyncCount = 1;
            ApplyGraphics(Graphics);
        }

        /// <summary>Lower levels work on a copy, so the settings of the project never change.</summary>
        static void ApplyGraphics(GraphicsLevel level)
        {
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
            lighter.renderScale = level == GraphicsLevel.Low ? 0.65f : 0.82f;
            lighter.shadowDistance = level == GraphicsLevel.Low ? 22f : 36f;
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
