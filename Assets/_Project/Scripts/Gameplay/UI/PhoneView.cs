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

        VisualElement panel, orders, contacts;
        Label time;
        float refreshAt;

        void OnEnable()
        {
            var root = GetComponent<UIDocument>().rootVisualElement;
            panel = root.Q("phone");
            orders = root.Q("phone-orders");
            contacts = root.Q("phone-contacts");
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
            if (Time.unscaledTime < refreshAt) return;
            refreshAt = Time.unscaledTime + RefreshSeconds;
            Refresh(phone.Town);
        }

        void Refresh(TownDirectory town)
        {
            time.text = $"Día {town.Clock.Day}   {town.Clock.TimeText}";
            orders.Clear();
            contacts.Clear();

            foreach (var neighbor in town.Neighbors.Where(n => n.Order != null).OrderBy(n => n.Order.Deadline))
            {
                var row = Row(orders, neighbor.Profile.displayName, $"${neighbor.Order.Reward}");
                row.Add(Text($"{neighbor.Order.Summary}, antes de las {GameClock.Format(neighbor.Order.Deadline)}", "phone__detail"));
            }
            if (orders.childCount == 0) orders.Add(Text("No hay pedidos por ahora", "phone__detail"));

            foreach (var neighbor in town.Neighbors.Where(n => n.Relationship.IsKnown))
            {
                string taste = neighbor.KnowsTaste ? $"Le gusta: {neighbor.Profile.likedAdditive.DisplayName}" : string.Empty;
                var row = Row(contacts, neighbor.Profile.displayName, taste);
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
            if (strangers > 0) contacts.Add(Text(strangers == 1 ? "Queda 1 vecino por conocer" : $"Quedan {strangers} vecinos por conocer", "phone__detail"));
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
