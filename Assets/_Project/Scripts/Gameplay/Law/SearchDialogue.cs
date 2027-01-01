using System;
using System.Collections.Generic;
using MareaBaja.Core;
using UnityEngine;

namespace MareaBaja.Gameplay
{
    /// <summary>An officer stops the player: cooperate, bribe or run.</summary>
    public sealed class SearchDialogue : IDialogue
    {
        readonly LawSystem law;
        readonly Officer officer;
        readonly List<DialogueOption> options = new List<DialogueOption>();
        bool resolved;
        bool running;

        public SearchDialogue(LawSystem system, Officer stoppedBy)
        {
            law = system;
            officer = stoppedBy;
            Line = law.Town.IsCurfew
                ? Words.Of("Hay toque de queda, joven. Contra la pared y bolsillos afuera.")
                : Words.Of("Lo veo nervioso. Vamos a ver qué lleva en los bolsillos.");

            int bribe = LawRules.Bribe(law.CountIllegal());
            options.Add(new DialogueOption(Words.Of("Cooperar"), true, () => Cooperate(1f)));
            options.Add(new DialogueOption(Words.Say($"Ofrecerle ${bribe} para el café"), law.Player.Wallet.Wallet.Cash >= bribe, () => Bribe(bribe, UnityEngine.Random.value)));
            options.Add(new DialogueOption(Words.Of("Salir corriendo"), true, Run));
        }

        public event Action Changed;

        public bool UsesCursor => true;
        public bool HasVoice => true;
        public string Speaker => officer.DisplayName;
        public string Line { get; private set; }
        public IReadOnlyList<DialogueOption> Options => options;
        public int Trust => -1;

        public void Tick(ModalInput input)
        {
            law.Player.Input.Look.FaceTowards(officer.EyePosition, 300f * Time.deltaTime);
            if (input.Number > 0) Choose(input.Number - 1);
        }

        public void Choose(int index)
        {
            if (index >= 0 && index < options.Count && options[index].Enabled) options[index].Choose();
        }

        /// <summary>Roll goes from 0 to 1. Obando is not easy to buy.</summary>
        public void Bribe(int amount, float roll)
        {
            if (roll < LawRules.BribeChance)
            {
                law.Charge(amount);
                Finish(Words.Of("Yo no vi nada, usted no vio nada. Circule."));
                return;
            }
            Cooperate(1.5f, Words.Of("¿Me está ofreciendo un soborno? "));
        }

        void Cooperate(float fineFactor, string intro = "")
        {
            int taken = law.Confiscate();
            if (taken > 0)
            {
                int fine = law.Charge(Mathf.RoundToInt(LawRules.SearchFine(law.Player.Wallet.Wallet.Cash) * fineFactor));
                Finish(Words.Say($"{intro}Esto se queda conmigo. Y son ${fine} de multa."));
            }
            else if (law.Town.IsCurfew)
            {
                Finish(Words.Say($"{intro}Está limpio, pero son ${law.Charge(LawRules.CurfewFine)} por andar a esta hora. Directo a su casa."));
            }
            else
            {
                Finish(intro.Length > 0 ? Words.Say($"{intro}Tiene suerte de estar limpio.") : Words.Of("Mmm. Todo en orden. Circule."));
            }
        }

        void Run()
        {
            resolved = true;
            running = true;
            law.Player.Input.CloseModal();
        }

        void Finish(string line)
        {
            resolved = true;
            Line = line;
            options.Clear();
            options.Add(new DialogueOption(Words.Of("Entendido"), true, () => law.Player.Input.CloseModal()));
            Changed?.Invoke();
        }

        public void OnClosed()
        {
            // Closing the panel without answering counts as cooperating.
            if (!resolved)
            {
                Cooperate(1f);
                law.Player.Messages.Post(Line);
            }
            if (running) law.RunFromSearch(officer);
            else law.EndSearch(officer);
        }
    }
}
