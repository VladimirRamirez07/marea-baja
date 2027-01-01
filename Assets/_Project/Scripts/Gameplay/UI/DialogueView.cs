using MareaBaja.Core;
using UnityEngine;
using UnityEngine.UIElements;

namespace MareaBaja.Gameplay
{
    /// <summary>Draws the current conversation.</summary>
    [RequireComponent(typeof(UIDocument))]
    public sealed class DialogueView : MonoBehaviour
    {
        [SerializeField] PlayerInputReader input;
        [SerializeField, Tooltip("Letters per second.")] float typingSpeed = 70f;

        VisualElement panel, options, trust, trustFill;
        Label speaker, line;
        Conversation conversation;
        float typedLetters;

        void OnEnable()
        {
            var root = GetComponent<UIDocument>().rootVisualElement;
            panel = root.Q("dialogue");
            options = root.Q("dialogue-options");
            trust = root.Q("dialogue-trust");
            trustFill = root.Q("dialogue-trust-fill");
            speaker = root.Q<Label>("dialogue-speaker");
            line = root.Q<Label>("dialogue-line");
        }

        void OnDisable() => Show(null);

        void Update()
        {
            var current = input.Modal as Conversation;
            if (current != conversation) Show(current);
            if (conversation == null) return;

            typedLetters += typingSpeed * Time.unscaledDeltaTime;
            line.text = conversation.Line.Substring(0, Mathf.Min(conversation.Line.Length, (int)typedLetters));
        }

        void Show(Conversation next)
        {
            if (conversation != null) conversation.Changed -= Refresh;
            conversation = next;
            panel.EnableInClassList("hidden", conversation == null);
            if (conversation == null) return;
            conversation.Changed += Refresh;
            Refresh();
        }

        void Refresh()
        {
            typedLetters = 0f;
            speaker.text = conversation.Speaker;
            trust.EnableInClassList("hidden", !conversation.IsKnown);
            trustFill.style.width = Length.Percent(100f * conversation.Trust / Relationship.Max);
            options.Clear();
            for (int i = 0; i < conversation.Options.Count; i++)
            {
                int index = i;
                var option = conversation.Options[i];
                var button = new Button(() => conversation?.Choose(index)) { text = $"{i + 1}.  {option.Label}", focusable = false };
                button.AddToClassList("answer");
                button.SetEnabled(option.Enabled);
                options.Add(button);
            }
        }
    }
}
