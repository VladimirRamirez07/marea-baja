using System;
using System.Collections.Generic;
using MareaBaja.Core;
using UnityEngine;
using Random = UnityEngine.Random;

namespace MareaBaja.Gameplay
{
    /// <summary>Anything the dialogue panel can draw.</summary>
    public interface IDialogue : IPlayerModal
    {
        event Action Changed;
        string Speaker { get; }
        string Line { get; }
        IReadOnlyList<DialogueOption> Options { get; }
        /// <summary>From 0 to 100, or negative to hide the bar.</summary>
        int Trust { get; }
        /// <summary>People have a voice. Signs and machines do not.</summary>
        bool HasVoice { get; }
        void Choose(int index);
    }

    public readonly struct DialogueOption
    {
        public readonly string Label;
        public readonly bool Enabled;
        public readonly Action Choose;

        public DialogueOption(string label, bool enabled, Action choose)
        {
            Label = label;
            Enabled = enabled;
            Choose = choose;
        }
    }

    /// <summary>A talk with a neighbor: one line at a time and a short list of answers.</summary>
    public sealed class Conversation : IDialogue
    {
        readonly Customer neighbor;
        readonly Interactor client;
        readonly List<DialogueOption> options = new List<DialogueOption>();

        public Customer Neighbor => neighbor;

        public Conversation(Customer customer, Interactor interactor)
        {
            neighbor = customer;
            client = interactor;
            neighbor.IsTalking = true;
            Line = Words.Of(OpeningLine());
            BuildOptions();
            neighbor.Speak(Line);
        }

        public event Action Changed;

        public bool UsesCursor => true;
        public bool HasVoice => true;
        public string Speaker => neighbor.Relationship.IsKnown ? neighbor.Profile.displayName : Words.Of("Desconocido");
        public int Trust => neighbor.Relationship.IsKnown ? neighbor.Relationship.Trust : -1;
        public string Line { get; private set; }
        public IReadOnlyList<DialogueOption> Options => options;

        Hotbar Bag => client.Inventory.Hotbar;

        public void Tick(ModalInput input)
        {
            client.Input.Look.FaceTowards(neighbor.FacePosition, 260f * Time.deltaTime);
            if (input.Number > 0) Choose(input.Number - 1);
        }

        public void Choose(int index)
        {
            if (index < 0 || index >= options.Count || !options[index].Enabled) return;
            options[index].Choose();
        }

        public void OnClosed() => neighbor.IsTalking = false;

        string OpeningLine()
        {
            if (!neighbor.Relationship.IsKnown) return neighbor.Profile.strangerLine;
            if (neighbor.Town.IsCurfew) return Words.Of("¿A esta hora? Shhh. De noche pago más, pero rápido.");
            if (neighbor.Order != null) return Words.Say($"¿Trajiste lo mío? Quedamos en {neighbor.Order.Summary}.");
            return neighbor.Relationship.Trust >= Relationship.TrustToIntroduce ? neighbor.Profile.friendGreeting : neighbor.Profile.greeting;
        }

        void BuildOptions()
        {
            options.Clear();
            if (!neighbor.Relationship.IsKnown)
            {
                bool hasSample = Bag.CountWhere(Customer.IsForSale) > 0;
                options.Add(new DialogueOption(hasSample ? Words.Of("Ofrecer una bolsita de muestra") : Words.Of("Ofrecer una muestra (no llevas bolsitas)"), hasSample, GiveSample));
            }
            else
            {
                AddOrderOption();
                AddSaleOption();
                options.Add(new DialogueOption(Words.Of("Conversar"), true, Chat));
                options.AddRange(client.Story.OptionsFor(this));
            }
            options.Add(new DialogueOption(Words.Of("Adiós"), true, () => client.Input.CloseModal()));
        }

        void AddOrderOption()
        {
            var order = neighbor.Order;
            if (order == null) return;
            int ready = Bag.CountWhere(order.Accepts);
            string progress = ready >= order.Count ? string.Empty : Words.Say($" - llevas {ready}");
            options.Add(new DialogueOption(Words.Say($"Entregar pedido: {order.Summary} (${order.Reward}){progress}"), ready >= order.Count, DeliverOrder));
        }

        void AddSaleOption()
        {
            var offered = Bag.PeekWhere(Customer.IsForSale);
            if (!neighbor.WantsToBuy) options.Add(new DialogueOption(Words.Of("Vender (compró hace poco)"), false, null));
            else if (offered.IsEmpty) options.Add(new DialogueOption(Words.Of("Vender (no llevas bolsitas)"), false, null));
            else options.Add(new DialogueOption(Words.Say($"Vender {offered.DisplayName} por ${neighbor.OfferFor(offered)}"), true, Sell));
        }

        void GiveSample()
        {
            client.Law.ReportDeal();
            bool liked = neighbor.TrySample(Bag.TakeOneWhere(Customer.IsForSale));
            if (liked)
            {
                client.Messages.Post(Words.Say($"Nuevo contacto: {neighbor.Profile.displayName}"));
                Say(Words.Say($"Uy, esto sí vale la pena. Me llamo {neighbor.Profile.displayName}. Búscame cuando tengas más."));
            }
            else
            {
                Say(Words.Of("Mmm, esto está flojo. Vuelve cuando tengas algo mejor."));
            }
        }

        void Sell()
        {
            client.Law.ReportDeal();
            var sold = Bag.TakeOneWhere(Customer.IsForSale);
            int price = neighbor.Buy(sold);
            client.Wallet.Wallet.Earn(price);
            client.Messages.Post($"+${price}");
            client.Story.RegisterSale(neighbor.transform.position);
            Say(ReactionTo(sold) + Introduction());
        }

        void DeliverOrder()
        {
            client.Law.ReportDeal();
            var order = neighbor.Order;
            for (int i = 0; i < order.Count; i++) Bag.TakeOneWhere(order.Accepts);
            int reward = neighbor.CompleteOrder();
            client.Wallet.Wallet.Earn(reward);
            client.Messages.Post(Words.Say($"+${reward}  Pedido entregado"));
            client.Story.RegisterSale(neighbor.transform.position);
            Say(Words.Of("A tiempo y completo. Así da gusto.") + Introduction());
        }

        void Chat()
        {
            neighbor.RegisterChat();
            var lines = neighbor.Profile.smallTalk;
            string line = lines.Length > 0 ? lines[Random.Range(0, lines.Length)] : Words.Of("Todo tranquilo por acá.");
            if (lines.Length > 1 && Words.Of(line) == Line) line = lines[(Array.IndexOf(lines, line) + 1) % lines.Length];
            Say(line);
        }

        string ReactionTo(ItemKey sold)
        {
            string favorite = neighbor.Profile.likedAdditive.DisplayName;
            if (sold.Quality == Quality.Low) return Words.Of("Esto quedó flojo... te pago menos.");
            if (sold.Additive == neighbor.Profile.likedAdditive) return Words.Of("¡Justo como me gusta!");
            return sold.Additive != null ? Words.Say($"Está bien, pero yo lo prefiero con {favorite}.") : Words.Say($"Bueno, pero con {favorite} estaría mejor.");
        }

        string Introduction()
        {
            var friend = neighbor.IntroduceFriend();
            if (friend == null) return string.Empty;
            client.Messages.Post(Words.Say($"Nuevo contacto: {friend.Profile.displayName}"));
            return Words.Say($" Por cierto, le hablé de ti a {friend.Profile.displayName}.");
        }

        /// <summary>Changes the line and goes back to the usual answers.</summary>
        public void Say(string line)
        {
            Line = Words.Of(line);
            neighbor.Speak(line);
            BuildOptions();
            Changed?.Invoke();
        }

        /// <summary>Changes the line with a special list of answers.</summary>
        public void Say(string line, IEnumerable<DialogueOption> answers)
        {
            Line = Words.Of(line);
            neighbor.Speak(line);
            options.Clear();
            options.AddRange(answers);
            Changed?.Invoke();
        }

        public void Restart() => Say(OpeningLine());
    }
}
