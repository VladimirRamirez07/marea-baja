using System.Linq;
using MareaBaja.Core;
using MareaBaja.Gameplay;
using UnityEditor;
using UnityEngine;

namespace MareaBaja.EditorTools
{
    /// <summary>Main menu, options and saved game.</summary>
    public static partial class SandboxBuilder
    {
        /// <summary>Pictures of the interface keep their size and have no smaller copies.</summary>
        static void ImportInterface()
        {
            foreach (var name in new[] { "Logo", "MenuShade" })
            {
                var importer = (TextureImporter)AssetImporter.GetAtPath($"{Root}/UI/{name}.png");
                if (importer.npotScale == TextureImporterNPOTScale.None && !importer.mipmapEnabled) continue;
                importer.npotScale = TextureImporterNPOTScale.None;
                importer.mipmapEnabled = false;
                importer.alphaIsTransparency = true;
                importer.wrapMode = TextureWrapMode.Clamp;
                importer.textureCompression = TextureImporterCompression.Uncompressed;
                importer.SaveAndReimport();
            }
        }

        static void BuildSession(GameObject player, TownDirectory town)
        {
            ImportInterface();
            var interactor = player.GetComponent<Interactor>();
            var input = player.GetComponent<PlayerInputReader>();
            var session = new GameObject("Session");

            var items = AssetDatabase.FindAssets("t:ItemDefinition", new[] { Root + "/Data" })
                .Select(guid => AssetDatabase.LoadAssetAtPath<ItemDefinition>(AssetDatabase.GUIDToAssetPath(guid))).ToArray();
            var saves = session.AddComponent<SaveSystem>();
            saves.Configure(interactor, town, items);

            MenuStage.Shot Shot(float x, float y, float z, float toX, float toY, float toZ, float pitch, float yaw) =>
                new MenuStage.Shot { from = new Vector3(x, y, z), to = new Vector3(toX, toY, toZ), angles = new Vector3(pitch, yaw, 0f) };
            var stage = session.AddComponent<MenuStage>();
            stage.Configure(town, input, Object.FindAnyObjectByType<TownClock>(), Object.FindAnyObjectByType<PlayerSounds>(), player.GetComponentInChildren<Camera>(), new[]
            {
                Shot(-2.2f, 1.5f, 33f, -1.8f, 1.7f, 24f, -2f, 168f),
                Shot(127f, 1.5f, -27.8f, 139f, 1.8f, -27.8f, -4f, 78f),
                Shot(-4f, 2.2f, 40f, 4f, 2.6f, 43f, 0f, 12f),
                Shot(128f, 1.7f, -37f, 133f, 2.2f, -35f, -2f, 168f),
                Shot(12f, 2.4f, -33f, 4f, 2.8f, -34f, -2f, 205f)
            });

            var hud = Object.FindAnyObjectByType<HudView>().gameObject;
            Assign(hud.AddComponent<CinemaView>(), ("cinema", BuildCinema(player, town)));
            Assign(hud.AddComponent<MenuView>(), ("input", input), ("saves", saves), ("stage", stage));
            Assign(hud.AddComponent<SpeechView>(), ("input", input), ("view", player.GetComponentInChildren<Camera>()));
            Assign(hud.AddComponent<SalesFeed>(), ("enterprise", town.GetComponent<Enterprise>()));
        }
    }
}
