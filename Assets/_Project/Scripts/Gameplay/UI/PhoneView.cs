using System.Linq;
using MareaBaja.Core;
using UnityEngine;
using UnityEngine.UIElements;

namespace MareaBaja.Gameplay
{
    /// <summary>Draws pending orders and contacts on the phone.</summary>
    [RequireComponent(typeof(UIDocument))]
    public sealed class PhoneView : MonoBehaviour
    {
        const float RefreshSeconds = 0.5f;

        [SerializeField] PlayerInputReader input;

        readonly Button[] tabs = new Button[3];
        VisualElement panel, content;
        Label time;
        float refreshAt;
        int page;

        void OnEnable()
        {
            var root = GetComponent<UIDocument>().rootVisualElement;
            panel = root.Q("phone");
            content = root.Q("phone-content");
            string[] names = { "tab-orders", "tab-contacts", "tab-business" };
            for (int i = 0; i < tabs.Length; i++)
            {
                int index = i;
                tabs[i] = root.Q<Button>(names[i]);
                tabs[i].clicked += () => Open(index);
            }
            time = root.Q<Label>("phone-time");
        }

        void Update()
        {
            var phone = input.Modal as Phone;
            panel.EnableInClassList("hidden", phone == null);
            if (phone == null)
            {
                refreshAt = 0f;
                return;
            }
            if (phone.PageRequest >= 0) Open(phone.TakePageRequest());
            if (Time.unscaledTime < refreshAt) return;
            refreshAt = Time.unscaledTime + RefreshSeconds;
            Refresh(phone);
        }

        void Open(int index)
        {
            page = index;
            refreshAt = 0f;
        }

        void Refresh(Phone phone)
        {
            time.text = $"Día {phone.Town.Clock.Day}   {phone.Town.Clock.TimeText}";
            for (int i = 0; i < tabs.Length; i++) tabs[i].EnableInClassList("phone__tab--active", i == page);
            content.Clear();
            if (page == 0) ShowOrders(phone.Town);
            else if (page == 1) ShowContacts(phone.Town);
            else ShowBusiness(phone.Owner);
        }

        void ShowOrders(TownDirectory town)
        {
            foreach (var neighbor in town.Neighbors.Where(n => n.Order != null).OrderBy(n => n.Order.Deadline))
            {
                var row = Row(content, neighbor.Profile.displayName, $"${neighbor.Order.Reward}");
                row.Add(Text($"{neighbor.Order.Summary}, antes de las {GameClock.Format(neighbor.Order.Deadline)}", "phone__detail"));
                row.Add(Text(neighbor.Whereabouts, "phone__detail"));
            }
            if (content.childCount == 0) content.Add(Text("No hay pedidos por ahora", "phone__detail"));
        }

        void ShowContacts(TownDirectory town)
        {
            foreach (var neighbor in town.Neighbors.Where(n => n.Relationship.IsKnown))
            {
                string taste = neighbor.KnowsTaste ? $"Le gusta: {neighbor.Profile.likedAdditive.DisplayName}" : string.Empty;
                var row = Row(content, neighbor.Profile.displayName, taste);
                row.Add(Text(neighbor.Whereabouts, "phone__detail"));
                var bar = new VisualElement();
                bar.AddToClassList("trust");
                var fill = new VisualElement();
                fill.AddToClassList("trust__fill");
                fill.style.width = Length.Percent(100f * neighbor.Relationship.Trust / Relationship.Max);
                bar.Add(fill);
                row.Add(bar);
            }
            int strangers = town.Neighbors.Count(n => !n.Relationship.IsKnown);
            if (strangers > 0) content.Add(Text(strangers == 1 ? "Queda 1 vecino por conocer" : $"Quedan {strangers} vecinos por conocer", "phone__detail"));
        }

        void ShowBusiness(Interactor owner)
        {
            var bank = owner.Enterprise.Bank;
            Row(content, "Banco", $"${bank.Balance}").Add(Text($"Hoy puedes depositar ${bank.LimitLeft} de ${bank.DailyLimit}", "phone__detail"));
            Row(content, "Ventas totales", $"${owner.Wallet.Wallet.TotalEarned}");
            foreach (var front in owner.Enterprise.Fronts) Row(content, front.BusinessName, $"+${front.DailyIncome} al día");
            foreach (var employee in owner.Enterprise.Employees.Where(e => e.IsHired))
            {
                Row(content, employee.name, $"-${employee.dailyWage} al día").Add(Text(employee.IsWorking ? employee.description : "No trabaja hasta que le pagues", "phone__detail"));
            }
            if (owner.Story.Stage >= StoryStage.Debt) Row(content, "Los Cangrejos", $"Influencia {owner.Story.Influence}%");
        }

        static VisualElement Row(VisualElement parent, string left, string right)
        {
            var row = new VisualElement();
            row.AddToClassList("phone__row");
            var header = new VisualElement();
            header.AddToClassList("phone__header");
            header.Add(Text(left, "phone__name"));
            header.Add(Text(right, "phone__value"));
            row.Add(header);
            parent.Add(row);
            return row;
        }

        static Label Text(string text, string className)
        {
            var label = new Label(text);
            label.AddToClassList(className);
            return label;
        }
    }
}
