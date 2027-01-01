using MareaBaja.Core;
using UnityEngine.UIElements;

namespace MareaBaja.Gameplay
{
    /// <summary>Moves cash between the pocket and another place: the exact amount, or everything.</summary>
    public sealed class MoneyPanel : VisualElement
    {
        readonly string putVerb, takeVerb, placeLabel;
        readonly Label cash = new Label(), saved = new Label();
        readonly AmountField amount = new AmountField(10);
        readonly Button put, take, putAll, takeAll;
        IMoneyPlace place;

        public MoneyPanel(string placeLabel, string putVerb, string takeVerb)
        {
            this.placeLabel = placeLabel;
            this.putVerb = putVerb;
            this.takeVerb = takeVerb;
            AddToClassList("money");

            var totals = Line("money__totals");
            cash.AddToClassList("money__total");
            saved.AddToClassList("money__total");
            totals.Add(cash);
            totals.Add(saved);

            var exact = Line("money__line");
            exact.Add(amount);
            exact.Add(put = Action(() => Move(amount.Value, true)));
            exact.Add(take = Action(() => Move(amount.Value, false)));

            var everything = Line("money__line");
            everything.Add(putAll = Action(() => Move(place.Cash, true)));
            everything.Add(takeAll = Action(() => Move(place.Saved, false)));
            putAll.AddToClassList("money__action--first");

            // Enter does the only thing that is possible, or saves the money if both are.
            amount.Confirmed += () => Move(amount.Value, place.Cash >= amount.Value);
        }

        public bool IsTyping => amount.IsTyping;

        VisualElement Line(string className)
        {
            var line = new VisualElement();
            line.AddToClassList(className);
            Add(line);
            return line;
        }

        static Button Action(System.Action onClick)
        {
            var button = new Button(onClick) { focusable = false };
            button.AddToClassList("money__action");
            return button;
        }

        public void Open(IMoneyPlace next)
        {
            place = next;
            Refresh();
            amount.Set(place.Cash > 0 ? place.Cash : place.Saved);
        }

        void Move(int money, bool saving)
        {
            if (money <= 0) return;
            if (saving) place.PutMoney(money);
            else place.TakeMoney(money);
            Refresh();
        }

        public void Refresh()
        {
            int inHand = place.Cash, there = place.Saved;
            amount.SetMax(System.Math.Max(inHand, there));
            amount.Refresh();
            cash.text = Words.Say($"En la mano: ${inHand}");
            saved.text = $"{Words.Of(placeLabel)}: ${there}";
            put.text = $"{Words.Of(putVerb)} ${amount.Value}";
            take.text = $"{Words.Of(takeVerb)} ${amount.Value}";
            putAll.text = Words.Say($"{Words.Of(putVerb)} todo (${inHand})");
            takeAll.text = Words.Say($"{Words.Of(takeVerb)} todo (${there})");
            put.SetEnabled(amount.Value > 0 && amount.Value <= inHand);
            take.SetEnabled(amount.Value > 0 && amount.Value <= there);
            putAll.SetEnabled(inHand > 0);
            takeAll.SetEnabled(there > 0);
        }
    }
}
