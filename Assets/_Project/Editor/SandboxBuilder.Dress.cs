using System.Collections.Generic;
using System.Linq;
using MareaBaja.Gameplay;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace MareaBaja.EditorTools
{
    /// <summary>The look of the town: real materials, windows, signs, cables, puddles, street props and camera effects.</summary>
    public static partial class SandboxBuilder
    {
        static MeshBag bag;

        // Street props, placed before the navigation bake

        static void BuildStreetDetails()
        {
            var group = Group("Street Details");
            bag = new MeshBag();

            void Prop(string model, Vector3 position, float yaw, float scale = 1f, bool solid = true, System.Predicate<string> part = null, string skin = null) =>
                StreetProp(group, model, position, yaw, scale, solid, part, skin);
            bool Rusty(string name) => name.Contains("rust");
            bool Clean(string name) => !name.Contains("rust");

            // Around the shop
            Prop("plastic_monobloc_chair_01", new Vector3(5.95f, Curb, -3.5f), -80f);
            Prop("plastic_monobloc_chair_01", new Vector3(5.9f, Curb, -4.35f), -105f);
            Prop("plastic_crate_02", new Vector3(6.1f, Curb, 4.2f), 12f);
            Prop("plastic_crate_02", new Vector3(6.12f, Curb + 0.27f, 4.2f), 5f, solid: false);
            Prop("cardboard_box_01", new Vector3(6.15f, Curb, 5.0f), 32f);
            Prop("cardboard_box_01", new Vector3(6.2f, Curb + 0.34f, 4.95f), 75f, 0.85f, solid: false);
            Prop("propane_tank", new Vector3(6.2f, Curb, -5.1f), 20f);
            Prop("propane_tank", new Vector3(6.25f, Curb, -5.5f), 140f);

            // Alleys
            Prop("metal_trash_can", new Vector3(-6.95f, 0f, 9.05f), 20f, part: Rusty);
            Prop("metal_trash_can", new Vector3(-7.75f, 0f, 9.0f), 70f, part: Clean);
            Prop("trashbag", new Vector3(-8.5f, -0.02f, 9.0f), 10f);
            Prop("trashbag", new Vector3(-7.35f, -0.02f, 8.35f), 130f, 0.8f);
            Prop("trashbag", new Vector3(8.0f, -0.02f, 21.1f), 60f);
            Prop("trashbag", new Vector3(8.6f, -0.02f, 21.0f), 200f, 0.9f);
            Prop("cardboard_box_01", new Vector3(7.3f, -0.02f, 20.9f), 15f, 1.2f);
            Prop("utility_box_02", new Vector3(-6.9f, 0f, 23.55f), 180f);
            Prop("old_tyre", new Vector3(-9.6f, 0f, 4.1f), 0f);
            Prop("barrel_03", new Vector3(8.9f, 0f, 5.05f), 0f);
            for (int i = 0; i < 2; i++) Prop("modular_chainlink_fence", new Vector3(13.4f, 0f, -7.15f + i * 1.9f), 90f, part: name => name == "modular_chainlink_fence_double");
            for (int i = 0; i < 3; i++) Prop("modular_chainlink_fence", new Vector3(13.4f, 0f, -8.1f + i * 1.9f), 90f, part: name => name == "modular_chainlink_fence_post");

            // Air conditioning on the walls
            void Air(float side, float y, float z, bool rusty) =>
                Prop("exterior_aircon_unit", new Vector3(side * 6.22f, y, z), side < 0f ? 90f : -90f, solid: false, part: name => name.Contains("rust") == rusty);
            Air(-1f, 2.75f, 11.5f, true);
            Air(-1f, 2.75f, 18.9f, false);
            Air(1f, 2.5f, 19.6f, true);
            Air(1f, 4.9f, 25.3f, false);
            Air(1f, 4.9f, 34.6f, true);
            Air(-1f, 2.6f, 25.2f, false);
            Air(-1f, 2.8f, -17f, true);
            Air(1f, 2.5f, -9.2f, false);

            // Gardens and doors
            foreach (float z in new[] { 27.3f, 33.2f })
            {
                Prop("planter_box_01", new Vector3(6.0f, Curb, z), 90f);
                for (int i = 0; i < 2; i++) Prop("fern_02", new Vector3(6.0f, Curb + 0.3f, z - 0.25f + i * 0.5f), z * 40f + i * 90f, 0.9f, solid: false, part: name => name.EndsWith(i == 0 ? "_b" : "_c"));
            }
            Prop("potted_plant_04", new Vector3(-6.15f, Curb, 15.3f), 40f);
            Prop("potted_plant_04", new Vector3(6.15f, Curb, 15.3f), 110f);
            Prop("potted_plant_04", new Vector3(-6.15f, Curb, 1.3f), 200f);

            // Road
            foreach (var spot in new[] { new Vector3(1.6f, -0.06f, 6f), new Vector3(-1.5f, -0.06f, 21f), new Vector3(1.4f, -0.06f, -14f) }) Prop("water_manhole_cover", spot, spot.z * 31f, solid: false);
            Prop("covered_car", new Vector3(2.8f, 0f, 28.5f), 180f);

            // Shipyard
            Prop("barrel_03", new Vector3(46.2f, 0f, 1.2f), 0f);
            Prop("barrel_03", new Vector3(46.9f, 0f, 1.0f), 50f);
            Prop("old_tyre", new Vector3(44.8f, 0f, 24.2f), 0f);
            Prop("old_tyre", new Vector3(44.9f, 0.19f, 24.1f), 40f, solid: false);

            var metal = Mat("Metal", 0.24f, 0.27f, 0.29f);
            foreach (var spot in new[] { new Vector3(-6.44f, 1.5f, 10.35f), new Vector3(6.44f, 1.5f, 10.2f), new Vector3(6.44f, 1.5f, 24.7f), new Vector3(-6.44f, 1.5f, 24.6f) })
            {
                Prop("power_box_01", spot, spot.x < 0f ? 90f : -90f, 0.8f, solid: false);
                bag.Tube(metal, new[] { spot + Vector3.up * 0.5f, spot + Vector3.up * 2.6f }, 0.022f);
            }
            BuildCables();
            BuildNeonSigns();
        }

        static void StreetProp(Transform group, string model, Vector3 position, float yaw, float scale = 1f, bool solid = true, System.Predicate<string> part = null, string skin = null)
        {
            var prop = ArtLibrary.Spawn(model, group, position, yaw, scale, part, skin);
            if (!solid) return;
            var bounds = ArtLibrary.BoundsOf(prop);
            var body = prop.AddComponent<BoxCollider>();
            body.center = prop.transform.InverseTransformPoint(bounds.center);
            var size = Quaternion.Inverse(prop.transform.rotation) * bounds.size;
            body.size = new Vector3(Mathf.Abs(size.x), Mathf.Abs(size.y), Mathf.Abs(size.z)) / scale;
        }

        /// <summary>A wire between two points, with the belly that its weight makes.</summary>
        static void Wire(Material material, Vector3 from, Vector3 to, float sag, float radius = 0.014f)
        {
            const int pieces = 14;
            var path = new Vector3[pieces + 1];
            for (int i = 0; i <= pieces; i++) path[i] = OnWire(from, to, sag, i / (float)pieces);
            bag.Tube(material, path, radius, 4);
        }

        static Vector3 OnWire(Vector3 from, Vector3 to, float sag, float t) => Vector3.Lerp(from, to, t) + Vector3.down * (sag * 4f * t * (1f - t));

        static void BuildCables()
        {
            var rubber = Mat("HairBlack", 0.12f, 0.10f, 0.10f);
            // Lines only reach a house if there is a wall to hold them.
            void Service(Vector3 from, Vector3 to, float sag)
            {
                if (Physics.CheckSphere(to + Vector3.down * 0.6f, 0.4f, ~0, QueryTriggerInteraction.Ignore)) Hang(from, to, sag, 0.011f);
            }
            void Hang(Vector3 from, Vector3 to, float sag, float radius = 0.014f) => Wire(rubber, from, to, sag, radius);
            for (int i = 0; i + 1 < poles.Count; i++)
            {
                for (int wire = 0; wire < 3; wire++)
                {
                    var offset = new Vector3(-0.52f + wire * 0.52f, 6.15f - (wire == 1 ? 0.15f : 0f), 0f);
                    Hang(poles[i] + offset, poles[i + 1] + offset, 0.45f + wire * 0.08f);
                }
                Hang(poles[i] + Vector3.up * 4.3f, poles[i + 1] + Vector3.up * 4.3f, 0.6f, 0.022f);
            }
            // Service lines to the houses on both sides.
            Physics.SyncTransforms();
            foreach (var pole in poles)
            {
                Service(pole + Vector3.up * 5.9f, new Vector3(6.5f, 3.9f, pole.z + 2.5f), 0.5f);
                Service(pole + Vector3.up * 5.7f, new Vector3(-6.5f, 3.8f, pole.z + 1.8f), 0.12f);
                Service(pole + Vector3.up * 5.8f, new Vector3(6.5f, 3.8f, pole.z - 3f), 0.6f);
            }
        }

        static void BuildNeonSigns()
        {
            var group = Group("Signs");
            var pink = new Color(1f, 0.20f, 0.50f);
            var cyan = new Color(0.15f, 0.80f, 1f);
            var green = new Color(0.25f, 1f, 0.55f);
            var amber = new Color(1f, 0.55f, 0.15f);
            var board = Mat("Metal", 0.24f, 0.27f, 0.29f);

            void Sign(string name, Vector3 position, Vector3 normal, float width, float height, Color letters, Color frame, bool bothSides = false, float flicker = 0f)
            {
                var material = ArtLibrary.Neon(name, letters, frame, flicker);
                var rotation = Quaternion.LookRotation(normal);
                bag.Box(board, position, new Vector3(width + 0.06f, height + 0.06f, 0.1f), rotation);
                bag.Pane(material, position + normal * 0.056f, normal, width, height);
                if (bothSides) bag.Pane(material, position - normal * 0.056f, -normal, width, height);
                var light = Child("Glow " + name, group, position + normal * (bothSides ? 0f : 0.9f) + Vector3.down * 0.2f).gameObject.AddComponent<Light>();
                light.type = LightType.Point;
                light.color = Color.Lerp(letters, Color.white, 0.18f);
                light.range = 7f;
                light.intensity = 6f;
                light.gameObject.SetActive(false);
                lamps.Add(light);
                Hum(group, position, Sound.NeonBuzz, 0.22f, 9f, withLamps: true);
            }
            Sign("Pulperia", new Vector3(6.3f, 4.05f, 0f), Vector3.left, 3.8f, 0.95f, pink, cyan);
            Sign("Abierto", new Vector3(6.44f, 1.95f, 3.7f), Vector3.left, 1.0f, 0.31f, green, amber);
            Sign("Lavanderia", new Vector3(-6.36f, 3.25f, -13f), Vector3.right, 3.2f, 0.8f, cyan, pink);
            Sign("Hotel", new Vector3(5.85f, 4.5f, 24.6f), Vector3.back, 0.8f, 3.2f, pink, cyan, bothSides: true);
            Sign("Bar", new Vector3(5.95f, 3.3f, 12.2f), Vector3.back, 0.64f, 1.6f, amber, green, bothSides: true, flicker: 1f);
            Sign("Soda", new Vector3(7.12f, 3.3f, 39.5f), Vector3.left, 1.7f, 0.85f, amber, cyan);
            Sign("Mercado", new Vector3(-15.3f, 3.35f, -42.1f), Vector3.right, 3.2f, 0.8f, green, amber);
        }

        /// <summary>A four-door car with its front towards north.</summary>
        static void Car(Transform parent, Vector3 position, float yaw, Material paint, bool taxi = false)
        {
            var car = new GameObject("Car").transform;
            car.SetParent(parent);
            car.SetPositionAndRotation(position, Quaternion.Euler(0f, yaw, 0f));
            var hit = car.gameObject.AddComponent<BoxCollider>();
            hit.center = new Vector3(0f, 0.7f, 0f);
            hit.size = new Vector3(1.75f, 1.4f, 4.4f);
            pendingCars.Add((position, yaw, paint, taxi));
        }

        static readonly List<(Vector3 position, float yaw, Material paint, bool taxi)> pendingCars = new List<(Vector3, float, Material, bool)>();

        static void DrawCar(Vector3 position, float yaw, Material paint, bool taxi)
        {
            paint.SetFloat("_Smoothness", 0.72f);
            paint.SetFloat("_Metallic", 0.25f);
            var turn = Quaternion.Euler(0f, yaw, 0f);
            var glass = Mat("CarGlass", 0.05f, 0.07f, 0.08f, 0.92f);
            var black = Mat("CarTrim", 0.06f, 0.06f, 0.065f, 0.35f);
            var chrome = Mat("Chrome", 0.70f, 0.72f, 0.74f, 0.85f);
            chrome.SetFloat("_Metallic", 1f);
            var lens = Mat("HeadLens", 0.88f, 0.88f, 0.84f, 0.9f);
            var red = Mat("TailLens", 0.55f, 0.05f, 0.04f, 0.8f);
            var orange = Mat("TurnLens", 0.95f, 0.45f, 0.08f, 0.8f);

            Vector3 At(float x, float y, float z) => position + turn * new Vector3(x, y, z);
            void Block(Material material, float x, float y, float z, float w, float h, float d, float topW = 0f, float topD = 0f) =>
                bag.Box(material, At(x, y, z), new Vector3(w, h, d), turn, new Vector3(topW > 0f ? topW : w, h, topD > 0f ? topD : d));

            // Body: sill, flanks that lean in, hood, trunk and cabin.
            Block(black, 0f, 0.30f, 0f, 1.56f, 0.16f, 4.0f);
            Block(paint, 0f, 0.47f, 0f, 1.66f, 0.24f, 4.34f, 1.76f, 4.42f);
            Block(paint, 0f, 0.72f, 0f, 1.76f, 0.26f, 4.42f, 1.70f, 4.36f);
            Block(paint, 0f, 0.885f, 1.38f, 1.70f, 0.07f, 1.58f, 1.56f, 1.44f);
            Block(paint, 0f, 0.895f, -1.66f, 1.70f, 0.09f, 1.0f, 1.56f, 0.9f);
            Block(paint, 0f, 1.13f, -0.34f, 1.60f, 0.56f, 2.50f, 1.22f, 1.42f);
            Block(paint, 0f, 1.425f, -0.34f, 1.24f, 0.05f, 1.44f, 1.12f, 1.28f);
            Block(black, 0f, 0.62f, 0f, 1.785f, 0.05f, 4.3f);

            // Glass leans with the cabin.
            void Glass(Vector3 a, Vector3 b, Vector3 c, Vector3 d) => bag.Sheet(glass, At(a.x, a.y, a.z), At(b.x, b.y, b.z), At(c.x, c.y, c.z), At(d.x, d.y, d.z), At(0f, 1f, -0.3f));
            Glass(new Vector3(-0.68f, 0.90f, 0.90f), new Vector3(0.68f, 0.90f, 0.90f), new Vector3(0.55f, 1.375f, 0.415f), new Vector3(-0.55f, 1.375f, 0.415f));
            Glass(new Vector3(-0.68f, 0.92f, -1.57f), new Vector3(0.68f, 0.92f, -1.57f), new Vector3(0.55f, 1.375f, -1.10f), new Vector3(-0.55f, 1.375f, -1.10f));
            for (int s = -1; s <= 1; s += 2)
            {
                float low = s * 0.812f, high = s * 0.650f;
                Glass(new Vector3(low, 0.93f, 0.58f), new Vector3(low, 0.93f, -0.36f), new Vector3(high, 1.36f, -0.36f), new Vector3(high, 1.36f, 0.24f));
                Glass(new Vector3(low, 0.93f, -0.46f), new Vector3(low, 0.93f, -1.22f), new Vector3(high, 1.36f, -0.96f), new Vector3(high, 1.36f, -0.46f));

                foreach (float z in new[] { 0.76f, -0.41f, -1.16f }) Block(black, s * 0.882f, 0.70f, z, 0.012f, 0.42f, 0.014f);
                foreach (float z in new[] { -0.22f, -1.0f }) Block(chrome, s * 0.89f, 0.78f, z, 0.03f, 0.03f, 0.16f);
                Block(black, s * 0.93f, 0.99f, 0.66f, 0.16f, 0.12f, 0.1f);

                foreach (float z in new[] { 1.36f, -1.34f })
                {
                    bag.Tube(black, new[] { At(s * 0.60f, 0.33f, z), At(s * 0.886f, 0.33f, z) }, 0.39f, 18);
                    bag.Tube(Mat("Rubber", 0.045f, 0.045f, 0.05f, 0.2f), new[] { At(s * 0.62f, 0.31f, z), At(s * 0.885f, 0.31f, z), At(s * 0.898f, 0.31f, z), At(s * 0.90f, 0.31f, z) }, 0.31f, 20, 0.30f);
                    bag.Disc(Mat("Rubber", 0.045f, 0.045f, 0.05f, 0.2f), At(s * 0.90f, 0.31f, z), turn * Vector3.right * s, 0.305f);
                    bag.Disc(chrome, At(s * 0.905f, 0.31f, z), turn * Vector3.right * s, 0.20f);
                    bag.Disc(black, At(s * 0.91f, 0.31f, z), turn * Vector3.right * s, 0.07f);
                    for (int i = 0; i < 5; i++)
                    {
                        var hole = turn * Quaternion.Euler(i * 72f, 0f, 0f) * new Vector3(0f, 0.135f, 0f);
                        bag.Disc(black, At(s * 0.909f, 0.31f, z) + hole, turn * Vector3.right * s, 0.035f);
                    }
                }

                Block(lens, s * 0.60f, 0.70f, 2.205f, 0.36f, 0.17f, 0.04f);
                Block(orange, s * 0.825f, 0.70f, 2.185f, 0.09f, 0.17f, 0.05f);
                Block(red, s * 0.64f, 0.72f, -2.20f, 0.40f, 0.18f, 0.04f);
                Block(orange, s * 0.39f, 0.72f, -2.20f, 0.10f, 0.18f, 0.04f);
            }
            Block(black, 0f, 0.70f, 2.20f, 0.80f, 0.17f, 0.03f);
            for (int i = 0; i < 4; i++) Block(chrome, 0f, 0.635f + i * 0.043f, 2.22f, 0.78f, 0.012f, 0.02f);
            Block(chrome, 0f, 0.47f, 2.24f, 1.74f, 0.13f, 0.1f);
            Block(chrome, 0f, 0.47f, -2.24f, 1.74f, 0.13f, 0.1f);
            Block(black, 0f, 0.47f, 2.27f, 1.70f, 0.04f, 0.08f);
            Block(lens, 0f, 0.47f, 2.315f, 0.34f, 0.13f, 0.01f);
            Block(lens, 0f, 0.72f, -2.225f, 0.34f, 0.13f, 0.01f);
            if (taxi) Block(Mat("TaxiSign", 1f, 0.85f, 0.45f), 0f, 1.53f, -0.3f, 0.5f, 0.15f, 0.2f, 0.42f, 0.14f);
        }

        // Final pass over the finished scene

        static Material hillLeaf;

        static void DressTown()
        {
            var group = Group("Details");
            Physics.SyncTransforms();
            foreach (var (position, yaw, paint, taxi) in pendingCars) DrawCar(position, yaw, paint, taxi);
            pendingCars.Clear();

            DressWindows();
            DressWalls();
            DressRoads(group);
            DressPlants();
            DressSea();
            SwapMaterials();
            var noShadow = new HashSet<string> { "Window", "Puddle", "GrassBlade", "Water", "River", "PineNeedles", "RoadPaint", "PlankGap", hillLeaf.name };
            bag.MergeColors();
            bag.Build(group, Root + "/Scenes/TownMesh-Sandbox.asset", material => !noShadow.Contains(material.name) && !material.name.StartsWith("Neon"));
            SortByDistance(group);
        }

        /// <summary>Small things go to layers that the camera stops drawing far away.</summary>
        static void SortByDistance(Transform details)
        {
            var far = new HashSet<string> { "HillLeaves", "PineNeedles", "Water", "River", "BridgeIron", "RoadPaint", "TreeLeaves", "PalmLeaves", "PalmTrunk", "LampGlass" };
            var near = new HashSet<string> { "GrassBlade", "Iron", "Chrome", "HeadLens", "TailLens", "TurnLens", "Rubber", "CamperSeam" };
            foreach (Transform piece in details)
            {
                string material = piece.GetComponent<Renderer>().sharedMaterial.name;
                if (far.Contains(material) || material.StartsWith("Neon") || material.Contains("Brick") || material.Contains("Roof") || material.StartsWith("Surface-Sand")) continue;
                piece.gameObject.layer = material == "PlankGap" ? DetailDistance.TinyLayer : near.Contains(material) ? DetailDistance.SmallLayer : DetailDistance.MediumLayer;
            }
            foreach (var skin in Object.FindObjectsByType<SkinnedMeshRenderer>(FindObjectsInactive.Include, FindObjectsSortMode.None)) skin.gameObject.layer = DetailDistance.MediumLayer;
            foreach (var renderer in level.GetComponentsInChildren<MeshRenderer>(true))
            {
                if (renderer.transform.parent == details || renderer.gameObject.layer != 0) continue;
                float size = renderer.bounds.size.magnitude;
                if (size < 2.6f) renderer.gameObject.layer = DetailDistance.SmallLayer;
                else if (size < 7f) renderer.gameObject.layer = DetailDistance.MediumLayer;
            }
        }

        static void SwapMaterials()
        {
            var skins = new Dictionary<string, Material>();
            Material Make(string name, string texture, float scale, float light = 1f, float gloss = 1f, float grime = 0.6f, float porous = 1f, Color? tint = null, float joints = 0f)
            {
                var original = AssetDatabase.LoadAssetAtPath<Material>(Root + "/Materials/" + name + ".mat");
                if (original == null) return null;
                var skin = ArtLibrary.Surface(name, texture, (tint ?? original.GetColor("_BaseColor")) * light, scale, gloss, grime, 1f, porous, joints);
                skin.SetFloat("_Dye", name.StartsWith("Brick") ? 1f : 0.3f);
                skin.SetFloat("_Wear", texture == "PaintedPlaster015" ? 0.36f : 1f);
                return skins[name] = skin;
            }
            foreach (var wall in new[] { "WallCoral", "WallLilac", "PoliceWall", "WallSand" }) Make(wall, "PaintedPlaster015", 0.34f, 1.55f, grime: 0.5f);
            foreach (var wall in new[] { "WallYellow", "WallBlue" }) Make(wall, "PaintedPlaster015", 0.27f, 1.5f, grime: 0.55f);
            foreach (var wall in new[] { "WallMint", "ChurchWhite" }) Make(wall, "PaintedPlaster017", 0.40f, 1.25f, grime: 0.6f);
            Make("Trim", "PaintedPlaster017", 0.6f, 0.9f, grime: 0.6f);
            Make("Plinth", "Bricks075A", 0.55f, tint: Color.white, grime: 0.6f);
            Make("Asphalt", "Asphalt025C", 0.42f, tint: new Color(1.35f, 1.32f, 1.28f), grime: 0.45f);
            Make("Sidewalk", "Concrete031", 0.38f, tint: new Color(1.45f, 1.38f, 1.26f), grime: 0.7f, joints: 1.25f);
            Make("PlazaTile", "PavingStones136", 0.42f, tint: new Color(1f, 0.80f, 0.66f), grime: 0.6f);
            Make("FloorTile", "Tiles040", 0.8f, tint: new Color(0.78f, 0.48f, 0.36f), gloss: 1.3f);
            Make("Concrete", "Concrete036", 0.25f, tint: new Color(0.95f, 0.93f, 0.90f), grime: 0.8f);
            Make("RoofFlat", "Concrete036", 0.3f, tint: new Color(0.75f, 0.70f, 0.66f), grime: 1f);
            Make("RoofZinc", "CorrugatedSteel005", 0.55f, tint: new Color(1.05f, 1.0f, 0.95f), grime: 0.9f, porous: 0.4f);
            Make("WarehouseRoof", "CorrugatedSteel005", 0.55f, tint: new Color(1.0f, 0.55f, 0.42f), grime: 1f, porous: 0.4f);
            Make("Sand", "Ground080", 0.30f, gloss: 0.3f, tint: new Color(1.12f, 1.05f, 0.92f), grime: 0.15f);
            Make("Grass", "Grass004", 0.45f, tint: new Color(1.05f, 1.05f, 0.8f), gloss: 0.15f, grime: 0.5f);
            Make("HillNear", "Grass004", 0.11f, tint: new Color(0.72f, 0.80f, 0.52f), gloss: 0.1f, grime: 0.9f);
            Make("RiverBank", "Ground048", 0.35f, tint: new Color(1.5f, 1.35f, 1.1f), gloss: 0.6f, grime: 0.4f);
            Make("BrickRed", "Bricks059", 0.55f, tint: new Color(1.0f, 0.78f, 0.72f), grime: 0.55f);
            Make("BrickDark", "Bricks097", 0.5f, tint: new Color(1.12f, 0.80f, 0.74f), grime: 0.5f);
            Make("BrickPale", "Bricks085", 0.5f, tint: new Color(1.15f, 1.02f, 0.92f), grime: 0.5f);
            Make("MotelWall", "PaintedPlaster017", 0.5f, 1.15f, grime: 0.35f);
            Make("StorePlaster", "PaintedPlaster017", 0.45f, 1.2f, grime: 0.8f);
            Make("RoofShingle", "RoofingTiles013A", 0.5f, tint: new Color(2.1f, 1.95f, 1.85f), grime: 0.6f, porous: 0.5f);
            foreach (var siding in new[] { "Cream", "Sage", "Blue", "Gray", "Rose" }) Make("WallSiding" + siding, "WoodSiding009", 0.72f, 1.15f, grime: 0.55f);
            Make("Wood", "Planks023A", 0.75f, tint: new Color(1.5f, 1.28f, 1.05f), grime: 0.4f);
            Make("DoorBrown", "Planks023A", 1.1f, tint: new Color(1.0f, 0.68f, 0.50f), grime: 0.4f);

            var glow = ArtLibrary.Simple("Glow", "Marea Baja/Glow");
            glow.SetColor("_Color", new Color(1f, 0.58f, 0.24f));
            glow.SetFloat("_Power", 1.9f);
            skins["LampGlass"] = glow;

            foreach (var renderer in level.GetComponentsInChildren<MeshRenderer>(true))
            {
                var material = renderer.sharedMaterial;
                if (material == null || !skins.TryGetValue(material.name, out var skin) || skin == null) continue;
                if (!renderer.gameObject.isStatic && material.name != "LampGlass") continue;
                renderer.sharedMaterials = renderer.sharedMaterials.Select(m => m != null && skins.TryGetValue(m.name, out var other) && other != null ? other : m).ToArray();
            }
            bag.Replace(skins);
        }

        /// <summary>Changes flat window boxes for framed glass with a room behind, and adds iron bars to some of them.</summary>
        static void DressWindows()
        {
            var glass = ArtLibrary.Simple("Window", "Marea Baja/Window");
            glass.SetFloat("_RoomLight", 0.85f);
            EditorUtility.SetDirty(glass);
            var trim = Mat("Trim", 0.95f, 0.91f, 0.82f);
            var iron = Mat("Iron", 0.07f, 0.07f, 0.075f, 0.4f);
            var dark = Mat("FrameDark", 0.10f, 0.13f, 0.13f, 0.35f);
            var names = new HashSet<string> { "Window", "BackWindow", "HighWindow", "ShopWindow", "SteelWindow", "StoreWindow" };
            var panes = level.GetComponentsInChildren<MeshRenderer>(true).Where(r => names.Contains(r.name) && r.gameObject.isStatic).ToArray();
            int count = 0;
            foreach (var pane in panes)
            {
                var target = pane.transform;
                bool modern = pane.name == "ShopWindow" || pane.name == "SteelWindow" || pane.name == "StoreWindow";
                var frame = modern ? dark : trim;
                var size = target.lossyScale;
                var thin = size.x < size.z ? target.right : target.forward;
                float width = Mathf.Max(size.x, size.z), height = size.y;
                var outside = Physics.CheckSphere(target.position + thin * 0.3f, 0.06f, ~0, QueryTriggerInteraction.Ignore) ? -thin : thin;
                outside = new Vector3(Mathf.Round(outside.x * 100f) / 100f, 0f, Mathf.Round(outside.z * 100f) / 100f).normalized;
                var turn = Quaternion.LookRotation(outside);
                var center = target.position;
                float seed = Mathf.Repeat(center.x * 0.137f + center.y * 0.291f + center.z * 0.417f, 1f);
                Vector3 At(float x, float y, float z) => center + turn * new Vector3(x, y, z);

                bag.Pane(glass, At(0f, 0f, 0.03f), outside, width, height, new Vector4(width, height, seed + 0.001f, pane.name == "StoreWindow" ? 1f : 0f));
                const float bar = 0.1f;
                for (int s = -1; s <= 1; s += 2)
                {
                    bag.Box(frame, At(s * (width * 0.5f + bar * 0.4f), 0f, 0.05f), new Vector3(bar, height + bar * 1.6f, 0.16f), turn);
                }
                bag.Box(frame, At(0f, height * 0.5f + bar * 0.4f, 0.05f), new Vector3(width, bar, 0.16f), turn);
                bag.Box(frame, At(0f, -height * 0.5f - bar * 0.3f, 0.09f), new Vector3(width + 0.36f, 0.08f, 0.26f), turn);
                bag.Box(frame, At(0f, 0f, 0.045f), new Vector3(0.045f, height, 0.05f), turn);
                if (pane.name == "SteelWindow")
                {
                    for (int s = -1; s <= 1; s += 2) bag.Box(frame, At(s * width * 0.25f, 0f, 0.045f), new Vector3(0.04f, height, 0.05f), turn);
                }
                if (pane.name != "ShopWindow" && pane.name != "StoreWindow") bag.Box(frame, At(0f, height * 0.18f, 0.045f), new Vector3(width, 0.04f, 0.05f), turn);

                if (!modern && center.y - (center.x < -47f ? TerraceHeight : 0f) < 2.7f && seed < 0.6f)
                {
                    int rods = Mathf.RoundToInt(width / 0.16f);
                    for (int i = 0; i <= rods; i++)
                    {
                        float x = -width * 0.5f + width * i / rods;
                        bag.Box(iron, At(x, 0f, 0.17f), new Vector3(0.018f, height + 0.08f, 0.018f), turn);
                    }
                    for (int s = -1; s <= 1; s++) bag.Box(iron, At(0f, s * height * 0.46f, 0.17f), new Vector3(width + 0.1f, 0.022f, 0.03f), turn);
                }
                if (!modern && pane.name == "Window" && center.x < RiverWest) Shutters(center, turn, width, height, seed, isLow: center.y - (center.x < -47f ? TerraceHeight : 0f) < 2.7f);
                count++;
                Object.DestroyImmediate(pane.gameObject);
            }
            foreach (var old in level.GetComponentsInChildren<MeshRenderer>(true).Where(r => r.name == "WindowFrame").ToArray()) Object.DestroyImmediate(old.gameObject);
            Debug.Log("DRESS windows " + count);
        }

        /// <summary>Corners, bands, door panels and gutters, so buildings stop looking like boxes.</summary>
        static void DressWalls()
        {
            var trim = Mat("Trim", 0.95f, 0.91f, 0.82f);
            var metal = Mat("Metal", 0.24f, 0.27f, 0.29f);
            var iron = Mat("Iron", 0.07f, 0.07f, 0.075f, 0.4f);
            var brass = Mat("GoodsYellow", 0.95f, 0.74f, 0.28f);
            foreach (var body in level.GetComponentsInChildren<MeshRenderer>(true).Where(r => r.gameObject.isStatic && r.name == "Body" && r.sharedMaterial != null))
            {
                string wall = body.sharedMaterial.name;
                if (!wall.StartsWith("Wall") && wall != "PoliceWall") continue;
                var box = body.transform;
                var size = box.lossyScale;
                if (size.x < 5f || size.z < 5f) continue;
                float bottom = box.position.y - size.y * 0.5f;
                Vector3 At(float x, float y, float z) => box.position + box.rotation * new Vector3(x, 0f, z) + Vector3.up * (bottom + y - box.position.y);
                for (int x = -1; x <= 1; x += 2)
                {
                    for (int z = -1; z <= 1; z += 2)
                    {
                        bag.Box(trim, At(x * size.x * 0.5f, size.y * 0.5f, z * size.z * 0.5f), new Vector3(0.34f, size.y, 0.34f), box.rotation);
                    }
                    bag.Tube(metal, new[] { At(x * (size.x * 0.5f - 0.35f), size.y, size.z * 0.5f + 0.1f), At(x * (size.x * 0.5f - 0.35f), 0.3f, size.z * 0.5f + 0.1f) }, 0.045f, 8);
                }
                bag.Box(trim, At(0f, size.y - 0.12f, 0f), new Vector3(size.x + 0.22f, 0.22f, size.z + 0.22f), box.rotation);
                bag.Box(trim, At(0f, size.y - 0.38f, 0f), new Vector3(size.x + 0.1f, 0.1f, size.z + 0.1f), box.rotation);
                if (size.y > 5.2f) bag.Box(trim, At(0f, 3.25f, 0f), new Vector3(size.x + 0.14f, 0.2f, size.z + 0.14f), box.rotation);
            }

            foreach (var door in level.GetComponentsInChildren<MeshRenderer>(true).Where(r => (r.name == "Door" && r.gameObject.isStatic) || r.name == "HomeDoor"))
            {
                var leaf = door.transform;
                var size = leaf.lossyScale;
                if (size.y > 2.5f) continue;
                var thin = size.x < size.z ? leaf.right : leaf.forward;
                float width = Mathf.Max(size.x, size.z);
                var outside = Physics.CheckSphere(leaf.position + thin * 0.35f, 0.06f, ~0, QueryTriggerInteraction.Ignore) ? -thin : thin;
                var turn = Quaternion.LookRotation(outside);
                float front = Mathf.Min(size.x, size.z) * 0.5f;
                Vector3 At(float x, float y, float z) => leaf.position + turn * new Vector3(x, y, front + z);
                var material = door.sharedMaterial;
                for (int s = -1; s <= 1; s += 2)
                {
                    bag.Box(material, At(s * width * 0.22f, 0.42f, 0.012f), new Vector3(width * 0.34f, 0.78f, 0.03f), turn, new Vector3(width * 0.34f, 0.78f, 0.03f));
                    bag.Box(material, At(s * width * 0.22f, -0.52f, 0.012f), new Vector3(width * 0.34f, 0.72f, 0.03f), turn);
                }
                bag.Box(brass, At(width * 0.41f, -0.05f, 0.03f), new Vector3(0.045f, 0.14f, 0.05f), turn);
                // A small roof over the entrance.
                bag.Box(iron, At(0f, size.y * 0.5f + 0.34f, 0.34f), new Vector3(width + 0.7f, 0.05f, 0.8f), turn * Quaternion.Euler(9f, 0f, 0f));
            }
        }

        static void DressRoads(Transform group)
        {
            var puddle = ArtLibrary.Simple("Puddle", "Marea Baja/Puddle");
            puddle.SetTexture("_Noise", ArtLibrary.Noise);
            puddle.SetFloat("_Amount", 0.13f);
            EditorUtility.SetDirty(puddle);
            var curb = Mat("Concrete", 0.56f, 0.56f, 0.54f);
            var paint = Mat("RoadPaint", 0.90f, 0.84f, 0.62f);
            var none = Quaternion.identity;

            var wet = new HashSet<string> { "Road", "Sidewalk", "Plaza", "Yard" };
            foreach (var ground in level.GetComponentsInChildren<MeshRenderer>(true).Where(r => wet.Contains(r.name)))
            {
                var bounds = ground.bounds;
                // Small tiles, so only the ones in view are drawn.
                int nx = Mathf.Max(1, Mathf.RoundToInt(bounds.size.x / 12f)), nz = Mathf.Max(1, Mathf.RoundToInt(bounds.size.z / 12f));
                float w = bounds.size.x / nx, d = bounds.size.z / nz;
                for (int x = 0; x < nx; x++)
                {
                    for (int z = 0; z < nz; z++)
                    {
                        bag.Pane(puddle, new Vector3(bounds.min.x + (x + 0.5f) * w, bounds.max.y + 0.014f, bounds.min.z + (z + 0.5f) * d), Vector3.up, w, d);
                    }
                }
            }

            for (int s = -1; s <= 1; s += 2)
            {
                bag.Box(curb, new Vector3(s * 4.06f, 0.07f, 13.25f), new Vector3(0.2f, 0.2f, 73.5f), none);
                bag.Box(paint, new Vector3(s * 3.45f, 0.004f, 13f), new Vector3(0.1f, 0.006f, 71f), none);
                bag.Box(curb, new Vector3(s * 32.44f, 0.07f, 7.6f), new Vector3(0.2f, 0.2f, 57.3f), none);
                bag.Box(curb, new Vector3(s * 39.56f, 0.07f, s < 0 ? 2.9f : 6.4f), new Vector3(0.2f, 0.2f, s < 0 ? 66.8f : 59.8f), none);
                bag.Box(curb, new Vector3(s * 18.3f, 0.07f, -23.44f), new Vector3(28.4f, 0.2f, 0.2f), none);
            }
            foreach (var (center, size) in curbs) bag.Box(curb, center, size, none);
            bag.Box(curb, new Vector3(0f, 0.07f, -30.56f), new Vector3(79f, 0.2f, 0.2f), none);
            foreach (var (center, alongX) in Crosswalks)
            {
                for (int i = 0; i < 8; i++)
                {
                    float at = -3.15f + i * 0.9f;
                    bag.Box(paint, center + (alongX ? new Vector3(at, 0.005f, 0f) : new Vector3(0f, 0.005f, at)), alongX ? new Vector3(0.5f, 0.007f, 2.4f) : new Vector3(2.4f, 0.007f, 0.5f), none);
                }
            }
        }

        static readonly List<(Vector3 position, float size, bool isPalm)> plants = new List<(Vector3, float, bool)>();

        static void Plant(Transform parent, Vector3 position, float size, bool isPalm)
        {
            var trunk = new GameObject(isPalm ? "Palm" : "Tree").AddComponent<BoxCollider>();
            trunk.transform.SetParent(parent);
            trunk.transform.position = position + Vector3.up;
            trunk.size = new Vector3(0.36f, 2f, 0.36f) * size;
            plants.Add((position, size, isPalm));
        }

        static Material Leaves(string name, Color color, Color tips, float wind)
        {
            var material = ArtLibrary.Simple(name, "Marea Baja/Foliage");
            material.SetColor("_BaseColor", color);
            material.SetColor("_TipColor", tips);
            material.SetFloat("_Wind", wind);
            EditorUtility.SetDirty(material);
            return material;
        }

        static void DressPlants()
        {
            var random = new System.Random(5);
            float Range(float from, float to) => from + (float)random.NextDouble() * (to - from);
            var bark = Mat("PalmTrunk", 0.58f, 0.44f, 0.30f);
            var palmLeaf = Leaves("PalmLeaves", new Color(0.13f, 0.30f, 0.10f), new Color(0.40f, 0.56f, 0.18f), 0.5f);
            hillLeaf = Leaves("HillLeaves", new Color(0.10f, 0.24f, 0.08f), new Color(0.34f, 0.50f, 0.17f), 0.3f);
            var treeLeaf = Leaves("TreeLeaves", new Color(0.10f, 0.24f, 0.08f), new Color(0.34f, 0.50f, 0.17f), 0.3f);
            var grass = Leaves("GrassBlade", new Color(0.15f, 0.27f, 0.08f), new Color(0.48f, 0.58f, 0.22f), 0.35f);

            foreach (var (position, size, isPalm) in plants)
            {
                float lean = Range(0.35f, 0.9f), direction = Range(0f, 360f);
                var tilt = Quaternion.Euler(0f, direction, 0f) * Vector3.forward * lean;
                if (isPalm)
                {
                    const int rings = 15;
                    float tall = Range(4.9f, 6.2f);
                    var path = new List<Vector3>();
                    for (int i = 0; i <= rings; i++)
                    {
                        float t = i / (float)rings;
                        path.Add(position + tilt * (t * t) + Vector3.up * (tall * t - 0.1f));
                    }
                    bag.Tube(bark, path, 0.19f, 9, 0.11f);
                    // Old leaf scars around the trunk.
                    for (int i = 1; i < rings; i++) bag.Tube(bark, new[] { path[i], path[i] + Vector3.up * 0.06f }, Mathf.Lerp(0.215f, 0.13f, i / (float)rings), 9);
                    var top = path[rings];
                    for (int i = 0; i < 4; i++) bag.Tube(Mat("DoorBrown", 0.40f, 0.26f, 0.20f), new[] { top + Quaternion.Euler(0f, i * 90f + 20f, 0f) * new Vector3(0.14f, -0.22f, 0f), top + Quaternion.Euler(0f, i * 90f + 20f, 0f) * new Vector3(0.17f, -0.02f, 0f) }, 0.1f, 7, 0.07f);

                    const int fronds = 13;
                    for (int f = 0; f < fronds; f++)
                    {
                        float yaw = f * 137.5f + Range(-8f, 8f), rise = Mathf.Lerp(62f, -8f, f / (float)(fronds - 1)), length = Range(2.3f, 2.9f);
                        var heading = Quaternion.Euler(0f, yaw, 0f);
                        var point = top;
                        const int pieces = 9;
                        for (int i = 0; i < pieces; i++)
                        {
                            float t = i / (float)pieces;
                            var along = heading * Quaternion.Euler(-(rise - t * t * 78f), 0f, 0f) * Vector3.forward;
                            var across = heading * Vector3.right;
                            var above = Vector3.Cross(along, across).normalized;
                            if (above.y < 0f) above = -above;
                            var next = point + along * (length / pieces);
                            bag.Leaf(palmLeaf, point, next, across, 0.05f, above, t * t, (t + 0.11f) * (t + 0.11f), 0.4f, 0.8f);
                            float reach = 0.72f * Mathf.Sin(Mathf.PI * Mathf.Clamp01(t * 0.9f + 0.14f));
                            for (int k = 0; k < 2; k++)
                            {
                                var from = Vector3.Lerp(point, next, k * 0.5f);
                                for (int s = -1; s <= 1; s += 2)
                                {
                                    var out1 = (across * s * 0.9f + along * 0.62f - above * (0.20f + t * 0.45f)).normalized;
                                    bag.Leaf(palmLeaf, from, from + out1 * reach, along, 0.085f, above + across * s * 0.3f, t * t, t * t + 0.25f, Range(0.25f, 0.95f));
                                }
                            }
                            point = next;
                        }
                    }
                }
                else
                {
                    float tall = 2.1f * size;
                    bag.Tube(bark, new[] { position - Vector3.up * 0.1f, position + tilt * 0.1f + Vector3.up * tall * 0.55f, position + tilt * 0.2f + Vector3.up * tall }, 0.2f * size, 8, 0.13f * size);
                    var crown = position + tilt * 0.2f + Vector3.up * tall;
                    for (int b = 0; b < 7; b++)
                    {
                        var heading = Quaternion.Euler(0f, b * 51f + direction, 0f) * Vector3.forward;
                        var center = crown + (b == 6 ? Vector3.up * 1.5f : heading * Range(0.7f, 1.15f) + Vector3.up * Range(0.35f, 1.1f)) * size;
                        bag.Tube(bark, new[] { crown - Vector3.up * 0.1f, Vector3.Lerp(crown, center, 0.9f) }, 0.07f * size, 5, 0.03f * size);
                        float radius = Range(0.8f, 1.05f) * size;
                        for (int i = 0; i < 95; i++)
                        {
                            float height = Range(-0.75f, 1f), angle = Range(0f, Mathf.PI * 2f), flat = Mathf.Sqrt(1f - height * height);
                            var normal = new Vector3(Mathf.Cos(angle) * flat, height, Mathf.Sin(angle) * flat);
                            var root = center + Vector3.Scale(normal, new Vector3(radius, radius * 0.72f, radius)) * Range(0.72f, 1f);
                            var side = Vector3.Cross(normal, new Vector3(Range(-1f, 1f), Range(-1f, 1f), Range(-1f, 1f)));
                            if (side.sqrMagnitude < 0.01f) side = Vector3.right;
                            var tip = root + (normal * 0.35f + Vector3.Cross(side.normalized, normal) * 0.8f + Vector3.down * 0.25f) * Range(0.26f, 0.42f) * size;
                            bag.Leaf(treeLeaf, root, tip, side, Range(0.17f, 0.27f) * size, normal + Vector3.up * 0.25f, 0.25f, 0.4f, Mathf.Clamp01(0.35f + height * 0.35f + Range(-0.2f, 0.3f)), 0.35f);
                        }
                    }
                }
            }
            plants.Clear();

            // Jungle on the hills: few big leaves, because nobody gets close.
            for (int i = 0; i < 430; i++)
            {
                float x = Range(-170f, 140f), z = Range(-165f, 46f), ground = HillHeight(x, z);
                if (ground < 1.2f) continue;
                float spread = Range(1.8f, 3.6f);
                var center = new Vector3(x, ground + spread * 0.3f, z);
                for (int k = 0; k < 28; k++)
                {
                    float height = Range(-0.5f, 1f), angle = Range(0f, Mathf.PI * 2f), flat = Mathf.Sqrt(1f - height * height);
                    var normal = new Vector3(Mathf.Cos(angle) * flat, height, Mathf.Sin(angle) * flat);
                    var side = Vector3.Cross(normal, new Vector3(Range(-1f, 1f), Range(-1f, 1f), Range(-1f, 1f)));
                    if (side.sqrMagnitude < 0.01f) side = Vector3.right;
                    var root = center + Vector3.Scale(normal, new Vector3(spread, spread * 0.8f, spread)) * 0.85f;
                    bag.Leaf(hillLeaf, root, root + (normal * 0.3f + Vector3.Cross(side.normalized, normal) * 0.9f) * Range(1f, 1.7f), side, Range(1f, 1.6f), normal + Vector3.up * 0.3f, 0.1f, 0.25f, Mathf.Clamp01(0.3f + height * 0.4f + Range(-0.15f, 0.25f)), 0.4f);
                }
            }

            // Pines on the hills of Ladrillal
            var needles = Mat("PineNeedles", 0.13f, 0.23f, 0.12f, 0.05f);
            for (int i = 0; i < 1500; i++)
            {
                float x = Range(66f, 345f), z = Range(-170f, 46f), ground = HillHeight(x, z);
                if (ground < 0.9f || RiverDistance(x, z) < 17f || Range(0f, 1f) > Mathf.PerlinNoise(x * 0.045f, z * 0.045f) * 1.7f - 0.2f) continue;
                float tall = Range(5f, 9.5f);
                var foot = new Vector3(x, ground - 0.3f, z);
                for (int k = 0; k < 3; k++)
                {
                    float low = 0.14f + k * 0.25f;
                    bag.Tube(needles, new[] { foot + Vector3.up * tall * low, foot + Vector3.up * tall * (low + 0.38f) }, tall * (0.23f - k * 0.055f), 6, 0.03f);
                }
                bag.Tube(bark, new[] { foot, foot + Vector3.up * tall * 0.25f }, 0.16f, 5);
            }
            // Bushes and rocks on the river banks
            for (int i = 0; i < 190; i++)
            {
                float z = Range(-64f, 40f), side = Range(0f, 1f) < 0.5f ? -1f : 1f, x = RiverAt(z) + side * Range(9.5f, 15.5f);
                if (x < 61f || x > 103f || Mathf.Abs(z + 27f) < 8.5f) continue;
                var spot = new Vector3(x, HillHeight(x, z), z);
                if (i % 3 == 0)
                {
                    bag.Box(Mat("Plinth", 0.45f, 0.42f, 0.40f), spot, new Vector3(Range(0.5f, 1.5f), Range(0.4f, 0.9f), Range(0.5f, 1.3f)), Quaternion.Euler(Range(-20f, 20f), Range(0f, 360f), Range(-20f, 20f)), new Vector3(0.45f, 1f, 0.45f));
                    continue;
                }
                for (int k = 0; k < 16; k++)
                {
                    float angle = Range(0f, 360f);
                    var lean = Quaternion.Euler(0f, angle, 0f) * Vector3.forward;
                    bag.Leaf(grass, spot, spot + lean * Range(0.2f, 0.7f) + Vector3.up * Range(0.7f, 1.5f), Quaternion.Euler(0f, angle + 90f, 0f) * Vector3.forward, 0.09f, Vector3.up + lean * 0.5f, 0f, 0.3f, Range(0.1f, 0.9f), 0.05f);
                }
            }

            void Tuft(Vector3 root, float height, int blades)
            {
                for (int i = 0; i < blades; i++)
                {
                    float yaw = Range(0f, 360f);
                    var side = Quaternion.Euler(0f, yaw, 0f) * Vector3.right;
                    var bend = Quaternion.Euler(0f, yaw + 90f, 0f) * Vector3.right * Range(0.1f, 0.6f);
                    var foot = root + new Vector3(Range(-0.09f, 0.09f), 0f, Range(-0.09f, 0.09f));
                    bag.Leaf(grass, foot, foot + (Vector3.up + bend) * height * Range(0.6f, 1.1f), side, 0.05f, Vector3.up + bend * 0.5f, 0f, 0.12f, Range(0.2f, 1f), 0.1f);
                }
            }
            foreach (var lawn in level.GetComponentsInChildren<MeshRenderer>(true).Where(r => r.name == "Grass" || r.name == "Lawn").ToArray())
            {
                var bounds = lawn.bounds;
                int count = Mathf.RoundToInt(bounds.size.x * bounds.size.z * (lawn.name == "Lawn" ? 1.5f : 3.4f));
                for (int i = 0; i < count; i++)
                {
                    var spot = new Vector3(Range(bounds.min.x, bounds.max.x), bounds.max.y + 0.6f, Range(bounds.min.z, bounds.max.z));
                    if (Physics.CheckSphere(spot, 0.15f, ~0, QueryTriggerInteraction.Ignore)) continue;
                    if (Physics.Raycast(spot, Vector3.down, out var below, 1f) && below.point.y > bounds.max.y + 0.01f) continue;
                    Tuft(spot - Vector3.up * 0.6f, Range(0.14f, 0.30f), 6);
                }
            }
            // Weeds where walls meet the ground.
            foreach (var wall in level.GetComponentsInChildren<MeshRenderer>(true).Where(r => r.name == "Plinth" && r.gameObject.isStatic).ToArray())
            {
                var bounds = wall.bounds;
                float around = 2f * (bounds.size.x + bounds.size.z);
                for (int i = 0; i < around * 0.9f; i++)
                {
                    float at = Range(0f, around);
                    Vector3 spot;
                    if (at < bounds.size.x * 2f) spot = new Vector3(bounds.min.x + at % bounds.size.x, 0f, at < bounds.size.x ? bounds.min.z - 0.05f : bounds.max.z + 0.05f);
                    else spot = new Vector3(at < bounds.size.x * 2f + bounds.size.z ? bounds.min.x - 0.05f : bounds.max.x + 0.05f, 0f, bounds.min.z + (at - bounds.size.x * 2f) % bounds.size.z);
                    if (!Physics.Raycast(new Vector3(spot.x, bounds.max.y + 0.2f, spot.z), Vector3.down, out var hit, 3f) || hit.normal.y < 0.9f) continue;
                    Tuft(hit.point, Range(0.08f, 0.24f), 5);
                }
            }
        }

        static void DressSea()
        {
            var water = ArtLibrary.Simple("Water", "Marea Baja/Water");
            water.SetTexture("_Noise", ArtLibrary.Noise);
            EditorUtility.SetDirty(water);
            foreach (var sea in level.GetComponentsInChildren<MeshRenderer>(true).Where(r => r.name == "Sea").ToArray())
            {
                var bounds = sea.bounds;
                sea.enabled = false;
                for (float x = bounds.min.x; x < bounds.max.x; x += 50f)
                {
                    bag.Pane(water, new Vector3(x + 25f, bounds.max.y, bounds.center.z), Vector3.up, 50f, bounds.size.z);
                }
            }
            var river = ArtLibrary.Simple("River", "Marea Baja/Water");
            river.SetTexture("_Noise", ArtLibrary.Noise);
            river.SetColor("_Shallow", new Color(0.16f, 0.42f, 0.38f));
            river.SetColor("_Deep", new Color(0.03f, 0.15f, 0.18f));
            river.SetFloat("_Foam", 0.15f);
            EditorUtility.SetDirty(river);
            for (float z = -188f; z < 50f; z += 17f) bag.Pane(river, new Vector3(81.5f, -0.4f, z + 8.5f), Vector3.up, 46f, 17f);
            // The beach goes down into the water, and the bottom gets darker.
            var sand = Mat("Sand", 0.86f, 0.77f, 0.58f);
            bag.Box(sand, new Vector3((RiverWest - 95f) * 0.5f, -1.07f, 55.6f), new Vector3(RiverWest + 95f, 0.3f, 11.4f), Quaternion.Euler(9.6f, 0f, 0f));
            bag.Box(sand, new Vector3((RiverEast + 250f) * 0.5f, -1.07f, 55.6f), new Vector3(250f - RiverEast, 0.3f, 11.4f), Quaternion.Euler(9.6f, 0f, 0f));
            bag.Box(sand, new Vector3(75f, -4.5f, 110f), new Vector3(450f, 0.3f, 110f), Quaternion.identity);
        }

        static void LightCone(Transform lamp, float scale)
        {
            var cone = new GameObject("Cone").transform;
            cone.SetParent(lamp, false);
            cone.rotation = Quaternion.identity;
            cone.localScale = Vector3.one * scale;
            cone.gameObject.AddComponent<MeshFilter>().sharedMesh = ConeMesh();
            var renderer = cone.gameObject.AddComponent<MeshRenderer>();
            var air = ArtLibrary.Simple("LightCone", "Marea Baja/Light Cone");
            air.SetFloat("_Strength", 0.46f);
            renderer.sharedMaterial = air;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;
        }

        /// <summary>The space that the light shader fills: four meters down and four to every side.</summary>
        static Mesh ConeMesh()
        {
            const string path = Root + "/Scenes/LightCone.asset";
            var mesh = AssetDatabase.LoadAssetAtPath<Mesh>(path);
            if (mesh != null) return mesh;
            const int sides = 14;
            var points = new List<Vector3> { Vector3.up * 0.05f, Vector3.down * 4f };
            var triangles = new List<int>();
            for (int i = 0; i < sides; i++)
            {
                float angle = i * Mathf.PI * 2f / sides;
                var direction = new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle));
                points.Add(direction * 0.35f + Vector3.up * 0.05f);
                points.Add(direction * 3.7f + Vector3.down * 4f);
            }
            for (int i = 0; i < sides; i++)
            {
                int a = 2 + i * 2, b = a + 1, c = 2 + (i + 1) % sides * 2, d = c + 1;
                triangles.AddRange(new[] { a, c, b, c, d, b, 0, c, a, 1, b, d });
            }
            mesh = new Mesh { name = "LightCone" };
            mesh.SetVertices(points);
            mesh.SetTriangles(triangles, 0);
            mesh.RecalculateBounds();
            AssetDatabase.CreateAsset(mesh, path);
            return mesh;
        }

        static void BuildCamera(GameObject player)
        {
            const string path = Root + "/Settings/TownLook.asset";
            AssetDatabase.DeleteAsset(path);
            var profile = ScriptableObject.CreateInstance<VolumeProfile>();
            AssetDatabase.CreateAsset(profile, path);
            T Add<T>() where T : VolumeComponent
            {
                var effect = profile.Add<T>(true);
                effect.name = typeof(T).Name;
                AssetDatabase.AddObjectToAsset(effect, profile);
                return effect;
            }
            Add<Tonemapping>().mode.value = TonemappingMode.ACES;
            var bloom = Add<Bloom>();
            bloom.threshold.value = 1.05f;
            bloom.intensity.value = 0.75f;
            bloom.scatter.value = 0.66f;
            bloom.highQualityFiltering.value = false;
            var color = Add<ColorAdjustments>();
            color.postExposure.value = 0.55f;
            color.contrast.value = 2f;
            color.saturation.value = 6f;
            var vignette = Add<Vignette>();
            vignette.intensity.value = 0.26f;
            vignette.smoothness.value = 0.45f;
            EditorUtility.SetDirty(profile);

            var volume = new GameObject("Look").AddComponent<Volume>();
            volume.isGlobal = true;
            volume.sharedProfile = profile;

            var probe = new GameObject("Sky Reflection").AddComponent<ReflectionProbe>();
            SkyReflection.Configure(probe);
            probe.gameObject.AddComponent<SkyReflection>();

            player.GetComponentInChildren<Camera>().gameObject.AddComponent<DetailDistance>();
            var data = player.GetComponentInChildren<Camera>().GetUniversalAdditionalCameraData();
            data.renderPostProcessing = true;
            data.antialiasing = AntialiasingMode.FastApproximateAntialiasing;
            data.dithering = true;
            EditorUtility.SetDirty(data);
        }
    }
}
