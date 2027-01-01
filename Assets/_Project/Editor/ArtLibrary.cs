using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace MareaBaja.EditorTools
{
    /// <summary>Imports the CC0 textures and models of the Art folder and gives them materials of the project.</summary>
    public static class ArtLibrary
    {
        const string Art = "Assets/_Project/Art";
        const string Materials = "Assets/_Project/Materials/Art";

        /// <summary>Sets how every picture and model is read. Only reimports what changed.</summary>
        public static void Import()
        {
            if (!AssetDatabase.IsValidFolder(Materials)) AssetDatabase.CreateFolder("Assets/_Project/Materials", "Art");
            foreach (var guid in AssetDatabase.FindAssets("t:Texture2D", new[] { Art }))
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                string name = Path.GetFileNameWithoutExtension(path).ToLowerInvariant();
                var importer = (TextureImporter)AssetImporter.GetAtPath(path);
                bool normal = name.Contains("_nor") || name.EndsWith("normalgl");
                bool color = name.Contains("_diff") || name.EndsWith("_color");
                var type = normal ? TextureImporterType.NormalMap : TextureImporterType.Default;
                bool sign = path.Contains("/Signs/");
                if (importer.textureType == type && importer.sRGBTexture == (color || normal) && importer.anisoLevel == 6) continue;
                importer.textureType = type;
                if (!normal) importer.sRGBTexture = color;
                importer.anisoLevel = 6;
                importer.mipmapEnabled = true;
                importer.maxTextureSize = 1024;
                importer.wrapMode = sign ? TextureWrapMode.Clamp : TextureWrapMode.Repeat;
                importer.alphaIsTransparency = false;
                importer.textureCompression = sign || path.Contains("/Noise/") ? TextureImporterCompression.CompressedHQ : TextureImporterCompression.Compressed;
                importer.SaveAndReimport();
            }
            foreach (var guid in AssetDatabase.FindAssets("t:Model", new[] { Art + "/Models" }))
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                var importer = (ModelImporter)AssetImporter.GetAtPath(path);
                if (importer.generateMeshLods && importer.animationType == ModelImporterAnimationType.None) continue;
                importer.animationType = ModelImporterAnimationType.None;
                importer.importCameras = false;
                importer.importLights = false;
                importer.importBlendShapes = false;
                importer.importNormals = ModelImporterNormals.Calculate;
                importer.normalSmoothingAngle = 62f;
                importer.isReadable = true;
                importer.generateMeshLods = true;
                importer.materialImportMode = ModelImporterMaterialImportMode.ImportStandard;
                importer.SaveAndReimport();
            }
            ImportCharacters();
        }

        static readonly string[] Animated = { "Man_Casual_Hoodie", "Woman_Casual" };
        static readonly string[] Loops = { "Idle_Neutral", "Walk", "Run" };
        static readonly string[] Gestures = { "Wave", "Interact" };

        /// <summary>Two models carry the animations for everyone, because all of them share the skeleton.</summary>
        static void ImportCharacters()
        {
            foreach (var guid in AssetDatabase.FindAssets("t:Model", new[] { Art + "/Characters" }))
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                var importer = (ModelImporter)AssetImporter.GetAtPath(path);
                bool animated = Animated.Contains(Path.GetFileNameWithoutExtension(path));
                if (importer.userData == "person smooth") continue;
                importer.animationType = ModelImporterAnimationType.Generic;
                importer.avatarSetup = ModelImporterAvatarSetup.NoAvatar;
                importer.importAnimation = animated;
                importer.importCameras = false;
                importer.importLights = false;
                importer.importBlendShapes = false;
                importer.importNormals = ModelImporterNormals.Calculate;
                importer.normalSmoothingAngle = 62f;
                if (animated)
                {
                    importer.clipAnimations = importer.defaultClipAnimations.Select(clip =>
                    {
                        clip.name = clip.name.Substring(clip.name.LastIndexOf('|') + 1);
                        clip.loopTime = Loops.Contains(clip.name);
                        return clip;
                    }).Where(clip => Loops.Contains(clip.name) || Gestures.Contains(clip.name)).ToArray();
                }
                importer.userData = "person smooth";
                importer.SaveAndReimport();
            }
        }

        public static GameObject Person(string name) => AssetDatabase.LoadAssetAtPath<GameObject>($"{Art}/Characters/{name}.fbx");

        public static Dictionary<string, AnimationClip> Clips(string name) =>
            AssetDatabase.LoadAllAssetsAtPath($"{Art}/Characters/{name}.fbx").OfType<AnimationClip>().Where(c => !c.name.StartsWith("__")).ToDictionary(c => c.name);

        public static Material Surface(string name, string texture, Color tint, float scale, float gloss = 1f, float grime = 0.5f, float bump = 1f, float porous = 1f, float joints = 0f)
        {
            var material = Load("Surface-" + name, "Marea Baja/Surface");
            material.SetTexture("_Albedo", Texture($"{Art}/Surfaces/{texture}_Color.jpg"));
            material.SetTexture("_Bump", Texture($"{Art}/Surfaces/{texture}_NormalGL.jpg"));
            material.SetTexture("_Rough", Texture($"{Art}/Surfaces/{texture}_Roughness.jpg"));
            material.SetColor("_BaseColor", tint);
            material.SetFloat("_Scale", scale);
            material.SetFloat("_Gloss", gloss);
            material.SetFloat("_Grime", grime);
            material.SetFloat("_BumpScale", bump);
            material.SetFloat("_Porous", porous);
            material.SetFloat("_Joints", joints);
            EditorUtility.SetDirty(material);
            return material;
        }

        public static Material Neon(string sign, Color letters, Color frame, float flicker = 0f)
        {
            var material = Load("Neon-" + sign, "Marea Baja/Neon");
            material.SetTexture("_Sign", Texture($"{Art}/Signs/{sign}.png"));
            material.SetColor("_Letters", letters);
            material.SetColor("_Frame", frame);
            material.SetFloat("_Flicker", flicker);
            EditorUtility.SetDirty(material);
            return material;
        }

        /// <summary>A bar of light that turns on with the street lamps.</summary>
        public static Material Tube(string name, Color color, float always = 0f)
        {
            var material = Load(name, "Marea Baja/Glow");
            material.SetColor("_Color", color);
            material.SetFloat("_Power", 3.2f);
            material.SetFloat("_Always", always);
            EditorUtility.SetDirty(material);
            return material;
        }

        public static Material Simple(string name, string shader) => Load(name, shader);

        public static Texture2D Noise => Texture($"{Art}/Noise/Noise.png");

        /// <summary>Places a model, or only the parts that pass the filter. The feet stay on the given point.</summary>
        public static GameObject Spawn(string model, Transform parent, Vector3 position, float yaw, float scale = 1f, System.Predicate<string> part = null, string skin = null)
        {
            var asset = AssetDatabase.LoadAssetAtPath<GameObject>($"{Art}/Models/{model}/{model}.fbx");
            var root = new GameObject(model);
            var copy = Object.Instantiate(asset);
            copy.name = model;
            foreach (var renderer in copy.GetComponentsInChildren<MeshRenderer>(true))
            {
                if (part != null && !part(renderer.name)) { Object.DestroyImmediate(renderer.gameObject.GetComponent<MeshFilter>()); Object.DestroyImmediate(renderer); continue; }
                renderer.sharedMaterials = renderer.sharedMaterials.Select(m => Skin(model, skin ?? (m != null ? m.name : model))).ToArray();
            }
            copy.transform.SetParent(root.transform, false);
            var bounds = BoundsOf(copy);
            copy.transform.position -= new Vector3(bounds.center.x, bounds.min.y, bounds.center.z);
            root.transform.localScale = Vector3.one * scale;
            root.transform.SetParent(parent);
            root.transform.SetPositionAndRotation(position, Quaternion.Euler(0f, yaw, 0f));
            return root;
        }

        public static Bounds BoundsOf(GameObject target)
        {
            var renderers = target.GetComponentsInChildren<Renderer>();
            var bounds = renderers[0].bounds;
            foreach (var renderer in renderers) bounds.Encapsulate(renderer.bounds);
            return bounds;
        }

        static Material Skin(string model, string name)
        {
            name = name.Replace(" (Instance)", string.Empty);
            string folder = $"{Art}/Models/{model}/";
            string Find(string stem, params string[] kinds)
            {
                foreach (var kind in kinds)
                {
                    foreach (var extension in new[] { "jpg", "png", "exr" })
                    {
                        string path = $"{folder}{stem}_{kind}_1k.{extension}";
                        if (File.Exists(path)) return path;
                    }
                }
                return null;
            }
            string stemName = Find(name, "diff") != null ? name : model;
            var material = Load("Model-" + name, "Marea Baja/Surface");
            material.SetFloat("_ModelUV", 1f);
            material.EnableKeyword("_MODEL_UV");
            void Set(string slot, string path) { if (path != null) material.SetTexture(slot, Texture(path)); }
            Set("_Albedo", Find(stemName, "diff"));
            Set("_Bump", Find(stemName, "nor_gl") ?? Find(model, "nor_gl"));
            Set("_Rough", Find(stemName, "rough") ?? Find(model, "rough"));
            Set("_Metal", Find(stemName, "metal") ?? Find(model, "metal"));
            string opacity = Find(stemName, "alpha", "opacity");
            if (opacity != null)
            {
                Set("_Opacity", opacity);
                material.SetFloat("_Cutout", 1f);
                material.SetFloat("_Cull", 0f);
                material.EnableKeyword("_CUTOUT");
            }
            material.SetFloat("_Porous", 0.5f);
            EditorUtility.SetDirty(material);
            return material;
        }

        static Texture2D Texture(string path)
        {
            var texture = AssetDatabase.LoadAssetAtPath<Texture2D>(path);
            if (texture == null) Debug.LogWarning("ART missing " + path);
            return texture;
        }

        static Material Load(string name, string shader)
        {
            string path = $"{Materials}/{name}.mat";
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material != null) return material;
            material = new Material(Shader.Find(shader));
            AssetDatabase.CreateAsset(material, path);
            return material;
        }

        [MenuItem("Marea Baja/List Art Models")]
        public static void ListModels()
        {
            Import();
            foreach (var guid in AssetDatabase.FindAssets("t:Model", new[] { Art + "/Models" }))
            {
                var model = AssetDatabase.LoadAssetAtPath<GameObject>(AssetDatabase.GUIDToAssetPath(guid));
                foreach (var renderer in model.GetComponentsInChildren<MeshRenderer>(true))
                {
                    var mesh = renderer.GetComponent<MeshFilter>().sharedMesh;
                    var size = renderer.bounds.size;
                    Debug.Log($"ART {model.name} | {renderer.name} | tris {mesh.triangles.Length / 3} | lods {mesh.lodCount} | {size.x:0.00} {size.y:0.00} {size.z:0.00} | {string.Join(",", renderer.sharedMaterials.Select(m => m != null ? m.name : "none"))}");
                }
            }
        }

        [MenuItem("Marea Baja/List Characters")]
        public static void ListCharacters()
        {
            foreach (var guid in AssetDatabase.FindAssets("t:Model", new[] { Art + "/Characters" }))
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                var model = AssetDatabase.LoadAssetAtPath<GameObject>(path);
                foreach (var skin in model.GetComponentsInChildren<SkinnedMeshRenderer>(true))
                {
                    var size = skin.bounds.size;
                    Debug.Log($"ART {model.name} | {skin.name} | tris {skin.sharedMesh.triangles.Length / 3} | {size.x:0.00} {size.y:0.00} {size.z:0.00} | bones {skin.bones.Length} | {string.Join(", ", skin.sharedMaterials.Select(m => m.name + " " + ColorUtility.ToHtmlStringRGB(m.HasProperty("_BaseColor") ? m.GetColor("_BaseColor") : m.color)))}");
                }
                var clips = AssetDatabase.LoadAllAssetsAtPath(path).OfType<AnimationClip>().Where(c => !c.name.StartsWith("__"));
                Debug.Log($"ART CLIPS {model.name}: {string.Join(", ", clips.Select(c => $"{c.name} {c.length:0.00}"))}");
            }
            var any = AssetDatabase.LoadAssetAtPath<GameObject>(Art + "/Characters/Man_Casual_Hoodie.fbx");
            foreach (var bone in any.GetComponentsInChildren<Transform>(true)) Debug.Log("ART BONE " + AnimationUtility.CalculateTransformPath(bone, any.transform) + " " + bone.position.ToString("0.00") + " " + bone.lossyScale.x.ToString("0.0"));
        }
    }
}
