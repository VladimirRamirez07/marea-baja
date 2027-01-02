using UnityEngine;
using UnityEngine.UIElements;

namespace MareaBaja.Gameplay
{
    /// <summary>Draws the black bars, the subtitles and the titles of the cinematics, and hides the rest of the interface.</summary>
    [RequireComponent(typeof(UIDocument))]
    public sealed class CinemaView : MonoBehaviour
    {
        const float BarShare = 11.5f;
        const float BarSeconds = 0.5f;
        const float HintSeconds = 5f;

        [SerializeField] CinemaDirector cinema;

        VisualElement hud, layer, black, top, bottom, logo;
        Label speaker, text, title, subtitle, hint;
        bool wasPlaying;
        float bars, startedAt;

        void OnEnable()
        {
            var root = GetComponent<UIDocument>().rootVisualElement;
            hud = root.Q("hud");
            layer = root.Q("cinema");
            black = root.Q("cinema-black");
            top = root.Q("cinema-top");
            bottom = root.Q("cinema-bottom");
            logo = root.Q("cinema-logo");
            speaker = root.Q<Label>("cinema-speaker");
            text = root.Q<Label>("cinema-text");
            title = root.Q<Label>("cinema-title");
            subtitle = root.Q<Label>("cinema-subtitle");
            hint = root.Q<Label>("cinema-hint");
        }

        void Update()
        {
            bool playing = cinema.IsPlaying;
            if (playing != wasPlaying)
            {
                wasPlaying = playing;
                startedAt = Time.time;
                hud.style.display = playing ? DisplayStyle.None : DisplayStyle.Flex;
            }
            bars = Mathf.MoveTowards(bars, playing ? 1f : 0f, Time.deltaTime / BarSeconds);
            layer.EnableInClassList("hidden", !playing && bars <= 0f && cinema.Darkness <= 0f);
            black.style.opacity = cinema.Darkness;
            top.style.height = bottom.style.height = Length.Percent(BarShare * Mathf.SmoothStep(0f, 1f, bars));

            var line = cinema.Line;
            speaker.text = line != null ? line.Speaker : string.Empty;
            text.text = line != null ? line.Text : string.Empty;

            var shot = cinema.Shot;
            float shown = shot == null ? 0f : Mathf.Clamp01(Mathf.Min(cinema.Progress * 5f - 0.6f, (1f - cinema.Progress) * 7f));
            title.text = shot?.Title ?? string.Empty;
            subtitle.text = shot?.Subtitle ?? string.Empty;
            title.style.opacity = subtitle.style.opacity = shown;
            bool showsLogo = shot != null && shot.ShowsLogo;
            logo.EnableInClassList("hidden", !showsLogo);
            logo.style.opacity = shown;
            hint.style.opacity = playing ? Mathf.Clamp01(HintSeconds - (Time.time - startedAt)) : 0f;
        }
    }
}
