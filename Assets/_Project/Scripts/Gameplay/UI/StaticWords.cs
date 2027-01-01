using System.Collections.Generic;
using MareaBaja.Core;
using UnityEngine;
using UnityEngine.UIElements;

namespace MareaBaja.Gameplay
{
    /// <summary>Translates the labels that are written in the layout file. It runs after the document exists (-100) and before anybody fills the other labels.</summary>
    [DefaultExecutionOrder(-90)]
    [RequireComponent(typeof(UIDocument))]
    public sealed class StaticWords : MonoBehaviour
    {
        readonly List<(TextElement label, string spanish)> labels = new List<(TextElement, string)>();

        void OnEnable()
        {
            labels.Clear();
            GetComponent<UIDocument>().rootVisualElement.Query<TextElement>().ForEach(label =>
            {
                if (Words.IsTranslated(label.text)) labels.Add((label, label.text));
            });
            Words.Changed += Apply;
            Words.Use(GameSettings.Language);
            Apply();
        }

        void OnDisable() => Words.Changed -= Apply;

        void Apply()
        {
            foreach (var (label, spanish) in labels) label.text = Words.Of(spanish);
        }
    }
}
