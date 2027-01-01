using System.Collections.Generic;
using MareaBaja.Core;
using UnityEngine;
using UnityEngine.UIElements;

namespace MareaBaja.Gameplay
{
    /// <summary>Draws the list of a shop and lets the player buy with the mouse.</summary>
    [RequireComponent(typeof(UIDocument))]
    public sealed class ShopView : MonoBehaviour
    {
        [SerializeField] PlayerInputReader input;

        readonly List<Button> rows = new List<Button>();
        VisualElement panel, list;
        Label title;
        Shop shop;

        void OnEnable()
        {
            var root = GetComponent<UIDocument>().rootVisualElement;
            panel = root.Q("shop");
            list = root.Q("shop-list");
            title = root.Q<Label>("shop-title");
            root.Q<Button>("shop-close").clicked += Close;
        }

        void OnDisable() => Show(null);

        void Update()
        {
            var current = input.Modal as Shop;
            if (current != shop) Show(current);
        }

        void Close()
        {
            if (shop != null) shop.Close();
        }

        void Show(Shop next)
        {
            if (shop != null) shop.Updated -= Refresh;
            shop = next;
            panel.EnableInClassList("hidden", shop == null);
            if (shop == null) return;

            shop.Updated += Refresh;
            title.text = shop.Keeper;
            list.Clear();
            rows.Clear();
            for (int i = 0; i < shop.Offers.Count; i++) list.Add(BuildRow(i));
            Refresh();
        }

        Button BuildRow(int index)
        {
            var offer = shop.Offers[index];
            var row = new Button(() => shop.Buy(index)) { focusable = false };
            row.AddToClassList("offer");
            row.Add(Text((index + 1).ToString(), "offer__number"));
            var swatch = new VisualElement { pickingMode = PickingMode.Ignore };
            swatch.AddToClassList("offer__swatch");
            swatch.style.backgroundColor = offer.Color;
            row.Add(swatch);
            row.Add(Text(offer.Label, "offer__name"));
            row.Add(Text($"${offer.price}", "offer__price"));
            rows.Add(row);
            return row;
        }

        static Label Text(string text, string className)
        {
            var label = new Label(text) { pickingMode = PickingMode.Ignore };
            label.AddToClassList(className);
            return label;
        }

        void Refresh()
        {
            for (int i = 0; i < rows.Count; i++)
            {
                rows[i].SetEnabled(shop.CanBuy(i));
                if (shop.IsLocked(i)) rows[i].Q<Label>(className: "offer__price").text = Words.Of("Pronto");
                if (shop.IsSoldOut(i)) rows[i].Q<Label>(className: "offer__price").text = Words.Of("Comprada");
            }
        }
    }
}
