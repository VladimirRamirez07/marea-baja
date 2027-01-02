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

        /// <summary>A phone has no mouse and no keys.</summary>
        static string ForFingers(string spanish)
        {
            switch (spanish)
            {
                case "Cerrar (Esc)": return "Cerrar";
                case "Clic o E": return "Toca";
                case "Esc para saltar": return "Toca la X para saltar";
                case "Clic o tecla de número para comprar": return "Toca lo que quieras comprar";
                case "Clic para elegir cuántas mover. Shift + clic las mueve todas.": return "Toca algo para elegir cuántas mover.";
                case "Escondido. Mueve el mouse para mirar y pulsa E para salir.": return "Escondido. Arrastra para mirar y toca la mano para salir.";
                case "1 Pedidos": return "Pedidos";
                case "2 Contactos": return "Contactos";
                case "3 Negocio": return "Negocio";
                case "4 Mapa": return "Mapa";
                default: return spanish;
            }
        }

        void Apply()
        {
            foreach (var (label, spanish) in labels) label.text = Words.Of(GameSettings.IsTouch ? ForFingers(spanish) : spanish);
        }
    }
}
