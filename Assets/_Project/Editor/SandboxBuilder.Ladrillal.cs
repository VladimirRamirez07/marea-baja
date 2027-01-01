using System.Collections.Generic;
using MareaBaja.Core;
using MareaBaja.Gameplay;
using UnityEditor;
using UnityEngine;

namespace MareaBaja.EditorTools
{
    /// <summary>The second town: a brick downtown, warehouses, a motel and wooden houses on the other side of the river.</summary>
    public static partial class SandboxBuilder
    {
        const float RiverWest = 62f;
        const float RiverEast = 102f;
        const float TownEast = 232f;
        const float Walk = 2.5f;

        static readonly List<(Vector3 center, Vector3 size)> curbs = new List<(Vector3, Vector3)>();

        /// <summary>A place to build on: x goes along the front, z comes out of the front and y goes up.</summary>
        readonly struct Site
        {
            readonly Transform root;
            readonly Vector3 origin;
            public readonly Quaternion Turn;

            public Site(Transform parent, string name, Vector3 front, float yaw)
            {
                root = new GameObject(name).transform;
                root.SetParent(parent);
                origin = front;
                Turn = Quaternion.Euler(0f, yaw, 0f);
            }

            public Transform Root => root;
            public Vector3 At(float x, float y, float z) => origin + Turn * new Vector3(x, y, z);
            public Vector3 Facing(float x, float y, float z) => Turn * new Vector3(x, y, z);

            public GameObject Solid(string name, float x, float y, float z, float w, float h, float d, Material material, bool solid = true)
            {
                var box = Box(name, root, At(x, y, z), new Vector3(w, h, d), material, solid);
                box.transform.rotation = Turn;
                return box;
            }

            public void Detail(Material material, float x, float y, float z, float w, float h, float d, float pitch = 0f, float roll = 0f) =>
                bag.Box(material, At(x, y, z), new Vector3(w, h, d), Turn * Quaternion.Euler(pitch, 0f, roll));

            public void Beam(Material material, Vector3 from, Vector3 to, float width) => SandboxBuilder.Beam(material, At(from.x, from.y, from.z), At(to.x, to.y, to.z), width);

            /// <summary>Glass is placed as a box first. The dressing step turns it into a framed window.</summary>
            public void Window(string name, float x, float y, float z, float w, float h) => Solid(name, x, y, z, w, h, 0.1f, Mat("Glass", 0.20f, 0.32f, 0.38f, 0.8f), solid: false);
        }

        static void Beam(Material material, Vector3 from, Vector3 to, float width) =>
            bag.Box(material, (from + to) * 0.5f, new Vector3(width, width, Vector3.Distance(from, to)), Quaternion.LookRotation(to - from));

        static void BuildLadrillal(Goods goods)
        {
            curbs.Clear();
            BuildBrickStreets();
            BuildBridge();
            BuildDowntown(goods);
            BuildWarehouseYard(goods);
            BuildMotel();
            BuildCottages();
            BuildGrowRoom(goods);
        }

        // Streets

        static void BuildBrickStreets()
        {
            var group = Group("Ladrillal Streets");
            var asphalt = Mat("Asphalt", 0.27f, 0.28f, 0.30f);
            var walk = Mat("Sidewalk", 0.66f, 0.63f, 0.58f);
            var paint = Mat("RoadPaint", 0.90f, 0.84f, 0.62f);
            var concrete = Mat("Concrete", 0.56f, 0.56f, 0.54f);
            var metal = Mat("Metal", 0.24f, 0.27f, 0.29f);
            var wood = Mat("Wood", 0.52f, 0.37f, 0.25f);

            Box("Ground", group, new Vector3((RiverEast + TownEast) * 0.5f + 1f, -0.56f, -12f), new Vector3(TownEast - RiverEast + 2f, 1f, 101f), concrete);
            Box("Sand", group, new Vector3(171f, -0.55f, 44.6f), new Vector3(138f, 1f, 12.8f), Mat("Sand", 0.86f, 0.77f, 0.58f));

            void Across(float from, float to, float z)
            {
                Box("Road", group, new Vector3((from + to) * 0.5f, -0.25f, z), new Vector3(to - from, 0.5f, 7f), asphalt);
                for (float x = from + 2f; x < to - 1f; x += 5f) bag.Box(paint, new Vector3(x + 1f, 0.004f, z), new Vector3(2f, 0.006f, 0.15f), Quaternion.identity);
            }
            void Along(float x, float from, float to)
            {
                Box("Road", group, new Vector3(x, -0.25f, (from + to) * 0.5f), new Vector3(7f, 0.5f, to - from), asphalt);
                for (float z = from + 2f; z < to - 1f; z += 5f) bag.Box(paint, new Vector3(x, 0.004f, z + 1f), new Vector3(0.15f, 0.006f, 2f), Quaternion.identity);
            }
            Across(39.5f, RiverWest, -27f);
            Across(RiverEast, TownEast, -27f);
            Across(125.5f, TownEast, 7f);
            Along(122f, -23.5f, 37f);
            foreach (float x in new[] { 158f, 196f })
            {
                Along(x, -61f, -30.5f);
                Along(x, -23.5f, 3.5f);
                Along(x, 10.5f, 37f);
            }

            foreach (float z in new[] { -31.75f, -22.25f })
            {
                Box("Sidewalk", group, new Vector3(52f, Curb - 0.25f, z), new Vector3(20f, 0.5f, Walk), walk);
                curbs.Add((new Vector3(50.75f, 0.07f, z < -27f ? -30.56f : -23.44f), new Vector3(22.5f, 0.2f, 0.2f)));
            }

            // A sidewalk around every block, with a lot inside.
            void Block(float x0, float z0, float x1, float z1, string lot)
            {
                float w = x1 - x0, d = z1 - z0, cx = (x0 + x1) * 0.5f, cz = (z0 + z1) * 0.5f;
                Box("Sidewalk", group, new Vector3(cx, Curb - 0.25f, z0 + Walk * 0.5f), new Vector3(w, 0.5f, Walk), walk);
                Box("Sidewalk", group, new Vector3(cx, Curb - 0.25f, z1 - Walk * 0.5f), new Vector3(w, 0.5f, Walk), walk);
                Box("Sidewalk", group, new Vector3(x0 + Walk * 0.5f, Curb - 0.25f, cz), new Vector3(Walk, 0.5f, d - Walk * 2f), walk);
                Box("Sidewalk", group, new Vector3(x1 - Walk * 0.5f, Curb - 0.25f, cz), new Vector3(Walk, 0.5f, d - Walk * 2f), walk);
                Box(lot, group, new Vector3(cx, -0.41f, cz), new Vector3(w - Walk * 2f, 0.9f, d - Walk * 2f), lot == "Lawn" ? Mat("Grass", 0.46f, 0.60f, 0.34f) : concrete);
                foreach (float z in new[] { z0 - 0.06f, z1 + 0.06f }) curbs.Add((new Vector3(cx, 0.07f, z), new Vector3(w + 0.3f, 0.2f, 0.2f)));
                foreach (float x in new[] { x0 - 0.06f, x1 + 0.06f }) curbs.Add((new Vector3(x, 0.07f, cz), new Vector3(0.2f, 0.2f, d + 0.3f)));
            }
            Block(RiverEast, -23.5f, 118.5f, 37f, "Yard");
            Block(RiverEast, -61f, 154.5f, -30.5f, "Lawn");
            Block(125.5f, -23.5f, 154.5f, 3.5f, "Yard");
            Block(161.5f, -23.5f, 192.5f, 3.5f, "Yard");
            Block(161.5f, -61f, 192.5f, -30.5f, "Lawn");
            Block(125.5f, 10.5f, 154.5f, 37f, "Lawn");
            Block(161.5f, 10.5f, 192.5f, 37f, "Lawn");
            Block(199.5f, -61f, TownEast, -30.5f, "Lawn");
            Block(199.5f, -23.5f, TownEast, 3.5f, "Lawn");
            Block(199.5f, 10.5f, TownEast, 37f, "Lawn");

            // Crossings
            foreach (float x in new[] { 122f, 158f, 196f })
            {
                for (int i = 0; i < 8; i++)
                {
                    bag.Box(paint, new Vector3(x - 3.15f + i * 0.9f, 0.005f, -21.6f), new Vector3(0.5f, 0.007f, 2.4f), Quaternion.identity);
                    if (x > 130f) bag.Box(paint, new Vector3(x - 5.6f, 0.005f, 3.85f + i * 0.9f), new Vector3(2.4f, 0.007f, 0.5f), Quaternion.identity);
                    if (x > 130f) bag.Box(paint, new Vector3(x + 5.6f, 0.005f, -30.15f + i * 0.9f), new Vector3(2.4f, 0.007f, 0.5f), Quaternion.identity);
                }
            }

            // Lamps
            void Lamp(float x, float z, float yaw) => Assembly(group, "Lamp", new Vector3(x, Curb, z), yaw, root => LampPost(root, Vector3.zero, metal, 1f));
            foreach (float x in new[] { 50f, 110f, 148f, 184f, 222f }) Lamp(x, -22.9f, 90f);
            foreach (float x in new[] { 128f, 168f, 206f }) Lamp(x, -31.1f, -90f);
            foreach (float x in new[] { 136f, 172f, 210f, 226f }) Lamp(x, 11.1f, 90f);
            foreach (float z in new[] { -4f, 18f }) Lamp(118f, z, 0f);
            foreach (float z in new[] { -46f, 27f }) { Lamp(154f, z, 0f); Lamp(200f, z - 4f, 180f); }

            // Wooden poles with cables along two streets
            void Line(float x, float side, params float[] spots)
            {
                poles.Clear();
                foreach (float z in spots) LampPost(group, new Vector3(x, Curb, z), metal, side, wooden: true);
                for (int i = 0; i + 1 < poles.Count; i++)
                {
                    for (int wire = 0; wire < 3; wire++)
                    {
                        var offset = new Vector3(-0.52f + wire * 0.52f, 6.15f - (wire == 1 ? 0.15f : 0f), 0f);
                        Wire(poles[i] + offset, poles[i + 1] + offset, 0.45f + wire * 0.08f);
                    }
                    Wire(poles[i] + Vector3.up * 4.3f, poles[i + 1] + Vector3.up * 4.3f, 0.6f, 0.022f);
                }
                poles.Clear();
            }
            Line(162.1f, -1f, -58f, -40f, -20f, 0f, 14f, 34f);
            Line(125.9f, -1f, -20f, -1f, 14f, 34f);

            // The street ends at the hills and the beach stays behind a low wall.
            Box("SeaWall", group, new Vector3((RiverEast + TownEast) * 0.5f, 0.45f, 38f), new Vector3(TownEast - RiverEast, 1f, 0.4f), Mat("WallSand", 0.84f, 0.72f, 0.58f));
            Box("Fence", group, new Vector3((RiverEast + TownEast) * 0.5f, 0.7f, -61.6f), new Vector3(TownEast - RiverEast, 1.5f, 0.12f), wood);
            Box("Fence", group, new Vector3(TownEast + 0.5f, 0.7f, -12f), new Vector3(0.12f, 1.5f, 99f), wood);
            foreach (float z in new[] { -27f, 7f })
            {
                for (int i = 0; i < 3; i++)
                {
                    Box("Barrier", group, new Vector3(TownEast - 1.2f, 0.45f, z - 2.3f + i * 2.3f), new Vector3(0.5f, 0.9f, 2f), concrete);
                    for (int k = 0; k < 3; k++) bag.Box(Mat("AwningRed", 0.82f, 0.30f, 0.26f), new Vector3(TownEast - 1.46f, 0.6f, z - 2.95f + i * 2.3f + k * 0.65f), new Vector3(0.02f, 0.3f, 0.3f), Quaternion.identity);
                }
            }
        }

        static void Wire(Vector3 from, Vector3 to, float sag, float radius = 0.014f)
        {
            const int pieces = 12;
            var path = new Vector3[pieces + 1];
            for (int i = 0; i <= pieces; i++)
            {
                float t = i / (float)pieces;
                path[i] = Vector3.Lerp(from, to, t) + Vector3.down * (sag * 4f * t * (1f - t));
            }
            bag.Tube(Mat("HairBlack", 0.12f, 0.10f, 0.10f), path, radius, 4);
        }

        // River

        /// <summary>Center of the river for every latitude.</summary>
        static float RiverAt(float z) => 81.5f + 6f * Mathf.Sin(z / 24f);

        static void BuildBridge()
        {
            var group = Group("Bridge");
            var iron = Mat("BridgeIron", 0.30f, 0.15f, 0.11f, 0.3f);
            var concrete = Mat("Concrete", 0.56f, 0.56f, 0.54f);
            var paint = Mat("RoadPaint", 0.90f, 0.84f, 0.62f);
            float middle = (RiverWest + RiverEast) * 0.5f, length = RiverEast - RiverWest;
            Box("Road", group, new Vector3(middle, -0.2f, -27f), new Vector3(length, 0.4f, 7f), Mat("Asphalt", 0.27f, 0.28f, 0.30f));
            for (float x = RiverWest + 1f; x < RiverEast - 1f; x += 5f) bag.Box(paint, new Vector3(x + 1f, 0.004f, -27f), new Vector3(2f, 0.006f, 0.15f), Quaternion.identity);
            for (int s = -1; s <= 1; s += 2)
            {
                float walk = -27f + s * 4.75f, side = -27f + s * 6.35f;
                Box("Sidewalk", group, new Vector3(middle, Curb - 0.25f, walk), new Vector3(length, 0.5f, Walk), Mat("Sidewalk", 0.66f, 0.63f, 0.58f));
                curbs.Add((new Vector3(middle, 0.07f, -27f + s * 3.56f), new Vector3(length, 0.2f, 0.2f)));

                // Truss: two chords, posts and diagonals.
                const int panels = 7;
                const float top = 5.4f, low = -0.15f, start = RiverWest + 2f;
                float panel = (length - 4f) / panels;
                Beam(iron, new Vector3(start, low, side), new Vector3(start + panel * panels, low, side), 0.5f);
                Beam(iron, new Vector3(start + panel, top, side), new Vector3(start + panel * (panels - 1), top, side), 0.42f);
                Beam(iron, new Vector3(start, low, side), new Vector3(start + panel, top, side), 0.42f);
                Beam(iron, new Vector3(start + panel * panels, low, side), new Vector3(start + panel * (panels - 1), top, side), 0.42f);
                for (int i = 1; i < panels; i++)
                {
                    float x = start + panel * i;
                    Beam(iron, new Vector3(x, low, side), new Vector3(x, top, side), 0.26f);
                    if (i < panels - 1)
                    {
                        bool left = i < panels / 2;
                        Beam(iron, new Vector3(left ? x : x + panel, top, side), new Vector3(left ? x + panel : x, low, side), 0.16f);
                        if (i == panels / 2) Beam(iron, new Vector3(x, top, side), new Vector3(x + panel, low, side), 0.16f);
                    }
                    bag.Box(iron, new Vector3(x, top, side), new Vector3(0.8f, 0.7f, 0.06f), Quaternion.identity);
                    bag.Box(iron, new Vector3(x, 0.15f, side), new Vector3(0.8f, 0.7f, 0.06f), Quaternion.identity);
                }
                foreach (float y in new[] { 0.55f, 0.85f, 1.15f }) bag.Box(iron, new Vector3(middle, y, side - s * 0.22f), new Vector3(length - 4f, 0.06f, 0.06f), Quaternion.identity);
                Box("Rail", group, new Vector3(middle, 0.6f, side), new Vector3(length, 1.2f, 0.3f), iron).GetComponent<MeshRenderer>().enabled = false;
            }
            for (int i = 1; i < 7; i++)
            {
                float x = RiverWest + 2f + (length - 4f) / 7f * i;
                Beam(iron, new Vector3(x, 5.5f, -33.35f), new Vector3(x, 5.5f, -20.65f), 0.3f);
                if (i < 6)
                {
                    float next = x + (length - 4f) / 7f;
                    Beam(iron, new Vector3(x, 5.5f, -33.35f), new Vector3(next, 5.5f, -20.65f), 0.1f);
                    Beam(iron, new Vector3(next, 5.5f, -33.35f), new Vector3(x, 5.5f, -20.65f), 0.1f);
                }
                bag.Box(iron, new Vector3(x, -0.62f, -27f), new Vector3(0.3f, 0.45f, 13f), Quaternion.identity);
            }
            foreach (float x in new[] { 75f, 89f })
            {
                bag.Box(concrete, new Vector3(x, -2.6f, -27f), new Vector3(1.6f, 3.6f, 12f), Quaternion.identity);
                bag.Box(concrete, new Vector3(x, -0.95f, -27f), new Vector3(2.1f, 0.3f, 13f), Quaternion.identity);
            }
            foreach (float x in new[] { RiverWest + 1f, RiverEast - 1f }) bag.Box(concrete, new Vector3(x, -2.2f, -27f), new Vector3(2.4f, 3.9f, 13.4f), Quaternion.identity);
        }

        // Brick downtown

        static Material RedBrick => Mat("BrickRed", 0.62f, 0.27f, 0.20f);
        static Material DarkBrick => Mat("BrickDark", 0.42f, 0.22f, 0.18f);
        static Material PaleBrick => Mat("BrickPale", 0.72f, 0.45f, 0.34f);

        /// <summary>A brick building of one to four floors. The ground floor can have shop windows with an awning.</summary>
        static void Brick(Transform parent, string name, Vector3 front, float yaw, float width, int floors, float depth, Material brick, Material awning = null, bool tank = false)
        {
            var site = new Site(parent, name, front, yaw);
            var stone = Mat("Concrete", 0.56f, 0.56f, 0.54f);
            var dark = Mat("FrameDark", 0.10f, 0.13f, 0.13f, 0.35f);
            var metal = Mat("Metal", 0.24f, 0.27f, 0.29f);
            const float ground = 3.7f, story = 3.1f;
            float height = ground + (floors - 1) * story + 0.3f;
            int bays = Mathf.Max(2, Mathf.RoundToInt(width / 2.7f));
            float bay = width / bays;

            site.Solid("Brick", 0f, height * 0.5f - 0.1f, -depth * 0.5f, width, height + 0.2f, depth, brick);
            site.Detail(stone, 0f, 0.2f, -depth * 0.5f, width + 0.12f, 0.6f, depth + 0.12f);
            site.Solid("RoofTop", 0f, height + 0.03f, -depth * 0.5f, width - 0.3f, 0.06f, depth - 0.3f, Mat("RoofFlat", 0.55f, 0.50f, 0.46f), solid: false);
            for (int s = -1; s <= 1; s += 2)
            {
                site.Detail(brick, 0f, height + 0.3f, -depth * 0.5f + s * (depth * 0.5f - 0.13f), width, 0.7f, 0.26f);
                site.Detail(stone, 0f, height + 0.7f, -depth * 0.5f + s * (depth * 0.5f - 0.13f), width + 0.16f, 0.12f, 0.42f);
                site.Detail(brick, s * (width * 0.5f - 0.13f), height + 0.3f, -depth * 0.5f, 0.26f, 0.7f, depth - 0.5f);
                site.Detail(stone, s * (width * 0.5f - 0.13f), height + 0.7f, -depth * 0.5f, 0.42f, 0.12f, depth - 0.2f);
            }

            // Front: pillars, cornice with teeth and a stone belt.
            for (int i = 0; i <= bays; i++)
            {
                float x = Mathf.Clamp(-width * 0.5f + i * bay, -width * 0.5f + 0.24f, width * 0.5f - 0.24f);
                site.Detail(brick, x, height * 0.5f, 0.03f, 0.48f, height, 0.18f);
            }
            site.Detail(stone, 0f, ground - 0.08f, 0.08f, width + 0.14f, 0.24f, 0.3f);
            site.Detail(stone, 0f, height - 0.12f, 0.16f, width + 0.3f, 0.16f, 0.5f);
            for (float x = -width * 0.5f + 0.3f; x < width * 0.5f; x += 0.62f) site.Detail(brick, x, height - 0.34f, 0.14f, 0.24f, 0.28f, 0.3f);

            for (int f = 1; f < floors; f++)
            {
                for (int i = 0; i < bays; i++)
                {
                    float x = -width * 0.5f + (i + 0.5f) * bay, y = ground + (f - 1) * story + 1.55f;
                    site.Window("Window", x, y, 0f, 1.15f, 1.75f);
                    site.Detail(stone, x, y + 1.06f, 0.05f, 1.6f, 0.24f, 0.16f);
                    site.Window("BackWindow", x, y, -depth, 1.05f, 1.4f);
                }
            }

            int door = bays / 2;
            for (int i = 0; i < bays; i++)
            {
                float x = -width * 0.5f + (i + 0.5f) * bay;
                if (i == door)
                {
                    site.Solid("Door", x, 1.05f, 0f, 1.0f, 2.1f, 0.2f, Mat(awning != null ? "DoorTeal" : "DoorBrown", awning != null ? 0.16f : 0.40f, awning != null ? 0.48f : 0.26f, awning != null ? 0.48f : 0.20f));
                    continue;
                }
                if (awning != null)
                {
                    site.Window("ShopWindow", x, 1.62f, 0f, bay - 0.75f, 1.8f);
                    site.Detail(dark, x, 0.38f, 0.07f, bay - 0.6f, 0.62f, 0.14f);
                }
                else
                {
                    site.Window("Window", x, 1.75f, 0f, 1.15f, 1.5f);
                    site.Detail(stone, x, 2.68f, 0.05f, 1.6f, 0.24f, 0.16f);
                }
            }
            if (awning != null)
            {
                site.Detail(awning, 0f, 2.92f, 0.72f, width - 0.5f, 0.05f, 1.5f, pitch: 20f);
                site.Detail(awning, 0f, 2.58f, 1.42f, width - 0.5f, 0.26f, 0.04f);
            }

            // Roof
            float seed = Mathf.Repeat(front.x * 0.37f + front.z * 0.11f, 1f);
            site.Detail(metal, (seed - 0.5f) * width * 0.5f, height + 0.55f, -depth * 0.35f, 1.5f, 1f, 1.1f);
            site.Detail(brick, (0.5f - seed) * width * 0.6f, height + 0.9f, -depth * 0.75f, 0.8f, 1.8f, 0.8f);
            site.Detail(stone, (0.5f - seed) * width * 0.6f, height + 1.85f, -depth * 0.75f, 1f, 0.14f, 1f);
            if (tank)
            {
                var wood = Mat("Wood", 0.52f, 0.37f, 0.25f);
                var foot = new Vector3(width * 0.22f, height, -depth * 0.55f);
                for (int i = 0; i < 4; i++) site.Beam(metal, foot + new Vector3(i % 2 == 0 ? 0.9f : -0.9f, 0f, i < 2 ? 0.9f : -0.9f), foot + new Vector3(i % 2 == 0 ? 0.7f : -0.7f, 1.9f, i < 2 ? 0.7f : -0.7f), 0.14f);
                var tankFoot = site.At(foot.x, foot.y + 1.9f, foot.z);
                bag.Tube(wood, new[] { tankFoot, tankFoot + Vector3.up * 2.2f }, 1.15f, 14);
                bag.Tube(metal, new[] { tankFoot + Vector3.up * 2.2f, tankFoot + Vector3.up * 3.1f }, 1.3f, 14, 0.05f);
            }
        }

        static void NeonSign(Transform group, string name, Vector3 position, Vector3 normal, float width, float height, Color letters, Color frame, bool bothSides = false, float flicker = 0f)
        {
            var material = ArtLibrary.Neon(name, letters, frame, flicker);
            bag.Box(Mat("Metal", 0.24f, 0.27f, 0.29f), position, new Vector3(width + 0.06f, height + 0.06f, 0.1f), Quaternion.LookRotation(normal));
            bag.Pane(material, position + normal * 0.056f, normal, width, height);
            if (bothSides) bag.Pane(material, position - normal * 0.056f, -normal, width, height);
            var light = Child("Glow " + name, group, position + normal * (bothSides ? 0f : 0.9f) + Vector3.down * 0.2f).gameObject.AddComponent<Light>();
            light.type = LightType.Point;
            light.color = Color.Lerp(letters, Color.white, 0.18f);
            light.range = 8f;
            light.intensity = 7f;
            light.gameObject.SetActive(false);
            lamps.Add(light);
            Hum(group, position, Sound.NeonBuzz, 0.22f, 9f, withLamps: true);
        }

        static void BuildDowntown(Goods goods)
        {
            var group = Group("Ladrillal Downtown");
            var green = Mat("AwningGreen", 0.20f, 0.42f, 0.32f);
            var red = Mat("AwningRed", 0.82f, 0.30f, 0.26f);
            var tan = Mat("AwningTan", 0.72f, 0.56f, 0.38f);
            var pink = new Color(1f, 0.20f, 0.50f);
            var cyan = new Color(0.15f, 0.80f, 1f);
            var lime = new Color(0.25f, 1f, 0.55f);
            var amber = new Color(1f, 0.55f, 0.15f);
            const float south = 180f, north = 0f, avenue = -21f;

            Brick(group, "Ferreteria", new Vector3(132.2f, Curb, avenue), south, 8.3f, 3, 9f, RedBrick, green);
            Brick(group, "Empeno", new Vector3(140.2f, Curb, avenue), south, 7.4f, 2, 9f, PaleBrick, tan);
            Brick(group, "Brick Corner", new Vector3(147.95f, Curb, avenue), south, 8f, 4, 9f, DarkBrick, tank: true);
            Brick(group, "Brick North", new Vector3(132.4f, Curb, 1f), north, 8.6f, 2, 8f, DarkBrick, red);
            Brick(group, "Brick North B", new Vector3(140.1f, Curb, 1f), north, 6.6f, 3, 8f, RedBrick);
            NeonSign(group, "Ferreteria", new Vector3(132.2f, 3.9f, avenue - 0.2f), Vector3.back, 4.2f, 1.05f, amber, lime);
            NeonSign(group, "Empeno", new Vector3(140.2f, 3.9f, avenue - 0.2f), Vector3.back, 3.6f, 0.9f, lime, amber, flicker: 1f);

            BuildCornerStore(group, new Vector3(170.6f, Curb, avenue), goods);
            Brick(group, "Billar", new Vector3(184.6f, Curb, avenue), south, 10.6f, 4, 9f, RedBrick, red, tank: true);
            NeonSign(group, "Billar", new Vector3(184.6f, 3.95f, avenue - 0.2f), Vector3.back, 4f, 1f, pink, cyan);
            Brick(group, "Brick West", new Vector3(169.6f, Curb, 1f), north, 11f, 3, 8f, PaleBrick, green);

            // Police station, facing the avenue from the south
            Brick(group, "Police Station", new Vector3(171f, Curb, -33f), north, 13.6f, 2, 10f, DarkBrick);
            NeonSign(group, "Policia", new Vector3(171f, 3.95f, -32.8f), Vector3.forward, 4.2f, 1.05f, new Color(0.35f, 0.60f, 1f), Color.white);
            Brick(group, "Brick South", new Vector3(184.6f, Curb, -33f), north, 10f, 3, 10f, RedBrick, tan);

            // Parking lots
            var paint = Mat("RoadPaint", 0.90f, 0.84f, 0.62f);
            foreach (var (x, count) in new[] { (145.2f, 3), (177.4f, 4) })
            {
                for (int i = 0; i <= count; i++) bag.Box(paint, new Vector3(x + i * 2.7f, 0.05f, -2.2f), new Vector3(0.1f, 0.01f, 5f), Quaternion.identity);
            }
            Car(group, new Vector3(146.5f, 0.04f, -2.4f), 0f, Mat("WallCoral", 0.90f, 0.53f, 0.42f));
            Car(group, new Vector3(181.5f, 0.04f, -2.4f), 180f, Mat("CarGray", 0.42f, 0.43f, 0.42f));
            Car(group, new Vector3(186.9f, 0.04f, -2.4f), 0f, Mat("WallBlue", 0.45f, 0.62f, 0.74f));
            Car(group, new Vector3(136f, 0f, -24.6f), 90f, Mat("WallYellow", 0.93f, 0.76f, 0.42f));
            Car(group, new Vector3(189f, 0f, -24.6f), 90f, Mat("TaxiRed", 0.80f, 0.20f, 0.16f));

            // Park behind the police station
            foreach (var spot in new[] { new Vector3(168f, 0.04f, -48f), new Vector3(176f, 0.04f, -55f), new Vector3(187f, 0.04f, -50f) }) Tree(group, spot, 1.35f);
            Bench(group, new Vector3(173f, 0.04f, -49.5f), 180f);
            Bench(group, new Vector3(182f, 0.04f, -52f), 200f);

            foreach (var spot in new[] { new Vector3(137.2f, 0.04f, -11.2f), new Vector3(178.6f, 0.04f, -11.3f) }) Dumpster(group, spot, 180f);
        }

        /// <summary>The 24 hour store: big windows that light the sidewalk and machines by the wall.</summary>
        static void BuildCornerStore(Transform group, Vector3 front, Goods goods)
        {
            var site = new Site(group, "Store 24", front, 180f);
            var plaster = Mat("StorePlaster", 0.62f, 0.58f, 0.52f);
            var dark = Mat("FrameDark", 0.10f, 0.13f, 0.13f, 0.35f);
            const float width = 12.8f, height = 4.3f, depth = 9f;
            var inside = Mat("StoreWall", 0.82f, 0.86f, 0.84f, 0.3f);
            const float wall = 0.2f;
            site.Solid("Floor", 0f, -0.05f, -depth * 0.5f, width, 0.14f, depth, Mat("StoreFloor", 0.74f, 0.76f, 0.74f, 0.55f));
            site.Solid("Brick", 0f, height - 0.05f, -depth * 0.5f, width, 0.3f, depth, plaster);
            site.Detail(inside, 0f, height - 0.9f, -depth * 0.5f, width - 0.3f, 0.06f, depth - 0.3f);
            site.Solid("StoreSide", 0f, height * 0.5f, -depth + wall * 0.5f, width, height, wall, plaster);
            site.Detail(inside, 0f, height * 0.5f, -depth + wall + 0.02f, width - 0.3f, height, 0.03f);
            for (int s = -1; s <= 1; s += 2)
            {
                site.Solid("StoreSide", s * (width - wall) * 0.5f, height * 0.5f, -depth * 0.5f, wall, height, depth, plaster);
                site.Detail(inside, s * (width * 0.5f - wall - 0.02f), height * 0.5f, -depth * 0.5f, 0.03f, height, depth - 0.3f);
            }
            // Front: openings for three windows and the entrance
            void Front(float from, float to, float low, float high) => site.Solid("StoreFront", (from + to) * 0.5f, (low + high) * 0.5f, -wall * 0.5f, to - from, high - low, wall, plaster);
            Front(-6.4f, 6.4f, 2.95f, height);
            Front(-6.4f, -1.75f, 0f, 0.5f);
            Front(0.1f, 6.4f, 0f, 0.5f);
            foreach (var (from, to) in new[] { (-6.4f, -6.1f), (-2.0f, -1.75f), (0.1f, 0.5f), (6.1f, 6.4f) }) Front(from, to, 0.5f, 2.95f);
            var glass = StoreGlass();
            void Glass(float from, float to)
            {
                var pane = site.Solid("StoreGlass", (from + to) * 0.5f, 1.72f, -wall * 0.5f, to - from, 2.46f, 0.03f, glass);
                pane.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                float middle = (from + to) * 0.5f;
                foreach (float x in new[] { from, middle, to }) site.Detail(dark, x, 1.72f, 0f, 0.07f, 2.5f, 0.1f);
                foreach (float y in new[] { 0.5f, 2.93f }) site.Detail(dark, middle, y, 0f, to - from + 0.07f, 0.08f, 0.14f);
            }
            Glass(-6.1f, -2.0f);
            Glass(0.5f, 6.1f);
            // The sliding doors stay open all day.
            for (int s = -1; s <= 1; s += 2) site.Detail(dark, -0.825f + s * 0.9f, 1.45f, 0.02f, 0.08f, 2.95f, 0.14f);
            site.Detail(dark, -0.825f, 2.9f, 0.02f, 1.9f, 0.12f, 0.16f);
            site.Detail(Mat("DoorMat", 0.16f, 0.17f, 0.18f), -0.825f, 0.03f, -1.1f, 1.6f, 0.02f, 1.1f);
            site.Solid("RoofTop", 0f, height + 0.13f, -depth * 0.5f, width - 0.3f, 0.06f, depth - 0.3f, Mat("RoofFlat", 0.55f, 0.50f, 0.46f), solid: false);
            site.Detail(dark, 0f, height + 0.1f, 0.1f, width + 0.3f, 1.5f, 0.35f);
            for (int s = -1; s <= 1; s += 2) site.Detail(dark, s * (width * 0.5f - 0.1f), height + 0.1f, -depth * 0.5f, 0.35f, 0.9f, depth);
            FillStore(site, goods);

            var pink = new Color(1f, 0.25f, 0.60f);
            var cyan = new Color(0.15f, 0.85f, 1f);
            NeonSign(group, "Horas24", site.At(0f, height + 0.15f, 0.34f), site.Facing(0f, 0f, 1f), 5.2f, 1.3f, pink, cyan);
            var tubePink = ArtLibrary.Tube("NeonPink", pink);
            var tubeCyan = ArtLibrary.Tube("NeonCyan", cyan);
            for (int s = -1; s <= 1; s += 2)
            {
                site.Detail(tubePink, s * 4.5f, height + 0.35f, 0.32f, 3.2f, 0.07f, 0.07f);
                site.Detail(tubeCyan, s * 4.5f, height - 0.05f, 0.32f, 3.2f, 0.07f, 0.07f);
            }
            for (int i = 0; i < 2; i++)
            {
                float x = -7.1f - i * 1.05f;
                site.Solid("Machine", x, 0.95f, 0.05f, 0.95f, 1.9f, 0.8f, i == 0 ? Mat("TaxiRed", 0.80f, 0.20f, 0.16f) : Mat("PoliceNavy", 0.16f, 0.22f, 0.36f));
                bag.Pane(ArtLibrary.Neon("Frescos", i == 0 ? pink : cyan, Color.white, 0f), site.At(x, 1.0f, 0.46f), site.Facing(0f, 0f, 1f), 0.75f, 1.5f);
            }
        }

        static Material StoreGlass()
        {
            var glass = Mat("StoreGlass", 0.62f, 0.78f, 0.80f, 0.95f);
            glass.SetFloat("_Surface", 1f);
            glass.SetFloat("_Blend", 0f);
            glass.SetFloat("_ZWrite", 0f);
            glass.SetFloat("_SrcBlend", (float)UnityEngine.Rendering.BlendMode.SrcAlpha);
            glass.SetFloat("_DstBlend", (float)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
            glass.SetFloat("_SrcBlendAlpha", 1f);
            glass.SetFloat("_DstBlendAlpha", (float)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
            glass.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            glass.SetOverrideTag("RenderType", "Transparent");
            glass.renderQueue = (int)UnityEngine.Rendering.RenderQueue.Transparent;
            glass.SetColor("_BaseColor", new Color(0.62f, 0.78f, 0.80f, 0.07f));
            return glass;
        }

        /// <summary>Shelves, fridges and the counter of the 24 hour store.</summary>
        static void FillStore(Site site, Goods goods)
        {
            var steel = Mat("StoreShelf", 0.78f, 0.80f, 0.80f, 0.4f);
            var dark = Mat("FrameDark", 0.10f, 0.13f, 0.13f, 0.35f);
            var packs = new[]
            {
                Mat("AwningRed", 0.82f, 0.30f, 0.26f), Mat("GoodsYellow", 0.95f, 0.74f, 0.28f), Mat("DoorTeal", 0.16f, 0.48f, 0.48f), Mat("ContainerOrange", 0.88f, 0.48f, 0.20f),
                Mat("WallBlue", 0.45f, 0.62f, 0.74f), Mat("Magenta", 0.82f, 0.30f, 0.52f), Mat("TreeLeaf", 0.24f, 0.50f, 0.28f), Mat("Trim", 0.95f, 0.91f, 0.82f)
            };
            var random = new System.Random(24);
            float Range(float from, float to) => from + (float)random.NextDouble() * (to - from);

            // A row of products: groups of the same pack, as in a real store
            void Row(float from, float to, float y, float z, float tallest)
            {
                float x = from;
                while (x < to - 0.1f)
                {
                    var pack = packs[random.Next(packs.Length)];
                    float w = Range(0.09f, 0.2f), h = Range(0.55f, 1f) * tallest;
                    int count = random.Next(2, 5);
                    for (int i = 0; i < count && x + w < to; i++, x += w + 0.015f) site.Detail(pack, x + w * 0.5f, y + h * 0.5f, z, w, h, 0.16f);
                    x += 0.02f;
                }
            }
            void Gondola(float x, float z, float length)
            {
                site.Solid("Gondola", x, 0.1f, z, length, 0.2f, 0.9f, dark);
                site.Solid("Gondola", x, 0.85f, z, length, 1.5f, 0.06f, steel);
                for (int s = -1; s <= 1; s += 2)
                {
                    for (int level = 0; level < 4; level++)
                    {
                        float y = 0.22f + level * 0.38f, deep = level == 0 ? 0.42f : 0.34f;
                        site.Detail(steel, x, y, z + s * (0.03f + deep * 0.5f), length, 0.03f, deep);
                        Row(x - length * 0.5f + 0.05f, x + length * 0.5f - 0.05f, y + 0.015f, z + s * (deep - 0.1f), 0.29f);
                    }
                    site.Detail(steel, x + s * length * 0.5f, 0.85f, z, 0.04f, 1.5f, 0.75f);
                }
                var body = new GameObject("GondolaBody").AddComponent<BoxCollider>();
                body.transform.SetParent(site.Root);
                body.transform.SetPositionAndRotation(site.At(x, 0.8f, z), site.Turn);
                body.size = new Vector3(length, 1.6f, 0.9f);
            }
            Gondola(-3.7f, -3.1f, 3.8f);
            Gondola(-3.7f, -5.5f, 3.8f);

            // Fridges along the back wall
            var cold = ArtLibrary.Tube("FridgeLight", new Color(0.80f, 0.95f, 1f));
            cold.SetFloat("_Power", 0.9f);
            for (int i = 0; i < 6; i++)
            {
                float x = -5.55f + i * 1.15f;
                site.Solid("Fridge", x, 1.1f, -8.62f, 1.13f, 2.2f, 0.3f, dark);
                site.Detail(cold, x, 1.15f, -8.46f, 1.0f, 1.8f, 0.02f);
                site.Detail(dark, x, 2.12f, -8.2f, 1.13f, 0.2f, 0.7f);
                site.Detail(dark, x, 0.1f, -8.2f, 1.13f, 0.2f, 0.7f);
                foreach (float s in new[] { -0.55f, 0.55f }) site.Detail(dark, x + s, 1.1f, -8.2f, 0.04f, 2.1f, 0.7f);
                for (int level = 0; level < 5; level++)
                {
                    float y = 0.24f + level * 0.36f;
                    site.Detail(steel, x, y, -8.25f, 1.05f, 0.02f, 0.4f);
                    var drink = packs[(i * 3 + level) % packs.Length];
                    for (int k = 0; k < 8; k++)
                    {
                        if (k == 4) drink = packs[(i + level * 5 + 2) % packs.Length];
                        var foot = site.At(x - 0.46f + k * 0.13f, y + 0.01f, -8.14f);
                        bag.Tube(drink, new[] { foot, foot + Vector3.up * 0.2f }, 0.042f, 7);
                        bag.Tube(drink, new[] { foot + Vector3.up * 0.2f, foot + Vector3.up * 0.28f }, 0.042f, 7, 0.016f);
                    }
                }
                var pane = site.Solid("StoreGlass", x, 1.12f, -7.86f, 1.08f, 1.85f, 0.02f, StoreGlass());
                pane.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                site.Detail(steel, x + 0.44f, 1.15f, -7.82f, 0.03f, 0.5f, 0.05f);
            }

            foreach (float x in new[] { -4.4f, -1f }) Hum(site.Root, site.At(x, 1f, -8.2f), Sound.Fridge, 0.4f, 7f);
            RadioSet(site.Root, site.At(5.6f, 1.06f, -2.95f), site.Turn.eulerAngles.y, Sound.RadioNeon, startsOn: false);

            // Counter with a wall of small things behind it
            site.Solid("Counter", 4.1f, 0.5f, -2.9f, 3.6f, 1f, 0.7f, Mat("DoorTeal", 0.16f, 0.48f, 0.48f));
            site.Solid("Counter", 4.1f, 1.03f, -2.9f, 3.8f, 0.06f, 0.85f, Mat("Trim", 0.95f, 0.91f, 0.82f));
            site.Solid("StoreSide", 4.1f, 1.6f, -5.1f, 4.2f, 3.2f, 0.12f, Mat("StoreWall", 0.82f, 0.86f, 0.84f, 0.3f));
            for (int level = 0; level < 4; level++)
            {
                site.Detail(steel, 4.1f, 1.1f + level * 0.42f, -4.9f, 3.6f, 0.03f, 0.3f);
                Row(2.4f, 5.8f, 1.115f + level * 0.42f, -4.9f, 0.3f);
            }
            for (int i = 0; i < 5; i++) site.Detail(packs[i], 2.75f + i * 0.17f, 1.14f, -2.7f, 0.13f, 0.16f, 0.16f);

            // Light panels
            var panel = ArtLibrary.Tube("StorePanel", new Color(0.92f, 1f, 0.97f));
            panel.SetFloat("_Power", 2f);
            foreach (float x in new[] { -3.7f, 0f, 3.9f })
            {
                foreach (float z in new[] { -2.2f, -6.4f }) site.Detail(panel, x, 3.36f, z, 1.5f, 0.04f, 0.5f);
            }
            foreach (var spot in new[] { new Vector3(-3.2f, 2.9f, -4.3f), new Vector3(3f, 2.9f, -2.4f) })
            {
                var light = new GameObject("StoreLight").AddComponent<Light>();
                light.transform.SetParent(site.Root);
                light.transform.position = site.At(spot.x, spot.y, spot.z);
                light.type = LightType.Point;
                light.color = new Color(0.90f, 1f, 0.97f);
                light.intensity = 4.5f;
                light.range = 9f;
            }

            var keeper = new GameObject("Yuli").transform;
            keeper.SetParent(site.Root);
            keeper.SetPositionAndRotation(site.At(3.9f, 0.02f, -3.8f), site.Turn);
            Character(keeper, new Look
            {
                Skin = Mat("SkinTan", 0.72f, 0.49f, 0.35f), Shirt = Mat("Trim", 0.95f, 0.91f, 0.82f), Legs = Mat("Jeans", 0.24f, 0.34f, 0.50f),
                Hair = Mat("HairPurple", 0.48f, 0.26f, 0.62f), Width = 1f
            });
            // The register is part of the shop, so the counter can be used from any angle.
            var register = Box("Register", keeper, site.At(4.9f, 1.2f, -2.95f), new Vector3(0.45f, 0.3f, 0.4f), dark, isStatic: false);
            register.transform.rotation = site.Turn;
            var screen = Box("RegisterScreen", keeper, site.At(4.9f, 1.45f, -3.0f), new Vector3(0.36f, 0.22f, 0.05f), cold, solid: false, isStatic: false);
            screen.transform.rotation = site.Turn;
            keeper.gameObject.AddComponent<Shop>().Configure("Yuli", new[]
            {
                new ShopOffer { item = goods.Brisa.ingredient, count = 1, price = 6 },
                new ShopOffer { item = goods.Bags, count = 30, price = 7 },
                new ShopOffer { item = goods.Syrup, count = 1, price = 2 },
                new ShopOffer { item = goods.Mint, count = 1, price = 2 },
                new ShopOffer { item = goods.Coconut, count = 1, price = 2 },
                new ShopOffer { item = goods.Coral.ingredient, count = 1, price = 12, requires = Unlock.Coral },
                new ShopOffer { item = goods.Seed, count = 1, price = 6, requires = Unlock.Garden },
                new ShopOffer { item = goods.Trueno.ingredient, count = 1, price = 19, requires = Unlock.Trueno }
            }, goods.Brisa.ingredient, goods.Bags);
        }

        /// <summary>A parked patrol car: black with white doors and a bar of lights on the roof.</summary>
        static void PatrolCar(Transform group, Vector3 position, float yaw, TownDirectory town, LawSystem law)
        {
            Car(group, position, yaw, Mat("PatrolBlack", 0.07f, 0.075f, 0.085f));
            var site = new Site(group, "Patrol Car", position, yaw);
            var white = Mat("PatrolWhite", 0.90f, 0.91f, 0.92f, 0.7f);
            var decal = Mat("PatrolDecal", 1f, 1f, 1f, 0.6f);
            decal.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>(Root + "/Art/Signs/Patrulla.png"));
            var black = Mat("CarTrim", 0.06f, 0.06f, 0.065f, 0.35f);
            var steel = Mat("Metal", 0.24f, 0.27f, 0.29f);
            for (int s = -1; s <= 1; s += 2)
            {
                site.Detail(white, s * 0.893f, 0.66f, -0.1f, 0.03f, 0.44f, 1.66f);
                bag.Pane(decal, site.At(s * 0.911f, 0.66f, -0.1f), site.Facing(s, 0f, 0f), 1.6f, 0.4f);
                site.Detail(black, s * 0.45f, 0.55f, 2.42f, 0.07f, 0.55f, 0.08f);
            }
            site.Detail(white, 0f, 1.46f, -0.34f, 1.12f, 0.02f, 1.28f);
            foreach (float y in new[] { 0.45f, 0.62f, 0.8f }) site.Detail(black, 0f, y, 2.44f, 1.25f, 0.06f, 0.06f);
            site.Detail(steel, 0f, 1.5f, -0.25f, 1.1f, 0.05f, 0.3f);
            site.Detail(white, 0f, 1.57f, -0.25f, 0.24f, 0.12f, 0.24f);

            GameObject Lamp(float x, string name, Color color)
            {
                site.Detail(Mat(name + "Lens", color.r * 0.35f, color.g * 0.35f, color.b * 0.35f, 0.9f), x, 1.57f, -0.25f, 0.42f, 0.11f, 0.24f);
                var holder = new GameObject(name);
                holder.transform.SetParent(site.Root);
                holder.transform.position = site.At(x, 1.57f, -0.25f);
                var bulb = Part(holder.transform, Vector3.zero, new Vector3(0.43f, 0.12f, 0.25f), ArtLibrary.Tube(name, color));
                bulb.rotation = site.Turn;
                var light = Child("Light", holder.transform, new Vector3(0f, 0.7f, 0f)).gameObject.AddComponent<Light>();
                light.type = LightType.Point;
                light.color = color;
                light.intensity = 22f;
                light.range = 15f;
                holder.SetActive(false);
                return holder;
            }
            var red = Lamp(-0.34f, "PoliceRed", new Color(1f, 0.08f, 0.06f));
            var blue = Lamp(0.34f, "PoliceBlue", new Color(0.08f, 0.25f, 1f));
            site.Root.gameObject.AddComponent<PoliceLights>().Configure(town, law, red, blue);
            site.Root.position = position;
            red.transform.position = site.At(-0.34f, 1.57f, -0.25f);
            blue.transform.position = site.At(0.34f, 1.57f, -0.25f);
        }

        static void Dumpster(Transform group, Vector3 position, float yaw)
        {
            var site = new Site(group, "Dumpster", position, yaw);
            var green = Mat("DumpsterGreen", 0.20f, 0.40f, 0.30f);
            var black = Mat("CarTrim", 0.06f, 0.06f, 0.065f, 0.35f);
            site.Solid("DumpsterBody", 0f, 0.62f, 0f, 1.9f, 1.0f, 1.1f, green);
            site.Detail(black, 0f, 1.2f, 0f, 1.98f, 0.08f, 1.2f, pitch: 8f);
            for (int i = -2; i <= 2; i++) site.Detail(green, i * 0.42f, 0.62f, 0f, 0.07f, 0.9f, 1.2f);
            for (int s = -1; s <= 1; s += 2) site.Detail(black, s * 0.98f, 0.85f, 0f, 0.1f, 0.1f, 0.7f);
        }

        // Warehouse and yard

        static void BuildWarehouseYard(Goods goods)
        {
            var group = Group("Ladrillal Warehouse");
            var site = new Site(group, "Brick Warehouse", new Vector3(115.6f, Curb, -11f), 90f);
            var zinc = Mat("RoofZinc", 0.56f, 0.60f, 0.62f);
            var stone = Mat("Concrete", 0.56f, 0.56f, 0.54f);
            var brick = RedBrick;
            const float wide = 9.4f, depth = 11.5f, wall = 4.6f, rise = 2.3f;
            const float thick = 0.3f, doorHalf = 1.9f, doorHeight = 3.4f;
            void Wall(float x0, float x1, float y0, float y1, float z0, float z1) => site.Solid("Brick", (x0 + x1) * 0.5f, (y0 + y1) * 0.5f, (z0 + z1) * 0.5f, x1 - x0, y1 - y0, z1 - z0, brick);
            site.Solid("LabFloor", 0f, -0.06f, -depth * 0.5f, wide * 2f - 0.1f, 0.12f, depth - 0.1f, stone);
            Wall(-wide, wide, -0.2f, wall, -depth, -depth + thick);
            Wall(-wide, -wide + thick, -0.2f, wall, -depth + thick, 0f);
            Wall(wide - thick, wide, -0.2f, wall, -depth + thick, 0f);
            Wall(-wide + thick, wide - thick, doorHeight, wall, -thick, 0f);
            Wall(-wide + thick, -wide * 0.5f - doorHalf, -0.2f, doorHeight, -thick, 0f);
            Wall(-wide * 0.5f + doorHalf, wide * 0.5f - doorHalf, -0.2f, doorHeight, -thick, 0f);
            Wall(wide * 0.5f + doorHalf, wide - thick, -0.2f, doorHeight, -thick, 0f);
            // The base follows the walls and leaves the entrances free.
            site.Detail(stone, 0f, 0.2f, -depth, wide * 2f + 0.14f, 0.6f, 0.14f);
            for (int s = -1; s <= 1; s += 2) site.Detail(stone, s * wide, 0.2f, -depth * 0.5f, 0.14f, 0.6f, depth + 0.14f);
            foreach (var (from, to) in new[] { (-wide, -wide * 0.5f - doorHalf), (-wide * 0.5f + doorHalf, wide * 0.5f - doorHalf), (wide * 0.5f + doorHalf, wide) }) site.Detail(stone, (from + to) * 0.5f, 0.2f, 0f, to - from, 0.6f, 0.14f);
            Property entrance = null;
            for (int s = -1; s <= 1; s += 2)
            {
                float cx = s * wide * 0.5f;
                foreach (float z in new[] { 0f, -depth })
                {
                    var inside = site.At(cx, wall, -depth * 0.5f);
                    bag.Sheet(zinc, site.At(cx - wide * 0.5f, wall, z), site.At(cx + wide * 0.5f, wall, z), site.At(cx + 0.01f, wall + rise, z), site.At(cx - 0.01f, wall + rise, z), inside);
                    float back = z + (z < 0f ? 0.05f : -0.05f);
                    bag.Sheet(zinc, site.At(cx - wide * 0.5f, wall, back), site.At(cx + wide * 0.5f, wall, back), site.At(cx + 0.01f, wall + rise, back), site.At(cx - 0.01f, wall + rise, back), site.At(cx, wall, z * 2f + (z < 0f ? 0f : 1f)));
                }
                float slope = Mathf.Atan2(rise, wide * 0.5f) * Mathf.Rad2Deg, run = Mathf.Sqrt(rise * rise + wide * wide * 0.25f) + 0.35f;
                for (int k = -1; k <= 1; k += 2)
                {
                    site.Detail(Mat("WarehouseRoof", 0.62f, 0.36f, 0.28f), cx + k * wide * 0.25f, wall + rise * 0.5f + 0.06f, -depth * 0.5f, run, 0.12f, depth + 0.7f, roll: -k * slope);
                    // Keeps the rain out
                    var cover = new GameObject("RoofBody").AddComponent<BoxCollider>();
                    cover.transform.SetParent(site.Root);
                    cover.transform.SetPositionAndRotation(site.At(cx + k * wide * 0.25f, wall + rise * 0.5f + 0.06f, -depth * 0.5f), site.Turn * Quaternion.Euler(0f, 0f, -k * slope));
                    cover.size = new Vector3(run, 0.12f, depth + 0.7f);
                }
                // Raised windows on the ridge
                site.Solid("Monitor", cx, wall + rise + 0.45f, -depth * 0.5f, 2.2f, 1.1f, 6f, zinc);
                site.Detail(zinc, cx, wall + rise + 1.06f, -depth * 0.5f, 2.8f, 0.1f, 6.5f);
                for (int k = -1; k <= 1; k += 2)
                {
                    for (int i = 0; i < 3; i++) bag.Box(Mat("CarGlass", 0.05f, 0.07f, 0.08f, 0.92f), site.At(cx + k * 1.11f, wall + rise + 0.45f, -depth * 0.5f - 1.9f + i * 1.9f), new Vector3(0.05f, 0.7f, 1.6f), site.Turn);
                }
                site.Detail(stone, cx, 3.55f, 0.06f, 4.4f, 0.3f, 0.26f);
                var shutter = Mat("Shutter", 0.50f, 0.54f, 0.56f, 0.4f);
                if (s > 0) site.Solid("Shutter", cx, doorHeight * 0.5f, -0.12f, doorHalf * 2f, doorHeight, 0.1f, zinc);
                else
                {
                    // This one rolls up.
                    var roll = new GameObject("Roll Door").transform;
                    roll.SetParent(site.Root);
                    roll.SetPositionAndRotation(site.At(cx, doorHeight, -0.12f), site.Turn);
                    roll.gameObject.AddComponent<RollDoor>();
                    var curtain = Part(roll, new Vector3(0f, -doorHeight * 0.5f, 0f), new Vector3(doorHalf * 2f, doorHeight, 0.08f), shutter);
                    curtain.gameObject.AddComponent<BoxCollider>();
                    for (int i = 0; i < 16; i++) Part(roll, new Vector3(0f, -0.1f - i * 0.21f, 0f), new Vector3(doorHalf * 2f, 0.07f, 0.13f), shutter);
                    Part(roll, new Vector3(0f, -doorHeight + 0.12f, 0.08f), new Vector3(0.5f, 0.05f, 0.06f), Mat("GoodsYellow", 0.95f, 0.74f, 0.28f));
                    entrance = curtain.gameObject.AddComponent<Property>();
                    site.Detail(stone, cx, doorHeight - 0.02f, -0.34f, doorHalf * 2f + 0.3f, 0.4f, 0.36f);
                }
                for (int k = -1; k <= 1; k += 2)
                {
                    var foot = site.At(cx + k * 2.4f, 0f, 0.55f);
                    bag.Tube(Mat("GoodsYellow", 0.95f, 0.74f, 0.28f), new[] { foot, foot + Vector3.up * 0.95f }, 0.09f, 10);
                }
            }
            BuildLaboratory(site, goods, wide, depth, wall, rise, entrance);
            for (int i = 0; i <= 2; i++) site.Detail(brick, -wide + i * wide, wall * 0.5f, 0.05f, 0.5f, wall, 0.24f);
            // Side and back windows with small panes
            foreach (float x in new[] { -7.2f, -2.4f, 2.4f, 7.2f }) site.Window("SteelWindow", x, 3.1f, -depth, 2.6f, 1.3f);
            for (int s = -1; s <= 1; s += 2)
            {
                for (int i = 0; i < 3; i++)
                {
                    var window = site.Solid("SteelWindow", s * wide, 3.1f, -2.4f - i * 3.4f, 0.1f, 1.3f, 2.2f, Mat("Glass", 0.20f, 0.32f, 0.38f, 0.8f), solid: false);
                    window.transform.rotation = site.Turn;
                }
            }
            foreach (float x in new[] { -8.6f, 0f, 8.6f }) ArtLibrary.Spawn("industrial_wall_lamp", site.Root, site.At(x, 3.7f, 0.25f), 90f);

            // Fenced yard with containers
            void Fence(Vector3 from, float yaw, int count)
            {
                var along = Quaternion.Euler(0f, yaw, 0f) * Vector3.right;
                for (int i = 0; i < count; i++) ArtLibrary.Spawn("modular_chainlink_fence", group, from + along * (1.9f * (i + 0.5f)), yaw, 1f, name => name == "modular_chainlink_fence_double");
                for (int i = 0; i <= count; i++) ArtLibrary.Spawn("modular_chainlink_fence", group, from + along * (1.9f * i), yaw, 1f, name => name == "modular_chainlink_fence_post");
                var body = new GameObject("FenceBody").AddComponent<BoxCollider>();
                body.transform.SetParent(group);
                body.transform.SetPositionAndRotation(from + along * (0.95f * count) + Vector3.up, Quaternion.Euler(0f, yaw, 0f));
                body.size = new Vector3(1.9f * count, 2f, 0.15f);
                for (int w = 0; w < 3; w++) Wire(from + Vector3.up * (1.95f + w * 0.12f), from + along * (1.9f * count) + Vector3.up * (1.95f + w * 0.12f), 0.02f, 0.008f);
            }
            Fence(new Vector3(115.7f, 0.04f, 10.2f), 90f, 4);
            Fence(new Vector3(115.7f, 0.04f, 33.6f), 90f, 9);
            Container(group, new Vector3(106.3f, 0.04f, 7f), 0f, Mat("DoorTeal", 0.16f, 0.48f, 0.48f));
            Container(group, new Vector3(109.1f, 0.04f, 7.5f), 0f, Mat("ContainerOrange", 0.88f, 0.48f, 0.20f));
            Container(group, new Vector3(107.3f, 2.56f, 7.2f), 5f, Mat("TaxiRed", 0.80f, 0.20f, 0.16f));
            Container(group, new Vector3(108.2f, 0.04f, 27f), 90f, Mat("PoliceNavy", 0.16f, 0.22f, 0.36f));
            foreach (var spot in new[] { new Vector3(112.5f, 0.04f, 24.5f), new Vector3(113.2f, 0.04f, 25f), new Vector3(112.9f, 0.04f, 23.8f) }) ArtLibrary.Spawn("barrel_03", group, spot, spot.x * 50f);
            for (int i = 0; i < 3; i++) ArtLibrary.Spawn("old_tyre", group, new Vector3(111f, 0.04f + i * 0.19f, 30.5f), i * 40f);
            Dumpster(group, new Vector3(114f, 0.04f, 4.5f), -90f);

            Camper(group, new Vector3(124.1f, 0f, 24f), 0f);
        }

        /// <summary>The old motorhome with brown stripes that never moves.</summary>
        static void Camper(Transform group, Vector3 position, float yaw)
        {
            var site = new Site(group, "Camper", position, yaw);
            var cream = Mat("CamperCream", 0.86f, 0.80f, 0.64f, 0.45f);
            var brown = Mat("CamperBrown", 0.45f, 0.22f, 0.15f, 0.45f);
            var tan = Mat("CamperTan", 0.66f, 0.48f, 0.30f, 0.45f);
            var glass = Mat("CarGlass", 0.05f, 0.07f, 0.08f, 0.92f);
            var black = Mat("CarTrim", 0.06f, 0.06f, 0.065f, 0.35f);
            var chrome = Mat("Chrome", 0.70f, 0.72f, 0.74f, 0.85f);
            var rubber = Mat("Rubber", 0.045f, 0.045f, 0.05f, 0.2f);
            var body = site.Root.gameObject.AddComponent<BoxCollider>();
            body.center = site.At(0f, 1.5f, 0f);
            body.size = new Vector3(2.3f, 3f, 7.4f);

            site.Detail(black, 0f, 0.45f, 0f, 2.0f, 0.3f, 6.9f);
            site.Detail(cream, 0f, 1.72f, -0.75f, 2.3f, 2.3f, 5.7f);
            site.Detail(cream, 0f, 2.5f, 2.35f, 2.2f, 0.95f, 1.5f);
            site.Detail(cream, 0f, 1.15f, 2.55f, 2.0f, 0.95f, 1.5f);
            site.Detail(cream, 0f, 0.85f, 3.3f, 1.9f, 0.6f, 0.9f);
            site.Detail(tan, 0f, 0.72f, -0.75f, 2.33f, 0.34f, 5.72f);
            site.Detail(brown, 0f, 1.02f, -0.75f, 2.33f, 0.12f, 5.72f);
            site.Detail(brown, 0f, 2.42f, -0.75f, 2.33f, 0.16f, 5.72f);
            site.Detail(tan, 0f, 2.24f, -0.75f, 2.33f, 0.08f, 5.72f);
            site.Detail(brown, 0f, 2.42f, 2.35f, 2.23f, 0.16f, 1.52f);
            for (int i = 0; i < 9; i++) site.Detail(Mat("CamperSeam", 0.70f, 0.64f, 0.50f, 0.4f), 0f, 1.22f + i * 0.11f, -0.75f, 2.31f, 0.012f, 5.71f);
            site.Detail(glass, 0f, 1.78f, 3.02f, 1.75f, 0.62f, 0.5f, pitch: -28f);
            site.Detail(glass, 0f, 1.7f, -3.61f, 1.3f, 0.7f, 0.04f);
            for (int s = -1; s <= 1; s += 2)
            {
                site.Detail(glass, s * 1.01f, 1.72f, 2.6f, 0.04f, 0.5f, 0.8f);
                foreach (float z in new[] { 0.9f, -0.9f, -2.5f }) site.Detail(glass, s * 1.155f, 1.72f, z, 0.03f, 0.62f, z > 0f ? 1.3f : 1.0f);
                site.Detail(glass, s * 1.105f, 2.62f, 2.35f, 0.03f, 0.35f, 0.9f);
                foreach (float z in new[] { 2.5f, -2.0f })
                {
                    bag.Tube(rubber, new[] { site.At(s * 0.72f, 0.38f, z), site.At(s * 1.03f, 0.38f, z) }, 0.38f, 18);
                    bag.Disc(rubber, site.At(s * 1.03f, 0.38f, z), site.Facing(s, 0f, 0f), 0.38f);
                    bag.Disc(chrome, site.At(s * 1.04f, 0.38f, z), site.Facing(s, 0f, 0f), 0.22f);
                    bag.Disc(black, site.At(s * 1.05f, 0.38f, z), site.Facing(s, 0f, 0f), 0.07f);
                }
                site.Detail(Mat("HeadLens", 0.88f, 0.88f, 0.84f, 0.9f), s * 0.7f, 0.95f, 3.76f, 0.3f, 0.2f, 0.04f);
                site.Detail(Mat("TailLens", 0.55f, 0.05f, 0.04f, 0.8f), s * 0.95f, 0.85f, -3.63f, 0.18f, 0.34f, 0.05f);
                site.Detail(chrome, s * 1.2f, 1.6f, 3.15f, 0.16f, 0.26f, 0.06f);
            }
            site.Detail(black, 0f, 0.92f, 3.76f, 0.9f, 0.24f, 0.03f);
            site.Detail(chrome, 0f, 0.55f, 3.82f, 2.0f, 0.16f, 0.12f);
            site.Detail(chrome, 0f, 0.55f, -3.7f, 2.1f, 0.16f, 0.14f);
            site.Detail(tan, 1.17f, 1.5f, -0.05f, 0.02f, 1.75f, 0.62f);
            site.Detail(cream, 0f, 2.98f, -1f, 0.8f, 0.24f, 1.1f);
            for (int s = -1; s <= 1; s += 2) site.Detail(chrome, s * 0.95f, 3.05f, -1.2f, 0.04f, 0.04f, 4f);
            for (int i = 0; i < 4; i++) site.Detail(chrome, 0f, 2.98f, -3f + i * 1.25f, 1.94f, 0.03f, 0.03f);
        }

        // Motel

        static void BuildMotel()
        {
            var group = Group("Motel");
            var wall = Mat("WallSand", 0.84f, 0.72f, 0.58f);
            var teal = Mat("DoorTeal", 0.16f, 0.48f, 0.48f);
            var stone = Mat("Concrete", 0.56f, 0.56f, 0.54f);
            var iron = Mat("Iron", 0.07f, 0.07f, 0.075f, 0.4f);
            var trim = Mat("Trim", 0.95f, 0.91f, 0.82f);
            var site = new Site(group, "Motel Rooms", new Vector3(138.4f, 0.04f, -51f), 0f);
            const float width = 24f, height = 6.2f, depth = 6.5f;
            Box("Yard", group, new Vector3(139.5f, -0.40f, -42f), new Vector3(25f, 0.93f, 17.9f), stone);
            site.Solid("Body", 0f, (height + 3.05f) * 0.5f, -depth * 0.5f, width, height - 2.95f, depth, wall);
            BuildMotelRoom(site, width, depth, wall);
            site.Solid("Parapet", 0f, height + 0.15f, -depth * 0.5f + 0.7f, width + 0.3f, 0.3f, depth + 1.8f, trim);
            site.Solid("Gallery", 0f, 3.05f, 0.8f, width, 0.2f, 1.6f, stone);
            for (int i = 0; i < 7; i++)
            {
                float x = -width * 0.5f + 0.4f + i * (width - 0.8f) / 6f;
                site.Solid("Post", x, height * 0.5f, 1.5f, 0.16f, height, 0.16f, teal);
            }
            foreach (float y in new[] { 3.5f, 3.85f, 4.15f }) site.Detail(iron, 0f, y, 1.52f, width, 0.05f, 0.05f);
            for (float x = -width * 0.5f; x <= width * 0.5f; x += 0.28f) site.Detail(iron, x, 3.65f, 1.52f, 0.025f, 1.0f, 0.025f);
            for (int floor = 0; floor < 2; floor++)
            {
                for (int room = 0; room < 6; room++)
                {
                    if (floor == 0 && room == 4) continue;
                    float x = -width * 0.5f + 1.9f + room * 3.95f, y = floor * 3.15f;
                    site.Solid("Door", x - 0.9f, y + 1.05f, 0f, 0.96f, 2.1f, 0.2f, teal);
                    site.Window("Window", x + 0.75f, y + 1.55f, 0f, 1.5f, 1.2f);
                }
            }
            // Stairs at the end of the gallery
            for (int i = 0; i < 14; i++) site.Solid("Step", width * 0.5f + 0.75f, 0.11f + i * 0.225f, 5.2f - i * 0.34f, 1.3f, 0.225f, 0.36f, stone);
            site.Solid("Landing", width * 0.5f + 0.75f, 3.05f, 0.25f, 1.5f, 0.2f, 1.5f, stone);

            // Pool
            var tile = Mat("PlazaTile", 0.84f, 0.62f, 0.50f);
            Box("PoolDeck", group, new Vector3(117f, -0.33f, -46f), new Vector3(14f, 0.9f, 10f), tile);
            for (int s = -1; s <= 1; s += 2)
            {
                Box("PoolRim", group, new Vector3(117f, 0.18f, -46f + s * 2.9f), new Vector3(9.4f, 0.14f, 0.5f), trim);
                Box("PoolRim", group, new Vector3(117f + s * 4.45f, 0.18f, -46f), new Vector3(0.5f, 0.14f, 5.4f), trim);
            }
            Box("Pool", group, new Vector3(117f, 0.135f, -46f), new Vector3(8.5f, 0.03f, 5.4f), Mat("PoolWater", 0.10f, 0.62f, 0.72f, 0.95f), solid: false);
            var pool = new GameObject("PoolBody").AddComponent<BoxCollider>();
            pool.transform.SetParent(group);
            pool.transform.position = new Vector3(117f, 0.7f, -46f);
            pool.size = new Vector3(8.5f, 1.4f, 5.4f);
            foreach (float x in new[] { 112.6f, 114.8f, 119.2f, 121.4f })
            {
                var chair = new Site(group, "Lounger", new Vector3(x, 0.12f, -42f), 180f);
                chair.Detail(trim, 0f, 0.3f, 0.3f, 0.6f, 0.07f, 1.3f);
                chair.Detail(trim, 0f, 0.52f, -0.52f, 0.6f, 0.07f, 0.7f, pitch: -42f);
                for (int i = 0; i < 4; i++) chair.Detail(trim, i % 2 == 0 ? 0.25f : -0.25f, 0.14f, i < 2 ? 0.8f : -0.2f, 0.05f, 0.3f, 0.05f);
            }
            foreach (var spot in new[] { new Vector3(108f, 0.04f, -38f), new Vector3(124.8f, 0.04f, -39f), new Vector3(109f, 0.04f, -54f) }) Palm(group, spot);
            foreach (var spot in new[] { new Vector3(117f, 0.04f, -55.5f), new Vector3(106.5f, 0.04f, -47f) }) Tree(group, spot, 1.3f);

            // Parking and the tall sign
            var paint = Mat("RoadPaint", 0.90f, 0.84f, 0.62f);
            for (int i = 0; i < 8; i++) bag.Box(paint, new Vector3(129.5f + i * 2.9f, 0.075f, -45.2f), new Vector3(0.1f, 0.01f, 4.6f), Quaternion.identity);
            Car(group, new Vector3(133.9f, 0.065f, -45f), 180f, Mat("WallMint", 0.55f, 0.78f, 0.68f));
            Car(group, new Vector3(145.4f, 0.065f, -45f), 0f, Mat("WallLilac", 0.68f, 0.58f, 0.74f));
            var pole = new Vector3(129f, Curb, -34f);
            Box("SignPole", group, pole + Vector3.up * 3.4f, new Vector3(0.3f, 7f, 0.3f), Mat("Metal", 0.24f, 0.27f, 0.29f));
            NeonSign(group, "Motel", pole + new Vector3(0f, 5f, 0.25f), Vector3.right, 1.25f, 5f, new Color(1f, 0.25f, 0.30f), new Color(1f, 0.75f, 0.25f), bothSides: true);
        }

        // Wooden houses

        static void BuildCottages()
        {
            var group = Group("Las Casitas");
            var paints = new[]
            {
                Mat("WallSidingCream", 0.88f, 0.84f, 0.70f), Mat("WallSidingSage", 0.60f, 0.70f, 0.58f), Mat("WallSidingBlue", 0.56f, 0.66f, 0.74f),
                Mat("WallSidingGray", 0.68f, 0.68f, 0.66f), Mat("WallSidingRose", 0.80f, 0.60f, 0.54f)
            };
            const float north = 0f, south = 180f;
            var homes = new[]
            {
                (new Vector3(133.6f, 0.04f, 18f), south), (new Vector3(146.4f, 0.04f, 18f), south), (new Vector3(170.2f, 0.04f, 18f), south), (new Vector3(184f, 0.04f, 18f), south),
                (new Vector3(208.4f, 0.04f, 18f), south), (new Vector3(222.6f, 0.04f, 18f), south),
                (new Vector3(208.4f, 0.04f, -2.5f), north), (new Vector3(222.6f, 0.04f, -2.5f), north), (new Vector3(215.5f, 0.04f, -17.8f), south),
                (new Vector3(208.4f, 0.04f, -36.5f), north), (new Vector3(222.6f, 0.04f, -36.5f), north), (new Vector3(207f, 0.04f, -52f), -90f)
            };
            for (int i = 0; i < homes.Length; i++) Cottage(group, homes[i].Item1, homes[i].Item2, paints[i % paints.Length], i);
            foreach (var spot in new[]
            {
                new Vector3(150f, 0.04f, 31f), new Vector3(130f, 0.04f, 32f), new Vector3(177f, 0.04f, 30f), new Vector3(167f, 0.04f, 32f), new Vector3(188f, 0.04f, 31f),
                new Vector3(203.8f, 0.04f, 31f), new Vector3(216f, 0.04f, 32f), new Vector3(228f, 0.04f, 30f), new Vector3(204.5f, 0.04f, -14f), new Vector3(227.5f, 0.04f, -15f),
                new Vector3(218f, 0.04f, -50f), new Vector3(226f, 0.04f, -55f), new Vector3(215.5f, 0.04f, -42f)
            }) Tree(group, spot, 1.15f + Mathf.Repeat(spot.x * 0.31f, 0.5f));
            Car(group, new Vector3(198.4f, 0f, 20f), 0f, Mat("WallCoral", 0.90f, 0.53f, 0.42f));
            Car(group, new Vector3(215f, 0f, 4.6f), 90f, Mat("WallMint", 0.55f, 0.78f, 0.68f));
            Car(group, new Vector3(155.6f, 0f, 22f), 180f, Mat("CarGray", 0.42f, 0.43f, 0.42f));
        }

        static void Cottage(Transform parent, Vector3 front, float yaw, Material siding, int index)
        {
            const float width = 8.4f, height = 3.3f, depth = 7f;
            House(parent, "Cottage " + index, front, yaw, width, height, depth, siding, sloped: true, roof: Mat("RoofShingle", 0.30f, 0.29f, 0.30f));
            var site = new Site(parent, "Porch " + index, front, yaw);
            var wood = Mat("Wood", 0.52f, 0.37f, 0.25f);
            var trim = Mat("Trim", 0.95f, 0.91f, 0.82f);
            var shingle = Mat("RoofShingle", 0.30f, 0.29f, 0.30f);
            float side = index % 2 == 0 ? 1f : -1f;
            site.Solid("Base", 0f, 0.05f, 1.0f, 4.6f, 0.22f, 2f, wood);
            site.Detail(shingle, 0f, 2.86f, 1.05f, 5.2f, 0.1f, 2.5f, pitch: 11f);
            for (int s = -1; s <= 1; s += 2)
            {
                site.Solid("Post", s * 2.15f, 1.35f, 1.85f, 0.14f, 2.5f, 0.14f, trim);
                foreach (float y in new[] { 0.45f, 0.9f }) site.Detail(trim, s * 1.45f, y, 1.85f, 1.3f, 0.06f, 0.06f);
                for (int i = 0; i < 6; i++) site.Detail(trim, s * (0.9f + i * 0.24f), 0.62f, 1.85f, 0.04f, 0.6f, 0.04f);
            }
            site.Detail(DarkBrick, side * 2.6f, height + 1.15f, -depth * 0.72f, 0.7f, 2.2f, 0.7f);
            site.Detail(Mat("Concrete", 0.56f, 0.56f, 0.54f), 0f, 0.0f, 2.35f, 1.4f, 0.06f, 1.7f);

            // Picket fence along the front with a gap for the path
            for (int s = -1; s <= 1; s += 2)
            {
                foreach (float y in new[] { 0.3f, 0.65f }) site.Detail(trim, s * 3.35f, y, 3.0f, 4.7f, 0.06f, 0.04f);
                for (int i = 0; i < 19; i++) site.Detail(trim, s * (1.05f + i * 0.255f), 0.45f, 3.03f, 0.1f, 0.85f, 0.03f);
                var body = new GameObject("PicketBody").AddComponent<BoxCollider>();
                body.transform.SetParent(site.Root);
                body.transform.SetPositionAndRotation(site.At(s * 3.35f, 0.5f, 3f), site.Turn);
                body.size = new Vector3(4.7f, 1f, 0.1f);
            }
            site.Detail(wood, side * 1.3f, 0.55f, 3.35f, 0.08f, 1.1f, 0.08f);
            site.Detail(siding, side * 1.3f, 1.15f, 3.35f, 0.22f, 0.22f, 0.42f);
        }
    }
}
