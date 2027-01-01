using MareaBaja.Core;
using UnityEngine;
using UnityEngine.UIElements;

namespace MareaBaja.Gameplay
{
    /// <summary>Draws the stirring game while a mixing station has the controls.</summary>
    [RequireComponent(typeof(UIDocument))]
    public sealed class MixingView : MonoBehaviour
    {
        [SerializeField] PlayerInputReader input;

        readonly VisualElement[] rounds = new VisualElement[MixingSession.Rounds];
        VisualElement panel, zone, core, needle;
        Label title, feedback;

        void OnEnable()
        {
            var root = GetComponent<UIDocument>().rootVisualElement;
            panel = root.Q("mixing");
            zone = root.Q("mixing-zone");
            core = root.Q("mixing-core");
            needle = root.Q("mixing-needle");
            title = root.Q<Label>("mixing-title");
            feedback = root.Q<Label>("mixing-feedback");
            var row = root.Q("mixing-rounds");
            row.Clear();
            for (int i = 0; i < rounds.Length; i++)
            {
                rounds[i] = new VisualElement();
                rounds[i].AddToClassList("round");
                row.Add(rounds[i]);
            }
        }

        void Update()
        {
            var station = input.Modal as MixingStation;
            var session = station != null ? station.Session : null;
            panel.EnableInClassList("hidden", session == null);
            if (session == null) return;

            title.text = station.Title;
            Place(zone, session.ZoneCenter, MixingSession.HalfZone);
            Place(core, session.ZoneCenter, MixingSession.HalfZone * 0.4f);
            needle.style.left = Length.Percent(session.Needle * 100f);
            for (int i = 0; i < rounds.Length; i++) rounds[i].EnableInClassList("round--done", i < session.Round);
            feedback.text = Feedback(session.LastScore);
        }

        static void Place(VisualElement element, float center, float half)
        {
            element.style.left = Length.Percent((center - half) * 100f);
            element.style.width = Length.Percent(half * 200f);
        }

        static string Feedback(float score)
        {
            if (score < 0f) return Words.Of("Detén la aguja en la franja clara");
            if (score >= 1f) return Words.Of("Perfecto");
            if (score >= 0.75f) return Words.Of("Bien");
            return score > 0f ? Words.Of("Casi") : Words.Of("Fuera");
        }
    }
}
