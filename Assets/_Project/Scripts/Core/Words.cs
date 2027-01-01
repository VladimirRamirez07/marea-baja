using System;
using System.Collections.Generic;
using System.Globalization;
using UnityEngine;

namespace MareaBaja.Core
{
    public enum Language
    {
        Spanish,
        English
    }

    /// <summary>The game is written in Spanish. The other language comes from Resources/English.txt, one line per text with a tab in the middle.</summary>
    public static class Words
    {
        const string File = "English";
        const char Separator = '\t';

        static Dictionary<string, string> english;

        public static event Action Changed;

        public static Language Language { get; private set; } = Language.Spanish;

        static Dictionary<string, string> English => english ??= Read(Resources.Load<TextAsset>(File));

        public static void Use(Language language)
        {
            if (Language == language) return;
            Language = language;
            Changed?.Invoke();
        }

        /// <summary>A fixed text. Without a translation it stays in Spanish.</summary>
        public static string Of(string spanish) =>
            Language == Language.Spanish || string.IsNullOrEmpty(spanish) || !English.TryGetValue(spanish, out string other) ? spanish : other;

        /// <summary>A text with values inside. The translation can put them in another order.</summary>
        public static string Say(FormattableString spanish) => string.Format(CultureInfo.InvariantCulture, Of(spanish.Format), spanish.GetArguments());

        public static bool IsTranslated(string spanish) => English.ContainsKey(spanish);

        public static IReadOnlyCollection<KeyValuePair<string, string>> All => English;

        static string Unfold(string text) => text.Replace("\\n", "\n");

        static Dictionary<string, string> Read(TextAsset source)
        {
            var found = new Dictionary<string, string>();
            if (source == null) return found;
            foreach (string line in source.text.Split('\n'))
            {
                int middle = line.IndexOf(Separator);
                if (middle > 0 && line[0] != '#') found[Unfold(line.Substring(0, middle))] = Unfold(line.Substring(middle + 1).TrimEnd('\r'));
            }
            return found;
        }
    }
}
