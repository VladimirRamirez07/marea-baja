using System.Collections.Generic;
using System.Linq;
using MareaBaja.Gameplay;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace MareaBaja.EditorTools
{
    /// <summary>What only appears in the cinematics: the actors, the bus and the lens.</summary>
    public static partial class SandboxBuilder
    {
        static CinemaDirector BuildCinema(GameObject player, TownDirectory town)
        {
            var group = new GameObject("Cinema").transform;
            var story = town.GetComponent<StoryDirector>();
            var people = Object.FindObjectsByType<CharacterAnimator>(FindObjectsInactive.Include, FindObjectsSortMode.None).ToArray();

            var cast = new List<CinemaActor>();
            void Add(Transform actor)
            {
                foreach (var part in actor.GetComponentsInChildren<SkinnedMeshRenderer>(true)) part.gameObject.layer = DetailDistance.MediumLayer;
                cast.Add(actor.gameObject.AddComponent<CinemaActor>());
                actor.gameObject.SetActive(false);
            }
            void Invent(string name, Look look)
            {
                var actor = new GameObject(name).transform;
                actor.SetParent(group);
                Character(actor, look);
                Object.DestroyImmediate(actor.GetComponent<Collider>());
                Add(actor);
            }
            Invent("Teo", new Look { Skin = Mat("SkinTan", 0.72f, 0.49f, 0.35f), Shirt = Mat("TeoHoodie", 0.90f, 0.62f, 0.20f), Legs = Mat("Jeans", 0.24f, 0.34f, 0.50f), Hair = Mat("HairBrown", 0.26f, 0.16f, 0.10f), Width = 1f, Extras = Extras.Backpack, Accent = Mat("TeoBackpack", 0.16f, 0.30f, 0.34f) });
            Invent("La Patrona", new Look { Skin = Mat("SkinLight", 0.93f, 0.74f, 0.58f), Shirt = Mat("PatronaWine", 0.36f, 0.06f, 0.12f), Legs = Mat("HairBlack", 0.12f, 0.10f, 0.10f), Hair = Mat("HairGray", 0.72f, 0.72f, 0.74f), Style = HairStyle.Bun, Width = 1f, Extras = Extras.Sunglasses });
            foreach (var name in new[] { "Tenaza", "Guard A", "Guard B", "Chispa", "Sargento Obando", "Cadete Rojas" }) Add(Double(people.Single(person => person.name == name), group));

            var bus = BuildBus(group);
            var director = group.gameObject.AddComponent<CinemaDirector>();
            director.Configure(player.GetComponent<Interactor>(), town, Object.FindAnyObjectByType<TownClock>(), player.GetComponentInChildren<Camera>(), BuildLens(group), BuildFill(group), cast.ToArray(), bus);
            Assign(story, ("cinema", director));
            return director;
        }

        /// <summary>A copy of the body of somebody, without a will of its own.</summary>
        static Transform Double(CharacterAnimator original, Transform group)
        {
            var copy = new GameObject(original.name).transform;
            copy.SetParent(group);
            var body = Object.Instantiate(original.Body.gameObject, copy).transform;
            body.name = original.Body.name;
            body.localPosition = Vector3.zero;
            body.localRotation = Quaternion.identity;
            body.gameObject.SetActive(true);

            // The parts of the copy are in the same order as the ones of the original.
            var old = original.Body.GetComponentsInChildren<Transform>(true);
            var parts = body.GetComponentsInChildren<Transform>(true);
            var source = new SerializedObject(original);
            Transform Same(Object part)
            {
                var place = part is GameObject thing ? thing.transform : part is Component piece ? piece.transform : null;
                return place == null ? null : parts[System.Array.IndexOf(old, place)];
            }
            var eyes = Same(source.FindProperty("redEyes").objectReferenceValue);
            copy.gameObject.AddComponent<CharacterAnimator>().Configure(body, Same(source.FindProperty("animator").objectReferenceValue).GetComponent<Animator>(),
                Same(source.FindProperty("mouth").objectReferenceValue), eyes != null ? eyes.gameObject : null, source.FindProperty("skinColor").colorValue);
            return copy;
        }

        static Volume BuildLens(Transform group)
        {
            const string path = Root + "/Settings/CinemaLens.asset";
            AssetDatabase.DeleteAsset(path);
            var profile = ScriptableObject.CreateInstance<VolumeProfile>();
            AssetDatabase.CreateAsset(profile, path);
            var blur = profile.Add<DepthOfField>(true);
            blur.name = "DepthOfField";
            blur.mode.value = DepthOfFieldMode.Bokeh;
            blur.focusDistance.value = 1.8f;
            blur.focalLength.value = 62f;
            blur.aperture.value = 3.2f;
            AssetDatabase.AddObjectToAsset(blur, profile);
            EditorUtility.SetDirty(profile);

            var lens = new GameObject("Lens").AddComponent<Volume>();
            lens.transform.SetParent(group);
            lens.isGlobal = true;
            lens.priority = 10f;
            lens.weight = 0f;
            lens.sharedProfile = profile;
            return lens;
        }

        static Light BuildFill(Transform group)
        {
            var fill = new GameObject("Fill").AddComponent<Light>();
            fill.transform.SetParent(group);
            fill.type = LightType.Point;
            fill.color = new Color(1f, 0.86f, 0.70f);
            fill.range = 7f;
            fill.intensity = 2.4f;
            fill.enabled = false;
            return fill;
        }

        /// <summary>The old bus of the coast. Its front looks north and its door is on the right side.</summary>
        static Transform BuildBus(Transform group)
        {
            const float half = 4.3f, side = 1.2f;
            var root = new GameObject("Bus").transform;
            root.SetParent(group);
            var mesh = new MeshBag();
            var teal = Mat("BusTeal", 0.10f, 0.46f, 0.48f, 0.6f);
            var cream = Mat("BusCream", 0.94f, 0.88f, 0.74f, 0.55f);
            var coral = Mat("BusCoral", 0.92f, 0.38f, 0.26f, 0.55f);
            var glass = Mat("CarGlass", 0.05f, 0.07f, 0.08f, 0.92f);
            var black = Mat("CarTrim", 0.06f, 0.06f, 0.065f, 0.35f);
            var chrome = Mat("Chrome", 0.70f, 0.72f, 0.74f, 0.85f);
            var rubber = Mat("Rubber", 0.045f, 0.045f, 0.05f, 0.2f);
            var lens = Mat("HeadLens", 0.88f, 0.88f, 0.84f, 0.9f);
            var red = Mat("TailLens", 0.55f, 0.05f, 0.04f, 0.8f);
            var orange = Mat("TurnLens", 0.95f, 0.45f, 0.08f, 0.8f);
            void Block(Material material, float x, float y, float z, float w, float h, float d, float topW = 0f, float topD = 0f) =>
                mesh.Box(material, new Vector3(x, y, z), new Vector3(w, h, d), Quaternion.identity, new Vector3(topW > 0f ? topW : w, h, topD > 0f ? topD : d));

            // Body: skirt, teal flanks, coral line, cream cabin and a round roof.
            Block(black, 0f, 0.42f, 0f, side * 2f - 0.16f, 0.2f, half * 2f - 0.3f);
            Block(teal, 0f, 0.88f, 0f, side * 2f, 0.76f, half * 2f);
            Block(coral, 0f, 1.31f, 0f, side * 2f + 0.03f, 0.11f, half * 2f + 0.03f);
            Block(cream, 0f, 1.44f, 0f, side * 2f, 0.16f, half * 2f);
            Block(black, 0f, 1.95f, 0f, side * 2f - 0.10f, 0.9f, half * 2f - 0.12f, side * 2f - 0.18f, half * 2f - 0.3f);
            Block(cream, 0f, 2.55f, 0f, side * 2f - 0.04f, 0.32f, half * 2f - 0.1f);
            Block(cream, 0f, 2.79f, 0f, side * 2f - 0.10f, 0.16f, half * 2f - 0.2f, side * 2f - 0.6f, half * 2f - 0.8f);

            // Windows with their frames on both sides. The first place of the right side is the door.
            const int windows = 7;
            const float step = 1.1f;
            for (int s = -1; s <= 1; s += 2)
            {
                var outside = Vector3.right * s;
                for (int i = 0; i < windows; i++)
                {
                    float z = half - 1.05f - i * step;
                    Block(cream, s * (side - 0.03f), 1.95f, z - step * 0.5f, 0.07f, 0.9f, 0.1f);
                    if (s > 0 && i == 0) continue;
                    mesh.Pane(glass, new Vector3(s * (side - 0.012f), 1.95f, z), outside, step - 0.16f, 0.78f);
                    Block(chrome, s * (side - 0.008f), 2.1f, z, 0.02f, 0.02f, step - 0.18f);
                }
                Block(cream, s * (side - 0.03f), 1.95f, half - 0.42f, 0.07f, 0.9f, 0.16f);
                Block(black, s * (side + 0.17f), 2.05f, half - 0.12f, 0.2f, 0.34f, 0.07f);
                foreach (float z in new[] { half - 2.1f, -half + 2f })
                {
                    mesh.Tube(black, new[] { new Vector3(s * (side - 0.3f), 0.5f, z), new Vector3(s * (side + 0.012f), 0.5f, z) }, 0.57f, 22);
                    mesh.Disc(black, new Vector3(s * (side + 0.012f), 0.5f, z), outside, 0.57f, 22);
                    mesh.Tube(rubber, new[] { new Vector3(s * (side - 0.25f), 0.47f, z), new Vector3(s * (side + 0.045f), 0.47f, z) }, 0.47f, 24);
                    mesh.Disc(rubber, new Vector3(s * (side + 0.045f), 0.47f, z), outside, 0.47f, 24);
                    mesh.Disc(chrome, new Vector3(s * (side + 0.05f), 0.47f, z), outside, 0.27f, 20);
                    mesh.Disc(coral, new Vector3(s * (side + 0.055f), 0.47f, z), outside, 0.12f, 16);
                }
                // Rails of the roof rack
                mesh.Tube(chrome, new[] { new Vector3(s * 0.8f, 3.06f, half - 1.6f), new Vector3(s * 0.8f, 3.06f, -half + 0.7f) }, 0.022f, 6);
                for (int i = 0; i < 6; i++) Block(chrome, s * 0.8f, 2.95f, half - 1.65f - i * 1.25f, 0.03f, 0.24f, 0.03f);
            }

            // Open door with its steps
            float door = half - 1.05f;
            Block(black, side - 0.02f, 1.42f, door, 0.07f, 1.98f, 0.92f);
            Block(chrome, side + 0.015f, 0.5f, door, 0.1f, 0.05f, 0.86f);
            Block(chrome, side + 0.02f, 1.5f, door - 0.38f, 0.03f, 1.1f, 0.03f);
            for (int s = -1; s <= 1; s += 2)
            {
                Block(teal, side + 0.18f, 1.02f, door + s * 0.47f, 0.4f, 1.1f, 0.05f);
                Block(glass, side + 0.18f, 1.97f, door + s * 0.47f, 0.34f, 0.74f, 0.04f);
                Block(cream, side + 0.18f, 2.37f, door + s * 0.47f, 0.4f, 0.07f, 0.05f);
            }

            // Front and back
            mesh.Pane(glass, new Vector3(0f, 1.97f, half - 0.03f), Vector3.forward, side * 2f - 0.34f, 0.82f);
            Block(cream, 0f, 1.97f, half - 0.03f, 0.05f, 0.84f, 0.04f);
            Block(black, 0f, 2.56f, half - 0.03f, 1.5f, 0.24f, 0.08f);
            Block(Mat("TaxiSign", 1f, 0.85f, 0.45f), 0f, 2.56f, half + 0.015f, 1.36f, 0.14f, 0.02f);
            mesh.Pane(glass, new Vector3(0f, 1.97f, -half + 0.03f), Vector3.back, side * 2f - 0.7f, 0.72f);
            Block(chrome, 0f, 0.5f, half + 0.06f, side * 2f + 0.04f, 0.2f, 0.14f);
            Block(chrome, 0f, 0.5f, -half - 0.06f, side * 2f + 0.04f, 0.2f, 0.14f);
            Block(black, 0f, 0.93f, half + 0.012f, 1.1f, 0.3f, 0.03f);
            for (int i = 0; i < 5; i++) Block(chrome, 0f, 0.82f + i * 0.055f, half + 0.03f, 1.06f, 0.016f, 0.03f);
            for (int s = -1; s <= 1; s += 2)
            {
                mesh.Tube(chrome, new[] { new Vector3(s * 0.84f, 0.93f, half - 0.02f), new Vector3(s * 0.84f, 0.93f, half + 0.05f) }, 0.165f, 18);
                mesh.Disc(lens, new Vector3(s * 0.84f, 0.93f, half + 0.052f), Vector3.forward, 0.14f);
                Block(orange, s * 1.06f, 1.16f, half + 0.01f, 0.12f, 0.08f, 0.04f);
                Block(red, s * 0.95f, 0.95f, -half - 0.01f, 0.2f, 0.2f, 0.04f);
                mesh.Tube(black, new[] { new Vector3(s * 0.05f, 1.6f, half + 0.02f), new Vector3(s * 0.55f, 1.95f, half + 0.02f) }, 0.012f, 5);
            }

            // Luggage on the roof
            var leather = Mat("SuitcaseBrown", 0.46f, 0.28f, 0.16f, 0.35f);
            var wood = Mat("Wood", 0.52f, 0.37f, 0.25f);
            var cloth = Mat("AwningRed", 0.82f, 0.30f, 0.26f);
            void Bag(Material material, float x, float z, float w, float h, float d, float yaw)
            {
                mesh.Box(material, new Vector3(x, 2.88f + h * 0.5f, z), new Vector3(w, h, d), Quaternion.Euler(0f, yaw, 0f));
                mesh.Box(black, new Vector3(x, 2.88f + h * 0.5f, z), new Vector3(w * 1.01f, h * 1.01f, 0.04f), Quaternion.Euler(0f, yaw, 0f));
            }
            Bag(leather, -0.35f, 1.3f, 0.8f, 0.34f, 0.55f, 8f);
            Bag(Mat("WallBlue", 0.45f, 0.62f, 0.74f), 0.4f, 1.1f, 0.55f, 0.42f, 0.75f, -12f);
            Bag(wood, 0.1f, 0f, 1f, 0.5f, 0.8f, 3f);
            Bag(cloth, -0.35f, -1.1f, 0.7f, 0.3f, 0.95f, 15f);
            Bag(leather, 0.38f, -1.5f, 0.6f, 0.44f, 0.7f, -6f);

            mesh.MergeColors();
            mesh.Build(root, Root + "/Scenes/TownMesh-Bus.asset", material => true);
            root.gameObject.SetActive(false);
            return root;
        }
    }
}
