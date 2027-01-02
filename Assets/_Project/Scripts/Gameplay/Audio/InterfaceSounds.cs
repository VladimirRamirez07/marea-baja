using UnityEngine;
using UnityEngine.UIElements;

namespace MareaBaja.Gameplay
{
    /// <summary>Clicks of the buttons and the voices of people, syllables without words while their line is written.</summary>
    [RequireComponent(typeof(UIDocument))]
    public sealed class InterfaceSounds : MonoBehaviour
    {
        const float SecondsPerSyllable = 0.085f;
        const float SecondsPerLetter = 0.03f;
        const float LongestSpeech = 2.6f;

        [SerializeField] PlayerInputReader input;

        VisualElement root;
        IDialogue dialogue;
        string line;
        float speaksUntil, syllableAt;

        void OnEnable()
        {
            root = GetComponent<UIDocument>().rootVisualElement;
            root.RegisterCallback<ClickEvent>(OnClick, TrickleDown.TrickleDown);
        }

        void OnDisable() => root.UnregisterCallback<ClickEvent>(OnClick, TrickleDown.TrickleDown);

        static void OnClick(ClickEvent click)
        {
            if (click.target is VisualElement target && (target is Button || target.GetFirstAncestorOfType<Button>() != null || target.GetFirstAncestorOfType<SlotElement>() != null)) TownAudio.PlayButton();
        }

        void Update()
        {
            dialogue = input.Modal as IDialogue;
            if (dialogue == null)
            {
                line = null;
                return;
            }
            if (dialogue.Line != line)
            {
                line = dialogue.Line;
                speaksUntil = dialogue.HasVoice ? Time.time + Mathf.Clamp(line.Length * SecondsPerLetter, 0.25f, LongestSpeech) : 0f;
            }
            if (Time.time >= speaksUntil || Time.time < syllableAt) return;
            syllableAt = Time.time + SecondsPerSyllable * Random.Range(0.85f, 1.5f);
            TownAudio.Play(Sound.Voice, 0.34f, Voices.PitchOf(dialogue.Speaker) * Random.Range(0.92f, 1.1f));
        }
    }

    /// <summary>Everybody has a voice of their own, and it is always the same.</summary>
    public static class Voices
    {
        static readonly string[] Women = { "Flor", "Gigi", "Abuela", "Doña", "Cadete Rojas", "Pulga", "Yuli", "Vilma", "Lupe", "Solís", "Patrona" };

        public static float PitchOf(string speaker)
        {
            int sum = 0;
            foreach (char letter in speaker) sum = (sum * 31 + letter) % 997;
            float own = sum / 997f;
            bool woman = System.Array.Exists(Women, name => speaker.Contains(name));
            return woman ? Mathf.Lerp(1.3f, 1.65f, own) : Mathf.Lerp(0.72f, 1.05f, own);
        }
    }
}
