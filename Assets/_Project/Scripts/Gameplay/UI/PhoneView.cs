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
        const float GroupDistance = 7f;

        static readonly Color OrderColor = new Color(1f, 0.52f, 0.35f);
        static readonly Color NeighborColor = new Color(0.97f, 0.94f, 0.87f);
        static readonly Color ShopColor = new Color(0.98f, 0.80f, 0.30f);
        static readonly Color MoneyColor = new Color(0.50f, 0.86f, 0.52f);
        static readonly Color BusColor = new Color(0.36f, 0.76f, 0.95f);
        static readonly Color HomeColor = new Color(0.80f, 0.60f, 0.95f);
        static readonly Color SaleColor = new Color(0.55f, 0.52f, 0.58f);
        static readonly Color GangColor = new Color(0.92f, 0.20f, 0.20f);

        [SerializeField] PlayerInputReader input;
        [SerializeField] Texture2D map;
        [SerializeField] Texture2D secondMap;

        readonly Button[] tabs = new Button[4];
        VisualElement panel, content;
        Label time;
        float refreshAt;
        int page;
        bool otherTown;

        void OnEnable()
        {
            var root = GetComponent<UIDocument>().rootVisualElement;
            panel = root.Q("phone");
            content = root.Q("phone-content");
            string[] names = { "tab-orders", "tab-contacts", "tab-business", "tab-map" };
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
            otherTown = false;
            refreshAt = 0f;
        }

        void Refresh(Phone phone)
        {
            time.text = Words.Say($"Día {phone.Town.Clock.Day}   {phone.Town.Clock.TimeText}");
            for (int i = 0; i < tabs.Length; i++) tabs[i].EnableInClassList("phone__tab--active", i == page);
            content.Clear();
            if (page == 0) ShowOrders(phone.Town);
            else if (page == 1) ShowContacts(phone.Town);
            else if (page == 2) ShowBusiness(phone.Owner);
            else ShowMap(phone);
        }

        void ShowOrders(TownDirectory town)
        {
            foreach (var neighbor in town.Neighbors.Where(n => n.Order != null).OrderBy(n => n.Order.Deadline))
            {
                var row = Row(content, neighbor.Profile.displayName, $"${neighbor.Order.Reward}");
                row.Add(Text(Words.Say($"{neighbor.Order.Summary}, antes de las {GameClock.Format(neighbor.Order.Deadline)}"), "phone__detail"));
                row.Add(Text(neighbor.Whereabouts, "phone__detail"));
            }
            if (content.childCount == 0) content.Add(Text(Words.Of("No hay pedidos por ahora"), "phone__detail"));
        }

        void ShowContacts(TownDirectory town)
        {
            var area = AddTownSwitch(town.Player.position);
            var residents = town.Neighbors.Where(n => n.HomeTown == area).ToArray();
            foreach (var neighbor in residents.Where(n => n.Relationship.IsKnown))
            {
                string taste = neighbor.KnowsTaste ? Words.Say($"Le gusta: {neighbor.Profile.likedAdditive.DisplayName}") : string.Empty;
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
            int strangers = residents.Count(n => !n.Relationship.IsKnown);
            if (strangers > 0) content.Add(Text(strangers == 1 ? Words.Of("Queda 1 vecino por conocer") : Words.Say($"Quedan {strangers} vecinos por conocer"), "phone__detail"));
        }

        /// <summary>A button that changes between the town where the player is and the other one. Returns the one to show.</summary>
        TownArea AddTownSwitch(Vector3 player)
        {
            var here = TownMap.At(player);
            var away = here == TownMap.Ladrillal ? TownMap.PuertoCalma : TownMap.Ladrillal;
            var shown = otherTown ? away : here;
            var change = new Button(() => { otherTown = !otherTown; refreshAt = 0f; }) { text = Words.Say($"{shown.Name}   (ver {(otherTown ? here : away).Name})"), focusable = false };
            change.AddToClassList("map__switch");
            content.Add(change);
            return shown;
        }

        void ShowMap(Phone phone)
        {
            var town = AddTownSwitch(phone.Owner.transform.position);
            var picture = new MapElement(town == TownMap.Ladrillal ? secondMap : map, town);
            content.Add(picture);
            foreach (var stop in FindObjectsByType<BusStop>(FindObjectsSortMode.None)) picture.AddPoint(stop.transform.position, BusColor, string.Empty);
            foreach (var shop in FindObjectsByType<Shop>(FindObjectsSortMode.None)) picture.AddPoint(shop.transform.position, ShopColor, string.Empty);
            picture.AddPoint(phone.Owner.Law.HomePosition, HomeColor, string.Empty);
            foreach (var property in FindObjectsByType<Property>(FindObjectsSortMode.None)) picture.AddPoint(property.transform.position, property.IsOwned ? HomeColor : SaleColor, string.Empty);
            picture.AddPoint(FindAnyObjectByType<CashMachine>().transform.position, MoneyColor, string.Empty);
            if (phone.Owner.Story.Stage == StoryStage.Posters)
            {
                foreach (var poster in FindObjectsByType<GangPoster>(FindObjectsSortMode.None)) picture.AddPoint(poster.transform.position, GangColor, string.Empty);
            }
            var pending = phone.Town.Neighbors.Where(n => n.Relationship.IsKnown).OrderByDescending(n => n.Order != null).ToList();
            while (pending.Count > 0)
            {
                // People standing together share one point, so the names can be read.
                var first = pending[0];
                var group = pending.Where(n => Vector3.Distance(n.transform.position, first.transform.position) < GroupDistance).ToList();
                picture.AddPoint(first.transform.position, first.Order != null ? OrderColor : NeighborColor, string.Join(", ", group.Select(n => n.Profile.displayName)));
                pending.RemoveAll(group.Contains);
            }
            var player = phone.Owner.transform;
            picture.AddPlayer(player.position, player.eulerAngles.y);

            var legend = new VisualElement();
            legend.AddToClassList("map__legend");
            void Entry(Color color, string text)
            {
                var swatch = new VisualElement();
                swatch.AddToClassList("map__swatch");
                swatch.style.backgroundColor = color;
                legend.Add(swatch);
                legend.Add(Text(text, "map__entry"));
            }
            Entry(HomeColor, Words.Of("Tuyo"));
            Entry(SaleColor, Words.Of("En venta"));
            Entry(OrderColor, Words.Of("Pedido"));
            Entry(NeighborColor, Words.Of("Vecino"));
            Entry(ShopColor, Words.Of("Tienda"));
            Entry(MoneyColor, Words.Of("Cajero"));
            Entry(BusColor, "Bus");
            if (phone.Owner.Story.Stage == StoryStage.Posters) Entry(GangColor, Words.Of("Cartel"));
            content.Add(legend);
        }

        void ShowBusiness(Interactor owner)
        {
            var bank = owner.Enterprise.Bank;
            Row(content, Words.Of("Banco"), $"${bank.Balance}").Add(Text(Words.Of("A salvo de la policía"), "phone__detail"));
            Row(content, Words.Of("Ventas totales"), $"${owner.Wallet.Wallet.TotalEarned}");
            foreach (var front in owner.Enterprise.Fronts) Row(content, Words.Of(front.BusinessName), Words.Say($"+${front.DailyIncome} al día"));
            foreach (var employee in owner.Enterprise.Employees.Where(e => e.IsHired))
            {
                Row(content, employee.name, Words.Say($"-${employee.dailyWage} al día")).Add(Text(employee.IsWorking ? Words.Of(employee.description) : Words.Of("No trabaja hasta que le pagues"), "phone__detail"));
            }
            if (owner.Enterprise.Sales.Count > 0)
            {
                content.Add(Text(Words.Of("Últimas ventas de tu gente"), "phone__detail"));
                foreach (var sale in owner.Enterprise.Sales.Take(4)) Row(content, sale.Detail, $"+${sale.Price}").Add(Text($"{sale.Seller}, {sale.Time}", "phone__detail"));
            }
            if (owner.Story.Stage >= StoryStage.Debt) Row(content, "Los Cangrejos", Words.Say($"Influencia {owner.Story.Influence}%"));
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
