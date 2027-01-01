using System.Collections.Generic;
using System.Linq;
using MareaBaja.Gameplay;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

namespace MareaBaja.EditorTools
{
    /// <summary>People of the town: bodies and heads from the CC0 packs, dressed with the colors of each character.</summary>
    public static partial class SandboxBuilder
    {
        enum HairStyle { Bald, Spikes, Bun, Cap, StrawHat, PoliceCap }

        struct Look
        {
            public Material Skin, Shirt, Legs, Hair;
            public HairStyle Style;
            public float Width;
            public Extras Extras;
            public Material Accent;
        }

        enum Role { Shirt, Legs, Hair, Skin }

        /// <summary>Body model, head model and size of everyone. The head can come from another model of the same kind.</summary>
        static readonly Dictionary<string, (string body, string head, float size)> Cast = new Dictionary<string, (string, string, float)>
        {
            ["Chispa"] = ("Man_Casual_Hoodie", "Man_Casual_Hoodie", 0.97f),
            ["Nico"] = ("Man_Casual", "Man_Casual", 1f),
            ["Flor"] = ("Woman_Casual", "Woman_Casual", 0.98f),
            ["Beto"] = ("Man_Farmer", "Man_Farmer", 0.98f),
            ["Kevin"] = ("Man_Beach", "Man_Suit", 1.04f),
            ["Ñato"] = ("Man_Worker", "Man_Worker", 1.02f),
            ["Wílmer"] = ("Man_Casual", "Man_Suit", 0.98f),
            ["Turi"] = ("Man_Beach", "Man_Punk", 1.02f),
            ["Gigi"] = ("Woman_Punk", "Woman_Punk", 1f),
            ["Abuela Nena"] = ("Woman_Suit", "Woman_Formal", 0.88f),
            ["Dona Mirna"] = ("Woman_Suit", "Woman_Suit", 0.94f),
            ["Don Chepe"] = ("Man_Farmer", "Man_Farmer", 0.96f),
            ["Sargento Obando"] = ("Man_Swat", "Man_Worker", 1.03f),
            ["Cadete Rojas"] = ("Woman_Soldier", "Woman_Soldier", 1f),
            ["Oficial Mena"] = ("Man_Swat", "Man_Suit", 1.02f),
            ["Tenaza"] = ("Man_Punk", "Man_Beach", 1.12f),
            ["Teo"] = ("Man_Casual_Hoodie", "Man_Casual", 1f),
            ["La Patrona"] = ("Woman_Suit", "Woman_Formal", 1f),
            ["Guard A"] = ("Man_Casual_Hoodie", "Man_Suit", 1.05f),
            ["Guard B"] = ("Man_Punk", "Man_Punk", 1.04f),
            ["Tono"] = ("Man_Casual", "Man_Beach", 1f),
            ["Pulga"] = ("Woman_Worker", "Woman_Casual", 0.95f),
            ["Mosca"] = ("Man_Casual_Hoodie", "Man_Casual", 0.95f),
            ["Yuli"] = ("Woman_Worker", "Woman_Casual", 0.97f),
            ["Vilma"] = ("Woman_Worker", "Woman_Formal", 0.98f),
            ["Memo"] = ("Man_Punk", "Man_Suit", 1.04f),
            ["Lupe"] = ("Woman_Suit", "Woman_Soldier", 1f),
            ["Profe Arce"] = ("Man_Farmer", "Man_Suit", 0.99f),
            ["Sami"] = ("Man_Casual_Hoodie", "Man_Casual", 0.98f),
            ["Dante"] = ("Man_Casual_Hoodie", "Man_Beach", 1.03f),
            ["Poncho"] = ("Man_Casual", "Man_Casual_Hoodie", 0.97f),
            ["Ivo"] = ("Man_Punk", "Man_Casual_Hoodie", 1f),
            ["Doña Cuca"] = ("Woman_Formal", "Woman_Suit", 0.92f),
            ["Oficial Brenes"] = ("Man_Casual", "Man_Suit", 1.03f),
            ["Oficial Solís"] = ("Woman_Soldier", "Woman_Casual", 1f),
            ["Cabo Cruz"] = ("Man_Casual", "Man_Casual_Hoodie", 1.05f)
        };

        /// <summary>Which original colors of each part change to the colors of the character.</summary>
        static readonly Dictionary<string, Role> Dyes = new Dictionary<string, Role>
        {
            ["Man_Beach/Body/LightBrown"] = Role.Shirt, ["Man_Beach/Legs/Red_Dark"] = Role.Legs, ["Man_Beach/Feet/Red_Dark"] = Role.Legs,
            ["Man_Casual/Body/LightBrown"] = Role.Shirt, ["Man_Casual/Legs/LightBlue"] = Role.Legs,
            ["Man_Casual_Hoodie/Body/Purple"] = Role.Shirt, ["Man_Casual_Hoodie/Legs/LightBlue"] = Role.Legs, ["Man_Casual_Hoodie/Feet/Purple"] = Role.Shirt,
            ["Man_Farmer/Body/Beige"] = Role.Shirt, ["Man_Farmer/Body/LightBlue"] = Role.Legs, ["Man_Farmer/Pants/LightBlue"] = Role.Legs,
            ["Man_Punk/Body/Black"] = Role.Shirt, ["Man_Punk/Legs/LightBlue"] = Role.Legs, ["Man_Punk/Head/Red"] = Role.Hair, ["Man_Punk/Head/Red_Dark"] = Role.Hair,
            ["Man_Worker/Body/LightBrown"] = Role.Shirt, ["Man_Worker/Head/Moustache"] = Role.Hair,
            ["Man_Swat/Body/Swat"] = Role.Shirt, ["Man_Swat/Legs/Swat"] = Role.Legs,
            ["Woman_Casual/Body/White"] = Role.Shirt, ["Woman_Casual/Legs/Orange"] = Role.Legs, ["Woman_Casual/Head/Hair_Blond"] = Role.Hair,
            ["Woman_Formal/Body/LimeGreen"] = Role.Shirt, ["Woman_Formal/Legs/LimeGreen"] = Role.Legs, ["Woman_Formal/Head/Red"] = Role.Hair,
            ["Woman_Punk/Body/Pink"] = Role.Shirt, ["Woman_Punk/Legs/Black"] = Role.Legs, ["Woman_Punk/Head/Pink"] = Role.Hair,
            ["Woman_Suit/Body/Black"] = Role.Shirt, ["Woman_Suit/Legs/Black"] = Role.Legs, ["Woman_Suit/Head/Hair_Blond"] = Role.Hair,
            ["Woman_Worker/Body/White"] = Role.Shirt, ["Woman_Worker/Legs/Brown2"] = Role.Legs,
            ["Woman_Soldier/Body/Swat"] = Role.Shirt, ["Woman_Soldier/Legs/Swat"] = Role.Legs, ["Woman_Soldier/Head/Hair_Brown"] = Role.Hair
        };

        static void Character(Transform root, Look look)
        {
            var collider = root.gameObject.AddComponent<CapsuleCollider>();
            collider.height = 1.85f;
            collider.radius = 0.32f;
            collider.center = Vector3.up * 0.92f;

            var (bodyName, headName, size) = Cast[root.name];
            var body = Child("Body", root, Vector3.zero);
            var model = Object.Instantiate(ArtLibrary.Person(bodyName));
            model.name = "Model";
            model.transform.SetParent(body, false);
            float wide = 1f + (look.Width - 1f) * 0.42f;
            model.transform.localScale = new Vector3(size * wide, size, size * wide);

            var bones = model.GetComponentsInChildren<Transform>(true).GroupBy(t => t.name).ToDictionary(g => g.Key, g => g.First());
            var skins = model.GetComponentsInChildren<SkinnedMeshRenderer>(true).ToList();
            if (headName != bodyName)
            {
                var old = skins.First(s => s.name.EndsWith("_Head"));
                var source = ArtLibrary.Person(headName).GetComponentsInChildren<SkinnedMeshRenderer>(true).First(s => s.name.EndsWith("_Head"));
                old.sharedMesh = source.sharedMesh;
                old.bones = source.bones.Select(bone => bones[bone.name]).ToArray();
                old.rootBone = source.rootBone != null ? bones[source.rootBone.name] : old.rootBone;
                old.localBounds = source.localBounds;
                old.sharedMaterials = source.sharedMaterials;
            }
            foreach (var skin in skins)
            {
                string part = skin.name.Substring(skin.name.LastIndexOf('_') + 1);
                string owner = part == "Head" ? headName : bodyName;
                skin.sharedMaterials = skin.sharedMaterials.Select(m => Dye(owner, part, m, look)).ToArray();
                skin.updateWhenOffscreen = false;
            }
            var headSkin = skins.First(s => s.name.EndsWith("_Head"));
            Headwear(bones, look, root, headName, headSkin);
            var mouth = Face(root, bones, headSkin, look, headSkin.sharedMaterials.Select(m => m.name).Contains("Person-31251C") ? "Person-31251C" : string.Empty);
            Dress(root, bones, skins, look);

            var animator = model.GetComponent<Animator>();
            if (animator == null) animator = model.AddComponent<Animator>();
            animator.runtimeAnimatorController = Movements(bodyName.StartsWith("Woman") ? "Woman_Casual" : "Man_Casual_Hoodie");
            animator.applyRootMotion = false;
            animator.cullingMode = AnimatorCullingMode.CullCompletely;
            root.gameObject.AddComponent<CharacterAnimator>().Configure(body, animator, mouth, root.GetComponentsInChildren<Transform>(true).FirstOrDefault(t => t.name == "RedEyes")?.gameObject, look.Skin.GetColor("_BaseColor"));
        }

        static Material Dye(string model, string part, Material original, Look look)
        {
            string name = original.name.Replace(" (Instance)", string.Empty);
            Color Of(Material material) => material.GetColor("_BaseColor");
            var color = original.HasProperty("_BaseColor") ? Of(original) : original.color;
            float smoothness = 0.22f;
            if (Dyes.TryGetValue($"{model}/{part}/{name}", out var role))
            {
                color = Of(role == Role.Shirt ? look.Shirt : role == Role.Legs ? look.Legs : role == Role.Hair ? look.Hair : look.Skin);
            }
            else if (name.StartsWith("Skin"))
            {
                color = Of(look.Skin) * (name == "Skin" ? 1f : 0.88f);
                smoothness = 0.35f;
            }
            else if (part == "Feet" && look.Style == HairStyle.PoliceCap) color = new Color(0.10f, 0.10f, 0.11f);
            else if (name == "Hair" || name == "DarkBrown") color = Of(look.Hair);
            else if (name == "Eyebrows" || name == "Hair_Brown") color = Of(look.Hair) * 0.7f;
            // The helmet of the worker becomes the cap of the sergeant.
            else if (part == "Head" && name == "Worker_Yellow" && look.Style == HairStyle.PoliceCap) color = Of(look.Shirt) * 0.8f;
            color.a = 1f;
            return Mat("Person-" + ColorUtility.ToHtmlStringRGB(color), color.r, color.g, color.b, smoothness);
        }

        static void Headwear(IReadOnlyDictionary<string, Transform> bones, Look look, Transform root, string headName, SkinnedMeshRenderer headSkin)
        {
            bool helmet = headName == "Man_Worker" || headName == "Man_Farmer";
            bool cap = look.Style == HairStyle.Cap && !helmet, police = look.Style == HairStyle.PoliceCap && !helmet, straw = look.Style == HairStyle.StrawHat && !helmet;
            if (!cap && !police && !straw) return;

            var head = bones["Head"];
            var up = (bones["Head_end"].position - head.position).normalized;
            var pivot = new GameObject("Headwear").transform;
            pivot.SetPositionAndRotation(head.position, Quaternion.LookRotation(Vector3.ProjectOnPlane(root.forward, up), up));
            // The cap takes the size of the hair.
            float wideHair = 0.222f, top = 0.222f, middle = 0.005f, longHair = 0.249f;
            using (var surface = new Surface(root, headSkin))
            {
                var origin = root.InverseTransformPoint(head.position);
                float line = origin.y + 0.165f;
                if (surface.Reach(new Vector3(origin.x + 1f, line, origin.z), Vector3.left, out var side, out _) && surface.Front(origin.x, line, out var front)
                    && surface.Reach(new Vector3(origin.x, line, origin.z - 1f), Vector3.forward, out var back, out _) && surface.Reach(new Vector3(origin.x, origin.y + 1f, origin.z), Vector3.down, out var crown, out _))
                {
                    wideHair = Mathf.Clamp((side.x - origin.x) * 2f + 0.014f, 0.215f, 0.30f);
                    longHair = Mathf.Clamp(front.z - back.z + 0.014f, 0.235f, 0.34f);
                    middle = (front.z + back.z) * 0.5f - origin.z;
                    top = Mathf.Clamp(crown.y - origin.y, 0.21f, 0.27f);
                }
            }
            var cloth = police ? Mat("PoliceNavy", 0.16f, 0.22f, 0.36f) : straw ? Mat("Straw", 0.80f, 0.66f, 0.42f) : look.Shirt;
            void Ring(float y, float width, float height, Material material, float forward = 0.005f)
            {
                var ring = Cylinder("Hat", pivot, Vector3.zero, new Vector3(width, height, width * 1.12f), material);
                ring.transform.localPosition = new Vector3(0f, y, forward);
                ring.transform.localRotation = Quaternion.identity;
            }
            void Band(float y, float scale, float height)
            {
                var band = Cylinder("Hat", pivot, Vector3.zero, new Vector3(wideHair * scale, height, longHair * scale), cloth);
                band.transform.localPosition = new Vector3(0f, y, middle);
                band.transform.localRotation = Quaternion.identity;
            }
            if (straw)
            {
                Ring(0.175f, 0.46f, 0.018f, cloth);
                Ring(0.235f, 0.262f, 0.12f, cloth);
                Ring(0.195f, 0.268f, 0.035f, Mat("Wood", 0.52f, 0.37f, 0.25f));
            }
            else
            {
                float low = 0.148f;
                Band((low + top) * 0.5f, 1f, top - low);
                Band(top + 0.012f, police ? 1.2f : 0.84f, 0.035f);
                float edge = middle + longHair * 0.5f;
                var brim = Part(pivot, new Vector3(0f, 0.156f, edge + 0.03f), new Vector3(wideHair * 0.78f, 0.014f, 0.11f), police ? Mat("HairBlack", 0.12f, 0.10f, 0.10f) : cloth);
                brim.localRotation = Quaternion.Euler(10f, 0f, 0f);
                if (police) Part(pivot, new Vector3(0f, 0.20f, edge + 0.004f), new Vector3(0.05f, 0.05f, 0.012f), Mat("GoodsYellow", 0.95f, 0.74f, 0.28f));
            }
            if ((look.Extras & Extras.BackwardsCap) != 0) pivot.rotation *= Quaternion.Euler(0f, 180f, 0f);
            pivot.SetParent(head, true);
        }

        /// <summary>Standing, walking and running by speed, plus a greeting and a gesture to take something.</summary>
        static AnimatorController Movements(string source)
        {
            string path = $"{Root}/Art/Characters/{source}.controller";
            var ready = AssetDatabase.LoadAssetAtPath<AnimatorController>(path);
            if (ready != null) return ready;

            var clips = ArtLibrary.Clips(source);
            var controller = AnimatorController.CreateAnimatorControllerAtPath(path);
            controller.AddParameter("Speed", AnimatorControllerParameterType.Float);
            controller.AddParameter("Offset", AnimatorControllerParameterType.Float);
            controller.AddParameter("Wave", AnimatorControllerParameterType.Trigger);
            controller.AddParameter("Take", AnimatorControllerParameterType.Trigger);
            var move = controller.CreateBlendTreeInController("Move", out var tree);
            tree.blendParameter = "Speed";
            tree.useAutomaticThresholds = false;
            tree.AddChild(clips["Idle_Neutral"], 0f);
            tree.AddChild(clips["Walk"], 1.5f);
            tree.AddChild(clips["Run"], 4.6f);
            move.cycleOffsetParameter = "Offset";
            move.cycleOffsetParameterActive = true;

            var machine = controller.layers[0].stateMachine;
            machine.defaultState = move;
            void Gesture(string trigger, string clip)
            {
                var state = machine.AddState(trigger);
                state.motion = clips[clip];
                var enter = machine.AddAnyStateTransition(state);
                enter.AddCondition(AnimatorConditionMode.If, 0f, trigger);
                enter.duration = 0.15f;
                enter.canTransitionToSelf = false;
                var leave = state.AddTransition(move);
                leave.hasExitTime = true;
                leave.exitTime = 0.85f;
                leave.duration = 0.2f;
            }
            Gesture("Wave", "Wave");
            Gesture("Take", "Interact");
            EditorUtility.SetDirty(controller);
            return controller;
        }
    }
}
