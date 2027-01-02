#if MAREA_TEST
using UnityEngine;

namespace MareaBaja.Gameplay
{
    /// <summary>Only in the test versions: writes the frames per second in a corner.</summary>
    public sealed class FrameMeter : MonoBehaviour
    {
        const float SecondsPerReading = 1f;

        string text = string.Empty;
        int frames;
        float startedAt, worst;
        GUIStyle style;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Begin() => DontDestroyOnLoad(new GameObject("Frame meter").AddComponent<FrameMeter>().gameObject);

        void Update()
        {
            frames++;
            worst = Mathf.Max(worst, Time.unscaledDeltaTime);
            float passed = Time.unscaledTime - startedAt;
            if (passed < SecondsPerReading) return;
            text = $"{frames / passed:0} fps   {worst * 1000f:0} ms   cpu {PhonePace.ProcessorMilliseconds:0}   gpu {PhonePace.GraphicsMilliseconds:0}   {GameSettings.Graphics} {GameSettings.PictureScale:0.00}";
            frames = 0;
            worst = 0f;
            startedAt = Time.unscaledTime;
        }

        void OnGUI()
        {
            style ??= new GUIStyle(GUI.skin.label) { fontSize = Screen.height / 32, alignment = TextAnchor.UpperCenter, normal = { textColor = new Color(1f, 0.9f, 0.5f) } };
            GUI.Label(new Rect(0f, 2f, Screen.width, Screen.height * 0.08f), text, style);
        }
    }
}
#endif
