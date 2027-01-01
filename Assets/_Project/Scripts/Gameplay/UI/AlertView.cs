using System.Linq;
using MareaBaja.Core;
using UnityEngine;
using UnityEngine.UIElements;

namespace MareaBaja.Gameplay
{
    /// <summary>Shows how much the police suspect, and the screen while hiding.</summary>
    [RequireComponent(typeof(UIDocument))]
    public sealed class AlertView : MonoBehaviour
    {
        [SerializeField] LawSystem law;

        VisualElement panel, fill, hidden;
        Label text, time;

        void OnEnable()
        {
            var root = GetComponent<UIDocument>().rootVisualElement;
            panel = root.Q("alert");
            fill = root.Q("alert-fill");
            text = root.Q<Label>("alert-text");
            time = root.Q<Label>("alert-time");
            hidden = root.Q("hidden-overlay");
        }

        void Update()
        {
            hidden.EnableInClassList("hidden", law.HiddenIn == null);
            bool visible = law.Suspicion > 1f && !law.IsBusy;
            panel.EnableInClassList("hidden", !visible);
            if (!visible) return;

            bool escaping = law.IsEscaping;
            time.EnableInClassList("hidden", !escaping);
            if (escaping)
            {
                int seconds = Mathf.CeilToInt(law.EscapeLeft);
                panel.EnableInClassList("alert--danger", false);
                fill.style.width = Length.Percent(law.EscapeLeft / LawRules.EscapeSeconds * 100f);
                text.text = Words.Of("Te están buscando");
                time.text = $"{seconds / 60}:{seconds % 60:00}";
                return;
            }

            bool chased = law.Officers.Any(o => o.State == OfficerState.Chasing);
            panel.EnableInClassList("alert--danger", chased);
            fill.style.width = Length.Percent(law.Suspicion);
            text.text = chased ? Words.Of("Te persiguen") : law.Officers.Any(o => o.State == OfficerState.Searching) ? Words.Of("Te están buscando")
                : law.Officers.Any(o => o.State == OfficerState.Approaching) ? Words.Of("Te van a registrar") : law.Suspicion >= 50f ? Words.Of("Sospechan de ti") : Words.Of("Te observan");
        }
    }
}
