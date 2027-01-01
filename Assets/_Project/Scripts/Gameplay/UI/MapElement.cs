using UnityEngine;
using UnityEngine.UIElements;

namespace MareaBaja.Gameplay
{
    /// <summary>Map of the town with an arrow for the player and labelled points.</summary>
    public sealed class MapElement : VisualElement
    {
        readonly TownArea town;

        public MapElement(Texture2D picture, TownArea area)
        {
            town = area;
            AddToClassList("map");
            style.backgroundImage = picture;
            foreach (var (name, center) in town.Districts) AddText(Core.Words.Of(name), "map__district", town.ToMap(center.x, center.y));
        }

        public void AddPoint(Vector3 position, Color color, string text)
        {
            if (!town.Contains(position)) return;
            var place = town.ToMap(position.x, position.z);
            var dot = new VisualElement();
            dot.AddToClassList("map__dot");
            dot.style.backgroundColor = color;
            dot.style.left = Length.Percent(place.x * 100f);
            dot.style.top = Length.Percent(place.y * 100f);
            Add(dot);
            if (!string.IsNullOrEmpty(text)) AddText(text, "map__label", place + new Vector2(0f, 0.022f));
        }

        public void AddPlayer(Vector3 position, float yaw)
        {
            if (!town.Contains(position)) return;
            var place = town.ToMap(position.x, position.z);
            var arrow = new VisualElement();
            arrow.AddToClassList("map__player");
            arrow.style.left = Length.Percent(place.x * 100f);
            arrow.style.top = Length.Percent(place.y * 100f);
            arrow.style.rotate = new Rotate(yaw);
            arrow.generateVisualContent += DrawArrow;
            Add(arrow);
        }

        static void DrawArrow(MeshGenerationContext context)
        {
            var area = context.visualElement.contentRect;
            var painter = context.painter2D;
            painter.fillColor = Color.white;
            painter.strokeColor = new Color(0.07f, 0.12f, 0.14f);
            painter.lineWidth = 2f;
            painter.BeginPath();
            painter.MoveTo(new Vector2(area.width * 0.5f, 1f));
            painter.LineTo(new Vector2(area.width - 2f, area.height - 1f));
            painter.LineTo(new Vector2(area.width * 0.5f, area.height * 0.72f));
            painter.LineTo(new Vector2(2f, area.height - 1f));
            painter.ClosePath();
            painter.Fill();
            painter.Stroke();
        }

        void AddText(string text, string className, Vector2 place)
        {
            var label = new Label(text);
            label.AddToClassList(className);
            label.style.left = Length.Percent(place.x * 100f);
            label.style.top = Length.Percent(place.y * 100f);
            Add(label);
        }
    }
}
