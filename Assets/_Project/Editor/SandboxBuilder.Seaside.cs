using System.Linq;
using MareaBaja.Gameplay;
using UnityEditor;
using UnityEngine;

namespace MareaBaja.EditorTools
{
    /// <summary>Details of the shipyard, the beach and the pier.</summary>
    public static partial class SandboxBuilder
    {
        static void Erase(string parent, params string[] names)
        {
            foreach (var part in level.GetComponentsInChildren<MeshRenderer>(true).Where(r => names.Contains(r.name) && r.transform.parent.name == parent).ToArray())
            {
                if (part.GetComponent<Collider>() != null) part.enabled = false;
                else Object.DestroyImmediate(part.gameObject);
            }
        }

        static void DetailShipyard()
        {
            var yellow = Mat("CraneYellow", 0.92f, 0.66f, 0.14f, 0.35f);
            var metal = Mat("Metal", 0.24f, 0.27f, 0.29f);
            var wood = Mat("PalletWood", 0.62f, 0.48f, 0.32f);
            var cream = Mat("Trim", 0.95f, 0.91f, 0.82f);
            var rust = Mat("Rust", 0.42f, 0.22f, 0.13f, 0.2f);

            // The crane is a real lattice.
            Erase("Crane", "CraneMast", "CraneArm", "CraneCable", "CraneHook");
            var turn = Quaternion.Euler(0f, -35f, 0f);
            Vector3 Crane(float x, float y, float z) => new Vector3(53f, 0f, 23f) + turn * new Vector3(x, y, z);
            void Lattice(System.Func<float, float, float, Vector3> at, float from, float to, float half, float step)
            {
                for (int i = 0; i < 4; i++)
                {
                    float a = i % 2 == 0 ? half : -half, b = i < 2 ? half : -half;
                    Beam(yellow, at(a, from, b), at(a, to, b), 0.1f);
                }
                int count = Mathf.RoundToInt((to - from) / step);
                for (int i = 0; i < count; i++)
                {
                    float low = Mathf.Lerp(from, to, i / (float)count), high = Mathf.Lerp(from, to, (i + 1f) / count);
                    for (int s = -1; s <= 1; s += 2)
                    {
                        Beam(yellow, at(s * half, low, -half * (i % 2 == 0 ? 1f : -1f)), at(s * half, high, half * (i % 2 == 0 ? 1f : -1f)), 0.05f);
                        Beam(yellow, at(-half * (i % 2 == 0 ? 1f : -1f), low, s * half), at(half * (i % 2 == 0 ? 1f : -1f), high, s * half), 0.05f);
                        Beam(yellow, at(s * half, high, -half), at(s * half, high, half), 0.05f);
                        Beam(yellow, at(-half, high, s * half), at(half, high, s * half), 0.05f);
                    }
                }
            }
            Lattice((a, t, b) => Crane(a, t, b), 1f, 11.6f, 0.42f, 0.95f);
            Lattice((a, t, b) => Crane(a, 11.3f + b, t), -2.6f, 9.4f, 0.32f, 0.85f);
            Beam(yellow, Crane(0f, 11.5f, 0f), Crane(0f, 13.6f, 0f), 0.16f);
            foreach (float z in new[] { 8.8f, 4.6f, -2.4f }) bag.Tube(metal, new[] { Crane(0f, 13.5f, 0f), Crane(0f, 11.6f, z) }, 0.025f, 5);
            foreach (float x in new[] { -0.08f, 0.08f }) bag.Tube(metal, new[] { Crane(x, 11f, 8.4f), Crane(x, 5.2f, 8.4f) }, 0.014f, 4);
            bag.Box(yellow, Crane(0f, 5.05f, 8.4f), new Vector3(0.34f, 0.42f, 0.2f), turn);
            bag.Tube(metal, Enumerable.Range(0, 9).Select(i => Crane(Mathf.Sin(i * 0.52f) * 0.17f, 4.66f - Mathf.Cos(i * 0.52f) * 0.17f + 0.02f, 8.4f)).ToArray(), 0.035f, 6);
            for (int i = 0; i < 24; i++) bag.Box(metal, Crane(0f, 1.3f + i * 0.4f, -0.5f), new Vector3(0.36f, 0.03f, 0.03f), turn);

            // Boats being repaired, in place of the old blocks.
            Erase("Upside Down Boat", "Hull", "HullTop", "Keel", "Stripe");
            var blue = Mat("BoatBlue", 0.14f, 0.34f, 0.56f, 0.4f);
            var red = Mat("BoatRed", 0.70f, 0.20f, 0.15f, 0.4f);
            var planks = Mat("BoatInside", 0.66f, 0.50f, 0.33f);
            Boat(bag, new Vector3(47.5f, 2.35f, 30f), Quaternion.Euler(0f, 15f, 180f), 6.4f, 2.5f, 1.15f, blue, cream, planks);
            Boat(bag, new Vector3(48.4f, 0.72f, 13.4f), Quaternion.Euler(0f, 82f, 0f), 6.2f, 2.3f, 1.2f, red, cream, planks);
            Solid(new Vector3(48.4f, 1.1f, 13.4f), new Vector3(2.2f, 2.2f, 6f), 82f);
            var cradle = Quaternion.Euler(0f, 82f, 0f);
            foreach (float z in new[] { -1.9f, 0f, 1.7f })
            {
                Vector3 At(float x, float y) => new Vector3(48.4f, 0f, 13.4f) + cradle * new Vector3(x, y, z);
                bag.Box(wood, At(0f, 0.62f), new Vector3(0.9f, 0.2f, 0.16f), cradle);
                for (int s = -1; s <= 1; s += 2)
                {
                    Beam(wood, At(s * 1.25f, 0f), At(s * 1.02f, 1.5f), 0.12f);
                    Beam(wood, At(s * 1.2f, 0.06f), At(0f, 0.55f), 0.1f);
                }
            }

            // Around them: ladder, paint, boards on trestles, spools and pallets.
            for (int s = -1; s <= 1; s += 2) Beam(wood, new Vector3(46.6f + s * 0.2f, 0f, 11.2f), new Vector3(46.6f + s * 0.2f, 2.3f, 12.1f), 0.06f);
            for (int i = 1; i < 8; i++) Beam(wood, new Vector3(46.4f, i * 0.29f, 11.2f + i * 0.113f), new Vector3(46.8f, i * 0.29f, 11.2f + i * 0.113f), 0.04f);
            var paints = new[] { red, blue, yellow, cream };
            for (int i = 0; i < 4; i++)
            {
                var can = new Vector3(44.9f + (i % 2) * 0.32f, 0f, 10.9f + (i / 2) * 0.34f);
                bag.Lathe(can, Quaternion.identity, new[] { (0.11f, 0f), (0.11f, 0.24f), (0.1f, 0.24f) }, 12, Mat("Chrome", 0.70f, 0.72f, 0.74f, 0.85f));
                bag.Ring(can + Vector3.up * 0.225f, 0f, 0.1f, 12, paints[i]);
            }
            void Trestle(Vector3 foot, float yaw)
            {
                var rest = Quaternion.Euler(0f, yaw, 0f);
                for (int s = -1; s <= 1; s += 2)
                {
                    bag.Box(wood, foot + rest * new Vector3(0f, 0.74f, s * 0.7f), new Vector3(1f, 0.09f, 0.09f), rest);
                    for (int k = 0; k < 4; k++) Beam(wood, foot + rest * new Vector3((k % 2 == 0 ? 0.42f : -0.42f), 0.72f, s * 0.7f), foot + rest * new Vector3(k % 2 == 0 ? 0.46f : -0.46f, 0f, s * 0.7f + (k < 2 ? 0.24f : -0.24f)), 0.06f);
                }
                for (int i = 0; i < 3; i++) bag.Box(wood, foot + rest * new Vector3(-0.28f + i * 0.27f, 0.81f, Between(-0.12f, 0.12f)), new Vector3(0.23f, 0.045f, 2.5f), rest);
                Solid(foot + Vector3.up * 0.42f, new Vector3(1f, 0.84f, 2.4f), yaw);
            }
            Trestle(new Vector3(56.2f, 0f, 27.6f), 8f);
            void Spool(Vector3 foot, float size)
            {
                bag.Lathe(foot, Quaternion.identity, new[] { (0f, 0f), (0.75f * size, 0f), (0.75f * size, 0.07f), (0.32f * size, 0.07f), (0.32f * size, 0.68f * size), (0.75f * size, 0.68f * size), (0.75f * size, 0.68f * size + 0.07f), (0f, 0.68f * size + 0.07f) }, 18, wood);
                for (int i = 0; i < 5; i++) bag.Tube(metal, Enumerable.Range(0, 19).Select(k => foot + Quaternion.Euler(0f, k * 20f, 0f) * Vector3.forward * 0.42f * size + Vector3.up * (0.15f + i * 0.11f) * size).ToArray(), 0.05f * size, 5);
                Solid(foot + Vector3.up * 0.35f * size, new Vector3(1.35f, 0.75f, 1.35f) * size);
            }
            Spool(new Vector3(56.8f, 0f, 15.6f), 1f);
            Spool(new Vector3(56.9f, 0f, 17.4f), 0.8f);
            Pallet(new Vector3(44.6f, 0f, 27.2f), 10f, 5);
            Pallet(new Vector3(56.7f, 0f, 3.2f), 86f, 3);
            Crate(new Vector3(56.5f, 0.45f, 3.1f), 12f, new Vector3(0.9f, 0.7f, 0.8f));
            Pallet(new Vector3(45.2f, 0f, -19.4f), 4f, 6);
            StreetProp(corners, "barrel_03", new Vector3(56.9f, 0f, 20.2f), 30f);
            StreetProp(corners, "barrel_03", new Vector3(56.3f, 0f, 20.9f), 110f);
            StreetProp(corners, "barrel_03", new Vector3(57.1f, 0f, 21.2f), 200f);
            StreetProp(corners, "propane_tank", new Vector3(45.6f, 0f, 9.9f), 60f);
            for (int i = 0; i < 4; i++) StreetProp(corners, "old_tyre", new Vector3(57.2f, i * 0.19f, 24.6f), i * 50f, solid: i == 0);
            Coil(new Vector3(45.2f, 0f, 29.4f), 0.34f, 5);
            Coil(new Vector3(51.2f, 0f, 27.4f), 0.3f, 4);

            // A ship anchor welcomes people to the shipyard.
            var stand = new Vector3(44.2f, 0f, 33.4f);
            bag.Box(Mat("Concrete", 0.56f, 0.56f, 0.54f), stand + Vector3.up * 0.2f, new Vector3(1.9f, 0.4f, 1.9f), Quaternion.identity, new Vector3(1.7f, 0.4f, 1.7f));
            Solid(stand + Vector3.up * 0.9f, new Vector3(1.7f, 1.8f, 1.7f));
            var iron = Mat("AnchorBlue", 0.13f, 0.24f, 0.34f, 0.45f);
            bag.Tube(iron, new[] { stand + Vector3.up * 0.55f, stand + Vector3.up * 2.5f }, 0.1f, 10);
            bag.Tube(iron, Enumerable.Range(0, 13).Select(i => stand + new Vector3(Mathf.Sin((i - 6) * 0.19f) * 1.05f, 1.55f - Mathf.Cos((i - 6) * 0.19f) * 1.05f, 0f)).ToArray(), 0.1f, 10);
            for (int s = -1; s <= 1; s += 2)
            {
                var tip = stand + new Vector3(s * 0.97f, 1.1f, 0f);
                bag.Box(iron, tip + Vector3.up * 0.1f, new Vector3(0.1f, 0.44f, 0.4f), Quaternion.Euler(0f, 0f, s * -12f), new Vector3(0.05f, 0.44f, 0.03f));
            }
            bag.Tube(iron, new[] { stand + new Vector3(-0.55f, 2.2f, 0f), stand + new Vector3(0.55f, 2.2f, 0f) }, 0.07f, 8);
            bag.Tube(iron, Enumerable.Range(0, 15).Select(i => stand + new Vector3(Mathf.Sin(i * 0.449f) * 0.19f, 2.68f - Mathf.Cos(i * 0.449f) * 0.19f, 0f)).ToArray(), 0.045f, 8);
            for (int i = 0; i < 8; i++) Flowers(stand + Quaternion.Euler(0f, i * 45f, 0f) * new Vector3(0f, 0.4f, 0.66f), Quaternion.identity, 0.5f, 0.3f, 0.3f, 9, i % 2);

            // The warehouse: rails, lamps, pipes and a crane beam over the door.
            Vector3 House(float x, float y, float z) => new Vector3(47f, 0f, -10f) + Quaternion.Euler(0f, -90f, 0f) * new Vector3(x, y, z);
            var front = Quaternion.Euler(0f, -90f, 0f);
            bag.Box(metal, House(-2f, 4.12f, 0.16f), new Vector3(5.6f, 0.3f, 0.34f), front);
            Beam(yellow, House(-2f, 6.1f, -0.4f), House(-2f, 6.1f, 2.4f), 0.2f);
            bag.Tube(metal, new[] { House(-2f, 6f, 2.1f), House(-2f, 4.9f, 2.1f) }, 0.02f, 5);
            bag.Box(yellow, House(-2f, 4.8f, 2.1f), new Vector3(0.24f, 0.3f, 0.2f), front);
            foreach (float x in new[] { -7.4f, 7.4f }) bag.Tube(rust, new[] { House(x, 0.2f, 0.12f), House(x, 6.2f, 0.12f) }, 0.07f, 8);
            for (float x = -7.6f; x < 7.8f; x += 0.42f) if (Mathf.Abs(x + 2f) > 2.75f && Mathf.Abs(x - 4.6f) > 0.7f) bag.Box(Mat("RoofZinc", 0.56f, 0.60f, 0.62f), House(x, 2.1f, 0.03f), new Vector3(0.2f, 4f, 0.05f), front);
            foreach (float x in new[] { -5.6f, 2.6f }) StreetProp(corners, "industrial_wall_lamp", House(x, 3.7f, 0.15f), -90f, 1f, solid: false);

            // Heron over the yard, on the side of the last house.
            Mural("Heron", new Vector3(26.5f, 3.35f, 18.17f), Vector3.forward, 4.6f, 4.6f);
        }

        static void DetailBeach()
        {
            var wood = Mat("PalletWood", 0.62f, 0.48f, 0.32f);
            var cream = Mat("Trim", 0.95f, 0.91f, 0.82f);
            var dark = Mat("FrameDark", 0.10f, 0.13f, 0.13f, 0.35f);
            var colors = new[] { Mat("AwningRed", 0.82f, 0.30f, 0.26f), Mat("GoodsYellow", 0.95f, 0.74f, 0.28f), Mat("WallBlue", 0.45f, 0.62f, 0.74f), Mat("DoorTeal", 0.16f, 0.48f, 0.48f) };

            var gap = Mat("PlankGap", 0.20f, 0.13f, 0.085f);
            // Gaps between the boards of the walk
            for (int s = -1; s <= 1; s += 2)
            {
                for (float x = 6.75f; x < 41.8f; x += 0.34f) bag.Box(gap, new Vector3(s * x, 0.038f, 37.4f), new Vector3(0.028f, 0.018f, 2.1f), Quaternion.identity);
                foreach (float z in new[] { 36.42f, 38.38f }) bag.Box(wood, new Vector3(s * 24.2f, 0.06f, z), new Vector3(35.4f, 0.07f, 0.12f), Quaternion.identity);
            }

            // Parasols with sectors, beds and towels
            var old = level.GetComponentsInChildren<Transform>(true).Where(t => t.name == "Parasol").ToArray();
            Erase("Parasol", "Shade", "ShadeTop", "Towel");
            for (int i = 0; i < old.Length; i++)
            {
                var foot = old[i].position;
                var lean = Quaternion.Euler(Between(-5f, 5f), Between(0f, 90f), Between(-5f, 5f));
                bag.Lathe(foot + Vector3.up * 2.05f, lean, new[] { (1.5f, -0.14f), (1.5f, 0f), (1.02f, 0.27f), (0.45f, 0.48f), (0f, 0.56f) }, 12, colors[i % 4], cream);
                bag.Lathe(foot + Vector3.up * 2.04f, lean, new[] { (0f, 0.53f), (1.48f, -0.02f) }, 12, colors[i % 4], cream);
                bag.Ball(cream, foot + Vector3.up * 2.64f, 0.06f);
                for (int s = -1; s <= 1; s += 2) Lounger(foot + new Vector3(s * 1.05f, 0f, -0.35f), Between(-8f, 8f), colors[(i + 1) % 4]);
                Crate(foot + new Vector3(0f, 0f, 0.5f), Between(0f, 90f), new Vector3(0.4f, 0.34f, 0.4f));
            }

            // Surfboards with the shape of a surfboard
            foreach (var board in level.GetComponentsInChildren<MeshRenderer>(true).Where(r => r.name == "Surfboard").ToArray())
            {
                Board(board.transform.position, board.transform.rotation, board.sharedMaterial, 2.3f);
                Object.DestroyImmediate(board.gameObject);
            }

            // The tower of the lifeguard
            var tower = new Vector3(-27f, 0f, 46f);
            for (int s = -1; s <= 1; s += 2)
            {
                Beam(wood, tower + new Vector3(s * 0.8f, 0.2f, 0.8f), tower + new Vector3(s * 0.8f, 1.7f, -0.8f), 0.07f);
                Beam(wood, tower + new Vector3(-0.8f, 0.2f, s * 0.8f), tower + new Vector3(0.8f, 1.7f, s * 0.8f), 0.07f);
                Beam(cream, tower + new Vector3(s * 1f, 2.9f, 0.28f), tower + new Vector3(s * 1f, 2.9f, 1f), 0.06f);
                Beam(cream, tower + new Vector3(s * 1f, 1.95f, 1f), tower + new Vector3(s * 1f, 2.9f, 1f), 0.06f);
                Beam(wood, tower + new Vector3(s * 0.25f, 0f, -2.2f), tower + new Vector3(s * 0.25f, 1.95f, -1f), 0.06f);
            }
            for (int i = 1; i < 7; i++) Beam(wood, tower + new Vector3(-0.25f, i * 0.28f, -2.2f + i * 0.172f), tower + new Vector3(0.25f, i * 0.28f, -2.2f + i * 0.172f), 0.045f);
            bag.Box(dark, tower + new Vector3(0f, 2.75f, 0.31f), new Vector3(1.1f, 0.6f, 0.03f), Quaternion.identity);
            bag.Box(cream, tower + new Vector3(0f, 2.42f, 0.34f), new Vector3(1.26f, 0.08f, 0.08f), Quaternion.identity);
            Lifebuoy(tower + new Vector3(0.84f, 2.55f, -0.3f), Vector3.right, 0.27f);
            bag.Tube(cream, new[] { tower + new Vector3(0.95f, 3.4f, 0.9f), tower + new Vector3(0.95f, 5.3f, 0.9f) }, 0.025f, 6);
            var flag = tower + new Vector3(0.95f, 5.25f, 0.9f);
            for (int i = 0; i < 5; i++) bag.Leaf(PartyColors[i < 3 ? 2 : 1], flag + Vector3.right * i * 0.17f, flag + Vector3.right * (i + 1) * 0.17f, Vector3.up, 0.5f, Vector3.back, i * 0.2f, (i + 1) * 0.2f, 0.8f, 1f);

            // Volleyball
            foreach (float x in new[] { 36.6f, 42.6f })
            {
                bag.Tube(wood, new[] { new Vector3(x, 0f, 42f), new Vector3(x, 2.5f, 42f) }, 0.06f, 8);
                Solid(new Vector3(x, 1.2f, 42f), new Vector3(0.2f, 2.4f, 0.2f));
            }
            var net = Mat("Rope", 0.72f, 0.62f, 0.44f);
            for (int i = 0; i <= 8; i++) Wire(net, new Vector3(36.6f, 1.55f + i * 0.105f, 42f), new Vector3(42.6f, 1.55f + i * 0.105f, 42f), 0.05f, i == 0 || i == 8 ? 0.014f : 0.005f);
            for (float x = 36.75f; x < 42.6f; x += 0.15f) bag.Tube(net, new[] { new Vector3(x, 1.5f, 42f), new Vector3(x, 2.36f, 42f) }, 0.004f, 3);
            var ball = new Vector3(38.4f, 0.16f, 40.4f);
            bag.Lathe(ball, Quaternion.Euler(25f, 0f, 30f), new[] { (0f, -0.16f), (0.11f, -0.115f), (0.157f, 0f), (0.11f, 0.115f), (0f, 0.16f) }, 12, colors[0], cream, colors[1], cream, colors[3], cream);

            // Boats pulled out of the water
            var inside = Mat("BoatInside", 0.66f, 0.50f, 0.33f);
            void Beached(Vector3 place, float yaw, float roll, Material paint, Material stripe)
            {
                Boat(bag, place, Quaternion.Euler(0f, yaw, roll), 4.6f, 1.75f, 0.78f, paint, stripe, inside);
                Solid(place + Vector3.up * 0.45f, new Vector3(1.6f, 0.9f, 4.4f), yaw);
            }
            Beached(new Vector3(-13.8f, 0f, 46.6f), 62f, 7f, Mat("BoatTeal", 0.10f, 0.46f, 0.46f, 0.4f), Mat("GoodsYellow", 0.95f, 0.74f, 0.28f));
            Beached(new Vector3(16f, 0f, 47f), -74f, -6f, Mat("BoatCoral", 0.88f, 0.38f, 0.26f, 0.4f), cream);
            Beached(new Vector3(-38.6f, 0f, 46.4f), 25f, 8f, Mat("BoatBlue", 0.14f, 0.34f, 0.56f, 0.4f), cream);
            Erase("Old Boat", "Hull", "Bow", "Keel");
            Boat(bag, new Vector3(-9f, 1.02f, 41.4f), Quaternion.Euler(0f, 0f, 180f), 4.3f, 1.9f, 0.98f, Mat("BoatHull", 0.86f, 0.42f, 0.30f), cream, inside);
            foreach (var spot in new[] { new Vector3(-12.2f, 0f, 44.2f), new Vector3(18.6f, 0f, 48.3f) }) Coil(spot, 0.3f, 4);
            foreach (float x in new[] { -12.6f, 17.6f }) Oar(new Vector3(x, 0.06f, 45.4f), Between(40f, 80f));

            // Sand castle, shells and driftwood
            var wet = Mat("WetSand", 0.68f, 0.56f, 0.38f);
            var castle = new Vector3(21.6f, 0f, 45.6f);
            bag.Lathe(castle, Quaternion.identity, new[] { (0.62f, 0f), (0.5f, 0.16f), (0f, 0.16f) }, 12, wet);
            for (int i = 0; i < 5; i++)
            {
                var at = castle + (i == 4 ? Vector3.zero : Quaternion.Euler(0f, 45f + i * 90f, 0f) * Vector3.forward * 0.36f) + Vector3.up * 0.14f;
                float tall = i == 4 ? 0.42f : 0.24f;
                bag.Lathe(at, Quaternion.identity, new[] { (0.13f, 0f), (0.1f, tall), (0.12f, tall), (0.12f, tall + 0.05f), (0f, tall + 0.05f) }, 9, wet);
                if (i == 4) bag.Leaf(PartyColors[0], at + Vector3.up * 0.62f, at + new Vector3(0.14f, 0.6f, 0f), Vector3.up, 0.1f, Vector3.back, 0f, 0.3f, 0.9f, 0.1f);
            }
            bag.Lathe(castle + new Vector3(0.95f, 0f, 0.2f), Quaternion.Euler(0f, 0f, 74f), new[] { (0.09f, 0f), (0.13f, 0.24f) }, 10, colors[2]);
            for (int i = 0; i < 60; i++)
            {
                float x = Between(-56f, 56f);
                if (Mathf.Abs(x) < 7f) continue;
                bag.Lathe(new Vector3(x, 0.0f, Between(39.5f, 49f)), Quaternion.Euler(Between(-30f, 30f), Between(0f, 360f), 0f), new[] { (Between(0.035f, 0.06f), 0f), (0.02f, 0.03f), (0f, 0.036f) }, 7, i % 3 == 0 ? Mat("ShellPink", 0.92f, 0.66f, 0.58f) : cream);
            }
            foreach (var (x, z, yaw) in new[] { (-45.5f, 47.3f, 20f), (31.5f, 47.8f, 100f), (-21.6f, 47.9f, 75f) })
            {
                var log = Quaternion.Euler(0f, yaw, 0f);
                var at = new Vector3(x, 0.1f, z);
                bag.Tube(Mat("Driftwood", 0.58f, 0.52f, 0.44f), new[] { at - log * Vector3.forward * 1f, at + log * new Vector3(0.12f, 0.06f, 0f), at + log * new Vector3(0f, 0.12f, 1.1f) }, 0.13f, 7, 0.06f);
                bag.Tube(Mat("Driftwood", 0.58f, 0.52f, 0.44f), new[] { at + log * new Vector3(0.08f, 0.05f, 0.1f), at + log * new Vector3(0.5f, 0.42f, 0.4f) }, 0.05f, 6, 0.02f);
            }

            // The wall of the promenade: fish, cap stones and lifebuoys
            var shoal = Painted("Shoal");
            for (int s = -1; s <= 1; s += 2)
            {
                for (int i = 0; i < 9; i++) bag.Pane(shoal, new Vector3(s * (5.9f + i * 6.1f), 0.42f, 49.435f), Vector3.back, 6.1f, 0.72f);
                bag.Box(Mat("Sidewalk", 0.66f, 0.63f, 0.58f), new Vector3(s * 30.5f, 0.93f, 49.7f), new Vector3(56.1f, 0.08f, 0.64f), Quaternion.identity);
                foreach (float x in new[] { 10f, 24f, 38f, 52f })
                {
                    bag.Box(cream, new Vector3(s * x, 1.25f, 49.7f), new Vector3(0.1f, 0.66f, 0.1f), Quaternion.identity);
                    Lifebuoy(new Vector3(s * x, 1.5f, 49.6f), Vector3.back, 0.27f);
                }
            }

            // Lights, benches and plants along the walk
            Garland(new Vector3(-24f, 4.5f, 36f), new Vector3(-13f, 4.5f, 36f), 0.9f);
            Garland(new Vector3(15f, 4.5f, 36f), new Vector3(24f, 4.5f, 36f), 0.8f);
            Garland(new Vector3(-13f, 4.5f, 36f), new Vector3(-7.7f, 2.9f, 44.6f), 0.7f);
            Garland(new Vector3(15f, 4.5f, 36f), new Vector3(9.9f, 2.9f, 38.2f), 0.3f);
            foreach (float x in new[] { -28.6f, -18.5f, 19.5f, 28.5f })
            {
                Bench(corners, new Vector3(x, 0f, 35.6f), 0f);
                for (int s = -1; s <= 1; s += 2) Pot(new Vector3(x + s * 1.35f, 0f, 35.6f), 1.25f, chance.Next(4));
            }

            // Tables of the soda and fish boxes of the fishmonger
            StreetProp(corners, "outdoor_table_chair_set_01", new Vector3(9.4f, 0f, 43.2f), 20f);
            bag.Lathe(new Vector3(9.4f, 2.1f, 43.2f), Quaternion.Euler(3f, 0f, -3f), new[] { (1.4f, -0.1f), (1.4f, 0f), (0f, 0.5f) }, 10, colors[2], cream);
            bag.Lathe(new Vector3(9.4f, 2.09f, 43.2f), Quaternion.Euler(3f, 0f, -3f), new[] { (0f, 0.47f), (1.38f, -0.02f) }, 10, colors[2], cream);
            bag.Tube(cream, new[] { new Vector3(9.4f, 0f, 43.2f), new Vector3(9.4f, 2.6f, 43.2f) }, 0.03f, 6);
            var fish = Mat("FishSilver", 0.62f, 0.70f, 0.74f, 0.75f);
            for (int i = 0; i < 2; i++)
            {
                var tray = new Vector3(-4.35f, Curb, 47.35f + i * 0.75f);
                Crate(tray, 90f, new Vector3(0.6f, 0.26f, 0.5f));
                bag.Box(Mat("Ice", 0.86f, 0.94f, 0.97f, 0.7f), tray + Vector3.up * 0.17f, new Vector3(0.46f, 0.08f, 0.56f), Quaternion.identity);
                for (int k = 0; k < 4; k++) Fish(tray + new Vector3(Between(-0.05f, 0.05f), 0.24f, -0.2f + k * 0.13f), 90f + Between(-12f, 12f), 0.36f, fish);
                Solid(tray + Vector3.up * 0.15f, new Vector3(0.6f, 0.3f, 0.6f));
            }
        }

        static void Lounger(Vector3 foot, float yaw, Material cloth)
        {
            var wood = Mat("PalletWood", 0.62f, 0.48f, 0.32f);
            var turn = Quaternion.Euler(0f, yaw, 0f);
            Vector3 At(float x, float y, float z) => foot + turn * new Vector3(x, y, z);
            for (int s = -1; s <= 1; s += 2)
            {
                Beam(wood, At(s * 0.31f, 0.3f, 0.95f), At(s * 0.31f, 0.3f, -0.55f), 0.06f);
                Beam(wood, At(s * 0.31f, 0.3f, -0.45f), At(s * 0.31f, 0.78f, -1f), 0.06f);
                foreach (float z in new[] { 0.8f, -0.4f }) Beam(wood, At(s * 0.31f, 0f, z), At(s * 0.31f, 0.3f, z), 0.06f);
            }
            bag.Box(cloth, At(0f, 0.36f, 0.24f), new Vector3(0.6f, 0.07f, 1.42f), turn);
            bag.Box(cloth, At(0f, 0.6f, -0.74f), new Vector3(0.6f, 0.07f, 0.72f), turn * Quaternion.Euler(41f, 0f, 0f));
            bag.Box(Mat("Trim", 0.95f, 0.91f, 0.82f), At(0f, 0.78f, -0.87f), new Vector3(0.44f, 0.09f, 0.2f), turn * Quaternion.Euler(41f, 0f, 0f));
            Solid(foot + Vector3.up * 0.25f, new Vector3(0.66f, 0.5f, 1.9f), yaw);
        }

        static void Board(Vector3 center, Quaternion turn, Material paint, float length)
        {
            var cream = Mat("Trim", 0.95f, 0.91f, 0.82f);
            const int pieces = 14;
            float Half(float t) => 0.27f * Mathf.Pow(Mathf.Max(0f, Mathf.Sin(Mathf.Pow(t, 0.86f) * Mathf.PI)), 0.62f);
            Vector3 At(float x, float t, float z) => center + turn * new Vector3(x, (t - 0.5f) * length, z + Mathf.Pow(Mathf.Abs(t - 0.5f) * 2f, 3f) * 0.08f);
            for (int i = 0; i < pieces; i++)
            {
                float a = i / (float)pieces, b = (i + 1f) / pieces, x = Mathf.Max(0.004f, Half(a)), y = Mathf.Max(0.004f, Half(b));
                var skin = i == 9 || i == 10 ? cream : paint;
                for (int s = -1; s <= 1; s += 2)
                {
                    bag.Sheet(skin, At(-x, a, s * 0.035f), At(x, a, s * 0.035f), At(y, b, s * 0.035f), At(-y, b, s * 0.035f), At(0f, (a + b) * 0.5f, 0f));
                    bag.Sheet(cream, At(s * x, a, -0.035f), At(s * x, a, 0.035f), At(s * y, b, 0.035f), At(s * y, b, -0.035f), At(0f, (a + b) * 0.5f, 0f));
                }
                bag.Sheet(cream, At(-0.012f, a, 0.038f), At(0.012f, a, 0.038f), At(0.012f, b, 0.038f), At(-0.012f, b, 0.038f), At(0f, a, 0f));
            }
        }

        static void Oar(Vector3 center, float yaw)
        {
            var wood = Mat("PalletWood", 0.62f, 0.48f, 0.32f);
            var turn = Quaternion.Euler(0f, yaw, 0f);
            bag.Tube(wood, new[] { center - turn * Vector3.forward * 1f, center + turn * Vector3.forward * 0.8f }, 0.025f, 6);
            bag.Box(Mat("TaxiRed", 0.80f, 0.20f, 0.16f), center + turn * Vector3.forward * 1f, new Vector3(0.17f, 0.025f, 0.5f), turn);
        }

        static void Fish(Vector3 center, float yaw, float length, Material skin)
        {
            var turn = Quaternion.Euler(0f, yaw, 0f) * Quaternion.Euler(90f, 0f, 0f);
            bag.Lathe(center - turn * Vector3.up * length * 0.5f, turn, new[] { (0.012f, 0f), (0.045f, length * 0.35f), (0.05f, length * 0.62f), (0.03f, length * 0.88f), (0f, length) }, 7, skin);
            bag.Box(skin, center - turn * Vector3.up * length * 0.56f, new Vector3(0.11f, 0.09f, 0.012f), turn, new Vector3(0.02f, 0.09f, 0.012f));
        }

        static void DetailPier()
        {
            var gap = Mat("PlankGap", 0.20f, 0.13f, 0.085f);
            var rope = Mat("Rope", 0.72f, 0.62f, 0.44f);
            var wood = Mat("PalletWood", 0.62f, 0.48f, 0.32f);
            for (float z = 50.3f; z < 82f; z += 0.32f) bag.Box(gap, new Vector3(0f, 0.008f, z), new Vector3(5f, 0.018f, 0.028f), Quaternion.identity);

            // Ropes between the posts, with slack
            for (int s = -1; s <= 1; s += 2)
            {
                for (int i = 0; i < 4; i++) foreach (float y in new[] { 0.72f, 0.42f }) Wire(rope, new Vector3(s * 2.4f, y, 53f + i * 7f), new Vector3(s * 2.4f, y, 60f + i * 7f), 0.16f, 0.022f);
                for (int i = 0; i < 5; i++) bag.Lathe(new Vector3(s * 2.4f, 0.8f, 53f + i * 7f), Quaternion.identity, new[] { (0.2f, 0f), (0.17f, 0.1f), (0f, 0.14f) }, 8, Mat("RoofZinc", 0.56f, 0.60f, 0.62f));
            }
            // Fishing gear, against the edges so nobody trips
            Coil(new Vector3(-2.02f, 0f, 62.3f), 0.26f, 4);
            Coil(new Vector3(2.02f, 0f, 69f), 0.26f, 4);
            void Trap(Vector3 foot, float yaw)
            {
                var turn = Quaternion.Euler(0f, yaw, 0f);
                for (int i = 0; i < 5; i++)
                {
                    float z = -0.34f + i * 0.17f;
                    bag.Tube(wood, Enumerable.Range(0, 9).Select(k => foot + turn * new Vector3(Mathf.Cos(k * Mathf.PI / 8f) * 0.26f, Mathf.Sin(k * Mathf.PI / 8f) * 0.34f, z)).ToArray(), 0.013f, 5);
                }
                for (int k = 0; k < 9; k++) bag.Tube(rope, new[] { foot + turn * new Vector3(Mathf.Cos(k * Mathf.PI / 8f) * 0.265f, Mathf.Sin(k * Mathf.PI / 8f) * 0.345f, -0.35f), foot + turn * new Vector3(Mathf.Cos(k * Mathf.PI / 8f) * 0.265f, Mathf.Sin(k * Mathf.PI / 8f) * 0.345f, 0.35f) }, 0.007f, 4);
                bag.Box(wood, foot + Vector3.up * 0.02f, new Vector3(0.56f, 0.03f, 0.74f), turn);
            }
            Trap(new Vector3(2f, 0f, 62.1f), 4f);
            Trap(new Vector3(2f, 0f, 62.95f), -6f);
            Trap(new Vector3(2f, 0.37f, 62.5f), 8f);
            Trap(new Vector3(-2f, 0f, 76.2f), 3f);
            void Rod(Vector3 foot, float side)
            {
                var hand = foot + new Vector3(0f, 0.95f, 0f);
                var tip = foot + new Vector3(side * 2.5f, 2.35f, 0.3f);
                bag.Tube(Mat("DoorBrown", 0.40f, 0.26f, 0.20f), new[] { foot + new Vector3(side * -0.35f, 0.12f, 0f), hand, Vector3.Lerp(hand, tip, 0.5f) + Vector3.up * 0.16f, tip }, 0.016f, 6, 0.004f);
                bag.Tube(rope, new[] { tip, tip + new Vector3(side * 0.5f, -2.8f, 0.1f) }, 0.003f, 3);
                bag.Lathe(foot + new Vector3(side * -0.28f, 0f, 0.5f), Quaternion.identity, new[] { (0.1f, 0f), (0.135f, 0.26f) }, 12, Mat("DoorTeal", 0.16f, 0.48f, 0.48f));
                bag.Ring(foot + new Vector3(side * -0.28f, 0.2f, 0.5f), 0f, 0.125f, 12, Mat("FishSilver", 0.62f, 0.70f, 0.74f, 0.75f));
            }
            Rod(new Vector3(2.25f, 0f, 79.2f), 1f);
            Rod(new Vector3(-2.25f, 0f, 69.6f), -1f);

            // Nets and floats by the entrance
            var floats = new[] { Mat("ContainerOrange", 0.88f, 0.48f, 0.20f), Mat("Trim", 0.95f, 0.91f, 0.82f), Mat("TaxiRed", 0.80f, 0.20f, 0.16f) };
            for (int s = -1; s <= 1; s += 2)
            {
                Wire(rope, new Vector3(s * 2.5f, 1.35f, 49.35f), new Vector3(s * 4.9f, 1.3f, 49.35f), 0.3f, 0.016f);
                foreach (float x in new[] { 2.5f, 4.9f }) bag.Tube(wood, new[] { new Vector3(s * x, 0f, 49.35f), new Vector3(s * x, 1.45f, 49.35f) }, 0.045f, 7);
                if (s > 0) for (int i = 1; i < 7; i++) bag.Ball(floats[i % 3], OnWire(new Vector3(2.5f, 1.35f, 49.35f), new Vector3(4.9f, 1.3f, 49.35f), 0.3f, i / 7f) + Vector3.down * 0.15f, 0.13f, 10);
            }

            BuildMooredBoats();
        }

        /// <summary>Boats in the water. They move, so each one is an object of its own.</summary>
        static void BuildMooredBoats()
        {
            var cream = Mat("Trim", 0.95f, 0.91f, 0.82f);
            var inside = Mat("BoatInside", 0.66f, 0.50f, 0.33f);
            var glass = Mat("CarGlass", 0.05f, 0.07f, 0.08f, 0.92f);
            var metal = Mat("Metal", 0.24f, 0.27f, 0.29f);
            void Moor(string name, Vector3 place, float yaw, float length, float width, float height, Material paint, Material stripe, bool isBig = false)
            {
                var root = new GameObject(name).transform;
                root.SetParent(corners);
                var mesh = new MeshBag();
                Boat(mesh, Vector3.down * height * 0.32f, Quaternion.identity, length, width, height, paint, stripe, inside);
                if (isBig)
                {
                    // Cabin, mast and nets of a small fishing ship.
                    float deck = height * 0.55f;
                    mesh.Box(inside, new Vector3(0f, deck - 0.03f, -0.2f), new Vector3(width * 0.84f, 0.06f, length * 0.72f), Quaternion.identity);
                    mesh.Box(cream, new Vector3(0f, deck + 0.75f, 0.7f), new Vector3(1.5f, 1.5f, 1.7f), Quaternion.identity, new Vector3(1.4f, 1.5f, 1.5f));
                    mesh.Box(stripe, new Vector3(0f, deck + 1.56f, 0.7f), new Vector3(1.8f, 0.12f, 2.1f), Quaternion.identity);
                    mesh.Box(glass, new Vector3(0f, deck + 1.05f, 1.5f), new Vector3(1.2f, 0.5f, 0.08f), Quaternion.Euler(-4f, 0f, 0f));
                    for (int s = -1; s <= 1; s += 2) mesh.Box(glass, new Vector3(s * 0.725f, deck + 1.05f, 0.8f), new Vector3(0.05f, 0.45f, 0.9f), Quaternion.identity);
                    mesh.Tube(metal, new[] { new Vector3(0f, deck, -0.6f), new Vector3(0f, deck + 4.2f, -0.6f) }, 0.05f, 7);
                    mesh.Tube(metal, new[] { new Vector3(0f, deck + 1.7f, -0.6f), new Vector3(0f, deck + 3f, -2.7f) }, 0.035f, 6);
                    foreach (var end in new[] { new Vector3(0f, height * 0.95f, length * 0.46f), new Vector3(0f, height * 0.7f, -length * 0.46f), new Vector3(0f, deck + 3f, -2.7f) }) mesh.Tube(metal, new[] { new Vector3(0f, deck + 4.1f, -0.6f), end }, 0.01f, 4);
                    for (int i = 0; i < 5; i++) mesh.Ball(Mat("ContainerOrange", 0.88f, 0.48f, 0.20f), new Vector3(-0.5f + (i % 3) * 0.4f, deck + 0.14f, -1.7f - (i / 3) * 0.35f), 0.15f, 9);
                }
                else
                {
                    // Outboard motor
                    mesh.Box(metal, new Vector3(0f, height * 0.95f, -length * 0.5f - 0.12f), new Vector3(0.24f, 0.36f, 0.3f), Quaternion.identity, new Vector3(0.2f, 0.36f, 0.24f));
                    mesh.Box(metal, new Vector3(0f, height * 0.4f, -length * 0.5f - 0.12f), new Vector3(0.08f, 0.9f, 0.12f), Quaternion.identity);
                }
                mesh.MergeColors();
                mesh.Build(root, $"{Root}/Scenes/TownMesh-{name.Replace(" ", string.Empty)}.asset", material => true);
                foreach (Transform piece in root) piece.gameObject.layer = DetailDistance.MediumLayer;
                root.SetPositionAndRotation(place, Quaternion.Euler(0f, yaw, 0f));
                root.gameObject.AddComponent<Floating>();
            }
            const float sea = -0.4f;
            Moor("Boat Marisol", new Vector3(-4.3f, sea, 58.5f), 4f, 4.8f, 1.8f, 0.85f, Mat("BoatTeal", 0.10f, 0.46f, 0.46f, 0.4f), Mat("GoodsYellow", 0.95f, 0.74f, 0.28f));
            Moor("Boat Lucero", new Vector3(4.4f, sea, 57.2f), 176f, 4.6f, 1.75f, 0.82f, Mat("BoatCoral", 0.88f, 0.38f, 0.26f, 0.4f), cream);
            Moor("Boat Canela", new Vector3(-4.5f, sea, 66.2f), -3f, 4.8f, 1.8f, 0.85f, Mat("GoodsYellow", 0.95f, 0.74f, 0.28f), Mat("BoatBlue", 0.14f, 0.34f, 0.56f, 0.4f));
            Moor("Fishing Ship", new Vector3(19f, sea, 66f), 250f, 8.4f, 3f, 1.7f, Mat("BoatBlue", 0.14f, 0.34f, 0.56f, 0.4f), Mat("BoatRed", 0.70f, 0.20f, 0.15f, 0.4f), isBig: true);
        }
    }
}
