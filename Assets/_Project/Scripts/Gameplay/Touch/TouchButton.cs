using UnityEngine;
using UnityEngine.UIElements;

namespace MareaBaja.Gameplay
{
    public enum TouchIcon
    {
        Hand,
        Jump,
        Crouch,
        Drop,
        Flashlight,
        Phone,
        Pause,
        Close
    }

    /// <summary>A round button with a drawing of lines. It only shows itself: TouchView knows who touches it.</summary>
    public sealed class TouchButton : VisualElement
    {
        // Every drawing is a list of lines over a square of 24 x 24. Lines are separated by null.
        static readonly Vector2?[][] Drawings =
        {
            Lines("7,13 7,7.5 8.2,6.5 9.4,7.5 9.4,11|9.4,11 9.4,4.8 10.7,3.8 12,4.8 12,11|12,11 12,5.4 13.3,4.4 14.6,5.4 14.6,11.4|14.6,11.4 14.6,7.6 15.9,6.7 17.2,7.6 17.2,15 15.6,19.2 14.4,20.4 9.6,20.4 7.4,18.4 4.2,14 5,12.6 6.2,12.8 7.6,14.6"),
            Lines("12,20 12,5|5.5,11.5 12,5 18.5,11.5"),
            Lines("12,4 12,16|5.5,9.5 12,16 18.5,9.5|5.5,20 18.5,20"),
            Lines("12,3.5 12,12.5|8,8.8 12,12.8 16,8.8|4,13 4,19.5 20,19.5 20,13"),
            Lines("8,3.5 16,3.5 16,7 14,10.5 14,20.5 10,20.5 10,10.5 8,7 8,3.5|8,7 16,7|12,13 12,15"),
            Lines("7,3 17,3 17,21 7,21 7,3|10.8,18.2 13.2,18.2|7,15.8 17,15.8"),
            Lines("8.5,5 8.5,19|15.5,5 15.5,19"),
            Lines("6,6 18,18|18,6 6,18")
        };

        readonly Vector2?[] drawing;

        public TouchKey Key { get; }

        public TouchButton(TouchKey key, TouchIcon icon, string style)
        {
            Key = key;
            drawing = Drawings[(int)icon];
            pickingMode = PickingMode.Ignore;
            AddToClassList("touch-button");
            AddToClassList(style);
            generateVisualContent += Draw;
        }

        public bool IsShown => resolvedStyle.display == DisplayStyle.Flex;

        public void Show(bool shown) => EnableInClassList("hidden", !shown);

        /// <summary>Fingers are wide: a little outside also counts.</summary>
        public bool Contains(Vector2 point)
        {
            const float forgiveness = 10f;
            return IsShown && Vector2.Distance(point, worldBound.center) <= worldBound.width * 0.5f + forgiveness;
        }

        void Draw(MeshGenerationContext context)
        {
            float size = contentRect.width * 0.5f;
            var corner = contentRect.center - new Vector2(size, size) * 0.5f;
            var pen = context.painter2D;
            pen.strokeColor = resolvedStyle.color;
            pen.lineWidth = Mathf.Max(2.5f, size / 15f);
            pen.lineCap = LineCap.Round;
            pen.lineJoin = LineJoin.Round;
            pen.BeginPath();
            bool starts = true;
            foreach (var point in drawing)
            {
                if (point == null)
                {
                    starts = true;
                    continue;
                }
                var at = corner + point.Value * (size / 24f);
                if (starts) pen.MoveTo(at);
                else pen.LineTo(at);
                starts = false;
            }
            pen.Stroke();
        }

        static Vector2?[] Lines(string text)
        {
            var points = new System.Collections.Generic.List<Vector2?>();
            foreach (string line in text.Split('|'))
            {
                foreach (string pair in line.Split(' '))
                {
                    var numbers = pair.Split(',');
                    points.Add(new Vector2(Number(numbers[0]), Number(numbers[1])));
                }
                points.Add(null);
            }
            return points.ToArray();
        }

        static float Number(string text) => float.Parse(text, System.Globalization.CultureInfo.InvariantCulture);
    }
}
