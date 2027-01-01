using System.Linq;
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
        Label text;

        void OnEnable()
        {
            var root = GetComponent<UIDocument>().rootVisualElement;
            panel = root.Q("alert");
            fill = root.Q("alert-fill");
            text = root.Q<Label>("alert-text");
            hidden = root.Q("hidden-overlay");
        }

        void Update()
        {
            hidden.EnableInClassList("hidden", law.HiddenIn == null);
            bool visible = law.Suspicion > 1f && !law.IsBusy;
            panel.EnableInClassList("hidden", !visible);
            if (!visible) return;

            bool chased = law.Officers.Any(o => o.State == OfficerState.Chasing);
            panel.EnableInClassList("alert--danger", chased);
            fill.style.width = Length.Percent(law.Suspicion);
            text.text = chased ? "Te persiguen" : law.Officers.Any(o => o.State == OfficerState.Searching) ? "Te están buscando"
                : law.Officers.Any(o => o.State == OfficerState.Approaching) ? "Te van a registrar" : law.Suspicion >= 50f ? "Sospechan de ti" : "Te observan";
        }
    }
}
