using System.IO;
using System.Linq;
using MareaBaja.Gameplay;
using UnityEditor;
using UnityEngine;

namespace MareaBaja.EditorTools
{
    /// <summary>Sounds of the town: the bank with every file, things that hum, radios and the music.</summary>
    public static partial class SandboxBuilder
    {
        const string AudioFolder = Root + "/Audio";

        static void BuildAudio(GameObject player, TownDirectory town)
        {
            var interactor = player.GetComponent<Interactor>();
            var law = town.GetComponent<LawSystem>();
            var ears = Object.FindAnyObjectByType<AudioListener>().transform;
            LayerMask solid = ~((1 << PlayerLayer) | (1 << LayerMask.NameToLayer("Ignore Raycast")));

            var audio = new GameObject("Audio");
            audio.AddComponent<TownAudio>().Configure(FillBank(), ears);
            var ambience = new GameObject("Ambience").AddComponent<TownAmbience>();
            ambience.transform.SetParent(audio.transform);
            ambience.Configure(town, ears, solid);
            var music = new GameObject("Music").AddComponent<TownMusic>();
            music.transform.SetParent(audio.transform);
            music.Configure(town, law);
            audio.AddComponent<PlayerSounds>().Configure(interactor, law, ambience, solid);
            Assign(Object.FindAnyObjectByType<HudView>().gameObject.AddComponent<InterfaceSounds>(), ("input", player.GetComponent<PlayerInputReader>()));
        }

        static SoundBank FillBank()
        {
            string path = Root + "/Data/SoundBank.asset";
            var bank = AssetDatabase.LoadAssetAtPath<SoundBank>(path);
            if (bank == null)
            {
                bank = ScriptableObject.CreateInstance<SoundBank>();
                AssetDatabase.CreateAsset(bank, path);
            }
            var files = AssetDatabase.FindAssets("t:AudioClip", new[] { AudioFolder }).Select(AssetDatabase.GUIDToAssetPath).OrderBy(file => file).ToArray();
            foreach (var file in files) ImportSound(file);
            bank.Fill(sound =>
            {
                var clips = files.Where(file => Path.GetFileNameWithoutExtension(file).TrimEnd('0', '1', '2', '3', '4', '5', '6', '7', '8', '9') == sound.ToString())
                    .Select(AssetDatabase.LoadAssetAtPath<AudioClip>).ToArray();
                if (clips.Length == 0) throw new FileNotFoundException("No audio file for " + sound);
                return clips;
            });
            EditorUtility.SetDirty(bank);
            return bank;
        }

        /// <summary>Long sounds stay compressed in memory. Short ones are ready to play at once.</summary>
        static void ImportSound(string file)
        {
            var importer = (AudioImporter)AssetImporter.GetAtPath(file);
            bool isLong = new FileInfo(file).Length > 60000;
            var settings = importer.defaultSampleSettings;
            var load = isLong ? AudioClipLoadType.CompressedInMemory : AudioClipLoadType.DecompressOnLoad;
            if (settings.loadType == load && Mathf.Approximately(settings.quality, 0.7f)) return;
            settings.loadType = load;
            settings.compressionFormat = AudioCompressionFormat.Vorbis;
            settings.quality = 0.7f;
            importer.defaultSampleSettings = settings;
            importer.SaveAndReimport();
        }

        static void Hum(Transform parent, Vector3 position, Sound sound, float volume, float range, bool withLamps = false)
        {
            var spot = new GameObject("Hum " + sound).AddComponent<SoundSpot>();
            spot.transform.SetParent(parent);
            spot.transform.position = position;
            spot.Configure(sound, volume, range, withLamps);
        }

        static void PlaceRadios()
        {
            var group = Group("Radios");
            RadioSet(group, new Vector3(9.4f, Curb + 1.06f, -2.85f), -90f, Sound.RadioCumbia, startsOn: true);
            RadioSet(group, new Vector3(105.05f, Curb + 0.92f, -8.45f), 90f, Sound.RadioNeon, startsOn: false);
            RadioSet(group, new Vector3(145.25f, 0.8f, -51.95f), 200f, Sound.RadioCumbia, startsOn: false);
        }

        static void RadioSet(Transform group, Vector3 foot, float yaw, Sound song, bool startsOn)
        {
            var radio = new GameObject("Radio").transform;
            radio.SetParent(group);
            radio.SetPositionAndRotation(foot, Quaternion.Euler(0f, yaw, 0f));
            var body = Mat("RadioRed", 0.62f, 0.16f, 0.14f, 0.45f);
            var dark = Mat("FrameDark", 0.10f, 0.13f, 0.13f, 0.35f);
            var cream = Mat("Trim", 0.95f, 0.91f, 0.82f);
            Part(radio, new Vector3(0f, 0.11f, 0f), new Vector3(0.36f, 0.2f, 0.12f), body);
            Part(radio, new Vector3(0f, 0.11f, 0.055f), new Vector3(0.33f, 0.17f, 0.02f), dark);
            for (int s = -1; s <= 1; s += 2)
            {
                for (int i = 0; i < 5; i++) Part(radio, new Vector3(s * 0.1f, 0.065f + i * 0.018f, 0.068f), new Vector3(0.1f, 0.008f, 0.006f), cream);
            }
            Part(radio, new Vector3(0f, 0.172f, 0.067f), new Vector3(0.2f, 0.022f, 0.006f), cream);
            Part(radio, new Vector3(0.03f, 0.172f, 0.071f), new Vector3(0.006f, 0.022f, 0.004f), body);
            Part(radio, new Vector3(0f, 0.245f, 0f), new Vector3(0.24f, 0.014f, 0.02f), dark);
            for (int s = -1; s <= 1; s += 2) Part(radio, new Vector3(s * 0.115f, 0.228f, 0f), new Vector3(0.014f, 0.04f, 0.02f), dark);
            Part(radio, new Vector3(0.15f, 0.33f, -0.04f), new Vector3(0.006f, 0.26f, 0.006f), Mat("Steel", 0.62f, 0.66f, 0.70f, 0.45f)).localRotation = Quaternion.Euler(0f, 0f, -14f);
            var box = radio.gameObject.AddComponent<BoxCollider>();
            box.center = new Vector3(0f, 0.13f, 0f);
            box.size = new Vector3(0.38f, 0.26f, 0.16f);
            radio.gameObject.AddComponent<Radio>().Configure(song, startsOn);
        }
    }
}
