using System.Collections.Generic;
using System.Linq;
using MareaBaja.Core;
using MareaBaja.Gameplay;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

namespace MareaBaja.EditorTools
{
    /// <summary>Everything about growing: the invented plants, the tools and the stand that sells them.</summary>
    public static partial class SandboxBuilder
    {
        /// <summary>Points and faces of one material of a plant.</summary>
        sealed class Shape
        {
            public readonly List<Vector3> Points = new List<Vector3>();
            public readonly List<int> Faces = new List<int>();

            public void Quad(Vector3 a, Vector3 b, Vector3 c, Vector3 d)
            {
                int first = Points.Count;
                Points.AddRange(new[] { a, b, c, d });
                Faces.AddRange(new[] { first, first + 1, first + 2, first, first + 2, first + 3 });
            }

            /// <summary>A round stem along a curve.</summary>
            public void Stem(Vector3[] path, float radius, float endRadius, int sides = 5)
            {
                int first = Points.Count;
                for (int i = 0; i < path.Length; i++)
                {
                    var along = (path[Mathf.Min(i + 1, path.Length - 1)] - path[Mathf.Max(i - 1, 0)]).normalized;
                    var turn = Quaternion.FromToRotation(Vector3.up, along);
                    float r = Mathf.Lerp(radius, endRadius, i / (path.Length - 1f));
                    for (int k = 0; k < sides; k++) Points.Add(path[i] + turn * (Quaternion.Euler(0f, k * 360f / sides, 0f) * Vector3.right * r));
                }
                for (int i = 0; i < path.Length - 1; i++)
                {
                    for (int k = 0; k < sides; k++)
                    {
                        int a = first + i * sides + k, b = first + i * sides + (k + 1) % sides;
                        Faces.AddRange(new[] { a, b, a + sides, b, b + sides, a + sides });
                    }
                }
            }

            /// <summary>A ball that can have ribs, like a pumpkin.</summary>
            public void Ball(Vector3 center, float radius, float height = 1f, int ribs = 0, int sides = 12, int rings = 8)
            {
                int first = Points.Count;
                for (int ring = 0; ring <= rings; ring++)
                {
                    float up = Mathf.PI * ring / rings;
                    for (int k = 0; k < sides; k++)
                    {
                        float around = k * Mathf.PI * 2f / sides;
                        float rib = ribs > 0 ? 1f - 0.11f * Mathf.Abs(Mathf.Cos(around * ribs * 0.5f)) : 1f;
                        float r = Mathf.Sin(up) * radius * rib;
                        Points.Add(center + new Vector3(Mathf.Cos(around) * r, Mathf.Cos(up) * radius * height, Mathf.Sin(around) * r));
                    }
                }
                for (int ring = 0; ring < rings; ring++)
                {
                    for (int k = 0; k < sides; k++)
                    {
                        int a = first + ring * sides + k, b = first + ring * sides + (k + 1) % sides;
                        Faces.AddRange(new[] { a, b, a + sides, b, b + sides, a + sides });
                    }
                }
            }

            /// <summary>A leaf that bends down, folded along the middle. The width says how round it is.</summary>
            public void Blade(Vector3 root, Quaternion turn, float length, float width, float rise, float drop, Shape line = null, float roundness = 0.72f, int pieces = 7)
            {
                Vector3 Spine(float s) => root + turn * new Vector3(0f, Mathf.Sin(s * Mathf.PI * 0.6f) * length * rise - s * s * length * drop, s * length);
                float Wide(float s) => width * Mathf.Sin(Mathf.PI * Mathf.Pow(Mathf.Clamp01(s), roundness)) + 0.0015f;
                var across = turn * Vector3.right;
                for (int p = 0; p < pieces; p++)
                {
                    float s0 = p / (float)pieces, s1 = (p + 1f) / pieces;
                    Vector3 a = Spine(s0), b = Spine(s1);
                    for (int side = -1; side <= 1; side += 2)
                    {
                        Vector3 ea = a + across * side * Wide(s0) + Vector3.up * Wide(s0) * 0.4f, eb = b + across * side * Wide(s1) + Vector3.up * Wide(s1) * 0.4f;
                        if (side > 0) Quad(a, b, eb, ea);
                        else Quad(a, ea, eb, b);
                        // The light runs along both edges.
                        line?.Quad(ea + Vector3.up * 0.002f, eb + Vector3.up * 0.002f, eb + Vector3.up * 0.002f - across * side * 0.005f, ea + Vector3.up * 0.002f - across * side * 0.005f);
                    }
                }
            }
        }

        struct PlantLook
        {
            public Mesh[][] Stages;
            public Material[] Materials;
        }

        static PlantLook DrawPlant(string id, System.Action<int, Shape, Shape, Shape> draw, params Material[] materials)
        {
            var stages = new Mesh[4][];
            for (int stage = 0; stage < 4; stage++)
            {
                var shapes = new[] { new Shape(), new Shape(), new Shape() };
                draw(stage, shapes[0], shapes[1], shapes[2]);
                stages[stage] = shapes.Select((shape, i) => shape.Points.Count > 0 ? Save($"{id}-{stage}-{i}", shape.Points, shape.Faces) : null).ToArray();
            }
            return new PlantLook { Stages = stages, Materials = materials };
        }

        static Material LeafPaint(string name, Color color, Color own, float shine = 0.3f)
        {
            var leaf = Mat(name, color.r, color.g, color.b, shine);
            leaf.SetFloat("_Cull", 0f);
            // A soft color of its own, so the purple lamps do not wash it out.
            leaf.EnableKeyword("_EMISSION");
            leaf.SetColor("_EmissionColor", own);
            return leaf;
        }

        static Vector3[] Curve(Vector3 from, Vector3 middle, Vector3 to, int pieces = 6) =>
            Enumerable.Range(0, pieces + 1).Select(i => i / (float)pieces).Select(t => Vector3.Lerp(Vector3.Lerp(from, middle, t), Vector3.Lerp(middle, to, t), t)).ToArray();

        static Quaternion Around(float degrees) => Quaternion.Euler(0f, degrees, 0f);

        /// <summary>Bubble flower: round leaves near the soil and thin stems that end in soap bubbles.</summary>
        static PlantLook BubbleFlower() => DrawPlant("BubbleFlower", (stage, leaf, line, bud) =>
        {
            int leaves = new[] { 3, 6, 9, 11 }[stage];
            float size = new[] { 0.10f, 0.17f, 0.23f, 0.25f }[stage];
            for (int i = 0; i < leaves; i++) leaf.Blade(Vector3.up * (0.02f + i * 0.004f), Around(i * 137f), size * (1f - i * 0.02f), size * 0.27f, 0.55f, 0.35f, line, 1.25f);
            int stems = new[] { 0, 2, 6, 11 }[stage];
            for (int i = 0; i < stems; i++)
            {
                float tall = new[] { 0f, 0.22f, 0.38f, 0.58f }[stage] * (0.62f + 0.38f * ((i * 7 % 10) / 10f)), lean = 0.06f + 0.15f * ((i * 3 % 7) / 7f);
                var tip = Around(i * 137f + 40f) * new Vector3(lean, tall, 0f);
                leaf.Stem(Curve(Vector3.zero, new Vector3(tip.x * 0.15f, tall * 0.75f, tip.z * 0.15f), tip), 0.006f, 0.003f);
                float ball = new[] { 0f, 0.014f, 0.024f, 0.042f }[stage] * (0.75f + 0.5f * ((i * 5 % 9) / 9f));
                bud.Ball(tip + Vector3.up * ball * 0.9f, ball);
                if (stage == 3 && i % 2 == 0) bud.Ball(tip + Around(i * 50f) * new Vector3(ball * 1.3f, ball * 1.7f, 0f), ball * 0.42f, sides: 8, rings: 6);
            }
        },
            LeafPaint("BubbleLeaf", new Color(0.10f, 0.42f, 0.46f), new Color(0.02f, 0.22f, 0.26f)),
            LeafPaint("BubbleEdge", new Color(0.55f, 0.95f, 1f), new Color(0.20f, 0.62f, 0.70f)),
            LeafPaint("BubbleBall", new Color(1f, 0.56f, 0.84f), new Color(0.52f, 0.12f, 0.36f), 0.92f));

        /// <summary>Ember cactus: thick dark blades with burning edges and a coal in the middle.</summary>
        static PlantLook EmberCactus() => DrawPlant("EmberCactus", (stage, leaf, line, bud) =>
        {
            int blades = new[] { 4, 8, 13, 18 }[stage];
            float size = new[] { 0.10f, 0.20f, 0.30f, 0.36f }[stage];
            for (int i = 0; i < blades; i++)
            {
                float inner = i / (float)blades;
                leaf.Blade(Vector3.up * (0.015f + inner * 0.05f), Around(i * 137f), size * Mathf.Lerp(1f, 0.55f, inner), size * 0.13f, Mathf.Lerp(0.75f, 2.1f, inner), 0.12f, line, 0.55f);
            }
            if (stage < 2) return;
            float core = stage == 2 ? 0.028f : 0.052f;
            float tall = stage == 2 ? 0.16f : 0.34f;
            leaf.Stem(new[] { Vector3.zero, Vector3.up * tall * 0.5f, Vector3.up * tall }, 0.022f, 0.016f, 7);
            for (int i = 0; i < (stage == 2 ? 3 : 12); i++) bud.Ball(Around(i * 137f) * new Vector3(core * 0.75f * (1f - i / 16f), 0f, 0f) + Vector3.up * (tall + i * core * 0.24f), core * (0.62f - i * 0.025f), 1.25f, sides: 7, rings: 5);
        },
            LeafPaint("EmberLeaf", new Color(0.30f, 0.09f, 0.10f), new Color(0.20f, 0.03f, 0.02f)),
            LeafPaint("EmberEdge", new Color(1f, 0.42f, 0.10f), new Color(0.95f, 0.26f, 0.03f)),
            LeafPaint("EmberCoal", new Color(1f, 0.45f, 0.10f), new Color(1.5f, 0.42f, 0.04f)));

        /// <summary>Balloon pumpkin: big leaves and ribbed fruits that look full of air.</summary>
        static PlantLook BalloonPumpkin() => DrawPlant("BalloonPumpkin", (stage, leaf, line, bud) =>
        {
            float tall = new[] { 0.10f, 0.24f, 0.40f, 0.46f }[stage];
            var stem = Curve(Vector3.zero, new Vector3(0.07f, tall * 0.5f, 0f), new Vector3(-0.01f, tall, 0.02f), 8);
            leaf.Stem(stem, 0.012f + stage * 0.003f, 0.008f, 7);
            int leaves = new[] { 2, 5, 8, 9 }[stage];
            float size = new[] { 0.10f, 0.17f, 0.23f, 0.25f }[stage];
            for (int i = 0; i < leaves; i++)
            {
                var at = stem[Mathf.Clamp(1 + i * 7 / leaves, 1, 7)];
                // Three lobes make a wide leaf.
                for (int lobe = -1; lobe <= 1; lobe++) leaf.Blade(at, Around(i * 137f + lobe * 38f), size * (lobe == 0 ? 1f : 0.78f), size * 0.24f, 0.5f, 0.38f, null, 1.1f);
            }
            if (stage < 2) return;
            void Fruit(Vector3 at, float size0)
            {
                bud.Ball(at, size0, 0.92f, ribs: 8, sides: 32, rings: 10);
                for (int k = 0; k < 8; k++)
                {
                    var turn = Around(k * 45f + 22.5f);
                    for (int p = 0; p < 9; p++)
                    {
                        Vector3 Skin(float u, float side) => at + turn * new Vector3(side * size0 * 0.075f * Mathf.Sin(u), Mathf.Cos(u) * size0 * 0.94f, Mathf.Sin(u) * size0 * 1.02f);
                        float u0 = 0.15f + p * 0.31f, u1 = u0 + 0.31f;
                        line.Quad(Skin(u0, -1f), Skin(u1, -1f), Skin(u1, 1f), Skin(u0, 1f));
                    }
                }
                leaf.Stem(new[] { at + Vector3.up * size0 * 0.85f, at + new Vector3(0.01f, size0 * 1.15f, 0f), at + new Vector3(0.03f, size0 * 1.3f, 0f) }, size0 * 0.13f, size0 * 0.08f, 6);
            }
            if (stage == 2) Fruit(new Vector3(-0.01f, tall + 0.045f, 0.02f), 0.05f);
            else
            {
                Fruit(new Vector3(-0.01f, tall + 0.12f, 0.02f), 0.135f);
                Fruit(new Vector3(0.17f, 0.24f, 0.06f), 0.075f);
                Fruit(new Vector3(-0.13f, 0.19f, -0.12f), 0.065f);
            }
        },
            LeafPaint("BalloonLeaf", new Color(0.16f, 0.44f, 0.12f), new Color(0.04f, 0.30f, 0.04f)),
            LeafPaint("BalloonStripe", new Color(1f, 0.80f, 0.25f), new Color(0.50f, 0.34f, 0.04f)),
            LeafPaint("BalloonFruit", new Color(0.50f, 0.20f, 0.66f), new Color(0.26f, 0.06f, 0.38f)));

        static GameObject PlantObject(string name, Transform parent, Mesh[] parts, Material[] materials)
        {
            var plant = new GameObject(name);
            plant.transform.SetParent(parent, false);
            for (int i = 0; i < parts.Length; i++)
            {
                if (parts[i] == null) continue;
                var piece = new GameObject("Part");
                piece.transform.SetParent(plant.transform, false);
                piece.AddComponent<MeshFilter>().sharedMesh = parts[i];
                piece.AddComponent<MeshRenderer>().sharedMaterial = materials[i];
            }
            return plant;
        }

        // Tools

        static ItemDefinition BuildTool(string id, string label, Color color, int stack, System.Action<Transform, Material> visual, ToolUse use)
        {
            var item = BuildItem(id, label, color, stack, visual, ItemKind.Tool);
            item.ConfigureTool(use);
            return item;
        }

        static void SackVisual(Transform parent, Material material)
        {
            Part(parent, new Vector3(0f, -0.01f, 0f), new Vector3(0.17f, 0.2f, 0.09f), Mat("SoilBag", 0.72f, 0.64f, 0.48f));
            Part(parent, new Vector3(0f, 0.1f, 0f), new Vector3(0.15f, 0.04f, 0.05f), Mat("SoilBag", 0.72f, 0.64f, 0.48f));
            Part(parent, new Vector3(0f, -0.01f, 0f), new Vector3(0.11f, 0.11f, 0.095f), material);
        }

        static void SprayVisual(Transform parent, Material material)
        {
            Part(parent, new Vector3(0f, -0.04f, 0f), new Vector3(0.1f, 0.15f, 0.08f), material);
            Part(parent, new Vector3(0f, 0.055f, 0f), new Vector3(0.05f, 0.05f, 0.05f), Mat("Trim", 0.95f, 0.91f, 0.82f));
            Part(parent, new Vector3(0f, 0.09f, 0.025f), new Vector3(0.045f, 0.035f, 0.12f), Mat("Trim", 0.95f, 0.91f, 0.82f));
            Part(parent, new Vector3(0f, 0.055f, 0.055f), new Vector3(0.02f, 0.06f, 0.015f), Mat("Trim", 0.95f, 0.91f, 0.82f)).localRotation = Quaternion.Euler(20f, 0f, 0f);
        }

        static void SprinklerVisual(Transform parent, Material material)
        {
            for (int i = 0; i < 8; i++) Part(parent, Around(i * 45f) * new Vector3(0f, -0.04f, 0.085f), new Vector3(0.075f, 0.018f, 0.018f), Mat("PotBlack", 0.07f, 0.07f, 0.075f, 0.3f)).localRotation = Around(i * 45f);
            Part(parent, new Vector3(0f, 0f, 0.085f), new Vector3(0.05f, 0.09f, 0.05f), material);
        }

        static void KitVisual(Transform parent, Material material)
        {
            Part(parent, Vector3.zero, new Vector3(0.24f, 0.14f, 0.17f), Mat("Cardboard", 0.62f, 0.45f, 0.28f));
            Part(parent, new Vector3(0f, 0.071f, 0f), new Vector3(0.242f, 0.004f, 0.04f), material);
            Part(parent, new Vector3(0f, 0f, 0.086f), new Vector3(0.12f, 0.07f, 0.004f), material);
        }

        static void PlanksVisual(Transform parent, Material material)
        {
            for (int i = 0; i < 4; i++) Part(parent, new Vector3((i % 2) * 0.01f, -0.045f + i * 0.026f, 0f), new Vector3(0.09f, 0.022f, 0.3f), material).localRotation = Around(i * 5f - 7f);
            foreach (float z in new[] { -0.08f, 0.08f }) Part(parent, new Vector3(0.005f, -0.005f, z), new Vector3(0.11f, 0.115f, 0.012f), Mat("Trim", 0.95f, 0.91f, 0.82f));
        }

        /// <summary>A hose around the pot with four little heads and a blue valve.</summary>
        static GameObject PotSprinkler(Transform pot)
        {
            var ring = new GameObject("Sprinkler");
            ring.transform.SetParent(pot, false);
            var hose = Mat("PotBlack", 0.07f, 0.07f, 0.075f, 0.3f);
            var blue = Mat("SprinklerBlue", 0.16f, 0.46f, 0.82f, 0.5f);
            for (int i = 0; i < 12; i++) Part(ring.transform, Around(i * 30f) * new Vector3(0f, 0.375f, 0.215f), new Vector3(0.118f, 0.02f, 0.02f), hose).localRotation = Around(i * 30f);
            for (int i = 0; i < 4; i++)
            {
                var turn = Around(i * 90f + 45f);
                Part(ring.transform, turn * new Vector3(0f, 0.415f, 0.205f), new Vector3(0.018f, 0.08f, 0.018f), hose).localRotation = turn;
                Part(ring.transform, turn * new Vector3(0f, 0.46f, 0.19f), new Vector3(0.036f, 0.024f, 0.05f), blue).localRotation = turn * Quaternion.Euler(25f, 0f, 0f);
            }
            Part(ring.transform, new Vector3(0f, 0.2f, 0.25f), new Vector3(0.018f, 0.36f, 0.018f), hose);
            Part(ring.transform, new Vector3(0f, 0.3f, 0.255f), new Vector3(0.07f, 0.06f, 0.05f), blue);
            ring.SetActive(false);
            return ring;
        }

        /// <summary>A cabinet over the chest. It is hidden until the player extends it.</summary>
        static GameObject ChestExtension(Transform chest)
        {
            var top = new GameObject("Extension");
            top.transform.SetParent(chest, false);
            var dark = Mat("DoorBrown", 0.40f, 0.26f, 0.20f);
            var wood = Mat("Wood", 0.52f, 0.37f, 0.25f);
            var metal = Mat("GoodsYellow", 0.95f, 0.74f, 0.28f);
            for (int s = -1; s <= 1; s += 2)
            {
                Part(top.transform, new Vector3(-0.27f, 0.68f, s * 0.53f), new Vector3(0.07f, 1.36f, 0.07f), dark);
                Part(top.transform, new Vector3(0.155f, 1.6f, s * 0.265f), new Vector3(0.025f, 0.44f, 0.5f), wood);
                Part(top.transform, new Vector3(0.175f, 1.5f, s * 0.07f), new Vector3(0.02f, 0.1f, 0.025f), metal);
            }
            Part(top.transform, new Vector3(-0.08f, 1.6f, 0f), new Vector3(0.46f, 0.5f, 1.12f), dark);
            Part(top.transform, new Vector3(-0.07f, 1.86f, 0f), new Vector3(0.52f, 0.035f, 1.18f), wood);
            Part(top.transform, new Vector3(-0.07f, 1.34f, 0f), new Vector3(0.5f, 0.035f, 1.16f), wood);
            top.SetActive(false);
            return top;
        }

        // Drying rack

        static void BuildDryingRack(Site site, Goods goods, float x, float floor, float z, float turn)
        {
            var rack = new GameObject("Drying Rack").transform;
            rack.SetParent(site.Root);
            rack.SetPositionAndRotation(site.At(x, floor, z), site.Turn * Around(turn));
            var wood = Mat("Wood", 0.52f, 0.37f, 0.25f);
            var beam = Mat("DoorBrown", 0.40f, 0.26f, 0.20f);
            var tape = Mat("GoodsYellow", 0.95f, 0.74f, 0.28f);
            const float half = 0.85f, deep = 0.24f, tall = 1.85f;

            // Empty place: tape on the floor
            var empty = new GameObject("Empty Place");
            empty.transform.SetParent(rack, false);
            for (int s = -1; s <= 1; s += 2)
            {
                Part(empty.transform, new Vector3(0f, 0.006f, s * deep), new Vector3(half * 2f, 0.008f, 0.05f), tape);
                Part(empty.transform, new Vector3(s * half, 0.006f, 0f), new Vector3(0.05f, 0.008f, deep * 2f + 0.05f), tape);
                Part(empty.transform, new Vector3(0f, 0.005f, 0f), new Vector3(0.62f, 0.008f, 0.04f), tape).localRotation = Around(s * 35f);
            }

            var frame = new GameObject("Frame");
            frame.transform.SetParent(rack, false);
            for (int s = -1; s <= 1; s += 2)
            {
                for (int d = -1; d <= 1; d += 2) Part(frame.transform, new Vector3(s * half, tall * 0.5f, d * deep * 0.55f), new Vector3(0.06f, tall + 0.03f, 0.06f), beam).localRotation = Quaternion.Euler(-d * 7.5f, 0f, 0f);
                Part(frame.transform, new Vector3(s * half, 0.45f, 0f), new Vector3(0.045f, 0.045f, deep * 1.5f), beam);
                Part(frame.transform, new Vector3(s * half, 1.35f, 0f), new Vector3(0.045f, 0.045f, deep * 0.9f), beam);
            }
            foreach (float y in new[] { 1.82f, 1.05f }) Part(frame.transform, new Vector3(0f, y, 0f), new Vector3(half * 2f + 0.14f, 0.045f, 0.045f), wood);
            Part(frame.transform, new Vector3(0f, 0.12f, 0f), new Vector3(half * 2f, 0.03f, deep * 1.6f), wood);
            // A little fan keeps the air moving.
            Part(frame.transform, new Vector3(half - 0.2f, 0.25f, 0f), new Vector3(0.24f, 0.24f, 0.1f), Mat("FrameDark", 0.10f, 0.13f, 0.13f, 0.35f));
            Part(frame.transform, new Vector3(half - 0.2f, 0.25f, 0.052f), new Vector3(0.18f, 0.03f, 0.01f), Mat("Steel", 0.62f, 0.66f, 0.70f, 0.45f)).localRotation = Quaternion.Euler(0f, 0f, 35f);
            Part(frame.transform, new Vector3(half - 0.2f, 0.25f, 0.054f), new Vector3(0.18f, 0.03f, 0.01f), Mat("Steel", 0.62f, 0.66f, 0.70f, 0.45f)).localRotation = Quaternion.Euler(0f, 0f, 125f);

            var bunch = new Shape();
            for (int i = 0; i < 7; i++) bunch.Blade(new Vector3(0f, -0.06f, 0f), Around(i * 51f) * Quaternion.Euler(64f, 0f, 0f), 0.34f + (i % 3) * 0.05f, 0.042f, 0.16f, 0.1f);
            bunch.Stem(new[] { Vector3.zero, Vector3.down * 0.05f, Vector3.down * 0.1f }, 0.012f, 0.02f);
            var mesh = Save("DryBunch", bunch.Points, bunch.Faces);
            var paint = Mat("DryLeaf", 1f, 1f, 1f, 0.05f);
            paint.SetFloat("_Cull", 0f);
            var bundles = new List<Renderer>();
            for (int i = 0; i < DryingRack.Capacity; i++)
            {
                var hanging = new GameObject("Bunch");
                hanging.transform.SetParent(frame.transform, false);
                hanging.transform.localPosition = new Vector3(-0.7f + (i % 6) * 0.28f, i < 6 ? 1.80f : 1.03f, 0f);
                hanging.transform.localRotation = Around(i * 63f);
                hanging.AddComponent<MeshFilter>().sharedMesh = mesh;
                var look = hanging.AddComponent<MeshRenderer>();
                look.sharedMaterial = paint;
                look.enabled = false;
                bundles.Add(look);
            }
            frame.SetActive(false);

            var body = rack.gameObject.AddComponent<BoxCollider>();
            body.isTrigger = false;
            body.center = new Vector3(0f, tall * 0.5f, 0f);
            body.size = new Vector3(half * 2f + 0.1f, tall, deep * 2f);
            rack.gameObject.AddComponent<DryingRack>().Configure(goods.Strains.Select(kind => kind.leaf).ToArray(), empty, frame, bundles.ToArray());
        }

        // The stand

        /// <summary>Vilma sells for the garden in front of the hardware store.</summary>
        static void BuildHardwareStand(Transform group, Goods goods, PlantLook[] plants)
        {
            var site = new Site(group, "Hardware Stand", new Vector3(134.9f, Curb, -21f), 180f);
            var wood = Mat("Wood", 0.52f, 0.37f, 0.25f);
            var beam = Mat("DoorBrown", 0.40f, 0.26f, 0.20f);
            var clay = Mat("Clay", 0.66f, 0.34f, 0.20f);
            site.Solid("Counter", 0f, 0.42f, 1.08f, 1.9f, 0.84f, 0.5f, beam);
            site.Solid("Counter", 0f, 0.87f, 1.08f, 2.02f, 0.06f, 0.6f, wood);
            for (int i = 0; i < 6; i++) site.Detail(wood, -0.78f + i * 0.312f, 0.42f, 1.34f, 0.27f, 0.72f, 0.03f);
            // Seeds in little boxes, one per plant
            for (int i = 0; i < goods.Strains.Length; i++)
            {
                float x = -0.8f + i * 0.27f;
                var color = Mat("Item" + goods.Strains[i].seed.name, goods.Strains[i].seed.Color.r, goods.Strains[i].seed.Color.g, goods.Strains[i].seed.Color.b, 0.35f);
                site.Detail(wood, x, 0.94f, 1.18f, 0.22f, 0.08f, 0.26f);
                for (int k = 0; k < 3; k++) site.Detail(color, x, 1.01f + k * 0.012f, 1.11f + k * 0.07f, 0.16f, 0.15f, 0.015f, pitch: -18f);
            }
            for (int i = 0; i < 3; i++) site.Detail(Mat("ItemAcelerador", 0.95f, 0.45f, 0.60f, 0.35f), 0.38f + i * 0.13f, 0.98f, 1.22f, 0.09f, 0.16f, 0.08f);
            for (int i = 0; i < 3; i++) site.Detail(Mat("Trim", 0.95f, 0.91f, 0.82f), 0.38f + i * 0.13f, 1.08f, 1.22f, 0.04f, 0.06f, 0.07f);

            // Plants on show, already grown
            for (int i = 0; i < plants.Length; i++)
            {
                var foot = site.At(new[] { -1.28f, 1.32f, 1.72f }[i], 0f, new[] { 0.9f, 0.95f, 0.5f }[i]);
                bag.Tube(clay, new[] { foot, foot + Vector3.up * 0.26f }, 0.13f, 14, 0.175f);
                bag.Tube(Mat("Soil", 0.16f, 0.10f, 0.07f), new[] { foot + Vector3.up * 0.24f, foot + Vector3.up * 0.245f }, 0.17f, 14, 0.005f);
                PlantObject("Plant On Show", site.Root, plants[i].Stages[3], plants[i].Materials).transform.SetPositionAndRotation(foot + Vector3.up * 0.24f, Around(i * 80f));
            }
            for (int i = 0; i < 4; i++)
            {
                site.Detail(Mat("SoilBag", 0.72f, 0.64f, 0.48f), -1.55f, 0.1f + i * 0.17f, 0.4f, 0.62f, 0.16f, 0.42f);
                site.Detail(Mat("ItemAbono", 0.46f, 0.62f, 0.26f, 0.35f), -1.55f, 0.1f + i * 0.17f, 0.4f, 0.34f, 0.165f, 0.425f);
            }
            for (int i = 0; i < 3; i++) site.Detail(wood, 1.25f + i * 0.07f, 0.85f, 0.16f, 0.05f, 1.7f, 0.14f, pitch: -7f);

            var keeper = new GameObject("Vilma").transform;
            keeper.SetParent(site.Root);
            keeper.SetPositionAndRotation(site.At(0.05f, 0f, 0.42f), site.Turn);
            Character(keeper, new Look
            {
                Skin = Mat("SkinBrown", 0.46f, 0.29f, 0.20f), Shirt = Mat("GoodsYellow", 0.95f, 0.74f, 0.28f), Legs = Mat("Jeans", 0.24f, 0.34f, 0.50f),
                Hair = Mat("HairBlack", 0.12f, 0.10f, 0.10f), Width = 1f
            });
            var box = Box("CashBox", keeper, site.At(0.84f, 0.97f, 1.02f), new Vector3(0.24f, 0.14f, 0.2f), Mat("DoorTeal", 0.16f, 0.48f, 0.48f), isStatic: false);
            box.transform.rotation = site.Turn;
            keeper.gameObject.AddComponent<Shop>().Configure("Vilma", new[]
            {
                new ShopOffer { item = goods.Seed, count = 1, price = 6 },
                new ShopOffer { item = goods.Strains[1].seed, count = 1, price = 9, requires = Unlock.Bruma },
                new ShopOffer { item = goods.Strains[2].seed, count = 1, price = 13, requires = Unlock.Espuma },
                new ShopOffer { item = goods.Strains[3].seed, count = 1, price = 18, requires = Unlock.Brasa },
                new ShopOffer { item = goods.Fertilizer, count = 1, price = 8 },
                new ShopOffer { item = goods.Booster, count = 1, price = 10 },
                new ShopOffer { item = goods.Sprinkler, count = 1, price = 60 },
                new ShopOffer { item = goods.Rack, count = 1, price = 150 },
                new ShopOffer { item = goods.ChestBoards, count = 1, price = 90 }
            }, goods.Brisa.ingredient, goods.Bags);
        }

        // Bubbles

        static void BuildBubbles(TownDirectory town)
        {
            const string picture = Root + "/Materials/Bubble-Picture.asset", path = Root + "/Materials/Bubble.mat";
            const int size = 64;
            var texture = AssetDatabase.LoadAssetAtPath<Texture2D>(picture);
            bool isNew = texture == null;
            if (isNew) texture = new Texture2D(size, size, TextureFormat.RGBA32, true) { name = "Bubble-Picture", wrapMode = TextureWrapMode.Clamp };
            var pixels = new Color[size * size];
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    var at = new Vector2(x + 0.5f, y + 0.5f) / size * 2f - Vector2.one;
                    float r = at.magnitude;
                    float rim = Mathf.Exp(-Mathf.Pow((r - 0.84f) / 0.09f, 2f)), shine = Mathf.Exp(-(at - new Vector2(-0.36f, 0.42f)).sqrMagnitude / 0.022f);
                    var tone = Color.HSVToRGB(Mathf.Repeat(0.5f + Mathf.Atan2(at.y, at.x) / (Mathf.PI * 2f) * 0.5f + 0.2f, 1f), 0.28f, 1f);
                    pixels[y * size + x] = new Color(Mathf.Lerp(tone.r, 1f, shine), Mathf.Lerp(tone.g, 1f, shine), Mathf.Lerp(tone.b, 1f, shine), r > 1f ? 0f : Mathf.Clamp01(rim * 0.85f + shine + (r < 0.84f ? 0.07f : 0f)));
                }
            }
            texture.SetPixels(pixels);
            texture.Apply();
            if (isNew) AssetDatabase.CreateAsset(texture, picture);
            EditorUtility.SetDirty(texture);

            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material == null)
            {
                material = new Material(AssetDatabase.LoadAssetAtPath<Material>(Root + "/Materials/Smoke.mat"));
                AssetDatabase.CreateAsset(material, path);
            }
            material.SetTexture("_BaseMap", texture);
            material.SetColor("_BaseColor", Color.white);
            EditorUtility.SetDirty(material);

            var bubbles = new GameObject("Bubbles").AddComponent<ParticleSystem>();
            bubbles.transform.SetParent(town.transform);
            var main = bubbles.main;
            main.startSpeed = 0f;
            main.maxParticles = 200;
            main.playOnAwake = false;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            var emission = bubbles.emission;
            emission.enabled = false;
            var growing = bubbles.sizeOverLifetime;
            growing.enabled = true;
            growing.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.EaseInOut(0f, 0.3f, 0.4f, 1f));
            var slowing = bubbles.limitVelocityOverLifetime;
            slowing.enabled = true;
            slowing.limit = 0.14f;
            slowing.dampen = 0.08f;
            var drifting = bubbles.noise;
            drifting.enabled = true;
            drifting.strength = 0.12f;
            drifting.frequency = 0.9f;
            var drawing = bubbles.GetComponent<ParticleSystemRenderer>();
            drawing.sharedMaterial = material;
            drawing.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            bubbles.gameObject.AddComponent<BubblePuffs>();
        }
    }
}
