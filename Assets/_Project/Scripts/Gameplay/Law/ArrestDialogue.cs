using System;
using System.Collections.Generic;
using MareaBaja.Core;

namespace MareaBaja.Gameplay
{
    /// <summary>Summary after being caught. Closing it sends the player home a few hours later.</summary>
    public sealed class ArrestDialogue : IDialogue
    {
        readonly LawSystem law;
        readonly List<DialogueOption> options = new List<DialogueOption>();

        public ArrestDialogue(LawSystem system)
        {
            law = system;
            int taken = law.Confiscate();
            int fine = law.Charge(LawRules.ArrestFine(law.Player.Wallet.Wallet.Cash));
            string goods = taken > 1 ? Words.Say($"Te quitaron {taken} productos") : taken == 1 ? Words.Of("Te quitaron 1 producto") : Words.Of("No llevabas nada encima");
            Line = Words.Say($"{goods} y pagaste ${fine} de multa. Lo que está en tu baúl sigue a salvo.");
            options.Add(new DialogueOption(Words.Of("Volver a casa"), true, () => law.Player.Input.CloseModal()));
        }

        event Action IDialogue.Changed { add { } remove { } }

        public bool UsesCursor => true;
        public bool HasVoice => false;
        public string Speaker => Words.Of("Arrestado");
        public string Line { get; }
        public IReadOnlyList<DialogueOption> Options => options;
        public int Trust => -1;

        public void Tick(ModalInput input)
        {
            if (input.Number == 1) Choose(0);
        }

        public void Choose(int index)
        {
            if (index == 0) options[0].Choose();
        }

        public void OnClosed() => law.EndArrest();
    }
}
