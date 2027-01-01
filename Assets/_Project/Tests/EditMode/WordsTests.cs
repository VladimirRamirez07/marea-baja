using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using MareaBaja.Core;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace MareaBaja.Tests
{
    public class WordsTests
    {
        static readonly Regex Hole = new Regex(@"\{\d+[^}]*\}");

        [TearDown]
        public void TearDown() => Words.Use(Language.Spanish);

        [Test]
        public void EveryTextOfTheCodeIsTranslated()
        {
            var missing = new List<string>();
            foreach (string file in Directory.GetFiles(Application.dataPath + "/_Project/Scripts", "*.cs", SearchOption.AllDirectories))
            {
                string code = File.ReadAllText(file);
                foreach (Match match in Regex.Matches(code, @"Words\.(Of|Say)\(\$?"""))
                {
                    string key = KeyAt(code, match.Index + match.Length, match.Value.Contains("$"));
                    if (!Words.IsTranslated(key)) missing.Add($"{Path.GetFileName(file)}: {key}");
                }
            }
            Assert.IsEmpty(missing);
        }

        /// <summary>Reads a text of the code and changes its values for numbers, as the compiler does.</summary>
        static string KeyAt(string code, int at, bool hasValues)
        {
            var key = new StringBuilder();
            int values = 0;
            for (int i = at; code[i] != '"'; i++)
            {
                if (code[i] == '\\')
                {
                    key.Append(code[++i] == 'n' ? '\n' : code[i]);
                    continue;
                }
                if (!hasValues || code[i] != '{')
                {
                    key.Append(code[i]);
                    continue;
                }
                int depth = 1;
                bool quoted = false;
                while (depth > 0)
                {
                    char letter = code[++i];
                    if (letter == '"') quoted = !quoted;
                    else if (!quoted && letter == '{') depth++;
                    else if (!quoted && letter == '}') depth--;
                }
                key.Append('{').Append(values++).Append('}');
            }
            return key.ToString();
        }

        [Test]
        public void EveryTextOfTheDataIsTranslated()
        {
            var texts = new List<string>();
            foreach (string guid in AssetDatabase.FindAssets("t:NeighborProfile"))
            {
                var profile = AssetDatabase.LoadAssetAtPath<NeighborProfile>(AssetDatabase.GUIDToAssetPath(guid));
                texts.AddRange(new[] { profile.strangerLine, profile.greeting, profile.friendGreeting });
                texts.AddRange(profile.smallTalk);
            }
            foreach (string guid in AssetDatabase.FindAssets("t:ItemDefinition"))
            {
                var item = AssetDatabase.LoadAssetAtPath<ItemDefinition>(AssetDatabase.GUIDToAssetPath(guid));
                texts.Add(item.DisplayName);
                texts.Add(item.ProductName);
            }
            var random = new System.Random(3);
            for (int i = 0; i < 600; i++) texts.AddRange(SmallTalk.Pick(random, i % 3 == 0, i % 3 == 1));
            Assert.Greater(texts.Count, 200);
            Assert.IsEmpty(texts.Distinct().Where(text => !Words.IsTranslated(text)).ToArray());
        }

        [Test]
        public void TranslationsKeepTheirValues()
        {
            foreach (var pair in Words.All)
            {
                string Values(string text) => string.Join(" ", Hole.Matches(text).Cast<Match>().Select(m => m.Value).OrderBy(v => v));
                Assert.AreEqual(Values(pair.Key), Values(pair.Value), pair.Key);
                Assert.IsNotEmpty(pair.Value, pair.Key);
            }
        }

        [Test]
        public void TheLanguageCanChange()
        {
            int changes = 0;
            void Count() => changes++;
            Words.Changed += Count;
            Words.Use(Language.English);
            Words.Use(Language.English);
            Words.Changed -= Count;
            Assert.AreEqual(1, changes);
            Assert.AreEqual("Open chest", Words.Of("Abrir baúl"));
            Assert.AreEqual("Day 3", Words.Say($"Día {3}"));
            Assert.AreEqual("sin traducir", Words.Of("sin traducir"));
            Words.Use(Language.Spanish);
            Assert.AreEqual("Día 3", Words.Say($"Día {3}"));
        }
    }
}
