using System.Linq;
using MareaBaja.Gameplay;
using UnityEditor;
using UnityEngine;

namespace MareaBaja.EditorTools
{
    /// <summary>Small things that make every district of Puerto Calma its own: shared pieces.</summary>
    public static partial class SandboxBuilder
    {
        static System.Random chance;
        static Transform corners;

        static float Between(float from, float to) => from + (float)chance.NextDouble() * (to - from);

        /// <summary>It runs before the navigation bake, so people walk around the new things.</summary>
        static void BuildCorners()
        {
            chance = new System.Random(11);
            corners = Group("Corners");
            Physics.SyncTransforms();
            DetailFences();
            DetailContainers();
            DetailAvenues();
            DetailHill();
            DetailShipyard();
            DetailBeach();
            DetailPier();
            DetailPlaza();
        }

        // Materials

        static Material Cloth(string name, float r, float g, float b) => Leaves("Cloth" + name, new Color(r, g, b) * 1.15f, new Color(r, g, b) * 1.15f, 0.35f);

        static Material[] PartyColors => new[] { Cloth("Coral", 0.90f, 0.28f, 0.18f), Cloth("Sun", 0.95f, 0.68f, 0.14f), Cloth("Teal", 0.08f, 0.52f, 0.54f), Cloth("Pink", 0.90f, 0.36f, 0.56f), Cloth("Cream", 0.95f, 0.90f, 0.78f) };

        static Material Bulb => ArtLibrary.Tube("Bulb", new Color(1f, 0.72f, 0.36f));

        static Material Painted(string mural)
        {
            var material = ArtLibrary.Simple("Mural-" + mural, "Marea Baja/Surface");
            material.SetTexture("_Albedo", AssetDatabase.LoadAssetAtPath<Texture2D>($"{Root}/Art/Murals/{mural}.jpg"));
            material.SetFloat("_ModelUV", 1f);
            material.EnableKeyword("_MODEL_UV");
            material.SetColor("_BaseColor", new Color(0.84f, 0.82f, 0.80f));
            material.SetFloat("_Grime", 0.15f);
            material.SetFloat("_Gloss", 0.5f);
            EditorUtility.SetDirty(material);
            return material;
        }

        // Pieces

        /// <summary>Only the body, for things that are drawn by the bag.</summary>
        static void Solid(Vector3 center, Vector3 size, float yaw = 0f)
        {
            var body = new GameObject("Solid").AddComponent<BoxCollider>();
            body.transform.SetParent(corners);
            body.transform.SetPositionAndRotation(center, Quaternion.Euler(0f, yaw, 0f));
            body.size = size;
        }

        static void Mural(string name, Vector3 center, Vector3 outside, float width, float height)
        {
            bag.Box(Mat("Trim", 0.95f, 0.91f, 0.82f), center - outside * 0.02f, new Vector3(width + 0.16f, height + 0.16f, 0.1f), Quaternion.LookRotation(outside));
            bag.Pane(Painted(name), center + outside * 0.034f, outside, width, height);
        }

        /// <summary>Wooden leaves beside a window without bars, and flowers under some of them.</summary>
        static void Shutters(Vector3 center, Quaternion turn, float width, float height, float seed, bool isLow)
        {
            bool hasBars = isLow && seed < 0.6f;
            if (!hasBars)
            {
                var colors = new[] { Mat("ShutterTeal", 0.10f, 0.40f, 0.42f), Mat("ShutterGreen", 0.20f, 0.36f, 0.22f), Mat("ShutterBlue", 0.14f, 0.28f, 0.46f), Mat("ShutterWine", 0.46f, 0.14f, 0.14f) };
                var paint = colors[Mathf.FloorToInt(Mathf.Repeat(center.x * 0.031f + center.z * 0.043f, 1f) * colors.Length) % colors.Length];
                const float leaf = 0.42f;
                for (int s = -1; s <= 1; s += 2)
                {
                    var hinge = center + turn * new Vector3(s * (width * 0.5f + 0.13f), 0f, 0.07f);
                    var open = turn * Quaternion.Euler(0f, s * (6f + seed * 16f), 0f);
                    Vector3 At(float x, float y, float z) => hinge + open * new Vector3(s * x, y, z);
                    foreach (float x in new[] { 0.03f, leaf - 0.03f }) bag.Box(paint, At(x, 0f, 0f), new Vector3(0.06f, height + 0.1f, 0.045f), open);
                    foreach (float y in new[] { -0.5f, 0f, 0.5f }) bag.Box(paint, At(leaf * 0.5f, y * (height + 0.03f), 0f), new Vector3(leaf, 0.07f, 0.045f), open);
                    for (float y = -height * 0.5f + 0.1f; y < height * 0.5f - 0.05f; y += 0.085f) bag.Box(paint, At(leaf * 0.5f, y, 0f), new Vector3(leaf - 0.1f, 0.012f, 0.07f), open * Quaternion.Euler(-35f, 0f, 0f));
                }
            }
            if (Mathf.Repeat(seed * 7.3f, 1f) < (isLow ? 0.35f : 0.6f)) WindowBox(center + turn * new Vector3(0f, -height * 0.5f - 0.2f, 0.28f), turn, width);
        }

        static void WindowBox(Vector3 center, Quaternion turn, float width)
        {
            bag.Box(Mat("ClayPot", 0.62f, 0.32f, 0.20f), center, new Vector3(width, 0.2f, 0.2f), turn, new Vector3(width + 0.06f, 0.2f, 0.26f));
            Flowers(center + Vector3.up * 0.1f, turn, width * 0.9f, 0.16f, 0.26f, Mathf.RoundToInt(width * 14f));
        }

        static Material[] petals;
        static Material Green => Leaves("FlowerLeaves", new Color(0.10f, 0.26f, 0.09f), new Color(0.34f, 0.54f, 0.20f), 0.25f);

        static Material[] Petals => petals != null && petals[0] != null ? petals : petals = new[]
        {
            Leaves("PetalPink", new Color(0.80f, 0.16f, 0.42f), new Color(1f, 0.42f, 0.66f), 0.25f), Leaves("PetalRed", new Color(0.70f, 0.08f, 0.06f), new Color(1f, 0.26f, 0.16f), 0.25f),
            Leaves("PetalYellow", new Color(0.86f, 0.52f, 0.05f), new Color(1f, 0.82f, 0.24f), 0.25f), Leaves("PetalWhite", new Color(0.80f, 0.76f, 0.70f), new Color(1f, 0.98f, 0.92f), 0.25f)
        };

        /// <summary>A bunch of leaves with flowers between them.</summary>
        static void Flowers(Vector3 center, Quaternion turn, float width, float depth, float height, int count, int color = -1)
        {
            var green = Green;
            var colors = Petals;
            if (color < 0) color = chance.Next(colors.Length);
            count = count * 3 / 2;
            for (int i = 0; i < count; i++)
            {
                var root = center + turn * new Vector3(Between(-0.5f, 0.5f) * width, 0f, Between(-0.5f, 0.5f) * depth);
                var side = Quaternion.Euler(0f, Between(0f, 360f), 0f) * Vector3.right;
                var tip = root + Vector3.up * height * Between(0.6f, 1.1f) + side * Between(-0.12f, 0.12f) + turn * Vector3.forward * Between(-0.02f, 0.12f);
                bag.Leaf(green, root, tip, side, 0.05f, Vector3.up, 0f, 0.3f, Between(0.3f, 1f), 0.2f);
                if (i % 2 == 0) Flower(tip, 0.048f, colors[(color + (i % 6 == 0 ? 1 : 0)) % colors.Length]);
            }
        }

        static void Flower(Vector3 heart, float size, Material material)
        {
            float start = Between(0f, 90f);
            var tilt = Quaternion.Euler(Between(-25f, 25f), 0f, Between(-25f, 25f));
            for (int i = 0; i < 4; i++)
            {
                var out1 = tilt * Quaternion.Euler(0f, start + i * 90f, 0f) * new Vector3(0f, 0.25f, 1f);
                bag.Leaf(material, heart, heart + out1 * size, Vector3.Cross(Vector3.up, out1), size * 1.2f, Vector3.up, 0.3f, 0.3f, Between(0.6f, 1f), 0.8f);
            }
        }

        /// <summary>Bougainvillea that falls over a wall.</summary>
        static void Creeper(Vector3 top, Vector3 outside, float width, float fall, int color)
        {
            var along = Vector3.Cross(Vector3.up, outside);
            var colors = Petals;
            var green = Green;
            int count = Mathf.RoundToInt(width * fall * 95f);
            for (int i = 0; i < count; i++)
            {
                float x = Between(-0.5f, 0.5f), reach = fall * (1f - 1.6f * x * x) * (0.75f + 0.25f * Mathf.Sin(x * 17f + top.z));
                float y = Between(-reach, 0.18f);
                var root = top + along * x * width + Vector3.up * y + outside * Between(0.02f, 0.16f);
                var tip = root + (outside * Between(0.2f, 0.8f) + Vector3.down * 0.5f + along * Between(-0.7f, 0.7f)).normalized * Between(0.1f, 0.18f);
                bool blooms = chance.NextDouble() < 0.55;
                bag.Leaf(blooms ? colors[color] : green, root, tip, along + Vector3.up * Between(-0.5f, 0.5f), Between(0.08f, 0.13f), outside + Vector3.up * 0.4f, 0.12f, 0.3f, Between(0.35f, 1f), 0.35f);
            }
        }

        static void Pot(Vector3 foot, float size, int color)
        {
            var clay = Mat("ClayPot", 0.62f, 0.32f, 0.20f);
            bag.Lathe(foot, Quaternion.identity, new[] { (0.13f * size, 0f), (0.19f * size, 0.28f * size), (0.22f * size, 0.28f * size), (0.22f * size, 0.34f * size), (0.17f * size, 0.34f * size) }, 10, clay);
            bag.Ring(foot + Vector3.up * 0.31f * size, 0f, 0.18f * size, 10, Mat("Soil", 0.20f, 0.14f, 0.10f));
            Flowers(foot + Vector3.up * 0.31f * size, Quaternion.identity, 0.26f * size, 0.26f * size, 0.42f * size, 12, color);
        }

        /// <summary>A line of warm bulbs that turn on with the street lamps.</summary>
        static void Garland(Vector3 from, Vector3 to, float sag, float step = 0.75f)
        {
            Wire(Mat("HairBlack", 0.12f, 0.10f, 0.10f), from, to, sag, 0.009f);
            int count = Mathf.Max(2, Mathf.RoundToInt(Vector3.Distance(from, to) / step));
            var bulb = Bulb;
            for (int i = 1; i < count; i++) bag.Ball(bulb, OnWire(from, to, sag, i / (float)count) + Vector3.down * 0.07f, 0.05f, 6);
        }

        static void Pennants(Vector3 from, Vector3 to, float sag)
        {
            Wire(Mat("Rope", 0.72f, 0.62f, 0.44f), from, to, sag, 0.008f);
            int count = Mathf.RoundToInt(Vector3.Distance(from, to) / 0.36f);
            var along = (to - from).normalized;
            var colors = PartyColors;
            for (int i = 1; i < count; i++)
            {
                var root = OnWire(from, to, sag, i / (float)count);
                bag.Leaf(colors[i % colors.Length], root, root + Vector3.down * 0.34f, along, 0.27f, Vector3.Cross(along, Vector3.up), 0f, 0.5f, 0.8f, 0.03f);
            }
        }

        static void Wheel(Vector3 center, Vector3 axis, float radius, Material tire, Material metal)
        {
            var turn = Quaternion.LookRotation(axis);
            const int pieces = 18;
            var rim = Enumerable.Range(0, pieces + 1).Select(i => center + turn * (Quaternion.Euler(0f, 0f, i * 360f / pieces) * Vector3.up * radius)).ToArray();
            bag.Tube(tire, rim, 0.022f, 5);
            for (int i = 0; i < 6; i++) Beam(metal, center, rim[i * 3], 0.006f);
        }

        static void Bicycle(Vector3 foot, float yaw, Material paint)
        {
            var lean = Quaternion.Euler(0f, yaw, 0f) * Quaternion.Euler(0f, 0f, 9f);
            Vector3 At(float y, float z, float x = 0f) => foot + lean * new Vector3(x, y, z);
            var rubber = Mat("Rubber", 0.045f, 0.045f, 0.05f, 0.2f);
            var chrome = Mat("Chrome", 0.70f, 0.72f, 0.74f, 0.85f);
            Wheel(At(0.33f, -0.5f), lean * Vector3.right, 0.31f, rubber, chrome);
            Wheel(At(0.33f, 0.52f), lean * Vector3.right, 0.31f, rubber, chrome);
            void Bar(Vector3 from, Vector3 to, float radius = 0.017f) => bag.Tube(paint, new[] { from, to }, radius, 6);
            Vector3 seat = At(0.76f, -0.2f), pedal = At(0.3f, -0.06f), neck = At(0.78f, 0.36f), back = At(0.33f, -0.5f), front = At(0.33f, 0.52f);
            Bar(seat, pedal); Bar(seat, neck); Bar(pedal, neck); Bar(back, seat, 0.011f); Bar(back, pedal, 0.011f); Bar(neck, front, 0.014f);
            bag.Tube(chrome, new[] { neck, At(0.98f, 0.33f) }, 0.013f, 6);
            bag.Tube(chrome, new[] { At(0.98f, 0.2f, -0.26f), At(0.99f, 0.34f, -0.18f), At(0.99f, 0.34f, 0.18f), At(0.98f, 0.2f, 0.26f) }, 0.012f, 6);
            bag.Box(rubber, At(0.86f, -0.22f), new Vector3(0.13f, 0.05f, 0.26f), lean, new Vector3(0.1f, 0.05f, 0.24f));
            bag.Tube(chrome, new[] { seat, At(0.84f, -0.22f) }, 0.012f, 6);
            bag.Box(Mat("Straw", 0.80f, 0.66f, 0.42f), At(0.92f, 0.56f), new Vector3(0.28f, 0.2f, 0.22f), lean, new Vector3(0.34f, 0.2f, 0.28f));
            Solid(foot + Vector3.up * 0.5f, new Vector3(0.4f, 1f, 1.6f), yaw);
        }

        /// <summary>A wooden boat with a real hull. The pivot is the bottom of its middle and its bow looks north.</summary>
        static void Boat(MeshBag target, Vector3 place, Quaternion turn, float length, float width, float height, Material paint, Material stripe, Material inside, bool hasBenches = true)
        {
            const int stations = 12;
            Vector3 At(float x, float y, float z) => place + turn * new Vector3(x, y, z);
            float Half(float t) => width * 0.5f * (0.72f + 0.28f * Mathf.Sin(Mathf.Min(1f, t * 1.6f) * Mathf.PI * 0.5f)) * Mathf.Sqrt(Mathf.Max(0f, 1f - Mathf.Pow(Mathf.Max(0f, (t - 0.42f) / 0.58f), 2.4f)));
            float Top(float t) => height * (1f + 0.34f * t * t + 0.06f * (1f - t));
            float Keel(float t) => height * 0.62f * Mathf.Pow(Mathf.Max(0f, (t - 0.55f) / 0.45f), 2.6f);
            // From the keel to the edge: bottom, side and painted line.
            Vector3[] Cut(int i, float skin)
            {
                float t = i / (float)stations, z = (t - 0.5f) * length, half = Mathf.Max(0f, Half(t) - skin), low = Keel(t) + skin, top = Top(t);
                return new[] { At(0f, low, z), At(half * 0.74f, Mathf.Lerp(low, top, 0.26f), z), At(half * 0.95f, Mathf.Lerp(low, top, 0.74f), z), At(half, top, z) };
            }
            Vector3 Mirror(Vector3 point)
            {
                var local = Quaternion.Inverse(turn) * (point - place);
                local.x = -local.x;
                return place + turn * local;
            }
            for (int i = 0; i < stations; i++)
            {
                float middle = ((i + 0.5f) / stations - 0.5f) * length;
                var core = At(0f, height * 0.7f, middle);
                Vector3[] a = Cut(i, 0f), b = Cut(i + 1, 0f), c = Cut(i, 0.05f), d = Cut(i + 1, 0.05f);
                for (int k = 0; k < 3; k++)
                {
                    var skin = k == 2 ? stripe : paint;
                    target.Sheet(skin, a[k], b[k], b[k + 1], a[k + 1], core);
                    target.Sheet(skin, Mirror(a[k]), Mirror(b[k]), Mirror(b[k + 1]), Mirror(a[k + 1]), core);
                    // The inside looks towards the middle, so its own inside is far out.
                    var right = At(width * 2f, height * 0.2f, middle);
                    target.Sheet(inside, c[k], d[k], d[k + 1], c[k + 1], right + turn * Vector3.down * 3f);
                    target.Sheet(inside, Mirror(c[k]), Mirror(d[k]), Mirror(d[k + 1]), Mirror(c[k + 1]), Mirror(right) + turn * Vector3.down * 3f);
                }
            }
            var edge = Enumerable.Range(0, stations + 1).Select(i => Cut(i, 0f)[3]).ToArray();
            target.Tube(inside, edge, 0.045f, 6);
            target.Tube(inside, edge.Select(Mirror).ToArray(), 0.045f, 6);
            var stern = Cut(0, 0f);
            var behind = At(0f, height * 0.5f, 0f);
            for (int k = 0; k < 3; k++) target.Sheet(k == 2 ? stripe : paint, stern[k], Mirror(stern[k]), Mirror(stern[k + 1]), stern[k + 1], behind);
            target.Box(inside, At(0f, height * 1.05f, -length * 0.5f + 0.02f), new Vector3(Half(0f) * 2f, 0.07f, 0.1f), turn);
            if (!hasBenches) return;
            foreach (float t in new[] { 0.16f, 0.42f, 0.66f }) target.Box(inside, At(0f, height * 0.72f, (t - 0.5f) * length), new Vector3(Half(t) * 1.84f, 0.05f, 0.28f), turn);
            target.Box(inside, At(0f, height * 0.2f, -length * 0.08f), new Vector3(Half(0.4f) * 1.15f, 0.03f, length * 0.66f), turn);
        }

        static void Coil(Vector3 center, float radius, int turns)
        {
            var rope = Mat("Rope", 0.72f, 0.62f, 0.44f);
            var path = new System.Collections.Generic.List<Vector3>();
            for (int i = 0; i <= turns * 14; i++)
            {
                float t = i / 14f;
                path.Add(center + Quaternion.Euler(0f, t * 360f, 0f) * Vector3.forward * (radius - Mathf.Repeat(t, 2f) * 0.03f) + Vector3.up * (0.025f + t * 0.035f));
            }
            bag.Tube(rope, path, 0.024f, 6);
        }

        static void Lifebuoy(Vector3 center, Vector3 outside, float radius)
        {
            var turn = Quaternion.LookRotation(outside);
            var red = Mat("TaxiRed", 0.80f, 0.20f, 0.16f);
            var cream = Mat("Trim", 0.95f, 0.91f, 0.82f);
            for (int i = 0; i < 8; i++)
            {
                var arc = Enumerable.Range(0, 5).Select(k => center + turn * (Quaternion.Euler(0f, 0f, i * 45f + k * 11.25f) * Vector3.up * radius)).ToArray();
                bag.Tube(i % 2 == 0 ? red : cream, arc, 0.07f, 8);
            }
        }

        static void Crate(Vector3 foot, float yaw, Vector3 size, Material content = null)
        {
            var wood = Mat("PalletWood", 0.62f, 0.48f, 0.32f);
            var turn = Quaternion.Euler(0f, yaw, 0f);
            Vector3 At(float x, float y, float z) => foot + turn * new Vector3(x, y, z);
            int slats = Mathf.Max(2, Mathf.RoundToInt(size.y / 0.12f));
            for (int i = 0; i < slats; i++)
            {
                float y = (i + 0.5f) * size.y / slats, tall = size.y / slats * 0.72f;
                for (int s = -1; s <= 1; s += 2)
                {
                    bag.Box(wood, At(0f, y, s * size.z * 0.5f), new Vector3(size.x, tall, 0.018f), turn);
                    bag.Box(wood, At(s * size.x * 0.5f, y, 0f), new Vector3(0.018f, tall, size.z), turn);
                }
            }
            for (int i = 0; i < 4; i++) bag.Box(wood, At((i % 2 == 0 ? 1f : -1f) * (size.x * 0.5f - 0.03f), size.y * 0.5f, (i < 2 ? 1f : -1f) * (size.z * 0.5f - 0.03f)), new Vector3(0.05f, size.y, 0.05f), turn);
            bag.Box(wood, At(0f, 0.02f, 0f), new Vector3(size.x, 0.03f, size.z), turn);
            if (content == null) return;
            for (float x = -size.x * 0.5f + 0.09f; x < size.x * 0.5f - 0.05f; x += 0.14f)
            {
                for (float z = -size.z * 0.5f + 0.09f; z < size.z * 0.5f - 0.05f; z += 0.14f) bag.Ball(content, At(x + Between(-0.02f, 0.02f), size.y * 0.9f + Between(0f, 0.05f), z), 0.078f, 7);
            }
        }

        static void Pallet(Vector3 foot, float yaw, int count)
        {
            var wood = Mat("PalletWood", 0.62f, 0.48f, 0.32f);
            for (int p = 0; p < count; p++)
            {
                var turn = Quaternion.Euler(0f, yaw + Between(-4f, 4f), 0f);
                Vector3 At(float x, float y, float z) => foot + turn * new Vector3(x, y + p * 0.15f, z);
                for (int i = 0; i < 7; i++) bag.Box(wood, At(0f, 0.13f, -0.54f + i * 0.18f), new Vector3(1.2f, 0.022f, 0.12f), turn);
                for (int i = -1; i <= 1; i++) bag.Box(wood, At(i * 0.54f, 0.065f, 0f), new Vector3(0.1f, 0.1f, 1.1f), turn);
            }
            Solid(foot + Vector3.up * count * 0.075f, new Vector3(1.2f, count * 0.15f, 1.15f), yaw);
        }

        // Things that were flat

        /// <summary>The fence at the edge of both towns gets posts, boards and gaps.</summary>
        static void DetailFences()
        {
            var wood = Mat("FenceWood", 0.46f, 0.36f, 0.27f);
            var dark = Mat("FenceDark", 0.36f, 0.27f, 0.20f);
            foreach (var fence in level.GetComponentsInChildren<MeshRenderer>(true).Where(r => r.name == "Fence").ToArray())
            {
                var box = fence.transform;
                var size = box.localScale;
                bool alongX = size.x > size.z;
                float length = Mathf.Max(size.x, size.z), foot = box.position.y - size.y * 0.5f;
                var turn = Quaternion.Euler(0f, alongX ? 0f : 90f, 0f);
                Vector3 At(float x, float y, float z) => new Vector3(box.position.x, foot, box.position.z) + turn * new Vector3(x, y, z);
                for (float x = -length * 0.5f + 0.1f; x < length * 0.5f; x += 0.21f)
                {
                    float tall = Between(1.38f, 1.62f);
                    bag.Box(chance.Next(4) == 0 ? dark : wood, At(x, tall * 0.5f, Between(-0.015f, 0.015f)), new Vector3(Between(0.15f, 0.19f), tall, 0.03f), turn * Quaternion.Euler(0f, 0f, Between(-1.6f, 1.6f)));
                }
                for (float x = -length * 0.5f; x <= length * 0.5f; x += 2.5f) bag.Box(dark, At(x, 0.85f, -0.07f), new Vector3(0.12f, 1.7f, 0.12f), turn);
                foreach (float y in new[] { 0.45f, 1.2f }) bag.Box(dark, At(0f, y, -0.04f), new Vector3(length, 0.09f, 0.05f), turn);
                fence.enabled = false;
            }
        }

        /// <summary>Waves in the metal, doors with bars and the frame of every container.</summary>
        static void DetailContainers()
        {
            var steel = Mat("Steel", 0.62f, 0.66f, 0.70f, 0.45f);
            var cream = Mat("Trim", 0.95f, 0.91f, 0.82f);
            foreach (var body in level.GetComponentsInChildren<MeshRenderer>(true).Where(r => r.name == "Body" && r.transform.parent.name == "Container"))
            {
                var paint = body.sharedMaterial;
                var center = body.transform.position;
                var turn = body.transform.rotation;
                Vector3 At(float x, float y, float z) => center + turn * new Vector3(x, y, z);
                for (int s = -1; s <= 1; s += 2)
                {
                    for (float z = -2.72f; z < 2.8f; z += 0.3f) bag.Box(paint, At(s * 1.215f, 0f, z), new Vector3(0.05f, 2.2f, 0.19f), turn, new Vector3(0.05f, 2.2f, 0.19f));
                    foreach (float z in new[] { -2.95f, 2.95f }) bag.Box(paint, At(s * 1.19f, 0f, z), new Vector3(0.14f, 2.54f, 0.14f), turn);
                    foreach (float y in new[] { -1.19f, 1.19f })
                    {
                        bag.Box(paint, At(s * 1.2f, y, 0f), new Vector3(0.12f, 0.16f, 5.9f), turn);
                        bag.Box(paint, At(0f, y, s * 2.97f), new Vector3(2.4f, 0.16f, 0.12f), turn);
                    }
                    for (float x = -0.95f; x < 1f; x += 0.3f) bag.Box(paint, At(x, 0f, -3.01f), new Vector3(0.18f, 2.2f, 0.05f), turn);
                    foreach (float x in new[] { 0.25f, 0.8f })
                    {
                        bag.Tube(steel, new[] { At(s * x, -1.1f, 3.06f), At(s * x, 1.1f, 3.06f) }, 0.022f, 6);
                        bag.Box(steel, At(s * (x + 0.1f), -0.25f, 3.07f), new Vector3(0.22f, 0.04f, 0.04f), turn);
                    }
                    bag.Box(cream, At(s * 1.245f, 0.78f, 1.9f), new Vector3(0.012f, 0.16f, 1.1f), turn);
                    bag.Box(cream, At(s * 1.245f, 0.54f, 2.1f), new Vector3(0.012f, 0.1f, 0.7f), turn);
                }
                bag.Box(Mat("CarTrim", 0.06f, 0.06f, 0.065f, 0.35f), At(0f, 0f, 3.01f), new Vector3(0.03f, 2.2f, 0.03f), turn);
                for (float z = -2.7f; z < 2.8f; z += 0.45f) bag.Box(paint, At(0f, 1.26f, z), new Vector3(2.2f, 0.04f, 0.24f), turn);
            }
        }

        // Birds

        static void BuildBirds(Transform player)
        {
            var group = new GameObject("Birds").transform;
            chance = new System.Random(23);
            var gray = Mat("PigeonGray", 0.44f, 0.47f, 0.53f, 0.3f);
            var green = Mat("PigeonNeck", 0.18f, 0.36f, 0.34f, 0.5f);
            var dark = Mat("PigeonDark", 0.22f, 0.24f, 0.28f, 0.3f);
            var white = Mat("GullWhite", 0.94f, 0.94f, 0.92f, 0.3f);
            var wing = Mat("GullGray", 0.58f, 0.62f, 0.67f, 0.3f);
            var orange = Mat("BirdOrange", 0.95f, 0.56f, 0.12f, 0.3f);
            var pigeon = BirdMesh("Pigeon", gray, green, dark, orange);
            var gull = BirdMesh("Gull", white, white, wing, orange);

            void Add(string name, Vector3 center, float spread, int count, float size, GameObject model, Material feathers, bool areGulls)
            {
                var flock = new GameObject(name).AddComponent<Flock>();
                flock.transform.SetParent(group);
                flock.transform.position = center;
                for (int i = 0; i < count; i++)
                {
                    float angle = i * 137.5f, reach = spread * Mathf.Sqrt((i + 0.6f) / count);
                    var bird = Object.Instantiate(model, flock.transform);
                    bird.name = "Bird";
                    bird.SetActive(true);
                    bird.transform.SetPositionAndRotation(center + Quaternion.Euler(0f, angle, 0f) * Vector3.forward * reach, Quaternion.Euler(0f, Between(0f, 360f), 0f));
                    bird.transform.localScale = Vector3.one * size * Between(0.92f, 1.08f);
                    for (int s = -1; s <= 1; s += 2)
                    {
                        var joint = Child(s < 0 ? "LeftWing" : "RightWing", bird.transform, new Vector3(s * 0.045f, 0.19f, 0.01f));
                        joint.localRotation = Quaternion.Euler(0f, 0f, s < 0 ? 78f : -78f);
                        Part(joint, new Vector3(s * 0.11f, 0f, 0f), new Vector3(0.22f, 0.012f, 0.13f), feathers);
                        Part(joint, new Vector3(s * 0.26f, 0f, -0.02f), new Vector3(0.12f, 0.01f, 0.09f), feathers);
                    }
                    foreach (var part in bird.GetComponentsInChildren<Renderer>(true)) part.gameObject.layer = DetailDistance.SmallLayer;
                }
                flock.Configure(player, areGulls);
            }
            Add("Pigeons", new Vector3(4.6f, Curb, -38.2f), 2.1f, 9, 1f, pigeon, gray, false);
            Add("Market Pigeons", new Vector3(-10.4f, Curb, -47.6f), 1.5f, 5, 1f, pigeon, gray, false);
            Add("Gulls", new Vector3(13.6f, 0f, 43.2f), 2.4f, 6, 1.45f, gull, wing, true);
            Add("West Gulls", new Vector3(-37.5f, 0f, 42f), 2.2f, 5, 1.45f, gull, wing, true);
            Object.DestroyImmediate(pigeon);
            Object.DestroyImmediate(gull);
        }

        static GameObject BirdMesh(string name, Material body, Material neck, Material tail, Material beak)
        {
            var root = new GameObject(name);
            var mesh = new MeshBag();
            var lying = Quaternion.Euler(72f, 0f, 0f);
            mesh.Lathe(new Vector3(0f, 0.15f, -0.13f), lying, new[] { (0f, 0f), (0.055f, 0.05f), (0.075f, 0.13f), (0.062f, 0.21f), (0.036f, 0.26f), (0f, 0.28f) }, 8, body);
            mesh.Lathe(new Vector3(0f, 0.2f, 0.07f), Quaternion.Euler(18f, 0f, 0f), new[] { (0.048f, 0f), (0.032f, 0.08f), (0.024f, 0.1f) }, 7, neck);
            mesh.Ball(body == neck ? body : tail, new Vector3(0f, 0.315f, 0.115f), 0.036f, 7);
            mesh.Box(beak, new Vector3(0f, 0.31f, 0.165f), new Vector3(0.016f, 0.014f, 0.05f), Quaternion.Euler(8f, 0f, 0f));
            mesh.Box(tail, new Vector3(0f, 0.145f, -0.17f), new Vector3(0.07f, 0.012f, 0.13f), Quaternion.Euler(-10f, 0f, 0f));
            for (int s = -1; s <= 1; s += 2)
            {
                mesh.Box(beak, new Vector3(s * 0.025f, 0.05f, 0f), new Vector3(0.009f, 0.1f, 0.009f), Quaternion.identity);
                mesh.Box(beak, new Vector3(s * 0.025f, 0.004f, 0.016f), new Vector3(0.026f, 0.006f, 0.045f), Quaternion.identity);
                mesh.Ball(Mat("CarTrim", 0.06f, 0.06f, 0.065f, 0.35f), new Vector3(s * 0.03f, 0.323f, 0.13f), 0.007f, 6);
            }
            mesh.MergeColors();
            mesh.Build(root.transform, $"{Root}/Scenes/TownMesh-{name}.asset", material => true);
            return root;
        }
    }
}
