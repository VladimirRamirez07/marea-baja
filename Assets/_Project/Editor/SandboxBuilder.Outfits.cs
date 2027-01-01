using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace MareaBaja.EditorTools
{
    /// <summary>Faces and things that people wear or carry. Everything hangs from the bones, so it moves with them.</summary>
    public static partial class SandboxBuilder
    {
        [System.Flags]
        enum Extras { None = 0, Sunglasses = 1, Glasses = 2, Beanie = 4, Beard = 8, Backpack = 16, Duffel = 32, Raincoat = 64, Badge = 128, BackwardsCap = 256 }

        /// <summary>Finds points on the surface of a person by looking at them from the front or the side.</summary>
        sealed class Surface : System.IDisposable
        {
            readonly Transform root;
            readonly MeshCollider skin;
            public readonly Mesh Baked = new Mesh();
            readonly SkinnedMeshRenderer source;

            public Surface(Transform root, SkinnedMeshRenderer source)
            {
                this.root = root;
                this.source = source;
                source.BakeMesh(Baked, true);
                skin = new GameObject("Probe").AddComponent<MeshCollider>();
                skin.transform.SetPositionAndRotation(source.transform.position, source.transform.rotation);
                skin.transform.localScale = source.transform.lossyScale;
                skin.sharedMesh = Baked;
            }

            /// <summary>Distance from the middle of the person to the surface at this height. Coordinates of the person.</summary>
            public bool Reach(Vector3 from, Vector3 direction, out Vector3 point, out Vector3 normal)
            {
                bool hit = skin.Raycast(new Ray(root.TransformPoint(from), root.TransformDirection(direction)), out var info, 3f);
                point = hit ? root.InverseTransformPoint(info.point) : default;
                normal = hit ? root.InverseTransformDirection(info.normal) : Vector3.forward;
                return hit;
            }

            public bool Front(float x, float y, out Vector3 point) => Reach(new Vector3(x, y, 1.5f), Vector3.back, out point, out _);

            public Vector3[] PointsOf(System.Predicate<string> material)
            {
                var vertices = Baked.vertices;
                var points = new List<Vector3>();
                var materials = source.sharedMaterials;
                for (int i = 0; i < materials.Length && i < Baked.subMeshCount; i++)
                {
                    if (material(materials[i].name)) points.AddRange(Baked.GetTriangles(i).Distinct().Select(v => root.InverseTransformPoint(skin.transform.TransformPoint(vertices[v]))));
                }
                return points.ToArray();
            }

            public void Dispose()
            {
                Object.DestroyImmediate(skin.gameObject);
                Object.DestroyImmediate(Baked);
            }
        }

        /// <summary>Small boxes placed with the coordinates of the person and then tied to a bone.</summary>
        static Transform Wear(Transform root, Transform bone, string name, PrimitiveType shape, Vector3 position, Vector3 size, Material material, Quaternion? turn = null)
        {
            var piece = GameObject.CreatePrimitive(shape);
            Object.DestroyImmediate(piece.GetComponent<Collider>());
            piece.name = name;
            piece.transform.SetPositionAndRotation(root.TransformPoint(position), root.rotation * (turn ?? Quaternion.identity));
            piece.transform.localScale = size;
            piece.GetComponent<Renderer>().sharedMaterial = material;
            piece.transform.SetParent(bone, true);
            return piece.transform;
        }

        static Transform Strap(Transform root, Transform bone, Vector3 from, Vector3 to, float width, Material material) =>
            Wear(root, bone, "Strap", PrimitiveType.Cube, (from + to) * 0.5f, new Vector3(width, 0.014f, Vector3.Distance(from, to) + 0.02f), material, Quaternion.LookRotation(to - from, Vector3.forward));

        /// <summary>Adds a mouth and looking eyes, and returns the mouth so it can move.</summary>
        static Transform Face(Transform root, IReadOnlyDictionary<string, Transform> bones, SkinnedMeshRenderer head, Look look, string eyeMaterial)
        {
            var bone = bones["Head"];
            var origin = root.InverseTransformPoint(bone.position);
            using (var surface = new Surface(root, head))
            {
                var black = Mat("HairBlack", 0.12f, 0.10f, 0.10f);
                var eyes = surface.PointsOf(name => name == eyeMaterial);
                float eyeHeight = eyes.Length > 0 ? eyes.Average(e => e.y) : origin.y + 0.13f;
                float eyeGap = eyes.Length > 0 ? eyes.Average(e => Mathf.Abs(e.x - origin.x)) : 0.045f;
                var lip = look.Skin.GetColor("_BaseColor") * new Color(0.62f, 0.36f, 0.36f, 1f);
                float mouthHeight = eyeHeight - 0.088f;
                Transform mouth = null;
                if (surface.Front(origin.x, mouthHeight, out var mouthAt))
                {
                    mouth = Wear(root, bone, "Mouth", PrimitiveType.Cube, mouthAt + Vector3.forward * 0.001f, new Vector3(0.056f, 0.009f, 0.012f), Mat("Person-" + ColorUtility.ToHtmlStringRGB(lip), lip.r, lip.g, lip.b, 0.3f));
                }

                RedEyes(root, bone, surface, eyes, origin, eyeHeight, eyeGap, look.Skin);

                bool shaded = (look.Extras & Extras.Sunglasses) != 0, lenses = (look.Extras & Extras.Glasses) != 0;
                var glass = Mat("CarGlass", 0.05f, 0.07f, 0.08f, 0.92f);
                for (int s = -1; s <= 1; s += 2)
                {
                    float x = origin.x + s * eyeGap;
                    if (!surface.Front(x, eyeHeight, out var eye)) continue;
                    if (shaded) Wear(root, bone, "Lens", PrimitiveType.Cube, eye + Vector3.forward * 0.012f, new Vector3(0.068f, 0.040f, 0.010f), glass);
                    if (lenses)
                    {
                        for (int k = -1; k <= 1; k += 2)
                        {
                            Wear(root, bone, "Frame", PrimitiveType.Cube, eye + new Vector3(0f, k * 0.020f, 0.016f), new Vector3(0.064f, 0.006f, 0.006f), black);
                            Wear(root, bone, "Frame", PrimitiveType.Cube, eye + new Vector3(k * 0.031f, 0f, 0.016f), new Vector3(0.006f, 0.042f, 0.006f), black);
                        }
                    }
                    if ((shaded || lenses) && surface.Reach(new Vector3(origin.x + s, eyeHeight, origin.z + 0.02f), Vector3.left * s, out var ear, out _))
                    {
                        Strap(root, bone, new Vector3(x + s * 0.032f, eyeHeight, eye.z + 0.01f), new Vector3(ear.x + s * 0.006f, eyeHeight, origin.z + 0.02f), 0.008f, black);
                    }
                }
                if ((shaded || lenses) && surface.Front(origin.x, eyeHeight, out var nose)) Wear(root, bone, "Bridge", PrimitiveType.Cube, nose + Vector3.forward * 0.008f, new Vector3(eyeGap * 0.9f, 0.007f, 0.007f), black);

                if ((look.Extras & Extras.Beard) != 0 && surface.Front(origin.x, mouthHeight - 0.03f, out var chin))
                {
                    Wear(root, bone, "Beard", PrimitiveType.Cube, chin + new Vector3(0f, -0.006f, -0.010f), new Vector3(0.098f, 0.048f, 0.05f), look.Hair, Quaternion.Euler(12f, 0f, 0f));
                    Wear(root, bone, "Moustache", PrimitiveType.Cube, mouthAt + new Vector3(0f, 0.016f, 0.004f), new Vector3(0.074f, 0.014f, 0.014f), look.Hair);
                    for (int s = -1; s <= 1; s += 2) Wear(root, bone, "Beard", PrimitiveType.Cube, chin + new Vector3(s * 0.052f, 0.028f, -0.034f), new Vector3(0.03f, 0.085f, 0.06f), look.Hair, Quaternion.Euler(0f, s * 38f, 0f));
                }
                return mouth;
            }
        }

        /// <summary>Tired red eyes with the lid half down. They replace the normal ones after smoking.</summary>
        static void RedEyes(Transform root, Transform bone, Surface surface, Vector3[] eyes, Vector3 origin, float height, float gap, Material skin)
        {
            var holder = Child("RedEyes", bone, Vector3.zero);
            var red = Mat("EyeRed", 0.80f, 0.13f, 0.11f, 0.5f);
            var black = Mat("HairBlack", 0.12f, 0.10f, 0.10f);
            var right = eyes.Where(e => e.x > origin.x).ToArray();
            float wide = right.Length > 1 ? Mathf.Clamp(right.Max(e => e.x) - right.Min(e => e.x), 0.022f, 0.045f) : 0.032f;
            float tall = right.Length > 1 ? Mathf.Clamp(right.Max(e => e.y) - right.Min(e => e.y), 0.016f, 0.036f) : 0.024f;
            for (int s = -1; s <= 1; s += 2)
            {
                if (!surface.Front(origin.x + s * gap, height, out var eye)) continue;
                var pieces = new[]
                {
                    Wear(root, bone, "Eye", PrimitiveType.Cube, eye, new Vector3(wide * 1.08f, tall * 1.05f, 0.008f), red),
                    Wear(root, bone, "Pupil", PrimitiveType.Cube, eye + new Vector3(0f, -tall * 0.1f, 0.002f), new Vector3(wide * 0.36f, tall * 0.62f, 0.008f), black),
                    Wear(root, bone, "Lid", PrimitiveType.Cube, eye + new Vector3(0f, tall * 0.34f, 0.003f), new Vector3(wide * 1.16f, tall * 0.48f, 0.010f), skin)
                };
                foreach (var piece in pieces) piece.SetParent(holder, true);
            }
            holder.gameObject.SetActive(false);
        }

        static void Dress(Transform root, IReadOnlyDictionary<string, Transform> bones, IReadOnlyList<SkinnedMeshRenderer> skins, Look look)
        {
            var extras = look.Extras;
            var accent = look.Accent != null ? look.Accent : Mat("Backpack", 0.20f, 0.21f, 0.22f, 0.2f);
            var black = Mat("HairBlack", 0.12f, 0.10f, 0.10f);
            var gold = Mat("Badge", 0.86f, 0.68f, 0.26f, 0.7f);
            var chest = bones["Chest"];
            var torso = bones["Torso"];
            var head = bones["Head"];

            if ((extras & Extras.Beanie) != 0)
            {
                var origin = root.InverseTransformPoint(head.position);
                Wear(root, head, "Beanie", PrimitiveType.Sphere, origin + new Vector3(0f, 0.185f, 0.012f), new Vector3(0.240f, 0.235f, 0.265f), accent);
                Wear(root, head, "Beanie", PrimitiveType.Cylinder, origin + new Vector3(0f, 0.168f, 0.014f), new Vector3(0.256f, 0.030f, 0.282f), accent);
            }

            using (var body = new Surface(root, skins.First(s => s.name.EndsWith("_Body"))))
            {
                if ((extras & Extras.Backpack) != 0 && body.Reach(new Vector3(0f, 1.2f, -1.5f), Vector3.forward, out var back, out _))
                {
                    Wear(root, chest, "Backpack", PrimitiveType.Cube, back + new Vector3(0f, 0.0f, -0.075f), new Vector3(0.30f, 0.42f, 0.16f), accent);
                    Wear(root, chest, "Backpack", PrimitiveType.Cube, back + new Vector3(0f, 0.2f, -0.07f), new Vector3(0.25f, 0.06f, 0.13f), accent);
                    Wear(root, chest, "Pocket", PrimitiveType.Cube, back + new Vector3(0f, -0.08f, -0.17f), new Vector3(0.22f, 0.2f, 0.06f), accent);
                    Wear(root, chest, "Zipper", PrimitiveType.Cube, back + new Vector3(0f, 0.03f, -0.202f), new Vector3(0.18f, 0.01f, 0.006f), black);
                    for (int s = -1; s <= 1; s += 2)
                    {
                        float x = s * 0.105f;
                        if (!body.Front(x, 1.36f, out var high) || !body.Front(x * 1.1f, 1.08f, out var low)) continue;
                        var top = new Vector3(x, 1.455f, 0.07f);
                        high.z += 0.012f;
                        low.z += 0.012f;
                        Strap(root, chest, low, high, 0.042f, black);
                        Strap(root, chest, high, top, 0.042f, black);
                        Strap(root, chest, top, back + new Vector3(x, 0.17f, -0.03f), 0.042f, black);
                    }
                }
                if ((extras & Extras.Duffel) != 0)
                {
                    var bag = new Vector3(0.33f, 0.86f, -0.03f);
                    Wear(root, torso, "Duffel", PrimitiveType.Capsule, bag, new Vector3(0.20f, 0.27f, 0.22f), accent, Quaternion.Euler(90f, 0f, 0f));
                    foreach (float z in new[] { -0.12f, 0.12f }) Wear(root, torso, "Band", PrimitiveType.Cylinder, bag + Vector3.forward * z, new Vector3(0.206f, 0.014f, 0.226f), black, Quaternion.Euler(90f, 0f, 0f));
                    if (body.Front(0f, 1.2f, out var middle))
                    {
                        var shoulder = new Vector3(-0.12f, 1.45f, 0.09f);
                        middle.z += 0.014f;
                        Strap(root, torso, shoulder, middle, 0.04f, black);
                        Strap(root, torso, middle, bag + new Vector3(-0.04f, 0.11f, 0.1f), 0.04f, black);
                        Strap(root, torso, shoulder, new Vector3(0f, 1.2f, -0.12f), 0.04f, black);
                    }
                }
                if ((extras & Extras.Badge) != 0)
                {
                    if (body.Front(0.085f, 1.30f, out var badge))
                    {
                        Wear(root, chest, "Badge", PrimitiveType.Cube, badge + Vector3.forward * 0.006f, new Vector3(0.045f, 0.045f, 0.012f), gold, Quaternion.Euler(0f, 0f, 45f));
                        Wear(root, chest, "Badge", PrimitiveType.Cube, badge + new Vector3(0f, 0.006f, 0.006f), new Vector3(0.05f, 0.03f, 0.013f), gold);
                    }
                    if (body.Front(-0.085f, 1.30f, out var plate)) Wear(root, chest, "Name", PrimitiveType.Cube, plate + Vector3.forward * 0.005f, new Vector3(0.07f, 0.016f, 0.01f), gold);
                    if (body.Front(-0.13f, 1.39f, out var radio))
                    {
                        Wear(root, chest, "Radio", PrimitiveType.Cube, radio + Vector3.forward * 0.014f, new Vector3(0.045f, 0.075f, 0.03f), black);
                        Wear(root, chest, "Radio", PrimitiveType.Cube, radio + new Vector3(-0.012f, 0.06f, 0.012f), new Vector3(0.008f, 0.06f, 0.008f), black);
                    }
                }
            }

            if ((extras & Extras.Badge) != 0)
            {
                // The belt follows the shape of the waist.
                using (var legs = new Surface(root, skins.First(s => s.name.EndsWith("_Legs") || s.name.EndsWith("_Pants"))))
                {
                    const float y = 0.955f;
                    if (legs.Front(0f, y, out var front) && legs.Reach(new Vector3(0f, y, -1.5f), Vector3.forward, out var rear, out _)
                        && legs.Reach(new Vector3(1.5f, y, (front.z + rear.z) * 0.5f), Vector3.left, out var side, out _))
                    {
                        var hips = bones["Hips"];
                        var center = new Vector3(0f, y, (front.z + rear.z) * 0.5f);
                        float half = Mathf.Abs(side.x) + 0.018f, deep = (front.z - rear.z) * 0.5f + 0.02f;
                        Wear(root, hips, "Belt", PrimitiveType.Cylinder, center, new Vector3(half * 2f, 0.026f, deep * 2f), black);
                        Wear(root, hips, "Buckle", PrimitiveType.Cube, center + new Vector3(0f, 0f, deep), new Vector3(0.05f, 0.04f, 0.012f), gold);
                        for (int s = -1; s <= 1; s += 2)
                        {
                            Wear(root, hips, "Pouch", PrimitiveType.Cube, center + new Vector3(s * half * 0.72f, -0.01f, deep * 0.78f), new Vector3(0.06f, 0.08f, 0.04f), black, Quaternion.Euler(0f, s * 35f, 0f));
                            Wear(root, hips, "Pouch", PrimitiveType.Cube, center + new Vector3(s * (half + 0.015f), -0.05f, 0f), new Vector3(0.04f, 0.15f, 0.07f), black);
                        }
                    }
                }
            }

            if ((extras & Extras.Raincoat) != 0)
            {
                float size = Cast[root.name].size;
                Garment(root, torso, PonchoMesh(), accent, size);
                Garment(root, head, HoodMesh(), accent, size);
            }
        }

        static void Garment(Transform root, Transform bone, Mesh mesh, Material cloth, float size)
        {
            cloth.SetFloat("_Cull", 0f);
            cloth.doubleSidedGI = true;
            var piece = new GameObject("Raincoat");
            piece.AddComponent<MeshFilter>().sharedMesh = mesh;
            piece.AddComponent<MeshRenderer>().sharedMaterial = cloth;
            piece.transform.SetPositionAndRotation(root.position, root.rotation);
            piece.transform.localScale = Vector3.one * size;
            piece.transform.SetParent(bone, true);
            piece.SetActive(false);
        }

        static Mesh PonchoMesh() => Shell("Poncho", 20, new[]
        {
            (1.500f, 0.085f, 0.085f, 0.07f), (1.465f, 0.15f, 0.12f, 0.06f), (1.42f, 0.25f, 0.16f, 0.055f), (1.25f, 0.34f, 0.21f, 0.05f), (1.0f, 0.40f, 0.26f, 0.05f), (0.74f, 0.45f, 0.31f, 0.05f)
        }, angle => 0.03f * Mathf.Sin(angle * 5f));

        static Mesh UmbrellaMesh() => Shell("UmbrellaTop", 8, new[] { (0.20f, 0.012f, 0.012f, 0f), (0.185f, 0.16f, 0.16f, 0f), (0.13f, 0.34f, 0.34f, 0f), (0.03f, 0.50f, 0.50f, 0f), (-0.03f, 0.56f, 0.56f, 0f) }, angle => 0f);

        /// <summary>Rings of points from top to bottom: height, half width, half depth and center.</summary>
        static Mesh Shell(string name, int sides, (float y, float x, float z, float center)[] rings, System.Func<float, float> fold)
        {
            var points = new List<Vector3>();
            var triangles = new List<int>();
            for (int r = 0; r < rings.Length; r++)
            {
                for (int s = 0; s < sides; s++)
                {
                    float angle = s * Mathf.PI * 2f / sides, wave = 1f + fold(angle) * r;
                    points.Add(new Vector3(Mathf.Cos(angle) * rings[r].x * wave, rings[r].y, Mathf.Sin(angle) * rings[r].z * wave + rings[r].center));
                }
            }
            for (int r = 0; r + 1 < rings.Length; r++)
            {
                for (int s = 0; s < sides; s++)
                {
                    int a = r * sides + s, b = r * sides + (s + 1) % sides;
                    triangles.AddRange(new[] { a, b, a + sides, b, b + sides, a + sides });
                }
            }
            return Save(name, points, triangles);
        }

        /// <summary>A ball around the head with the face left open.</summary>
        static Mesh HoodMesh()
        {
            const int sides = 18, rings = 10;
            var center = new Vector3(0f, 1.665f, 0.085f);
            var points = new List<Vector3>();
            var triangles = new List<int>();
            for (int r = 0; r <= rings; r++)
            {
                // From the back of the head to the edge around the face
                float open = Mathf.Lerp(0f, 128f, r / (float)rings) * Mathf.Deg2Rad;
                for (int s = 0; s < sides; s++)
                {
                    float angle = s * Mathf.PI * 2f / sides;
                    var direction = new Vector3(Mathf.Sin(open) * Mathf.Cos(angle), Mathf.Sin(open) * Mathf.Sin(angle), -Mathf.Cos(open));
                    points.Add(center + Vector3.Scale(direction, new Vector3(0.165f, direction.y > 0f ? 0.195f : 0.20f, 0.175f)));
                }
            }
            for (int r = 0; r < rings; r++)
            {
                for (int s = 0; s < sides; s++)
                {
                    int a = r * sides + s, b = r * sides + (s + 1) % sides;
                    triangles.AddRange(new[] { a, a + sides, b, b, a + sides, b + sides });
                }
            }
            return Save("Hood", points, triangles);
        }

        static Mesh Save(string name, List<Vector3> points, List<int> triangles)
        {
            string path = $"{Root}/Art/Characters/{name}.asset";
            var mesh = AssetDatabase.LoadAssetAtPath<Mesh>(path);
            bool isNew = mesh == null;
            if (isNew) mesh = new Mesh { name = name };
            mesh.Clear();
            mesh.SetVertices(points);
            mesh.SetTriangles(triangles, 0);
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            if (isNew) AssetDatabase.CreateAsset(mesh, path);
            EditorUtility.SetDirty(mesh);
            return mesh;
        }
    }
}
