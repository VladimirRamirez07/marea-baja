using MareaBaja.Core;
using UnityEngine;
using UnityEngine.UIElements;

namespace MareaBaja.Gameplay
{
    /// <summary>Shows each sale of the people who work for the player, as it happens.</summary>
    [RequireComponent(typeof(UIDocument))]
    public sealed class SalesFeed : MonoBehaviour
    {
        const float Seconds = 7f;
        const int Most = 4;

        [SerializeField] Enterprise enterprise;

        VisualElement feed;

        void OnEnable()
        {
            feed = GetComponent<UIDocument>().rootVisualElement.Q("feed");
            enterprise.Sold += Show;
        }

        void OnDisable() => enterprise.Sold -= Show;

        void Show(Sale sale)
        {
            var entry = new VisualElement { pickingMode = PickingMode.Ignore };
            entry.AddToClassList("sale");
            var text = new VisualElement { pickingMode = PickingMode.Ignore };
            text.Add(NewLabel(Words.Say($"{sale.Seller} vendió"), "sale__title"));
            text.Add(NewLabel(sale.Detail, "sale__detail"));
            entry.Add(text);
            entry.Add(NewLabel($"+${sale.Price}", "sale__price"));
            feed.Add(entry);
            while (feed.childCount > Most) feed.RemoveAt(0);
            entry.schedule.Execute(() => entry.AddToClassList("sale--leaving")).StartingIn((long)((Seconds - 0.6f) * 1000f));
            entry.schedule.Execute(entry.RemoveFromHierarchy).StartingIn((long)(Seconds * 1000f));
        }

        static Label NewLabel(string text, string className)
        {
            var label = new Label(text);
            label.AddToClassList(className);
            return label;
        }
    }
}
