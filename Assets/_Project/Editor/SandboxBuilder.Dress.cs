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

            void Prop(string model, Vector3 position, float yaw, float scale = 1f, bool solid = true, System.Predicate<string> part = null, string skin = null)
            {
                var prop = ArtLibrary.Spawn(model, group, position, yaw, scale, part, skin);
                if (!solid) return;
                var bounds = ArtLibrary.BoundsOf(prop);
                var body = prop.AddComponent<BoxCollider>();
                body.center = prop.transform.InverseTransformPoint(bounds.center);
                var size = Quaternion.Inverse(prop.transform.rotation) * bounds.size;
                body.size = new Vector3(Mathf.Abs(size.x), Mathf.Abs(size.y), Mathf.Abs(size.z)) / scale;
            }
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
            foreach (var spot in new[] { new Vector3(1.6f, 0.004f, 6f), new Vector3(-1.5f, 0.004f, 21f), new Vector3(1.4f, 0.004f, -14f) }) Prop("water_manhole_cover", spot, spot.z * 31f, solid: false);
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

        static void BuildCables()
        {
            var rubber = Mat("HairBlack", 0.12f, 0.10f, 0.10f);
            void Hang(Vector3 from, Vector3 to, float sag, float radius = 0.014f)
            {
                const int pieces = 14;
                var path = new Vector3[pieces + 1];
                for (int i = 0; i <= pieces; i++)
                {
                    float t = i / (float)pieces;
                    path[i] = Vector3.Lerp(from, to, t) + Vector3.down * (sag * 4f * t * (1f - t));
                }
                bag.Tube(rubber, path, radius, 4);
            }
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
            foreach (var pole in poles)
            {
                Hang(pole + Vector3.up * 5.9f, new Vector3(6.5f, 3.9f, pole.z + 2.5f), 0.5f, 0.011f);
                Hang(pole + Vector3.up * 5.7f, new Vector3(-6.5f, 3.8f, pole.z + 1.8f), 0.12f, 0.011f);
                Hang(pole + Vector3.up * 5.8f, new Vector3(6.5f, 3.8f, pole.z - 3f), 0.6f, 0.011f);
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
                light.color = Color.Lerp(letters, frame, 0.3f);
                light.range = 7f;
                light.intensity = 9f;
                light.gameObject.SetActive(false);
                lamps.Add(light);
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

        static void DressTown()
        {
            var group = Group("Details");
            Physics.SyncTransforms();
            foreach (var (position, yaw, paint, taxi) in pendingCars) DrawCar(position, yaw, paint, taxi);
            pendingCars.Clear();

            DressWindows();
            DressWalls();
            DressRoads(group);
            SwapMaterials();
            var noShadow = new HashSet<string> { "Window", "Puddle" };
            bag.Build(group, Root + "/Scenes/TownMesh-Sandbox.asset", material => !noShadow.Contains(material.name) && !material.name.StartsWith("Neon"));
        }

        static void SwapMaterials()
        {
            var skins = new Dictionary<string, Material>();
            Material Make(string name, string texture, float scale, float light = 1f, float gloss = 1f, float grime = 0.6f, float porous = 1f, Color? tint = null)
            {
                var original = AssetDatabase.LoadAssetAtPath<Material>(Root + "/Materials/" + name + ".mat");
                if (original == null) return null;
                return skins[name] = ArtLibrary.Surface(name, texture, (tint ?? original.GetColor("_BaseColor")) * light, scale, gloss, grime, 1f, porous);
            }
            foreach (var wall in new[] { "WallCoral", "WallLilac", "PoliceWall", "WallSand" }) Make(wall, "PaintedPlaster015", 0.34f, 1.12f, grime: 0.8f);
            foreach (var wall in new[] { "WallYellow", "WallBlue" }) Make(wall, "PaintedPlaster014", 0.30f, 1.15f, grime: 0.7f);
            foreach (var wall in new[] { "WallMint", "ChurchWhite" }) Make(wall, "PaintedPlaster017", 0.40f, 1.05f, grime: 0.75f);
            Make("Trim", "PaintedPlaster017", 0.6f, 0.9f, grime: 0.6f);
            Make("Plinth", "Bricks075A", 0.55f, tint: Color.white, grime: 0.6f);
            Make("Asphalt", "Asphalt025C", 0.42f, tint: new Color(1.35f, 1.32f, 1.28f), grime: 0.45f);
            Make("Sidewalk", "Concrete031", 0.38f, tint: new Color(1.30f, 1.22f, 1.10f), grime: 0.8f);
            Make("PlazaTile", "PavingStones136", 0.42f, tint: new Color(1f, 0.80f, 0.66f), grime: 0.6f);
            Make("FloorTile", "Tiles040", 0.8f, tint: new Color(0.78f, 0.48f, 0.36f), gloss: 1.3f);
            Make("Concrete", "Concrete036", 0.25f, tint: new Color(0.95f, 0.93f, 0.90f), grime: 0.8f);
            Make("RoofFlat", "Concrete036", 0.3f, tint: new Color(0.75f, 0.70f, 0.66f), grime: 1f);
            Make("RoofZinc", "CorrugatedSteel005", 0.55f, tint: new Color(1.05f, 1.0f, 0.95f), grime: 0.9f, porous: 0.4f);
            Make("WarehouseRoof", "CorrugatedSteel005", 0.55f, tint: new Color(1.0f, 0.55f, 0.42f), grime: 1f, porous: 0.4f);
            Make("Sand", "Ground080", 0.30f, tint: new Color(1.12f, 1.05f, 0.92f), grime: 0.15f);
            Make("Grass", "Grass004", 0.45f, tint: new Color(1.15f, 1.15f, 0.95f), grime: 0.3f);
            Make("Wood", "Planks023A", 0.75f, tint: new Color(1.5f, 1.28f, 1.05f), grime: 0.4f);
            Make("DoorBrown", "Planks023A", 1.1f, tint: new Color(1.0f, 0.68f, 0.50f), grime: 0.4f);

            var glow = ArtLibrary.Simple("Glow", "Marea Baja/Glow");
            glow.SetColor("_Color", new Color(1f, 0.74f, 0.44f));
            skins["LampGlass"] = glow;

            foreach (var renderer in level.GetComponentsInChildren<MeshRenderer>(true))
            {
                var material = renderer.sharedMaterial;
                if (material == null || !skins.TryGetValue(material.name, out var skin) || skin == null) continue;
                if (!renderer.gameObject.isStatic && material.name != "LampGlass") continue;
                renderer.sharedMaterial = skin;
            }
            bag.Replace(skins);
        }

        /// <summary>Changes flat window boxes for framed glass with a room behind, and adds iron bars to some of them.</summary>
        static void DressWindows()
        {
            var glass = ArtLibrary.Simple("Window", "Marea Baja/Window");
            var frame = Mat("Trim", 0.95f, 0.91f, 0.82f);
            var iron = Mat("Iron", 0.07f, 0.07f, 0.075f, 0.4f);
            var names = new HashSet<string> { "Window", "BackWindow", "HighWindow" };
            var panes = level.GetComponentsInChildren<MeshRenderer>(true).Where(r => names.Contains(r.name) && r.gameObject.isStatic).ToArray();
            int count = 0;
            foreach (var pane in panes)
            {
                var target = pane.transform;
                var size = target.lossyScale;
                var thin = size.x < size.z ? target.right : target.forward;
                float width = Mathf.Max(size.x, size.z), height = size.y;
                var outside = Physics.CheckSphere(target.position + thin * 0.3f, 0.06f, ~0, QueryTriggerInteraction.Ignore) ? -thin : thin;
                outside = new Vector3(Mathf.Round(outside.x * 100f) / 100f, 0f, Mathf.Round(outside.z * 100f) / 100f).normalized;
                var turn = Quaternion.LookRotation(outside);
                var center = target.position;
                float seed = Mathf.Repeat(center.x * 0.137f + center.y * 0.291f + center.z * 0.417f, 1f);
                Vector3 At(float x, float y, float z) => center + turn * new Vector3(x, y, z);

                bag.Pane(glass, At(0f, 0f, 0.03f), outside, width, height, new Vector4(width, height, seed + 0.001f, 0f));
                const float bar = 0.1f;
                for (int s = -1; s <= 1; s += 2)
                {
                    bag.Box(frame, At(s * (width * 0.5f + bar * 0.4f), 0f, 0.05f), new Vector3(bar, height + bar * 1.6f, 0.16f), turn);
                }
                bag.Box(frame, At(0f, height * 0.5f + bar * 0.4f, 0.05f), new Vector3(width, bar, 0.16f), turn);
                bag.Box(frame, At(0f, -height * 0.5f - bar * 0.3f, 0.09f), new Vector3(width + 0.36f, 0.08f, 0.26f), turn);
                bag.Box(frame, At(0f, 0f, 0.045f), new Vector3(0.045f, height, 0.05f), turn);
                bag.Box(frame, At(0f, height * 0.18f, 0.045f), new Vector3(width, 0.04f, 0.05f), turn);

                if (center.y - (center.x < -47f ? TerraceHeight : 0f) < 2.7f && seed < 0.6f)
                {
                    int rods = Mathf.RoundToInt(width / 0.16f);
                    for (int i = 0; i <= rods; i++)
                    {
                        float x = -width * 0.5f + width * i / rods;
                        bag.Box(iron, At(x, 0f, 0.17f), new Vector3(0.018f, height + 0.08f, 0.018f), turn);
                    }
                    for (int s = -1; s <= 1; s++) bag.Box(iron, At(0f, s * height * 0.46f, 0.17f), new Vector3(width + 0.1f, 0.022f, 0.03f), turn);
                }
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
                bag.Box(curb, new Vector3(s * 39.56f, 0.07f, 2.9f), new Vector3(0.2f, 0.2f, 66.8f), none);
                bag.Box(curb, new Vector3(s * 18.3f, 0.07f, -23.44f), new Vector3(28.4f, 0.2f, 0.2f), none);
            }
            bag.Box(curb, new Vector3(0f, 0.07f, -30.56f), new Vector3(79f, 0.2f, 0.2f), none);
            for (int i = 0; i < 8; i++) bag.Box(paint, new Vector3(-3.15f + i * 0.9f, 0.005f, -20.6f), new Vector3(0.5f, 0.007f, 2.4f), none);
            for (int i = 0; i < 8; i++) bag.Box(paint, new Vector3(-3.15f + i * 0.9f, 0.005f, 35f), new Vector3(0.5f, 0.007f, 2.4f), none);
        }

        static void LightCone(Transform lamp, float scale)
        {
            var cone = new GameObject("Cone").transform;
            cone.SetParent(lamp, false);
            cone.rotation = Quaternion.identity;
            cone.localScale = Vector3.one * scale;
            cone.gameObject.AddComponent<MeshFilter>().sharedMesh = ConeMesh();
            var renderer = cone.gameObject.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = ArtLibrary.Simple("LightCone", "Marea Baja/Light Cone");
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
            color.contrast.value = 8f;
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

            var data = player.GetComponentInChildren<Camera>().GetUniversalAdditionalCameraData();
            data.renderPostProcessing = true;
            data.antialiasing = AntialiasingMode.FastApproximateAntialiasing;
            data.dithering = true;
            EditorUtility.SetDirty(data);
        }
    }
}
