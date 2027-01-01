using UnityEngine;
using UnityEngine.SceneManagement;
using MareaBaja.Core;

namespace MareaBaja.Gameplay
{
    public enum SessionMode
    {
        /// <summary>The town is the background of the main menu.</summary>
        Menu,
        NewGame,
        Continue,

        /// <summary>A game that is never saved, for the tests.</summary>
        Practice
    }

    /// <summary>How the town scene has to start.</summary>
    public static class GameSession
    {
        public static SessionMode Mode { get; private set; } = SessionMode.Menu;
        public static bool IsSaved => Mode == SessionMode.NewGame || Mode == SessionMode.Continue;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void Reset() => Mode = SessionMode.Menu;

        /// <summary>Says how the scene starts the next time it loads.</summary>
        public static void Prepare(SessionMode mode) => Mode = mode;

        public static void Begin(SessionMode mode)
        {
            Prepare(mode);
            Time.timeScale = 1f;
            AudioListener.pause = false;
            SceneManager.LoadScene(SceneNames.Sandbox);
        }
    }
}
