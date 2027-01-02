using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace MareaBaja.EditorTools
{
    /// <summary>Collects small details by material and area, and turns them into a few big meshes that are cheap to draw.</summary>
    public sealed class MeshBag
    {
        const float CellSize = 26f;

        sealed class Part
        {
            public readonly List<Vector3> Points = new List<Vector3>();
            public readonly List<Vector3> Normals = new List<Vector3>();
            public readonly List<Vector4> Tangents = new List<Vector4>();
            public readonly List<Vector2> Uvs = new List<Vector2>();
            public readonly List<Vector4> Extra = new List<Vector4>();
            public readonly List<Color> Colors = new List<Color>();
            public readonly List<int> Triangles = new List<int>();
        }

        readonly Dictionary<(Material material, int x, int z), Part> parts = new Dictionary<(Material, int, int), Part>();

        Part PartAt(Material material, Vector3 position)
        {
            var key = (material, Mathf.FloorToInt(position.x / CellSize), Mathf.FloorToInt(position.z / CellSize));
            if (!parts.TryGetValue(key, out var part)) parts.Add(key, part = new Part());
            return part;
        }

        public void Box(Material material, Vector3 center, Vector3 size, Quaternion rotation) => Box(material, center, size, rotation, size);

        /// <summary>A box whose top can be smaller than its base.</summary>
        public void Box(Material material, Vector3 center, Vector3 size, Quaternion rotation, Vector3 topSize)
        {
            var part = PartAt(material, center);
            Vector3 Corner(int x, int y, int z)
            {
                var s = y > 0 ? topSize : size;
                return center + rotation * new Vector3(x * s.x * 0.5f, y * size.y * 0.5f, z * s.z * 0.5f);
            }
            var b = new[] { Corner(-1, -1, -1), Corner(1, -1, -1), Corner(1, -1, 1), Corner(-1, -1, 1) };
            var t = new[] { Corner(-1, 1, -1), Corner(1, 1, -1), Corner(1, 1, 1), Corner(-1, 1, 1) };
            for (int i = 0; i < 4; i++)
            {
                int j = (i + 1) % 4;
                Face(part, center, b[i], b[j], t[j], t[i]);
            }
            Face(part, center, t[0], t[1], t[2], t[3]);
            Face(part, center, b[0], b[1], b[2], b[3]);
        }

        static void Face(Part part, Vector3 inside, Vector3 a, Vector3 b, Vector3 c, Vector3 d)
        {
            var normal = Vector3.Cross(b - a, d - a);
            bool outwards = Vector3.Dot(normal, (a + b + c + d) * 0.25f - inside) > 0f;
            if (outwards) AddFacing(part, a, b, c, d, normal.normalized);
            else AddFacing(part, b, a, d, c, -normal.normalized);
        }

        /// <summary>Four corners in order. The texture starts at the first one.</summary>
        static void AddFacing(Part part, Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector3 normal, Vector4 extra = default)
        {
            int first = part.Points.Count;
            var right = (b - a).normalized;
            float hand = Vector3.Dot(Vector3.Cross(normal, right), d - a) >= 0f ? 1f : -1f;
            part.Points.AddRange(new[] { a, b, c, d });
            for (int i = 0; i < 4; i++)
            {
                part.Normals.Add(normal);
                part.Tangents.Add(new Vector4(right.x, right.y, right.z, hand));
                part.Extra.Add(extra);
            }
            part.Uvs.AddRange(new[] { Vector2.zero, Vector2.right, Vector2.one, Vector2.up });
            // Only the side that the normal points to is drawn.
            bool forward = Vector3.Dot(Vector3.Cross(b - a, c - a), normal) > 0f;
            part.Triangles.AddRange(forward ? new[] { first, first + 1, first + 2, first, first + 2, first + 3 } : new[] { first, first + 2, first + 1, first, first + 3, first + 2 });
        }

        /// <summary>A rectangle that looks towards the normal, with its texture upright.</summary>
        public void Pane(Material material, Vector3 center, Vector3 normal, float width, float height, Vector4 extra = default)
        {
            var up = Mathf.Abs(normal.y) > 0.9f ? Vector3.forward : Vector3.up;
            var right = Vector3.Cross(normal, up).normalized * (width * 0.5f);
            up = Vector3.Cross(right, normal).normalized * (height * 0.5f);
            var part = PartAt(material, center);
            AddFacing(part, center - right - up, center + right - up, center + right + up, center - right + up, normal, extra);
        }

        /// <summary>A flat piece with any four corners that looks away from the inside point.</summary>
        public void Sheet(Material material, Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector3 inside) =>
            Face(PartAt(material, a), inside, a, b, c, d);

        /// <summary>A leaf or blade: wide at the base, narrow at the tip, seen from both sides.</summary>
        public void Leaf(Material material, Vector3 root, Vector3 tip, Vector3 side, float width, Vector3 normal, float swayRoot, float swayTip, float tone, float tipWidth = 0.15f)
        {
            var part = PartAt(material, root);
            int first = part.Points.Count;
            var half = side.normalized * (width * 0.5f);
            part.Points.AddRange(new[] { root - half, root + half, tip + half * tipWidth, tip - half * tipWidth });
            part.Uvs.AddRange(new[] { Vector2.zero, Vector2.right, Vector2.one, Vector2.up });
            for (int i = 0; i < 4; i++)
            {
                part.Normals.Add(normal.normalized);
                part.Tangents.Add(new Vector4(1f, 0f, 0f, 1f));
                part.Extra.Add(new Vector4(i < 2 ? swayRoot : swayTip, tone, 0f, 0f));
            }
            part.Triangles.AddRange(new[] { first, first + 1, first + 2, first, first + 2, first + 3 });
        }

        /// <summary>A round thing with flat faces: every step of the profile has a radius and a height. Several materials make sectors, like a parasol.</summary>
        public void Lathe(Vector3 foot, Quaternion rotation, (float radius, float height)[] profile, int sides, params Material[] materials)
        {
            for (int i = 0; i + 1 < profile.Length; i++)
            {
                var (r0, y0) = profile[i];
                var (r1, y1) = profile[i + 1];
                // Flat rings look up when the next one is smaller and down when it is bigger. The rest looks away from the middle.
                bool flat = Mathf.Abs(r1 - r0) > Mathf.Abs(y1 - y0) * 4f;
                var inside = foot + rotation * (Vector3.up * ((y0 + y1) * 0.5f + (flat ? r1 < r0 ? -10f : 10f : 0f)));
                for (int s = 0; s < sides; s++)
                {
                    Vector3 At(float radius, float height, int side)
                    {
                        float angle = side * Mathf.PI * 2f / sides;
                        return foot + rotation * new Vector3(Mathf.Cos(angle) * radius, height, Mathf.Sin(angle) * radius);
                    }
                    var part = PartAt(materials[s % materials.Length], foot);
                    if (r0 > 0f) Face(part, inside, At(r0, y0, s), At(r0, y0, s + 1), At(r1, y1, s + 1), At(r1, y1, s));
                    else Face(part, inside, At(r1, y1, s), At(r1, y1, s + 1), At(r0, y0, s + 1), At(r0, y0, s));
                }
            }
        }

        public void Ball(Material material, Vector3 center, float radius, int sides = 8)
        {
            int rings = Mathf.Max(5, sides / 2);
            var profile = new (float, float)[rings + 1];
            for (int i = 0; i <= rings; i++)
            {
                float angle = Mathf.PI * i / rings;
                profile[i] = (i == 0 || i == rings ? 0f : Mathf.Sin(angle) * radius, -Mathf.Cos(angle) * radius);
            }
            Lathe(center, Quaternion.identity, profile, sides, material);
        }

        /// <summary>A flat ring on the ground, seen from above.</summary>
        public void Ring(Vector3 center, float inner, float outer, int sides, params Material[] materials)
        {
            for (int s = 0; s < sides; s++)
            {
                Vector3 At(float radius, int side) => center + Quaternion.Euler(0f, side * 360f / sides, 0f) * Vector3.forward * radius;
                Face(PartAt(materials[s % materials.Length], center), center + Vector3.down, At(outer, s), At(outer, s + 1), At(inner, s + 1), At(inner, s));
            }
        }

        public void Disc(Material material, Vector3 center, Vector3 normal, float radius, int sides = 18)
        {
            var part = PartAt(material, center);
            var up = Vector3.up;
            var right = Vector3.Cross(up, normal).normalized;
            for (int i = 0; i < sides; i += 2)
            {
                Vector3 At(int step)
                {
                    float angle = step * Mathf.PI * 2f / sides;
                    return center + (right * Mathf.Cos(angle) + up * Mathf.Sin(angle)) * radius;
                }
                AddFacing(part, center, At(i), At(i + 1), At(i + 2), normal);
            }
        }

        /// <summary>Changes materials by name for everything collected so far.</summary>
        public void Replace(IReadOnlyDictionary<string, Material> skins)
        {
            foreach (var key in parts.Keys.ToArray())
            {
                if (!skins.TryGetValue(key.material.name, out var skin) || skin == null || skin == key.material) continue;
                var part = parts[key];
                parts.Remove(key);
                parts.Add((skin, key.x, key.z), part);
            }
        }

        public void Tube(Material material, IReadOnlyList<Vector3> path, float radius, int sides = 5, float endRadius = -1f)
        {
            if (endRadius < 0f) endRadius = radius;
            var part = PartAt(material, path[path.Count / 2]);
            int first = part.Points.Count;
            var side = Vector3.zero;
            for (int i = 0; i < path.Count; i++)
            {
                var forward = (path[Mathf.Min(i + 1, path.Count - 1)] - path[Mathf.Max(i - 1, 0)]).normalized;
                // Every ring follows the one before, so curves do not twist.
                side = Vector3.ProjectOnPlane(side, forward);
                side = side.sqrMagnitude > 0.0001f ? side.normalized : Vector3.Cross(forward, Mathf.Abs(forward.y) > 0.95f ? Vector3.right : Vector3.up).normalized;
                var up = Vector3.Cross(side, forward);
                float r = Mathf.Lerp(radius, endRadius, i / (float)(path.Count - 1));
                for (int s = 0; s <= sides; s++)
                {
                    float angle = s * Mathf.PI * 2f / sides;
                    var normal = side * Mathf.Cos(angle) + up * Mathf.Sin(angle);
                    part.Points.Add(path[i] + normal * r);
                    part.Normals.Add(normal);
                    part.Tangents.Add(new Vector4(forward.x, forward.y, forward.z, 1f));
                    part.Uvs.Add(new Vector2(s / (float)sides, i));
                    part.Extra.Add(Vector4.zero);
                }
            }
            for (int i = 0; i < path.Count - 1; i++)
            {
                for (int s = 0; s < sides; s++)
                {
                    int a = first + i * (sides + 1) + s, b = a + 1, c = a + sides + 1, d = c + 1;
                    var normal = part.Normals[a];
                    var face = Vector3.Cross(part.Points[c] - part.Points[a], part.Points[b] - part.Points[a]);
                    if (Vector3.Dot(face, normal) > 0f) part.Triangles.AddRange(new[] { a, c, b, b, c, d });
                    else part.Triangles.AddRange(new[] { a, b, c, b, d, c });
                }
            }
        }

        // These keep a material of their own, because they stop being drawn at other distances or have no shadow.
        static readonly HashSet<string> Apart = new HashSet<string> { "Iron", "Chrome", "HeadLens", "TailLens", "TurnLens", "Rubber", "CamperSeam", "BridgeIron", "RoadPaint", "PalmTrunk", "PlankGap" };

        /// <summary>Plain colors move to the vertices, so all of them fit in one material per area. Leaves, petals and flags go to another one.</summary>
        public void MergeColors()
        {
            var paint = ArtLibrary.Simple("Paint", "Marea Baja/Paint");
            var petals = ArtLibrary.Simple("PaintedLeaves", "Marea Baja/Paint");
            petals.SetFloat("_Wind", 0.3f);
            petals.SetFloat("_Glow", 1f);
            petals.SetFloat("_Cull", 0f);
            EditorUtility.SetDirty(petals);
            foreach (var key in parts.Keys.ToArray())
            {
                var material = key.material;
                bool isLeaf = material.name.StartsWith("Petal") || material.name.StartsWith("Cloth") || material.name == "FlowerLeaves";
                bool isPlain = material.shader.name == "Universal Render Pipeline/Lit" && material.GetFloat("_Metallic") <= 0f && material.GetTexture("_BaseMap") == null && !Apart.Contains(material.name);
                if (!isLeaf && !isPlain) continue;
                var from = parts[key];
                parts.Remove(key);
                var target = (isLeaf ? petals : paint, key.x, key.z);
                if (!parts.TryGetValue(target, out var to)) parts.Add(target, to = new Part());
                int first = to.Points.Count;
                var color = material.GetColor("_BaseColor").linear;
                var tip = isLeaf ? material.GetColor("_TipColor").linear : color;
                float smoothness = isLeaf ? 0.25f : material.GetFloat("_Smoothness");
                for (int i = 0; i < from.Points.Count; i++)
                {
                    float up = from.Uvs[i].y * from.Uvs[i].y;
                    var shade = isLeaf ? Color.Lerp(color, tip, up) * Mathf.Lerp(0.65f, 1.2f, from.Extra[i].y) : color;
                    shade.a = smoothness;
                    to.Colors.Add(shade);
                }
                to.Points.AddRange(from.Points);
                to.Normals.AddRange(from.Normals);
                to.Tangents.AddRange(from.Tangents);
                to.Uvs.AddRange(from.Uvs);
                to.Extra.AddRange(from.Extra);
                to.Triangles.AddRange(from.Triangles.Select(i => i + first));
            }
        }

        /// <summary>Writes every mesh in one asset file and puts the renderers in the scene.</summary>
        public void Build(Transform parent, string assetPath, System.Func<Material, bool> castsShadow)
        {
            AssetDatabase.DeleteAsset(assetPath);
            bool created = false;
            foreach (var pair in parts.OrderBy(p => p.Key.material.name).ThenBy(p => p.Key.x).ThenBy(p => p.Key.z))
            {
                var part = pair.Value;
                var mesh = new Mesh { name = $"{pair.Key.material.name} {pair.Key.x} {pair.Key.z}", indexFormat = part.Points.Count > 65000 ? IndexFormat.UInt32 : IndexFormat.UInt16 };
                mesh.SetVertices(part.Points);
                mesh.SetNormals(part.Normals);
                mesh.SetTangents(part.Tangents);
                mesh.SetUVs(0, part.Uvs);
                if (part.Extra.Any(e => e != Vector4.zero)) mesh.SetUVs(1, part.Extra);
                if (part.Colors.Count > 0) mesh.SetColors(part.Colors);
                mesh.SetTriangles(part.Triangles, 0);
                mesh.RecalculateBounds();
                MeshUtility.SetMeshCompression(mesh, ModelImporterMeshCompression.Low);
                if (created) AssetDatabase.AddObjectToAsset(mesh, assetPath);
                else AssetDatabase.CreateAsset(mesh, assetPath);
                created = true;

                var target = new GameObject(mesh.name);
                target.transform.SetParent(parent);
                target.AddComponent<MeshFilter>().sharedMesh = mesh;
                var renderer = target.AddComponent<MeshRenderer>();
                renderer.sharedMaterial = pair.Key.material;
                renderer.shadowCastingMode = castsShadow(pair.Key.material) ? ShadowCastingMode.On : ShadowCastingMode.Off;
            }
        }
    }
}
