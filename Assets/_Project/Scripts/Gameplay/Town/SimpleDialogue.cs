using System;
using System.Collections.Generic;
using MareaBaja.Core;
using UnityEngine;

namespace MareaBaja.Gameplay
{
    /// <summary>A dialogue written step by step with Say. Used by story characters, the cash machine and hiring.</summary>
    public sealed class SimpleDialogue : IDialogue
    {
        readonly PlayerInputReader input;
        readonly Func<Vector3> face;
        readonly Action closed;
        DialogueOption[] options = Array.Empty<DialogueOption>();

        public SimpleDialogue(string speaker, PlayerInputReader player, Func<Vector3> facePosition = null, Action onClosed = null)
        {
            Speaker = speaker;
            input = player;
            face = facePosition;
            closed = onClosed;
        }

        public event Action Changed;

        public bool UsesCursor => true;
        public bool HasVoice => face != null;
        public string Speaker { get; }
        public string Line { get; private set; } = string.Empty;
        public IReadOnlyList<DialogueOption> Options => options;
        public int Trust => -1;

        public DialogueOption Close(string label = null) => new DialogueOption(label ?? Words.Of("Adiós"), true, () => input.CloseModal());

        public void Say(string line, params DialogueOption[] answers)
        {
            Line = line;
            options = answers;
            Changed?.Invoke();
        }

        public void Tick(ModalInput modalInput)
        {
            if (face != null) input.Look.FaceTowards(face(), 260f * Time.deltaTime);
            if (modalInput.Number > 0) Choose(modalInput.Number - 1);
        }

        public void Choose(int index)
        {
            if (index >= 0 && index < options.Length && options[index].Enabled) options[index].Choose();
        }

        public void OnClosed() => closed?.Invoke();
    }
}
