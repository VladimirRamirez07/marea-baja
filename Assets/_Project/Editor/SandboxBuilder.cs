using System.Collections.Generic;
using MareaBaja.Core;
using MareaBaja.Gameplay;
using Unity.AI.Navigation;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.InputSystem;
using UnityEngine.Rendering;
using UnityEngine.UIElements;

namespace MareaBaja.EditorTools
{
    /// <summary>Rebuilds the blockout town from code. Manual edits to the Sandbox scene are lost when it runs.</summary>
    public static partial class SandboxBuilder
    {
        const string Root = "Assets/_Project";
        const float Curb = 0.15f;
        const int PlayerLayer = 6;

        struct Goods
        {
            public ItemDefinition Syrup, Mint, Coconut, Bags, Seed;
            public ItemDefinition Fertilizer, Booster, Sprinkler, Rack, ChestBoards;
            public ProductLine Brisa, Coral, Trueno, Bruma, Espuma, Brasa, Globo;

            /// <summary>What can be sown, without the plants yet.</summary>
            public Strain[] Strains;

            public ProductLine[] Lines => new[] { Brisa, Coral, Trueno, Bruma, Espuma, Brasa, Globo };
        }

        static Transform level;
        static readonly List<Light> lamps = new List<Light>();
        static readonly List<Vector3> poles = new List<Vector3>();

        [MenuItem("Marea Baja/Rebuild Sandbox")]
        public static void Build()
        {
            foreach (var folder in new[] { "Materials", "Prefabs", "Data" })
            {
                if (!AssetDatabase.IsValidFolder(Root + "/" + folder)) AssetDatabase.CreateFolder(Root, folder);
            }

            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var goods = new Goods
            {
                Syrup = BuildItem("Sirope", "Sirope", new Color(0.85f, 0.25f, 0.30f), 10, BottleVisual, ItemKind.Additive),
                Mint = BuildItem("Menta", "Menta", new Color(0.55f, 0.85f, 0.45f), 10, LeafVisual, ItemKind.Additive),
                Coconut = BuildItem("Coco", "Coco rallado", new Color(0.96f, 0.93f, 0.86f), 10, CoconutVisual, ItemKind.Additive),
                Bags = BuildItem("Bolsas", "Bolsas vacías", new Color(0.80f, 0.88f, 0.92f), 50, BagsVisual, ItemKind.Supply),
                Brisa = BuildProduct("Brisa", 1f, ProductEffect.Relax, Unlock.None, new Color(0.38f, 0.78f, 0.95f), new Color(0.20f, 0.55f, 0.90f),
                    BuildItem("Alga", "Alga luminosa", new Color(0.30f, 0.80f, 0.55f), 20, AlgaeVisual, ItemKind.Ingredient)),
                Coral = BuildProduct("Coral", 1.6f, ProductEffect.Colors, Unlock.Coral, new Color(1f, 0.55f, 0.62f), new Color(0.92f, 0.34f, 0.48f),
                    BuildItem("Cristal", "Cristal de arrecife", new Color(0.98f, 0.70f, 0.78f), 20, CrystalVisual, ItemKind.Ingredient)),
                Trueno = BuildProduct("Trueno", 2.3f, ProductEffect.Fast, Unlock.Trueno, new Color(1f, 0.86f, 0.35f), new Color(0.95f, 0.70f, 0.15f),
                    BuildItem("SalTormenta", "Sal de tormenta", new Color(0.62f, 0.60f, 0.80f), 20, CrystalVisual, ItemKind.Ingredient)),
                Seed = BuildItem("SemillaLunar", "Semilla lunar", new Color(0.72f, 0.70f, 0.92f), 20, SeedVisual, ItemKind.Seed),
                Bruma = BuildProduct("Bruma", 2f, ProductEffect.Glow, Unlock.Bruma, new Color(0.42f, 0.95f, 0.72f), new Color(0.22f, 0.72f, 0.52f),
                    BuildItem("HojaLunar", "Hoja lunar", new Color(0.24f, 0.72f, 0.50f), 20, LeafVisual, ItemKind.Ingredient)),
                Espuma = BuildProduct("Espuma", 2.4f, ProductEffect.Bubbles, Unlock.Espuma, new Color(0.98f, 0.74f, 0.92f), new Color(0.90f, 0.52f, 0.78f),
                    BuildItem("PetaloBurbuja", "Pétalo burbuja", new Color(0.95f, 0.62f, 0.86f), 20, LeafVisual, ItemKind.Ingredient)),
                Brasa = BuildProduct("Brasa", 2.8f, ProductEffect.Ember, Unlock.Brasa, new Color(1f, 0.52f, 0.20f), new Color(0.88f, 0.30f, 0.12f),
                    BuildItem("EspinaBrasa", "Espina de brasa", new Color(0.86f, 0.30f, 0.16f), 20, LeafVisual, ItemKind.Ingredient)),
                Globo = BuildProduct("Globo", 3.3f, ProductEffect.Inflate, Unlock.Globo, new Color(0.72f, 0.42f, 0.92f), new Color(0.52f, 0.24f, 0.74f),
                    BuildItem("PulpaGlobo", "Pulpa de globo", new Color(0.62f, 0.32f, 0.82f), 20, LeafVisual, ItemKind.Ingredient)),
                Fertilizer = BuildTool("Abono", "Abono", new Color(0.46f, 0.62f, 0.26f), 10, SackVisual, ToolUse.Fertilizer),
                Booster = BuildTool("Acelerador", "Acelerador", new Color(0.95f, 0.45f, 0.60f), 10, SprayVisual, ToolUse.Booster),
                Sprinkler = BuildTool("Regador", "Regador automático", new Color(0.16f, 0.46f, 0.82f), 6, SprinklerVisual, ToolUse.Sprinkler),
                Rack = BuildTool("KitSecador", "Kit de secador", new Color(0.90f, 0.62f, 0.22f), 1, KitVisual, ToolUse.Rack),
                ChestBoards = BuildTool("TablasBaul", "Ampliación de baúl", new Color(0.62f, 0.44f, 0.28f), 3, PlanksVisual, ToolUse.ChestExtension)
            };
            goods.Strains = new[]
            {
                new Strain { plantName = "Hierba lunar", seed = goods.Seed, leaf = goods.Bruma.ingredient, growMinutes = 480f, opens = Unlock.Bruma },
                new Strain { plantName = "Flor burbuja", seed = BuildItem("SemillaBurbuja", "Semilla burbuja", new Color(0.98f, 0.66f, 0.88f), 20, SeedVisual, ItemKind.Seed), leaf = goods.Espuma.ingredient, growMinutes = 540f, opens = Unlock.Espuma },
                new Strain { plantName = "Cactus brasa", seed = BuildItem("SemillaBrasa", "Semilla de brasa", new Color(0.95f, 0.40f, 0.16f), 20, SeedVisual, ItemKind.Seed), leaf = goods.Brasa.ingredient, growMinutes = 660f, opens = Unlock.Brasa },
                new Strain { plantName = "Calabaza globo", seed = BuildItem("SemillaGlobo", "Semilla de globo", new Color(0.66f, 0.36f, 0.88f), 20, SeedVisual, ItemKind.Seed), leaf = goods.Globo.ingredient, growMinutes = 780f, opens = Unlock.Globo }
            };

            ArtLibrary.Import();
            lamps.Clear();
            poles.Clear();
            BuildSky(out var sun, out var moon);
            level = new GameObject("Level").transform;
            BuildGround();
            BuildRoom(goods);
            BuildShop(goods);
            BuildBlocks();
            BuildProps();
            BuildBusinesses();
            BuildDistricts(goods);
            BuildStreetDetails();
            BuildLadrillal(goods);
            BuildCorners();
            PlaceRadios();
            BuildBounds();
            BakeNavigation();

            var player = BuildPlayer();
            player.transform.SetPositionAndRotation(new Vector3(-10f, Curb + 0.05f, 0f), Quaternion.Euler(0f, 90f, 0f));
            var town = BuildTown(goods, player, sun, moon);
            BuildPolice(town, player);
            BuildStory(town, player);
            BuildRain(town, player);
            BuildSmoke(town);
            BuildBubbles(town);
            BuildBirds(player.transform);
            DressTown();
            BuildCamera(player);
            BuildHud(player, town);
            BuildAudio(player, town);
            BuildSession(player, town);

            string path = Root + "/Scenes/" + SceneNames.Sandbox + ".unity";
            EditorSceneManager.SaveScene(scene, path);
            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(path, true) };
            AssetDatabase.SaveAssets();
            Debug.Log("SANDBOX_BUILT");
        }

        // World

        static void BuildSky(out Light sun, out Light moon)
        {
            sun = new GameObject("Sun").AddComponent<Light>();
            sun.type = LightType.Directional;
            sun.shadows = LightShadows.Soft;
            moon = new GameObject("Moon").AddComponent<Light>();
            moon.type = LightType.Directional;
            moon.color = new Color(0.55f, 0.68f, 1f);
            moon.intensity = 0.55f;
            moon.shadows = LightShadows.Soft;
            moon.transform.rotation = Quaternion.Euler(55f, 40f, 0f);

            RenderSettings.sun = sun;
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.skybox = SkyMaterial();
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.Linear;
        }

        static Material SkyMaterial()
        {
            const string path = Root + "/Materials/TownSky.mat";
            var sky = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (sky == null)
            {
                sky = new Material(AssetDatabase.LoadAssetAtPath<Shader>(Root + "/Shaders/TownSky.shader"));
                AssetDatabase.CreateAsset(sky, path);
            }
            sky.SetTexture("_Noise", ArtLibrary.Noise);
            EditorUtility.SetDirty(sky);
            return sky;
        }

        static void BakeNavigation()
        {
            const string path = Root + "/Scenes/NavMesh-Sandbox.asset";
            MarkStreets();
            var surface = level.gameObject.AddComponent<NavMeshSurface>();
            surface.collectObjects = CollectObjects.Children;
            surface.useGeometry = NavMeshCollectGeometry.PhysicsColliders;
            surface.BuildNavMesh();
            AssetDatabase.DeleteAsset(path);
            AssetDatabase.CreateAsset(surface.navMeshData, path);
        }

        /// <summary>Tells streets, crossings and sand apart, so people on foot can choose.</summary>
        static void MarkStreets()
        {
            foreach (var ground in level.GetComponentsInChildren<BoxCollider>(true))
            {
                bool road = ground.name == "Road";
                if (!road && ground.name != "Sand" && ground.name != "Grass" && ground.name != "Lawn") continue;
                var modifier = ground.gameObject.AddComponent<NavMeshModifier>();
                modifier.overrideArea = true;
                modifier.area = road ? Streets.Road : Streets.Rough;
            }
            var group = Group("Crossings");
            foreach (var (center, alongX) in Crosswalks)
            {
                var volume = new GameObject("Crossing").AddComponent<NavMeshModifierVolume>();
                volume.transform.SetParent(group);
                volume.transform.position = center;
                volume.center = Vector3.zero;
                volume.size = alongX ? new Vector3(8.6f, 1.4f, 1.6f) : new Vector3(1.6f, 1.4f, 8.6f);
                volume.area = Streets.Crossing;
            }
        }

        /// <summary>Every painted crossing of both towns, and if people walk along x on it.</summary>
        static readonly (Vector3 center, bool alongX)[] Crosswalks =
        {
            (new Vector3(0f, 0f, -20.6f), true), (new Vector3(0f, 0f, 6f), true), (new Vector3(0f, 0f, 35f), true),
            (new Vector3(-5.25f, 0f, -27f), false), (new Vector3(5.25f, 0f, -27f), false), (new Vector3(-31.25f, 0f, -27f), false), (new Vector3(31.25f, 0f, -27f), false),
            (new Vector3(-36f, 0f, -19.6f), true), (new Vector3(36f, 0f, -19.6f), true), (new Vector3(-36f, 0f, 20f), true), (new Vector3(36f, 0f, 16f), true),
            (new Vector3(106f, 0f, -27f), false), (new Vector3(127.6f, 0f, -27f), false), (new Vector3(163.6f, 0f, -27f), false), (new Vector3(175f, 0f, -27f), false), (new Vector3(201.6f, 0f, -27f), false),
            (new Vector3(122f, 0f, -21.6f), true), (new Vector3(158f, 0f, -21.6f), true), (new Vector3(196f, 0f, -21.6f), true),
            (new Vector3(158f, 0f, -32.4f), true), (new Vector3(196f, 0f, -32.4f), true),
            (new Vector3(152.4f, 0f, 7f), false), (new Vector3(190.4f, 0f, 7f), false), (new Vector3(127.6f, 0f, 7f), false), (new Vector3(201.6f, 0f, 7f), false),
            (new Vector3(122f, 0f, 1.6f), true), (new Vector3(158f, 0f, 12.4f), true), (new Vector3(196f, 0f, 12.4f), true), (new Vector3(196f, 0f, 1.6f), true)
        };

        static void BuildGround()
        {
            var group = Group("Ground");
            var sand = Mat("Sand", 0.86f, 0.77f, 0.58f);
            var asphalt = Mat("Asphalt", 0.27f, 0.28f, 0.30f);
            var walk = Mat("Sidewalk", 0.66f, 0.63f, 0.58f);
            var paint = Mat("RoadPaint", 0.90f, 0.84f, 0.62f);

            Box("Sand", group, new Vector3((RiverWest - 85f) * 0.5f, -0.55f, -20f), new Vector3(RiverWest + 85f, 1f, 142f), sand);
            Box("Road", group, new Vector3(0f, -0.25f, 13.25f), new Vector3(8f, 0.5f, 73.5f), asphalt);
            for (int s = -1; s <= 1; s += 2)
            {
                Box("Sidewalk", group, new Vector3(s * 5.25f, Curb - 0.25f, 13.25f), new Vector3(2.5f, 0.5f, 73.5f), walk);
            }
            for (float z = -18f; z < 48f; z += 5f)
            {
                Box("Line", group, new Vector3(0f, 0.005f, z), new Vector3(0.15f, 0.01f, 2f), paint, solid: false);
            }

            var sea = Mat("Sea", 0.13f, 0.50f, 0.56f, 0.85f);
            Box("Sea", group, new Vector3(75f, -0.9f, 105f), new Vector3(450f, 1f, 110f), sea);
            var wood = Mat("Wood", 0.52f, 0.37f, 0.25f);
            Box("Pier", group, new Vector3(0f, -0.1f, 66f), new Vector3(5f, 0.2f, 32f), wood);
            for (int i = 0; i < 5; i++)
            {
                for (int s = -1; s <= 1; s += 2)
                {
                    Box("PierPost", group, new Vector3(s * 2.4f, 0f, 53f + i * 7f), new Vector3(0.3f, 1.6f, 0.3f), wood);
                }
            }
        }

        static void BuildRoom(Goods goods)
        {
            var group = Group("Rented Room");
            var wall = Mat("WallCoral", 0.90f, 0.53f, 0.42f);
            var floor = Mat("FloorTile", 0.60f, 0.42f, 0.33f);
            var roof = Mat("RoofZinc", 0.56f, 0.60f, 0.62f);
            var trim = Mat("Trim", 0.95f, 0.91f, 0.82f);
            var wood = Mat("Wood", 0.52f, 0.37f, 0.25f);
            var cloth = Mat("Cloth", 0.25f, 0.45f, 0.60f);

            Box("Floor", group, new Vector3(-10f, Curb - 0.25f, 0f), new Vector3(7f, 0.5f, 7f), floor);
            Box("Roof", group, new Vector3(-9.9f, 3.25f, 0f), new Vector3(7.8f, 0.2f, 7.6f), roof);
            Box("WallBack", group, new Vector3(-13.4f, 1.65f, 0f), new Vector3(0.2f, 3f, 7f), wall);
            Box("WallSide", group, new Vector3(-10f, 1.65f, -3.4f), new Vector3(7f, 3f, 0.2f), wall);
            Box("WallSide", group, new Vector3(-10f, 1.65f, 3.4f), new Vector3(7f, 3f, 0.2f), wall);

            void Front(float z0, float z1, float y0, float y1) =>
                Box("WallFront", group, new Vector3(-6.6f, Curb + (y0 + y1) / 2f, (z0 + z1) / 2f), new Vector3(0.2f, y1 - y0, z1 - z0), wall);
            Front(-3.3f, -0.5f, 0f, 3f);
            Front(-0.5f, 0.5f, 2.2f, 3f);
            Front(0.5f, 1.5f, 0f, 3f);
            Front(1.5f, 2.7f, 0f, 1f);
            Front(1.5f, 2.7f, 2.2f, 3f);
            Front(2.7f, 3.3f, 0f, 3f);
            Box("WindowSill", group, new Vector3(-6.55f, Curb + 1f, 2.1f), new Vector3(0.4f, 0.08f, 1.4f), trim);
            Box("WindowBar", group, new Vector3(-6.6f, Curb + 1.6f, 2.1f), new Vector3(0.06f, 1.2f, 0.06f), trim);

            var door = new GameObject("Door");
            door.transform.SetParent(group);
            door.transform.position = new Vector3(-6.6f, Curb, -0.49f);
            door.AddComponent<Door>();
            Box("Panel", door.transform, door.transform.position + new Vector3(0f, 1.1f, 0.49f), new Vector3(0.07f, 2.16f, 0.96f), Mat("DoorTeal", 0.16f, 0.48f, 0.48f), isStatic: false);
            Box("Knob", door.transform, door.transform.position + new Vector3(0f, 1.05f, 0.86f), new Vector3(0.18f, 0.07f, 0.07f), trim, solid: false, isStatic: false);

            var bed = new GameObject("Bed").transform;
            bed.SetParent(group);
            bed.gameObject.AddComponent<Bed>();
            Box("BedFrame", bed, new Vector3(-12.3f, 0.4f, 2.1f), new Vector3(2f, 0.5f, 2.2f), wood);
            Box("Mattress", bed, new Vector3(-12.3f, 0.72f, 2.1f), new Vector3(1.9f, 0.18f, 2.1f), cloth);
            Box("Pillow", bed, new Vector3(-12.95f, 0.87f, 2.1f), new Vector3(0.45f, 0.14f, 1.2f), trim, solid: false);
            Table(group, new Vector3(-12.5f, Curb, -2.2f), new Vector3(1.4f, 0.85f, 2f), wood);

            var bulb = new GameObject("CeilingLight").AddComponent<Light>();
            bulb.transform.SetParent(group);
            bulb.transform.position = new Vector3(-10f, 2.75f, 0f);
            bulb.type = LightType.Point;
            bulb.color = new Color(1f, 0.82f, 0.58f);
            bulb.intensity = 9f;
            bulb.range = 8f;
            bulb.enabled = false;

            var toggle = Box("LightSwitch", group, new Vector3(-6.72f, Curb + 1.3f, 0.85f), new Vector3(0.05f, 0.16f, 0.12f), trim, isStatic: false);
            Assign(toggle.AddComponent<LightSwitch>(), ("target", bulb));

            Place(goods.Brisa.ingredient, new Vector3(-12.3f, 1.14f, -2.6f), 3);
            Place(goods.Bags, new Vector3(-12.3f, 1.14f, -1.8f), 10);
            BuildMixingStation(group, goods, new Vector3(-9.5f, Curb, -2.85f));
            BuildPackingStation(group, goods, new Vector3(-9.5f, Curb, 2.85f));

            var chest = Child("Chest", group, new Vector3(-12.95f, Curb, -0.1f));
            chest.localPosition = new Vector3(-12.95f, Curb, -0.1f);
            Box("ChestBody", chest, chest.position + Vector3.up * 0.25f, new Vector3(0.65f, 0.5f, 1.1f), Mat("DoorBrown", 0.40f, 0.26f, 0.20f), isStatic: false);
            var lid = Child("Lid", chest, new Vector3(-0.32f, 0.5f, 0f));
            Part(lid, new Vector3(0.32f, 0.07f, 0f), new Vector3(0.69f, 0.14f, 1.14f), wood);
            Part(lid, new Vector3(0.67f, 0.02f, 0f), new Vector3(0.05f, 0.14f, 0.16f), Mat("GoodsYellow", 0.95f, 0.74f, 0.28f));
            Assign(chest.gameObject.AddComponent<StorageBox>(), ("lid", lid), ("extension", ChestExtension(chest)));
        }

        static void BuildMixingStation(Transform room, Goods goods, Vector3 place, int batches = 1)
        {
            var station = Child("Mixing Station", room, Vector3.zero);
            station.position = place;
            var wood = Mat("Wood", 0.52f, 0.37f, 0.25f);
            var metal = Mat("Metal", 0.24f, 0.27f, 0.29f);
            var steel = Mat("Steel", 0.62f, 0.66f, 0.70f, 0.45f);
            var origin = station.position;

            Table(station, origin, new Vector3(1.7f, 0.9f, 0.8f), wood);
            Box("Burner", station, origin + new Vector3(0f, 0.93f, 0f), new Vector3(0.55f, 0.07f, 0.5f), metal);
            Cylinder("Pot", station, origin + new Vector3(0f, 1.1f, 0f), new Vector3(0.46f, 0.26f, 0.46f), steel);
            var liquid = Cylinder("Liquid", station, origin + new Vector3(0f, 1.235f, 0f), new Vector3(0.4f, 0.012f, 0.4f), Mat("ItemBrisa", 0.38f, 0.78f, 0.95f, 0.6f));
            Box("PotHandle", station, origin + new Vector3(0f, 1.14f, 0f), new Vector3(0.62f, 0.05f, 0.1f), metal, solid: false);

            var spoon = Child("Spoon", station, new Vector3(0f, 1.25f, 0f));
            var stick = Part(spoon, new Vector3(0.06f, 0.16f, 0f), new Vector3(0.03f, 0.5f, 0.03f), wood);
            stick.localRotation = Quaternion.Euler(0f, 0f, -18f);

            // Shown once the bigger pot is bought.
            var bigPot = Child("Big Pot", station, new Vector3(0.58f, 1.05f, 0f)).gameObject;
            Cylinder("Tank", bigPot.transform, bigPot.transform.position + Vector3.up * 0.12f, new Vector3(0.42f, 0.5f, 0.42f), steel);
            Cylinder("Cap", bigPot.transform, bigPot.transform.position + Vector3.up * 0.39f, new Vector3(0.3f, 0.06f, 0.3f), metal);
            bigPot.SetActive(false);

            station.gameObject.AddComponent<MixingStation>().Configure(goods.Lines, spoon, liquid.GetComponent<Renderer>(), bigPot, batches);
        }

        static void BuildPackingStation(Transform room, Goods goods, Vector3 place, int bags = 1)
        {
            var station = Child("Packing Station", room, Vector3.zero);
            station.position = place;
            var wood = Mat("Wood", 0.52f, 0.37f, 0.25f);
            var red = Mat("AwningRed", 0.82f, 0.30f, 0.26f);
            var metal = Mat("Metal", 0.24f, 0.27f, 0.29f);
            var origin = station.position;

            Table(station, origin, new Vector3(1.5f, 0.9f, 0.8f), wood);
            Box("PressBase", station, origin + new Vector3(0f, 0.95f, 0f), new Vector3(0.6f, 0.1f, 0.45f), metal);
            for (int s = -1; s <= 1; s += 2)
            {
                Box("PressColumn", station, origin + new Vector3(s * 0.25f, 1.25f, 0.1f), new Vector3(0.06f, 0.55f, 0.06f), metal);
            }
            var press = Child("Press", station, new Vector3(0f, 1.38f, 0f));
            Part(press, Vector3.zero, new Vector3(0.56f, 0.12f, 0.34f), red);
            Part(press, new Vector3(0f, 0.1f, -0.2f), new Vector3(0.08f, 0.06f, 0.4f), metal);

            station.gameObject.AddComponent<PackingStation>().Configure(goods.Bags, press, bags);
        }

        static void BuildShop(Goods stock)
        {
            var group = Group("Pulperia");
            var wall = Mat("WallMint", 0.55f, 0.78f, 0.68f);
            var floor = Mat("FloorTile", 0.60f, 0.42f, 0.33f);
            var roof = Mat("RoofZinc", 0.56f, 0.60f, 0.62f);
            var wood = Mat("Wood", 0.52f, 0.37f, 0.25f);
            var cream = Mat("Trim", 0.95f, 0.91f, 0.82f);
            var red = Mat("AwningRed", 0.82f, 0.30f, 0.26f);

            Box("Floor", group, new Vector3(10f, Curb - 0.25f, 0f), new Vector3(7f, 0.5f, 9f), floor);
            Box("Roof", group, new Vector3(10f, 3.45f, 0f), new Vector3(7.4f, 0.2f, 9.4f), roof);
            Box("WallBack", group, new Vector3(13.4f, 1.75f, 0f), new Vector3(0.2f, 3.2f, 9f), wall);
            Box("WallSide", group, new Vector3(10f, 1.75f, -4.4f), new Vector3(7f, 3.2f, 0.2f), wall);
            Box("WallSide", group, new Vector3(10f, 1.75f, 4.4f), new Vector3(7f, 3.2f, 0.2f), wall);
            Box("WallFront", group, new Vector3(6.6f, 1.75f, -3.65f), new Vector3(0.2f, 3.2f, 1.3f), wall);
            Box("WallFront", group, new Vector3(6.6f, 1.75f, 3.65f), new Vector3(0.2f, 3.2f, 1.3f), wall);
            Box("Lintel", group, new Vector3(6.6f, 2.95f, 0f), new Vector3(0.2f, 0.8f, 6f), wall);

            for (int i = 0; i < 8; i++)
            {
                var strip = Box("Awning", group, new Vector3(5.85f, 2.62f, -3.5f + i), new Vector3(1.6f, 0.06f, 1f), i % 2 == 0 ? red : cream);
                strip.transform.rotation = Quaternion.Euler(0f, 0f, 14f);
                Box("AwningEdge", group, new Vector3(5.08f, 2.24f, -3.5f + i), new Vector3(0.05f, 0.4f, 1f), i % 2 == 0 ? red : cream, solid: false);
            }

            Box("Counter", group, new Vector3(9.4f, Curb + 0.5f, -0.6f), new Vector3(0.7f, 1f, 5.2f), wood);
            Box("CounterTop", group, new Vector3(9.4f, Curb + 1.03f, -0.6f), new Vector3(0.9f, 0.06f, 5.4f), cream);

            var goods = new[] { red, cream, Mat("DoorTeal", 0.16f, 0.48f, 0.48f), Mat("GoodsYellow", 0.95f, 0.74f, 0.28f) };
            for (int shelf = 0; shelf < 3; shelf++)
            {
                float y = 0.8f + shelf * 0.75f;
                Box("Shelf", group, new Vector3(13f, y, 0f), new Vector3(0.6f, 0.06f, 7.6f), wood);
                for (int i = 0; i < 12; i++)
                {
                    float h = 0.24f + 0.07f * ((i * 5 + shelf) % 3);
                    Box("Goods", group, new Vector3(13f, y + 0.03f + h / 2f, -3.5f + i * 0.63f), new Vector3(0.28f, h, 0.32f), goods[(i + shelf) % goods.Length], solid: false);
                }
            }

            var lamp = new GameObject("ShopLight").AddComponent<Light>();
            lamp.transform.SetParent(group);
            lamp.transform.position = new Vector3(10.5f, 2.9f, 0f);
            lamp.type = LightType.Point;
            lamp.color = new Color(1f, 0.90f, 0.72f);
            lamp.intensity = 8f;
            lamp.range = 9f;

            var keeper = new GameObject("Dona Mirna").transform;
            keeper.SetParent(group);
            keeper.SetPositionAndRotation(new Vector3(10.5f, Curb, 0f), Quaternion.Euler(0f, -90f, 0f));
            Character(keeper, new Look
            {
                Skin = Mat("SkinTan", 0.72f, 0.49f, 0.35f), Shirt = Mat("GoodsYellow", 0.95f, 0.74f, 0.28f),
                Legs = Mat("WallLilac", 0.68f, 0.58f, 0.74f), Hair = Mat("HairGray", 0.72f, 0.72f, 0.74f), Style = HairStyle.Bun, Width = 1.25f
            });
            // The register is part of the shop, so the counter can be used from any angle.
            Box("Register", keeper, new Vector3(9.45f, Curb + 1.2f, 1.1f), new Vector3(0.45f, 0.3f, 0.5f), Mat("DoorTeal", 0.16f, 0.48f, 0.48f), isStatic: false);
            Box("RegisterScreen", keeper, new Vector3(9.55f, Curb + 1.42f, 1.1f), new Vector3(0.1f, 0.18f, 0.36f), Mat("Metal", 0.24f, 0.27f, 0.29f), isStatic: false);

            keeper.gameObject.AddComponent<Shop>().Configure("Doña Mirna", new[]
            {
                new ShopOffer { item = stock.Brisa.ingredient, count = 1, price = 5 },
                new ShopOffer { item = stock.Bags, count = 10, price = 3 },
                new ShopOffer { item = stock.Mint, count = 1, price = 2 },
                new ShopOffer { item = stock.Syrup, count = 1, price = 2 },
                new ShopOffer { isBigPot = true, count = 1, price = 120 },
                new ShopOffer { item = stock.Coral.ingredient, count = 1, price = 11, requires = Unlock.Coral },
                new ShopOffer { item = stock.Trueno.ingredient, count = 1, price = 18, requires = Unlock.Trueno }
            }, stock.Brisa.ingredient, stock.Bags);
        }

        static TownDirectory BuildTown(Goods goods, GameObject player, Light sun, Light moon)
        {
            var townObject = new GameObject("Town");
            var clock = townObject.AddComponent<TownClock>();
            var town = townObject.AddComponent<TownDirectory>();
            townObject.AddComponent<DayLight>().Configure(town, player.GetComponentInChildren<Camera>().transform, sun, moon, lamps.ToArray(), SkyMaterial());
            var enterprise = townObject.AddComponent<Enterprise>();
            Assign(townObject.AddComponent<OrderBook>(), ("town", town), ("enterprise", enterprise));

            var places = BuildPlaces();
            var neighbors = BuildNeighbors(goods, town);
            town.Configure(clock, player.transform, player.GetComponent<PlayerMessages>(), places, neighbors);
            var interactor = player.GetComponent<Interactor>();
            enterprise.Configure(town, interactor, level.Find("Rented Room").GetComponentInChildren<StorageBox>(), goods.Lines, goods.Bags, BuildEmployees());
            Assign(interactor, ("enterprise", enterprise));
            Assign(player.GetComponent<Phone>(), ("town", town), ("owner", interactor));
            foreach (var bed in Object.FindObjectsByType<Bed>(FindObjectsSortMode.None)) Assign(bed, ("town", town));
            foreach (var planter in Object.FindObjectsByType<Planter>(FindObjectsSortMode.None)) Assign(planter, ("town", town));
            foreach (var rack in Object.FindObjectsByType<DryingRack>(FindObjectsSortMode.None)) Assign(rack, ("town", town));
            townObject.GetComponent<DayLight>().Apply(8f, 0f);
            return town;
        }

        static Place[] BuildPlaces()
        {
            var group = Group("Places");
            var places = new List<Place>();
            void Add(string id, string label, float x, float z, float yaw, bool indoors = false, float height = Curb)
            {
                var place = new GameObject(id).AddComponent<Place>();
                place.transform.SetParent(group);
                place.transform.SetPositionAndRotation(new Vector3(x, height, z), Quaternion.Euler(0f, yaw, 0f));
                place.Configure(id, label, indoors);
                places.Add(place);
            }

            Add("pulperia", "la pulpería", 5.3f, 2.2f, -90f);
            Add("parada", "la parada de bus", -5.2f, -6f, 90f);
            Add("callejon", "el callejón", -6.2f, 6f, 90f);
            Add("esquina", "la esquina", 5.3f, 23f, -90f);
            Add("malecon", "el malecón", 0f, 46.5f, 180f);
            Add("muelle", "el muelle", 0f, 60f, 0f);
            Add("casa-chispa", "su casa", -5.9f, 16.3f, 90f, true);
            Add("casa-nico", "su casa", 5.9f, 16.3f, -90f, true);
            Add("casa-flor", "su casa", -5.9f, 31.3f, 90f, true);
            Add("casa-beto", "su casa", 5.9f, -13f, -90f, true);
            Add("hotel", "el hotel", 5.9f, 31.3f, -90f, true);
            Add("mercado", "el mercado", -12.6f, -42f, 90f);
            Add("plaza", "la plaza", 0f, -37.5f, 0f);
            Add("taxis", "la parada de taxis", 9f, -32f, 0f);
            Add("mirador", "el mirador", -49.5f, 28f, 90f, height: TerraceHeight);
            Add("astillero", "el astillero", 41f, 12f, -90f);
            Add("playa", "la playa", 24f, 41.5f, 0f);
            Add("casa-nato", "su casa", 30.6f, 28f, 90f, true);
            Add("casa-wilmer", "su casa", 33f, -32.4f, 0f, true);
            Add("casa-turi", "su casa", -30.6f, 28f, -90f, true);
            Add("casa-gigi", "su casa", -30.6f, -14f, -90f, true);
            Add("casa-nena", "su casa", -49.8f, 5.5f, 90f, true, TerraceHeight);
            Add("tienda24", "la tienda 24 horas", 168f, -22.7f, 180f);
            Add("billar", "el billar", 183f, -22.7f, 180f);
            Add("ferreteria", "la ferretería", 131f, -22.7f, 180f);
            Add("empeno", "la casa de empeño", 140.5f, -22.7f, 180f);
            Add("parada-ladrillal", "la parada de Ladrillal", 146.5f, -31.6f, 0f);
            Add("bodega", "las bodegas", 117.2f, -2f, 90f);
            Add("piscina", "la piscina del motel", 117f, -41.4f, 180f, height: 0.12f);
            Add("parque", "el parque", 177f, -49f, 0f, height: 0.04f);
            Add("casitas", "la esquina de Las Casitas", 203f, 12f, 180f);
            Add("puente", "el puente", 92f, -22f, 180f);
            Add("casa-lupe", "su casa", 133.6f, 17.4f, 180f, true);
            Add("casa-cuca", "su casa", 146.4f, 17.4f, 180f, true);
            Add("casa-poncho", "su casa", 170.2f, 17.4f, 180f, true);
            Add("casa-arce", "su casa", 184f, 17.4f, 180f, true);
            Add("casa-sami", "su casa", 208.4f, -1.9f, 0f, true);
            Add("casa-ivo", "su casa", 208.4f, 17.4f, 180f, true);
            Add("cuarto-dante", "su cuarto del motel", 135.3f, -50.4f, 0f, true, 0.07f);
            Add("casa-memo", "su apartamento", 147.95f, -21.6f, 180f, true);
            return places.ToArray();
        }

        static Customer[] BuildNeighbors(Goods goods, TownDirectory town)
        {
            var group = Group("Neighbors");
            var light = Mat("SkinLight", 0.93f, 0.74f, 0.58f);
            var tan = Mat("SkinTan", 0.72f, 0.49f, 0.35f);
            var dark = Mat("SkinDark", 0.42f, 0.27f, 0.20f);
            var black = Mat("HairBlack", 0.12f, 0.10f, 0.10f);
            var jeans = Mat("Jeans", 0.24f, 0.34f, 0.50f);
            var khaki = Mat("Khaki", 0.74f, 0.66f, 0.50f);
            var teal = Mat("DoorTeal", 0.16f, 0.48f, 0.48f);
            var red = Mat("AwningRed", 0.82f, 0.30f, 0.26f);

            // Ladrillal: they pay more, and most of them know each other
            var poncho = Profile("Poncho", goods.Syrup, 19, false, null,
                "¿Va a llover? Dime la verdad. ¿Va a llover?",
                "Hola, hola. Mira esa nube. No me gusta esa nube.",
                "¡Amigo! Contigo hasta un aguacero se disfruta.",
                new[] { "No me dicen Poncho por la capa. La capa fue después.", "El río subió en 2014. Yo ya tenía las botas puestas.", "Cuando llueve salgo. Ya me compré la capa, hay que usarla.", "El pronóstico dice sol. Por eso ando preocupado." },
                (8, "puente"), (11, "tienda24"), (14, "parque"), (18, "parada-ladrillal"), (21, "casa-poncho"));
            var cuca = Profile("Doña Cuca", goods.Coconut, 20, false, poncho,
                "Joven, límpiese los zapatos antes de hablarme.",
                "Ah, el muchacho del puente. ¿Y su tío?",
                "Mi cielo, usted sí es educado. No como los de este pueblo.",
                new[] { "Nena y yo fuimos compañeras de escuela. Ella copiaba.", "Este barrio era puro monte. Mejor época, menos ruido.", "El de la casa de empeño me quiso comprar la cerca. Con la casa adentro.", "Un poquito de coco y una duerme como bendita." },
                (7, "casitas"), (10, "tienda24"), (13, "parque"), (17, "casitas"), (20, "casa-cuca"));
            var ivo = Profile("Ivo", goods.Mint, 21, false, cuca,
                "Espera, estoy en una llamada. No, no es contigo.",
                "Dime rápido, me queda cuatro por ciento de batería.",
                "¡Bro! Te guardé de favorito. El número, digo.",
                new[] { "Trabajo en línea. ¿En qué? En línea.", "En la mochila llevo tres cargadores. Ninguno sirve.", "El wifi del motel llega hasta la piscina. Coincidencia que yo también.", "Con menta programo el doble. Y borro el triple." },
                (9, "piscina"), (12, "tienda24"), (15, "casitas"), (18, "billar"), (21, "casa-ivo"));
            var arce = Profile("Profe Arce", goods.Mint, 22, false, ivo,
                "Si vienes a empeñar, ese reloj es falso. Lo sé desde aquí.",
                "Adelante. Toca todo, rompe nada.",
                "Mi mejor alumno. Y eso que nunca te di clases.",
                new[] { "Fui profesor de química treinta años. No preguntes más.", "En la casa de empeño hay catorce guitarras. Ningún músico.", "Cada cosa tiene su precio. Las personas también, pero con descuento.", "La menta es lo único que no se puede falsificar. Lo intenté." },
                (8, "empeno"), (12, "parque"), (14, "empeno"), (18, "billar"), (21, "casa-arce"));
            var lupe = Profile("Lupe", goods.Coconut, 20, false, arce,
                "¿Tornillo, tuerca o problema?",
                "¿Qué se te rompió ahora?",
                "¡Ese es mi cliente! Hoy no te cobro el consejo.",
                new[] { "Todo se arregla con cinta. Lo demás se arregla con más cinta.", "El puente cruje de noche. Yo le aprieto los tornillos gratis.", "Memo dice que es peligroso. Le tiene miedo a las palomas.", "Si ves a Brenes, no corras. Le encanta que corran." },
                (7, "ferreteria"), (12, "tienda24"), (14, "ferreteria"), (18, "puente"), (20, "casa-lupe"));
            var sami = Profile("Sami", goods.Syrup, 20, false, lupe,
                "Yo no vi nada. ¿Qué no vi?",
                "¿Qué lo qué? Habla bajito.",
                "¡Mi hermano! Lo mío es tuyo. Menos la gorra.",
                new[] { "La casa rodante del frente no se mueve, pero de noche se le prende la luz.", "Cargo cajas. No pregunto qué tienen. Pesan, eso sí.", "Cruz solo sale de noche. Como los murciélagos, pero con radio.", "Algo dulce y cargo el doble de cajas." },
                (7, "bodega"), (12, "tienda24"), (14, "bodega"), (19, "billar"), (21, "casa-sami"));
            var dante = Profile("Dante", goods.Coconut, 23, false, sami,
                "El bolso es ropa. ¿Por qué me miras el bolso?",
                "Sigo de paso. Llevo ocho meses de paso.",
                "Socio, si un día me voy, te aviso. Quizás.",
                new[] { "El motel tiene piscina. El agua tiene opiniones.", "Nunca desempaco. Da mala suerte.", "En cada pueblo hay un billar. En cada billar, un Memo.", "Me gusta el coco. Me recuerda a un lugar que no puedo decir." },
                (8, "parada-ladrillal"), (11, "piscina"), (16, "tienda24"), (19, "billar"), (21, "cuarto-dante"));
            var memo = Profile("Memo", goods.Mint, 24, false, dante,
                "No me quito los lentes ni para dormir. Siguiente pregunta.",
                "El de Puerto Calma. Te estaba esperando. Mentira, pero suena bien.",
                "Aquí mandas tú. Bueno, mando yo, pero te dejo.",
                new[] { "En este billar nadie pierde. Porque nadie termina la partida.", "El chaleco es de cuero. De qué animal, no se sabe.", "Ladrillal es serio. Aquí hasta los perros tienen apodo.", "Wílmer me trajo una vez en taxi. Llegamos caminando." },
                (10, "billar"), (13, "tienda24"), (15, "billar"), (19, "puente"), (20, "billar"), (22, "casa-memo"));

            var nena = Profile("Abuela Nena", goods.Coconut, 16, false, null,
                "Ay, mi amor, ¿tú eres de quién?",
                "Pasa, pasa. ¿Ya comiste?",
                "¡Mi nieto favorito! No le digas a los otros.",
                new[] { "Desde aquí arriba lo veo todo. Todo.", "Subo esas gradas tres veces al día. Las rodillas protestan, yo no.", "El coco rallado le va bien a cualquier cosa. A cualquiera.", "En mis tiempos esto se llamaba remedio y nadie preguntaba." },
                (7, "mirador"), (11, "mercado"), (15, "mirador"), (20, "casa-nena"));
            var gigi = Profile("Gigi", goods.Syrup, 15, false, nena,
                "Ese corte te lo hicieron con rencor, ¿verdad?",
                "¡Hola, guapo! Cuéntame un chisme o véndeme algo.",
                "¡Mi proveedor de alegría! Ven, que te cuento todo.",
                new[] { "En la peluquería me entero de todo. De lo demás me entero en el mercado.", "Obando se tiñe el bigote. Eso no lo sabes por mí.", "La Abuela Nena sube esas gradas más rápido que yo.", "Algo dulce y me pongo a cantar. Avisado estás." },
                (8, "mercado"), (12, "plaza"), (15, "playa"), (18, "plaza"), (21, "casa-gigi"));
            var turi = Profile("Turi", goods.Coconut, 14, false, gigi,
                "Shhh. Estoy escuchando la ola.",
                "Buenas vibras, hermano. ¿Qué traes?",
                "¡Hermano de mar! Contigo el agua está más tibia.",
                new[] { "La ola perfecta pasó ayer. Yo estaba durmiendo.", "Kevin quiso surfear. El mar dijo que no.", "Con coco sabe a vacaciones. Y yo vivo de vacaciones.", "Cuando llueve hay que meterse al mar. Ya estás mojado, entonces no pierdes nada." },
                (6, "playa"), (11, "plaza"), (14, "playa"), (19, "malecon"), (21, "casa-turi"));
            var wilmer = Profile("Wílmer", goods.Mint, 15, false, memo,
                "¿Taxi? ¿No? Entonces no me tape el parabrisas.",
                "¿A dónde lo llevo? Broma. El carro no arranca.",
                "¡Jefe! Para usted la carrera es gratis, cuando el carro prenda.",
                new[] { "Diez años de taxista. Ocho esperando un repuesto.", "El bus me roba los clientes. Bueno, los dos que tenía.", "La menta me mantiene despierto. El taxi, en vela.", "Mena patrulla la plaza todo el día. Yo lo saludo de lejos." },
                (7, "taxis"), (12, "mercado"), (14, "taxis"), (18, "plaza"), (21, "casa-wilmer"));
            var nato = Profile("Ñato", goods.Mint, 14, false, wilmer,
                "Aquí se trabaja. ¿Vienes a cargar o a estorbar?",
                "Habla rápido, que tengo un barco al revés.",
                "¡Ese es mi compa! Oigan, a este no le cobren.",
                new[] { "Arreglo barcos. Los barcos no me arreglan a mí.", "Beto trabajó aquí. Lo encontramos dormido en tres lanchas distintas.", "Los Cangrejos quieren el astillero también. Que vengan.", "Esa grúa no se mueve desde 2009. Le tenemos cariño." },
                (7, "astillero"), (12, "taxis"), (14, "astillero"), (18, "esquina"), (21, "casa-nato"));
            var kevin = Profile("Kevin", goods.Syrup, 17, false, turi,
                "Hello! ¿Dónde está la... cómo se dice... la diversión?",
                "¡Pura vida, amigo! ¿Así se dice?",
                "¡Mi mejor amigo del Caribe! ¿O es el Pacífico?",
                new[] { "El protector solar era factor 2. Compré el número equivocado.", "En el hotel me cobraron por la sombra. ¿Eso es normal?", "Vine por tres días. Eso fue en marzo.", "Anything with sirope. Yo soy simple." },
                (9, "malecon"), (12, "pulperia"), (15, "muelle"), (18, "esquina"), (21, "hotel"));
            var flor = Profile("Flor", goods.Syrup, 13, false, kevin,
                "No compro nada, no firmo nada y no creo en nada. ¿Qué quieres?",
                "Ah, eres tú. Habla rápido, que tengo cosas que hacer.",
                "Qué bueno verte. No se lo digas a nadie, pero me caes bien.",
                new[] { "El bus pasa a las siete. De qué día, nadie sabe.", "Hay un turista que lleva meses en el hotel. Le cobran hasta el saludo.", "Lo dulce me calma. Por eso ando siempre con sirope.", "Doña Mirna sabe todo. Si quieres un secreto, no compres pan." },
                (7, "parada"), (9, "esquina"), (12, "plaza"), (16, "malecon"), (20, "casa-flor"));
            var beto = Profile("Beto", goods.Mint, 13, false, nato,
                "Estás tapando el sol, joven.",
                "Buenas. ¿Traes algo o solo vienes a saludar?",
                "¡Campeón! Siéntate, que de pie gastas energía.",
                new[] { "Yo antes cargaba lanchas. Ahora cargo con los recuerdos.", "La menta es medicina. Lo dice mi primo, que casi fue doctor.", "Anda con cuidado por el muelle. Los Cangrejos no perdonan.", "Mi rutina es sencilla: me siento aquí, luego me siento allá." },
                (8, "parada"), (12, "mercado"), (15, "callejon"), (19, "esquina"), (21, "casa-beto"));
            var nico = Profile("Nico", goods.Mint, 12, true, beto,
                "¿Te conozco?",
                "¿Qué hay, Teo? ¿Todo tranquilo?",
                "¡Teo! Justo estaba pensando en ti. Bueno, en lo que vendes.",
                new[] { "Hoy no picó ni un pez. Creo que ya me reconocen.", "Si la mezclas con menta, respiro hasta por las orejas.", "Beto es buena gente. Habla mucho, pero sentado.", "El muelle era de todos. Ahora hay que pedir permiso." },
                (6, "muelle"), (11, "pulperia"), (14, "esquina"), (17, "malecon"), (21, "casa-nico"));
            var chispa = Profile("Chispa", goods.Syrup, 12, true, flor,
                "¿Te conozco?",
                "¡Volviste al barrio! Dime que traes algo.",
                "¡Socio! Esto va creciendo, ¿eh?",
                new[] { "La herencia de tu tío era una deuda, ¿no? Clásico.", "Un consejo: vende de día. De noche todo se pone raro.", "Con sirope se vende solo. Bueno, me lo vendes a mí.", "Flor parece brava, pero con una buena muestra se ablanda." },
                (7, "callejon"), (13, "pulperia"), (15, "esquina"), (18, "callejon"), (21, "casa-chispa"));

            var neighbors = new List<Customer>();
            void Add(NeighborProfile profile, Look look)
            {
                var root = new GameObject(profile.displayName).transform;
                root.SetParent(group);
                root.position = new Vector3(-5.2f, Curb, 10f + neighbors.Count);
                Character(root, look);
                var agent = root.gameObject.AddComponent<NavMeshAgent>();
                agent.radius = 0.3f;
                agent.height = 1.8f;
                agent.speed = 1.5f;
                agent.acceleration = 6f;
                agent.angularSpeed = 260f;
                agent.stoppingDistance = 0.1f;
                var customer = root.gameObject.AddComponent<Customer>();
                customer.Configure(profile, goods.Brisa.packed, town, neighbors.Count % 10);
                if ((look.Extras & Extras.Raincoat) == 0) Umbrella(root.Find("Body"), neighbors.Count);
                neighbors.Add(customer);
            }

            Add(chispa, new Look { Skin = tan, Shirt = red, Legs = jeans, Hair = black, Style = HairStyle.Spikes, Width = 0.9f });
            Add(nico, new Look { Skin = dark, Shirt = Mat("WallMint", 0.55f, 0.78f, 0.68f), Legs = khaki, Hair = black, Style = HairStyle.Cap, Width = 1f });
            Add(flor, new Look { Skin = light, Shirt = Mat("WallLilac", 0.68f, 0.58f, 0.74f), Legs = teal, Hair = Mat("HairRed", 0.70f, 0.28f, 0.14f), Style = HairStyle.Bun, Width = 0.95f });
            Add(beto, new Look { Skin = tan, Shirt = Mat("WallBlue", 0.45f, 0.62f, 0.74f), Legs = jeans, Hair = black, Style = HairStyle.Bald, Width = 1.35f });
            Add(kevin, new Look { Skin = Mat("SkinSunburn", 0.94f, 0.56f, 0.46f), Shirt = Mat("GoodsYellow", 0.95f, 0.74f, 0.28f), Legs = khaki, Hair = Mat("HairBlond", 0.90f, 0.74f, 0.40f), Style = HairStyle.StrawHat, Width = 1.1f });
            Add(nato, new Look { Skin = tan, Shirt = Mat("ContainerOrange", 0.88f, 0.48f, 0.20f), Legs = jeans, Hair = black, Style = HairStyle.Cap, Width = 1.3f });
            Add(wilmer, new Look { Skin = dark, Shirt = light, Legs = khaki, Hair = Mat("HairGray", 0.72f, 0.72f, 0.74f), Style = HairStyle.Bald, Width = 1.15f });
            Add(turi, new Look { Skin = dark, Shirt = Mat("WallBlue", 0.45f, 0.62f, 0.74f), Legs = red, Hair = Mat("HairBlond", 0.90f, 0.74f, 0.40f), Style = HairStyle.Spikes, Width = 0.9f });
            Add(gigi, new Look { Skin = tan, Shirt = Mat("Magenta", 0.82f, 0.30f, 0.52f), Legs = black, Hair = Mat("HairPurple", 0.48f, 0.26f, 0.62f), Style = HairStyle.Bun, Width = 1f });
            Add(nena, new Look { Skin = light, Shirt = Mat("WallMint", 0.55f, 0.78f, 0.68f), Legs = Mat("WallLilac", 0.68f, 0.58f, 0.74f), Hair = Mat("HairGray", 0.72f, 0.72f, 0.74f), Style = HairStyle.Bun, Width = 1.1f });

            var gray = Mat("HairGray", 0.72f, 0.72f, 0.74f);
            var brown = Mat("HairBrown", 0.26f, 0.16f, 0.10f);
            var charcoal = Mat("ClothCharcoal", 0.17f, 0.18f, 0.20f);
            var olive = Mat("ClothOlive", 0.33f, 0.38f, 0.22f);
            var wine = Mat("ClothWine", 0.45f, 0.16f, 0.20f);
            var navy = Mat("ClothNavy", 0.14f, 0.19f, 0.32f);
            Add(memo, new Look { Skin = light, Shirt = Mat("Leather", 0.10f, 0.095f, 0.10f, 0.55f), Legs = jeans, Hair = brown, Width = 1.1f, Extras = Extras.Sunglasses });
            Add(dante, new Look { Skin = tan, Shirt = navy, Legs = charcoal, Hair = black, Width = 1.05f, Extras = Extras.Duffel, Accent = Mat("Duffel", 0.25f, 0.24f, 0.21f) });
            Add(sami, new Look { Skin = dark, Shirt = wine, Legs = olive, Hair = black, Width = 1f, Extras = Extras.Beanie, Accent = charcoal });
            Add(lupe, new Look { Skin = tan, Shirt = Mat("Flannel", 0.62f, 0.15f, 0.13f), Legs = jeans, Hair = brown, Style = HairStyle.Bun, Width = 1f });
            Add(arce, new Look { Skin = light, Shirt = charcoal, Legs = Mat("Apron", 0.30f, 0.27f, 0.21f), Hair = gray, Width = 1.05f, Extras = Extras.Glasses | Extras.Beard });
            Add(ivo, new Look { Skin = light, Shirt = olive, Legs = charcoal, Hair = brown, Width = 0.95f, Extras = Extras.Backpack });
            Add(cuca, new Look { Skin = tan, Shirt = Mat("WallLilac", 0.68f, 0.58f, 0.74f), Legs = navy, Hair = gray, Width = 1.15f, Extras = Extras.Raincoat, Accent = Mat("CoatBlue", 0.20f, 0.42f, 0.62f, 0.7f) });
            Add(poncho, new Look { Skin = dark, Shirt = Mat("WallBlue", 0.45f, 0.62f, 0.74f), Legs = charcoal, Hair = black, Width = 1f, Extras = Extras.Raincoat, Accent = Mat("CoatYellow", 0.95f, 0.72f, 0.08f, 0.7f) });
            return neighbors.ToArray();
        }

        static NeighborProfile Profile(string name, ItemDefinition likes, int price, bool known, NeighborProfile introduces,
            string stranger, string greeting, string friendGreeting, string[] smallTalk, params (int hour, string place)[] routine)
        {
            string path = Root + "/Data/Neighbor-" + name + ".asset";
            var profile = AssetDatabase.LoadAssetAtPath<NeighborProfile>(path);
            if (profile == null)
            {
                profile = ScriptableObject.CreateInstance<NeighborProfile>();
                AssetDatabase.CreateAsset(profile, path);
            }
            profile.displayName = name;
            profile.likedAdditive = likes;
            profile.basePrice = price;
            profile.knownFromStart = known;
            profile.introduces = introduces;
            profile.strangerLine = stranger;
            profile.greeting = greeting;
            profile.friendGreeting = friendGreeting;
            profile.smallTalk = smallTalk;
            profile.routine = System.Array.ConvertAll(routine, stop => new RoutineStop { hour = stop.hour, placeId = stop.place });
            EditorUtility.SetDirty(profile);
            return profile;
        }

        static void BuildPolice(TownDirectory town, GameObject player)
        {
            var group = Group("Police");
            var navy = Mat("PoliceNavy", 0.16f, 0.22f, 0.36f);
            var law = town.gameObject.AddComponent<LawSystem>();
            var interactor = player.GetComponent<Interactor>();

            Officer Add(string name, bool night, Look look, params Vector3[] route)
            {
                var root = new GameObject(name).transform;
                root.SetParent(group);
                root.position = route[0];
                look.Extras |= Extras.Badge;
                Character(root, look);
                var agent = root.gameObject.AddComponent<NavMeshAgent>();
                agent.radius = 0.3f;
                agent.height = 1.8f;
                agent.angularSpeed = 420f;
                agent.stoppingDistance = 0.1f;

                var marker = Child("Alert", root, new Vector3(0f, 2.15f, 0f));
                var glow = Mat("AlertMark", 1f, 0.80f, 0.25f);
                var parts = new[]
                {
                    Part(marker, new Vector3(0f, 0.2f, 0f), new Vector3(0.1f, 0.28f, 0.1f), glow).GetComponent<Renderer>(),
                    Part(marker, Vector3.zero, new Vector3(0.1f, 0.1f, 0.1f), glow).GetComponent<Renderer>()
                };
                var officer = root.gameObject.AddComponent<Officer>();
                officer.Configure(name, law, route, night, name.StartsWith("Sargento"), marker.gameObject, parts);
                return officer;
            }

            var obando = Add("Sargento Obando", false,
                new Look { Skin = Mat("SkinTan", 0.72f, 0.49f, 0.35f), Shirt = navy, Legs = navy, Hair = Mat("HairBlack", 0.12f, 0.10f, 0.10f), Style = HairStyle.PoliceCap, Width = 1.3f },
                new Vector3(5.2f, Curb, 40f), new Vector3(5.2f, Curb, 20f), new Vector3(5.2f, Curb, -8f), new Vector3(-5.2f, Curb, -12f), new Vector3(-5.2f, Curb, 12f), new Vector3(-5.2f, Curb, 40f));
            var rojas = Add("Cadete Rojas", true,
                new Look { Skin = Mat("SkinLight", 0.93f, 0.74f, 0.58f), Shirt = navy, Legs = navy, Hair = Mat("HairRed", 0.70f, 0.28f, 0.14f), Style = HairStyle.PoliceCap, Width = 0.9f },
                new Vector3(-5.2f, Curb, -14f), new Vector3(-5.2f, Curb, 26f), new Vector3(0f, Curb, 46f), new Vector3(5.2f, Curb, 26f), new Vector3(5.2f, Curb, -14f));

            var mena = Add("Oficial Mena", false,
                new Look { Skin = Mat("SkinDark", 0.42f, 0.27f, 0.20f), Shirt = navy, Legs = navy, Hair = Mat("HairBlack", 0.12f, 0.10f, 0.10f), Style = HairStyle.PoliceCap, Width = 1.05f },
                new Vector3(12f, Curb, -32f), new Vector3(0f, Curb, -36.5f), new Vector3(-12f, Curb, -32f), new Vector3(-31.2f, Curb, -19f), new Vector3(-31.2f, Curb, 33f), new Vector3(-31.2f, Curb, -19f),
                new Vector3(0f, 0f, -27f), new Vector3(31.2f, Curb, -19f), new Vector3(31.2f, Curb, 33f), new Vector3(31.2f, Curb, -19f));

            var skin = Mat("SkinTan", 0.72f, 0.49f, 0.35f);
            var hair = Mat("HairBlack", 0.12f, 0.10f, 0.10f);
            var brenes = Add("Oficial Brenes", false, new Look { Skin = Mat("SkinLight", 0.93f, 0.74f, 0.58f), Shirt = navy, Legs = navy, Hair = hair, Style = HairStyle.PoliceCap, Width = 1.1f },
                new Vector3(176f, Curb, -31.8f), new Vector3(150f, Curb, -31.8f), new Vector3(128f, Curb, -31.8f), new Vector3(128f, Curb, -22.3f), new Vector3(153f, Curb, -22.3f), new Vector3(191f, Curb, -22.3f), new Vector3(191f, Curb, -31.8f));
            var solis = Add("Oficial Solís", false, new Look { Skin = skin, Shirt = navy, Legs = navy, Hair = Mat("HairBrown", 0.26f, 0.16f, 0.10f), Style = HairStyle.PoliceCap, Width = 1f },
                new Vector3(200.8f, Curb, -21f), new Vector3(200.8f, Curb, 2f), new Vector3(228f, Curb, 2f), new Vector3(228f, Curb, 11.8f), new Vector3(164f, Curb, 11.8f), new Vector3(127f, Curb, 11.8f), new Vector3(127f, Curb, 2.2f), new Vector3(153f, Curb, 2.2f), new Vector3(190f, Curb, 2.2f));
            var cruz = Add("Cabo Cruz", true, new Look { Skin = skin, Shirt = navy, Legs = navy, Hair = hair, Style = HairStyle.PoliceCap, Width = 1.2f },
                new Vector3(190f, Curb, -31.8f), new Vector3(190f, Curb, -22.3f), new Vector3(127f, Curb, -22.3f), new Vector3(117.3f, Curb, -20f), new Vector3(117.3f, Curb, 22f), new Vector3(127f, Curb, 11.8f), new Vector3(163f, Curb, 11.8f), new Vector3(163f, Curb, -20f));

            var home = new Bounds(new Vector3(-10f, 1.7f, 0f), new Vector3(6.9f, 3.6f, 7f));
            law.Configure(town, interactor, new[] { obando, rojas, mena, brenes, solis, cruz }, home, new Vector3(-9.5f, Curb + 0.05f, 0f), ~((1 << PlayerLayer) | (1 << 2)));
            Assign(interactor, ("law", law));
            PatrolCar(group, new Vector3(179.5f, 0f, -29.4f), -90f, town, law);
            PatrolCar(group, new Vector3(160.6f, 0f, -44f), 0f, town, law);

            var homes = new (string place, string resident)[] { ("casa-chispa", "Chispa"), ("casa-nico", "Nico"), ("casa-flor", "Flor"), ("casa-beto", "Beto"), ("hotel", "Kevin"),
                ("casa-nato", "Ñato"), ("casa-wilmer", "Wílmer"), ("casa-turi", "Turi"), ("casa-gigi", "Gigi"), ("casa-nena", "Abuela Nena"),
                ("casa-lupe", "Lupe"), ("casa-cuca", "Doña Cuca"), ("casa-poncho", "Poncho"), ("casa-arce", "Profe Arce"), ("casa-sami", "Sami"), ("casa-ivo", "Ivo"), ("cuarto-dante", "Dante"), ("casa-memo", "Memo") };
            foreach (var (placeId, resident) in homes)
            {
                var place = town.FindPlace(placeId).transform;
                var center = place.position - place.forward * 0.48f + Vector3.up * 1.05f;
                var door = Box("HomeDoor", place, center, new Vector3(0.92f, 2.05f, 0.04f), Mat("DoorBrown", 0.40f, 0.26f, 0.20f), isStatic: false);
                door.transform.rotation = place.rotation;
                var knocker = Box("Knocker", place, center + place.forward * 0.04f + Vector3.up * 0.3f, new Vector3(0.12f, 0.12f, 0.05f), Mat("GoodsYellow", 0.95f, 0.74f, 0.28f), solid: false, isStatic: false);
                knocker.transform.rotation = place.rotation;
                door.AddComponent<HomeDoor>().Configure(System.Linq.Enumerable.First(town.Neighbors, n => n.Profile.displayName == resident));
            }
        }

        static void BuildBlocks()
        {
            Block("Block A", -1, -13f, 10f, 5.5f, Mat("WallYellow", 0.93f, 0.76f, 0.42f));
            Block("Block B", 1, -13f, 10f, 4f, Mat("WallBlue", 0.45f, 0.62f, 0.74f));
            Block("Block C", -1, 15f, 11f, 6.5f, Mat("WallSand", 0.84f, 0.72f, 0.58f));
            Block("Block D", 1, 15f, 11f, 4.2f, Mat("WallLilac", 0.68f, 0.58f, 0.74f));
            Block("Block E", -1, 30f, 12f, 4.4f, Mat("WallMint", 0.55f, 0.78f, 0.68f));
            Block("Block F", 1, 30f, 12f, 7f, Mat("WallCoral", 0.90f, 0.53f, 0.42f));
        }

        static void Block(string name, int side, float z, float width, float height, Material wall)
        {
            var group = Group(name);
            var trim = Mat("Trim", 0.95f, 0.91f, 0.82f);
            var glass = Mat("Glass", 0.20f, 0.32f, 0.38f, 0.8f);
            var plinth = Mat("Plinth", 0.45f, 0.42f, 0.40f);
            var door = Mat("DoorBrown", 0.40f, 0.26f, 0.20f);
            float face = side * 6.5f;

            Box("Body", group, new Vector3(side * 10f, height / 2f, z), new Vector3(7f, height, width), wall);
            Box("Plinth", group, new Vector3(side * 9.97f, 0.35f, z), new Vector3(7.1f, 0.7f, width + 0.1f), plinth);
            Box("Parapet", group, new Vector3(side * 10f, height + 0.15f, z), new Vector3(7.3f, 0.3f, width + 0.3f), trim);
            Box("RoofTop", group, new Vector3(side * 10f, height + 0.29f, z), new Vector3(6.7f, 0.06f, width - 0.3f), Mat("RoofFlat", 0.55f, 0.50f, 0.46f), solid: false);

            int floors = Mathf.Max(1, Mathf.FloorToInt(height / 2.9f));
            int columns = Mathf.FloorToInt(width / 2.6f);
            for (int f = 0; f < floors; f++)
            {
                for (int c = 0; c < columns; c++)
                {
                    float wz = z + (c - (columns - 1) / 2f) * 2.6f;
                    if (f == 0 && c == columns / 2)
                    {
                        Box("DoorFrame", group, new Vector3(face, Curb + 1.12f, wz), new Vector3(0.14f, 2.25f, 1.2f), trim);
                        Box("Door", group, new Vector3(face, Curb + 1.05f, wz), new Vector3(0.2f, 2.1f, 0.96f), door);
                        continue;
                    }
                    float wy = 1.75f + f * 2.7f;
                    Box("BackWindow", group, new Vector3(side * 13.5f, wy, wz), new Vector3(0.1f, 1.1f, 1.1f), glass, solid: false);
                    Box("WindowFrame", group, new Vector3(face, wy, wz), new Vector3(0.14f, 1.3f, 1.3f), trim, solid: false);
                    Box("Window", group, new Vector3(face, wy, wz), new Vector3(0.18f, 1.1f, 1.1f), glass, solid: false);
                }
            }
        }

        static void BuildProps()
        {
            var group = Group("Props");
            var wood = Mat("Wood", 0.52f, 0.37f, 0.25f);
            var metal = Mat("Metal", 0.24f, 0.27f, 0.29f);
            var green = Mat("DumpsterGreen", 0.20f, 0.40f, 0.30f);

            // Jump practice: two steps that lead to a container lid.
            Box("CrateLow", group, new Vector3(-9f, 0.4f, 8f), new Vector3(0.9f, 0.9f, 0.9f), wood);
            Dumpster(group, new Vector3(-10.6f, 0f, 8f), green, metal);
            Dumpster(group, new Vector3(9.2f, 0f, 22.3f), green, metal);

            // Old boat on the sand
            var hull = Mat("BoatHull", 0.86f, 0.42f, 0.30f);
            var boat = Hideout(group, "Old Boat", new Vector3(-9f, 0f, 41f), "Esconderse bajo la lancha", -0.35f);
            Box("Hull", boat, new Vector3(-9f, 0.45f, 41f), new Vector3(1.5f, 1f, 3.2f), hull);
            Box("Bow", boat, new Vector3(-9f, 0.35f, 42.9f), new Vector3(0.9f, 0.8f, 0.7f), hull);
            Box("Keel", boat, new Vector3(-9f, 1f, 41.2f), new Vector3(0.16f, 0.14f, 3.6f), Mat("Trim", 0.95f, 0.91f, 0.82f), solid: false);

            // Crouch practice: a low beam on two posts that crosses the alley.
            Box("Beam", group, new Vector3(-8f, 1.5f, 6.25f), new Vector3(0.28f, 0.45f, 5.5f), wood);
            Box("BeamPost", group, new Vector3(-8f, 0.85f, 3.75f), new Vector3(0.34f, 1.8f, 0.34f), wood);
            Box("BeamPost", group, new Vector3(-8f, 0.85f, 9.2f), new Vector3(0.34f, 1.8f, 0.34f), wood);

            Box("Crate", group, new Vector3(7.6f, 0.35f, 7.8f), new Vector3(0.8f, 0.8f, 0.8f), wood);
            Box("Crate", group, new Vector3(8.5f, 0.45f, 8.6f), new Vector3(1f, 1f, 1f), wood);

            foreach (float z in new[] { -18f, -4f, 9f, 22f, 35f }) LampPost(group, new Vector3(-4.4f, Curb, z), metal, 1f, wooden: true);
            foreach (float z in new[] { -10f, 4.6f, 14.5f, 30f }) LampPost(group, new Vector3(4.4f, Curb, z), metal, -1f);
            // Cover on the pier
            for (int i = 0; i < 4; i++)
            {
                float x = i % 2 == 0 ? 1.3f : -1.3f;
                Box("PierCrate", group, new Vector3(x, 0.65f, 57f + i * 7f), new Vector3(1.5f, 1.3f, 1.2f), wood);
            }
            for (int i = 0; i < 2; i++)
            {
                float side = i == 0 ? 2.35f : -2.35f;
                Box("LanternPost", group, new Vector3(side, 1.1f, 60.5f + i * 14f), new Vector3(0.1f, 2.2f, 0.1f), metal);
                var lantern = Box("Lantern", group, new Vector3(side, 2.3f, 60.5f + i * 14f), new Vector3(0.22f, 0.28f, 0.22f), Mat("LampGlass", 1f, 0.90f, 0.68f), solid: false);
                var glow = Child("Glow", lantern.transform, Vector3.zero).gameObject.AddComponent<Light>();
                glow.type = LightType.Point;
                glow.color = new Color(1f, 0.78f, 0.48f);
                glow.range = 8f;
                glow.intensity = 5f;
                glow.gameObject.SetActive(false);
                lamps.Add(glow);
            }

            foreach (float z in new[] { -18f, 7f, 22.5f, 40f }) Palm(group, new Vector3(5.4f, Curb, z));
            Palm(group, new Vector3(-9f, 0f, 44f));
            Palm(group, new Vector3(11f, 0f, 45f));

            var wall = Mat("WallSand", 0.84f, 0.72f, 0.58f);
            for (int s = -1; s <= 1; s += 2)
            {
                Box("SeaWall", group, new Vector3(s * 30.5f, 0.45f, 49.7f), new Vector3(56f, 0.9f, 0.5f), wall);
            }
        }

        static void Dumpster(Transform parent, Vector3 position, Material body, Material lid)
        {
            var spot = Hideout(parent, "Dumpster", position, "Esconderse en el contenedor", -0.3f);
            Box("Body", spot, position + Vector3.up * 0.75f, new Vector3(1.8f, 1.6f, 1.3f), body);
            Box("Lid", spot, position + Vector3.up * 1.58f, new Vector3(1.9f, 0.08f, 1.4f), lid);
        }

        static Transform Hideout(Transform parent, string name, Vector3 position, string prompt, float seatHeight)
        {
            var spot = new GameObject(name).transform;
            spot.SetParent(parent);
            spot.position = position;
            spot.gameObject.AddComponent<HidingSpot>().Configure(prompt, Child("Inside", spot, Vector3.up * seatHeight));
            return spot;
        }

        static void BuildBusinesses()
        {
            var group = Group("Businesses");
            var steel = Mat("Steel", 0.62f, 0.66f, 0.70f, 0.45f);
            var teal = Mat("DoorTeal", 0.16f, 0.48f, 0.48f);

            var machine = new GameObject("Cash Machine").transform;
            machine.SetParent(group);
            machine.gameObject.AddComponent<CashMachine>();
            Box("Body", machine, new Vector3(6.25f, Curb + 0.85f, 9.9f), new Vector3(0.5f, 1.7f, 0.7f), teal);
            Box("Screen", machine, new Vector3(5.99f, Curb + 1.25f, 9.9f), new Vector3(0.04f, 0.3f, 0.44f), Mat("Screen", 0.55f, 0.90f, 0.95f, 0.6f), solid: false);
            Box("Keys", machine, new Vector3(5.97f, Curb + 0.95f, 9.9f), new Vector3(0.1f, 0.06f, 0.34f), steel, solid: false);

            // The laundry uses the yellow building.
            var laundry = new GameObject("Laundry").transform;
            laundry.SetParent(group);
            Box("Door", laundry, new Vector3(-6.38f, Curb + 1.05f, -13f), new Vector3(0.04f, 2.05f, 0.92f), teal, isStatic: false);
            
            var bubbles = new GameObject("Open").transform;
            bubbles.SetParent(laundry);
            for (int i = 0; i < 5; i++)
            {
                Box("Bubble", bubbles, new Vector3(-6.28f, 2.75f + (i % 2) * 0.12f, -13.9f + i * 0.45f), Vector3.one * (0.16f + (i % 3) * 0.06f), Mat("Screen", 0.55f, 0.90f, 0.95f, 0.6f), solid: false, isStatic: false);
            }
            bubbles.gameObject.SetActive(false);
            laundry.gameObject.AddComponent<Front>().Configure("Lavandería Espuma", 300, 35, Unlock.None, bubbles.gameObject);

            Kiosk(group, "Soda El Ancla", new Vector3(8.5f, 0f, 39.5f), -1f, Mat("WallBlue", 0.45f, 0.62f, 0.74f), 650, 80, Unlock.None);
            Kiosk(group, "Pescadería del Muelle", new Vector3(-6.3f, 0f, 46.3f), 1f, Mat("WallMint", 0.55f, 0.78f, 0.68f), 1200, 150, Unlock.FishShop);
        }

        static void Kiosk(Transform parent, string name, Vector3 position, float facing, Material wall, int price, int income, Unlock unlock)
        {
            var kiosk = new GameObject(name).transform;
            kiosk.SetParent(parent);
            var wood = Mat("Wood", 0.52f, 0.37f, 0.25f);
            var trim = Mat("Trim", 0.95f, 0.91f, 0.82f);
            Box("Body", kiosk, position + Vector3.up * 1.3f, new Vector3(2.6f, 2.6f, 3f), wall);
            Box("Roof", kiosk, position + Vector3.up * 2.7f, new Vector3(3.2f, 0.2f, 3.6f), Mat("RoofZinc", 0.56f, 0.60f, 0.62f));
            Box("Counter", kiosk, position + new Vector3(facing * 1.45f, 0.95f, 0f), new Vector3(0.5f, 0.12f, 2.6f), wood);
            Box("Shutter", kiosk, position + new Vector3(facing * 1.31f, 1.65f, 0f), new Vector3(0.06f, 1.2f, 2.4f), Mat("Metal", 0.24f, 0.27f, 0.29f), isStatic: false);

            var open = new GameObject("Open").transform;
            open.SetParent(kiosk);
            Box("Light", open, position + new Vector3(facing * 1.33f, 1.65f, 0f), new Vector3(0.06f, 1.15f, 2.35f), Mat("LampGlass", 1f, 0.90f, 0.68f), solid: false, isStatic: false);
            for (int i = 0; i < 4; i++)
            {
                var strip = Box("Awning", open, position + new Vector3(facing * 1.75f, 2.35f, -1.05f + i * 0.7f), new Vector3(1f, 0.05f, 0.7f), i % 2 == 0 ? trim : Mat("AwningRed", 0.82f, 0.30f, 0.26f), solid: false, isStatic: false);
                strip.transform.rotation = Quaternion.Euler(0f, 0f, facing * -16f);
            }
            open.gameObject.SetActive(false);
            kiosk.gameObject.AddComponent<Front>().Configure(name, price, income, unlock, open.gameObject);
        }

        static Employee[] BuildEmployees()
        {
            var group = Group("Employees");
            GameObject Person(string name, Vector3 position, float yaw, Look look)
            {
                var person = new GameObject(name).transform;
                person.SetParent(group);
                person.SetPositionAndRotation(position, Quaternion.Euler(0f, yaw, 0f));
                Character(person, look);
                person.gameObject.SetActive(false);
                return person.gameObject;
            }

            GameObject Walker(string name, Vector3 position, float yaw, Look look)
            {
                var person = Person(name, position, yaw, look);
                var agent = person.AddComponent<NavMeshAgent>();
                agent.radius = 0.3f;
                agent.height = 1.8f;
                agent.acceleration = 8f;
                agent.angularSpeed = 300f;
                agent.stoppingDistance = 0.1f;
                person.AddComponent<StreetDealer>();
                return person;
            }

            var black = Mat("HairBlack", 0.12f, 0.10f, 0.10f);
            var jeans = Mat("Jeans", 0.24f, 0.34f, 0.50f);
            return new[]
            {
                new Employee { name = "Toño", job = Job.Dealer, hiringCost = 60, dailyWage = 20, description = "vendedor",
                    body = Walker("Tono", new Vector3(-5.6f, Curb, 12.4f), 90f, new Look { Skin = Mat("SkinTan", 0.72f, 0.49f, 0.35f), Shirt = Mat("DoorTeal", 0.16f, 0.48f, 0.48f), Legs = jeans, Hair = black, Style = HairStyle.Cap, Width = 1.05f }) },
                new Employee { name = "Pulga", job = Job.Producer, hiringCost = 90, dailyWage = 30, description = "productora",
                    body = Person("Pulga", new Vector3(-8.2f, Curb, -2.95f), -20f, new Look { Skin = Mat("SkinDark", 0.42f, 0.27f, 0.20f), Shirt = Mat("GoodsYellow", 0.95f, 0.74f, 0.28f), Legs = jeans, Hair = black, Style = HairStyle.Bun, Width = 0.85f }) },
                new Employee { name = "Mosca", job = Job.Lookout, hiringCost = 50, dailyWage = 15, description = "vigilante",
                    body = Person("Mosca", new Vector3(6.05f, Curb, 21.1f), -90f, new Look { Skin = Mat("SkinLight", 0.93f, 0.74f, 0.58f), Shirt = Mat("DumpsterGreen", 0.20f, 0.40f, 0.30f), Legs = jeans, Hair = black, Style = HairStyle.Spikes, Width = 0.85f }) }
            };
        }

        static void BuildStory(TownDirectory town, GameObject player)
        {
            var group = Group("Story");
            var interactor = player.GetComponent<Interactor>();
            var story = town.gameObject.AddComponent<StoryDirector>();
            var crabRed = Mat("CrabRed", 0.78f, 0.18f, 0.16f);
            var black = Mat("HairBlack", 0.12f, 0.10f, 0.10f);

            var tenaza = new GameObject("Tenaza").transform;
            tenaza.SetParent(group);
            tenaza.SetPositionAndRotation(new Vector3(1.7f, 0f, 49.3f), Quaternion.Euler(0f, 180f, 0f));
            Character(tenaza, new Look { Skin = Mat("SkinSunburn", 0.94f, 0.56f, 0.46f), Shirt = crabRed, Legs = black, Hair = black, Style = HairStyle.Bald, Width = 1.45f });
            var collector = tenaza.gameObject.AddComponent<StoryCharacter>();
            collector.Configure("Tenaza", story);
            story.Configure(town, interactor, collector);
            Assign(interactor, ("story", story));

            void Poster(Vector3 position, float yaw, float height = 0.95f)
            {
                var poster = Box("Poster", group, position, new Vector3(0.7f, height, 0.05f), crabRed, isStatic: false);
                poster.AddComponent<GangPoster>();
                var cream = Mat("Trim", 0.95f, 0.91f, 0.82f);
                void Mark(float x, float y, float w, float h) =>
                    Box("Mark", poster.transform, position + new Vector3(x, y, 0.03f), new Vector3(w, h, 0.02f), cream, solid: false, isStatic: false);
                Mark(0f, -0.05f, 0.3f, 0.18f);
                for (int s = -1; s <= 1; s += 2)
                {
                    Mark(s * 0.22f, 0.1f, 0.12f, 0.14f);
                    Mark(s * 0.07f, 0.09f, 0.04f, 0.1f);
                    Mark(s * 0.2f, -0.1f, 0.12f, 0.03f);
                    Mark(s * 0.19f, -0.17f, 0.12f, 0.03f);
                }
                poster.transform.rotation = Quaternion.Euler(0f, yaw, 0f);
            }
            Poster(new Vector3(-35.83f, 1.75f, -32.96f), 0f);
            Poster(new Vector3(9f, 1.7f, 4.54f), 0f);
            Poster(new Vector3(-29.97f, 1.8f, 14.3f), -90f);
            Poster(new Vector3(46.96f, 1.8f, -17f), -90f);
            Poster(new Vector3(-3.6f, 0.5f, 49.41f), 180f, 0.7f);

            var ledgerSpots = new[] { new Vector3(1.5f, 0f, 58.2f), new Vector3(-1.5f, 0f, 65.2f), new Vector3(1.2f, 0f, 80.8f) };
            foreach (var spot in ledgerSpots)
            {
                var ledger = new GameObject("Ledger").transform;
                ledger.SetParent(group);
                ledger.position = spot;
                var hit = ledger.gameObject.AddComponent<BoxCollider>();
                hit.center = Vector3.up * 0.2f;
                hit.size = new Vector3(0.5f, 0.4f, 0.5f);
                var book = Child("Visual", ledger, Vector3.zero);
                Part(book, new Vector3(0f, 0.1f, 0f), new Vector3(0.45f, 0.2f, 0.45f), Mat("Wood", 0.52f, 0.37f, 0.25f));
                Part(book, new Vector3(0f, 0.235f, 0f), new Vector3(0.26f, 0.06f, 0.34f), crabRed).localRotation = Quaternion.Euler(0f, 20f, 0f);
                ledger.gameObject.AddComponent<Ledger>().Configure(story, book.gameObject);
            }

            void Guard(string name, Look look, params Vector3[] route)
            {
                var root = new GameObject(name).transform;
                root.SetParent(group);
                root.position = route[0];
                Character(root, look);
                var agent = root.gameObject.AddComponent<NavMeshAgent>();
                agent.radius = 0.3f;
                agent.height = 1.8f;
                agent.speed = 1.5f;
                agent.angularSpeed = 260f;
                agent.stoppingDistance = 0.1f;
                root.gameObject.AddComponent<GangGuard>().Configure(story, player.GetComponent<PlayerMotor>(), route, ~((1 << PlayerLayer) | (1 << 2)));
            }
            Guard("Guard A", new Look { Skin = Mat("SkinTan", 0.72f, 0.49f, 0.35f), Shirt = crabRed, Legs = black, Hair = black, Style = HairStyle.Cap, Width = 1.2f }, new Vector3(0f, 0f, 53f), new Vector3(0f, 0f, 66.5f));
            Guard("Guard B", new Look { Skin = Mat("SkinDark", 0.42f, 0.27f, 0.20f), Shirt = crabRed, Legs = black, Hair = black, Style = HairStyle.Spikes, Width = 1.1f }, new Vector3(0f, 0f, 80f), new Vector3(0f, 0f, 68.5f));
        }

        static void LampPost(Transform parent, Vector3 position, Material metal, float towardsRoad, bool wooden = false)
        {
            const float height = 4.7f;
            if (wooden)
            {
                // An old power pole that also carries the lamp.
                ArtLibrary.Spawn("modular_electricity_poles", parent, position - Vector3.up * 0.15f, 0f, 1.05f, name => name.StartsWith("preset_01"));
                poles.Add(position);
            }
            else
            {
                Cylinder("LampPost", parent, position + Vector3.up * height * 0.5f, new Vector3(0.14f, height, 0.14f), metal);
                Cylinder("LampBase", parent, position + Vector3.up * 0.25f, new Vector3(0.26f, 0.5f, 0.26f), metal);
            }
            var trunk = new GameObject("PostBody").AddComponent<BoxCollider>();
            trunk.transform.SetParent(parent);
            trunk.transform.position = position + Vector3.up * 2f;
            trunk.size = new Vector3(0.2f, 4f, 0.2f);
            var elbow = position + new Vector3(towardsRoad * 0.55f, height + 0.3f, 0f);
            Strut(parent, position + Vector3.up * (height - 0.25f), elbow, 0.055f, metal);
            Strut(parent, elbow, position + new Vector3(towardsRoad * 1.15f, height + 0.32f, 0f), 0.05f, metal);
            var head = position + new Vector3(towardsRoad * 1.35f, height + 0.27f, 0f);
            Box("LampHead", parent, head, new Vector3(0.62f, 0.12f, 0.26f), metal, solid: false);
            Box("LampBulb", parent, head - Vector3.up * 0.075f, new Vector3(0.42f, 0.05f, 0.2f), Mat("LampGlass", 1f, 0.90f, 0.68f), solid: false);

            var lamp = Child("LampLight", parent, head - Vector3.up * 0.14f).gameObject.AddComponent<Light>();
            lamp.type = LightType.Spot;
            lamp.transform.rotation = Quaternion.Euler(90f, 0f, 0f);
            lamp.spotAngle = 142f;
            lamp.innerSpotAngle = 52f;
            lamp.range = 16f;
            lamp.intensity = 105f;
            lamp.color = new Color(1f, 0.72f, 0.42f);
            LightCone(lamp.transform, 1.2f);
            lamp.gameObject.SetActive(false);
            lamps.Add(lamp);
        }

        static void Strut(Transform parent, Vector3 from, Vector3 to, float width, Material material)
        {
            var strut = Box("Strut", parent, (from + to) * 0.5f, new Vector3(width, width, Vector3.Distance(from, to) + width), material, solid: false);
            strut.transform.rotation = Quaternion.LookRotation(to - from);
        }

        static void Palm(Transform parent, Vector3 position) => Plant(parent, position, 1f, isPalm: true);

        static void BuildBounds()
        {
            var group = Group("Bounds");
            void Wall(Vector3 center, Vector3 size)
            {
                var go = new GameObject("Bound");
                go.transform.SetParent(group);
                go.transform.position = center;
                go.AddComponent<BoxCollider>().size = size;
            }
            Wall(new Vector3(-58.8f, 8f, -5f), new Vector3(1f, 20f, 114f));
            // The only way out of town is the bridge.
            foreach (float x in new[] { 58.8f, RiverEast + 0.4f })
            {
                Wall(new Vector3(x, 8f, -47.4f), new Vector3(1f, 20f, 28f));
                Wall(new Vector3(x, 8f, 15.2f), new Vector3(1f, 20f, 72f));
            }
            foreach (float z in new[] { -33.5f, -20.5f }) Wall(new Vector3(80.8f, 8f, z), new Vector3(44f, 20f, 0.5f));
            Wall(new Vector3(167f, 8f, 37.7f), new Vector3(TownEast - RiverEast + 2f, 20f, 0.5f));
            Wall(new Vector3(167f, 8f, -61.5f), new Vector3(TownEast - RiverEast + 2f, 20f, 0.5f));
            Wall(new Vector3(TownEast + 0.3f, 8f, -12f), new Vector3(0.5f, 20f, 100f));
            Wall(new Vector3(0f, 8f, -60.5f), new Vector3(120f, 20f, 1f));
            Wall(new Vector3(-30.7f, 8f, 50.3f), new Vector3(56f, 20f, 0.5f));
            Wall(new Vector3(30.7f, 8f, 50.3f), new Vector3(56f, 20f, 0.5f));
            Wall(new Vector3(-2.75f, 6f, 66f), new Vector3(0.4f, 14f, 32f));
            Wall(new Vector3(2.75f, 6f, 66f), new Vector3(0.4f, 14f, 32f));
            Wall(new Vector3(0f, 6f, 82.2f), new Vector3(6f, 14f, 0.5f));
        }

        // Player and HUD

        static GameObject BuildPlayer()
        {
            string settingsPath = Root + "/Data/MovementSettings.asset";
            var settings = AssetDatabase.LoadAssetAtPath<MovementSettings>(settingsPath);
            if (settings == null)
            {
                settings = ScriptableObject.CreateInstance<MovementSettings>();
                AssetDatabase.CreateAsset(settings, settingsPath);
            }

            int mask = ~((1 << PlayerLayer) | (1 << 2));
            var player = new GameObject("Player") { layer = PlayerLayer, tag = "Player" };
            var body = player.AddComponent<CharacterController>();
            body.height = 1.8f;
            body.center = Vector3.up * 0.9f;
            body.radius = 0.3f;
            body.stepOffset = 0.3f;
            body.skinWidth = 0.03f;
            body.minMoveDistance = 0f;

            var head = Child("Head", player.transform, Vector3.up * 1.66f);
            var cameraObject = Child("Camera", head, Vector3.zero).gameObject;
            cameraObject.tag = "MainCamera";
            var camera = cameraObject.AddComponent<Camera>();
            camera.fieldOfView = 70f;
            camera.nearClipPlane = 0.05f;
            camera.farClipPlane = 320f;
            cameraObject.AddComponent<AudioListener>();
            var hand = Child("Hand", cameraObject.transform, new Vector3(0.3f, -0.26f, 0.55f));
            hand.localRotation = Quaternion.Euler(0f, -15f, 0f);
            hand.localScale = Vector3.one * 0.7f;

            var flashlight = Child("Flashlight", cameraObject.transform, new Vector3(0.15f, -0.1f, 0.1f)).gameObject.AddComponent<Light>();
            flashlight.type = LightType.Spot;
            flashlight.spotAngle = 52f;
            flashlight.innerSpotAngle = 22f;
            flashlight.range = 18f;
            flashlight.intensity = 45f;
            flashlight.color = new Color(1f, 0.96f, 0.86f);
            flashlight.enabled = false;

            var motor = player.AddComponent<PlayerMotor>();
            Assign(motor, ("settings", settings), ("head", head));
            SetMask(motor, "obstacleMask", mask);
            var look = player.AddComponent<PlayerLook>();
            Assign(look, ("head", head));
            Assign(cameraObject.AddComponent<CameraBob>(), ("motor", motor));
            var inventory = player.AddComponent<PlayerInventory>();
            Assign(inventory, ("view", cameraObject.transform), ("hand", hand));
            SetMask(inventory, "obstacleMask", mask);
            var interactor = player.AddComponent<Interactor>();
            var wallet = player.AddComponent<PlayerWallet>();
            var messages = player.AddComponent<PlayerMessages>();
            var phone = player.AddComponent<Phone>();
            SetMask(interactor, "mask", mask);
            var actions = AssetDatabase.LoadAssetAtPath<InputActionAsset>(Root + "/Input/InputSystem_Actions.inputactions");
            var input = player.AddComponent<PlayerInputReader>();
            Assign(interactor, ("view", cameraObject.transform), ("inventory", inventory), ("wallet", wallet), ("messages", messages), ("input", input));
            Assign(input, ("actions", actions), ("motor", motor), ("look", look),
                ("interactor", interactor), ("inventory", inventory), ("flashlight", flashlight), ("phone", phone));

            PrefabUtility.SaveAsPrefabAssetAndConnect(player, Root + "/Prefabs/Player.prefab", InteractionMode.AutomatedAction);
            return player;
        }

        static void BuildHud(GameObject player, TownDirectory town)
        {
            string panelPath = Root + "/UI/HudPanel.asset";
            var panel = AssetDatabase.LoadAssetAtPath<PanelSettings>(panelPath);
            if (panel == null)
            {
                panel = ScriptableObject.CreateInstance<PanelSettings>();
                AssetDatabase.CreateAsset(panel, panelPath);
            }
            panel.themeStyleSheet = AssetDatabase.LoadAssetAtPath<ThemeStyleSheet>(Root + "/UI/HudTheme.tss");
            panel.scaleMode = PanelScaleMode.ScaleWithScreenSize;
            panel.referenceResolution = new Vector2Int(1920, 1080);
            panel.match = 1f;
            EditorUtility.SetDirty(panel);

            var hud = new GameObject("HUD");
            var document = hud.AddComponent<UIDocument>();
            document.panelSettings = panel;
            document.visualTreeAsset = AssetDatabase.LoadAssetAtPath<VisualTreeAsset>(Root + "/UI/Hud.uxml");
            var input = player.GetComponent<PlayerInputReader>();
            var inventory = player.GetComponent<PlayerInventory>();
            var objective = hud.AddComponent<Objective>();
            Assign(objective, ("player", player.GetComponent<Interactor>()), ("town", town));
            Assign(hud.AddComponent<HudView>(), ("input", input), ("inventory", inventory), ("interactor", player.GetComponent<Interactor>()),
                ("wallet", player.GetComponent<PlayerWallet>()), ("messages", player.GetComponent<PlayerMessages>()), ("objective", objective), ("town", town));
            Assign(hud.AddComponent<MixingView>(), ("input", input));
            Assign(hud.AddComponent<ShopView>(), ("input", input));
            Assign(hud.AddComponent<DialogueView>(), ("input", input));
            Assign(hud.AddComponent<PhoneView>(), ("input", input), ("map", DrawMap(TownMap.PuertoCalma, "TownMap")), ("secondMap", DrawMap(TownMap.Ladrillal, "TownMap-Ladrillal")));
            Assign(hud.AddComponent<StorageView>(), ("input", input));
            Assign(hud.AddComponent<BankView>(), ("input", input));
            hud.AddComponent<StaticWords>();
            Assign(hud.AddComponent<AlertView>(), ("law", town.GetComponent<LawSystem>()));
        }

        // Items

        static ItemDefinition BuildItem(string id, string displayName, Color color, int maxStack, System.Action<Transform, Material> buildVisual, ItemKind kind)
        {
            string dataPath = Root + "/Data/" + id + ".asset";
            var item = AssetDatabase.LoadAssetAtPath<ItemDefinition>(dataPath);
            if (item == null)
            {
                item = ScriptableObject.CreateInstance<ItemDefinition>();
                AssetDatabase.CreateAsset(item, dataPath);
            }

            var go = new GameObject(id);
            var visual = Child("Visual", go.transform, Vector3.zero);
            buildVisual(visual, Mat("Item" + id, color.r, color.g, color.b, 0.35f));
            go.AddComponent<BoxCollider>().size = new Vector3(0.24f, 0.24f, 0.24f);
            var body = go.AddComponent<Rigidbody>();
            body.mass = 0.5f;
            body.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
            Assign(go.AddComponent<ItemPickup>(), ("item", item), ("visual", visual));
            var prefab = PrefabUtility.SaveAsPrefabAsset(go, Root + "/Prefabs/" + id + ".prefab");
            Object.DestroyImmediate(go);

            item.Configure(displayName, maxStack, color, prefab, kind);
            EditorUtility.SetDirty(item);
            return item;
        }

        static ProductLine BuildProduct(string name, float value, ProductEffect effect, Unlock unlock, Color looseColor, Color packedColor, ItemDefinition ingredient)
        {
            var loose = BuildItem(name, name, looseColor, 20, CrystalVisual, ItemKind.Loose);
            var packed = BuildItem(name + "Empacada", "Bolsita de " + name, packedColor, 20, PouchVisual, ItemKind.Packed);
            loose.ConfigureProduct(name, value, effect, packed);
            packed.ConfigureProduct(name, value, effect, null);
            return new ProductLine { ingredient = ingredient, loose = loose, packed = packed, unlock = unlock };
        }

        static void AlgaeVisual(Transform parent, Material material)
        {
            for (int i = 0; i < 5; i++)
            {
                var strand = Part(parent, new Vector3((i - 2) * 0.035f, 0f, (i % 2) * 0.03f), new Vector3(0.025f, 0.22f - Mathf.Abs(i - 2) * 0.03f, 0.05f), material);
                strand.localRotation = Quaternion.Euler(0f, i * 25f, (2 - i) * 9f);
            }
        }

        static void BottleVisual(Transform parent, Material material)
        {
            Part(parent, new Vector3(0f, -0.03f, 0f), new Vector3(0.11f, 0.17f, 0.11f), material);
            Part(parent, new Vector3(0f, 0.07f, 0f), new Vector3(0.05f, 0.06f, 0.05f), material);
            Part(parent, new Vector3(0f, 0.11f, 0f), new Vector3(0.06f, 0.03f, 0.06f), Mat("Trim", 0.95f, 0.91f, 0.82f));
            Part(parent, new Vector3(0f, -0.03f, 0f), new Vector3(0.115f, 0.07f, 0.115f), Mat("Trim", 0.95f, 0.91f, 0.82f));
        }

        static void LeafVisual(Transform parent, Material material)
        {
            for (int i = 0; i < 4; i++)
            {
                var leaf = Part(parent, Quaternion.Euler(0f, i * 90f, 0f) * new Vector3(0f, 0.02f, 0.06f), new Vector3(0.08f, 0.015f, 0.12f), material);
                leaf.localRotation = Quaternion.Euler(0f, i * 90f, 0f) * Quaternion.Euler(-35f, 0f, 0f);
            }
            Part(parent, new Vector3(0f, -0.05f, 0f), new Vector3(0.02f, 0.13f, 0.02f), material);
        }

        static void CoconutVisual(Transform parent, Material material)
        {
            var shell = Mat("PalmTrunk", 0.58f, 0.44f, 0.30f);
            Part(parent, new Vector3(0f, -0.05f, 0f), new Vector3(0.18f, 0.1f, 0.18f), shell);
            Part(parent, new Vector3(0f, -0.05f, 0f), new Vector3(0.18f, 0.1f, 0.18f), shell).localRotation = Quaternion.Euler(0f, 45f, 0f);
            Part(parent, new Vector3(0f, 0.005f, 0f), new Vector3(0.15f, 0.03f, 0.15f), material).localRotation = Quaternion.Euler(0f, 22f, 0f);
            Part(parent, new Vector3(0.01f, 0.03f, 0f), new Vector3(0.09f, 0.03f, 0.08f), material).localRotation = Quaternion.Euler(0f, 60f, 0f);
        }

        static void BagsVisual(Transform parent, Material material)
        {
            for (int i = 0; i < 3; i++)
            {
                var bag = Part(parent, new Vector3(0f, -0.09f + i * 0.025f, 0f), new Vector3(0.2f, 0.018f, 0.16f), material);
                bag.localRotation = Quaternion.Euler(0f, i * 11f, 0f);
            }
        }

        static void SeedVisual(Transform parent, Material material)
        {
            for (int i = 0; i < 6; i++)
            {
                var seed = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                Object.DestroyImmediate(seed.GetComponent<Collider>());
                seed.transform.SetParent(parent, false);
                seed.transform.localPosition = new Vector3((i % 3 - 1) * 0.035f, -0.03f + i / 3 * 0.018f, (i / 3 - 0.5f) * 0.04f);
                seed.transform.localRotation = Quaternion.Euler(i * 13f, i * 61f, 0f);
                seed.transform.localScale = new Vector3(0.026f, 0.02f, 0.038f);
                seed.GetComponent<Renderer>().sharedMaterial = material;
            }
        }

        static void CrystalVisual(Transform parent, Material material)
        {
            for (int i = 0; i < 5; i++)
            {
                float angle = i * 72f;
                var shard = Part(parent, Quaternion.Euler(0f, angle, 0f) * new Vector3(0f, -0.02f + (i % 2) * 0.02f, 0.045f), new Vector3(0.05f, 0.12f + (i % 3) * 0.04f, 0.05f), material);
                shard.localRotation = Quaternion.Euler(18f, angle, 12f);
            }
        }

        static void PouchVisual(Transform parent, Material material)
        {
            Part(parent, new Vector3(0f, -0.02f, 0f), new Vector3(0.15f, 0.16f, 0.06f), material);
            Part(parent, new Vector3(0f, 0.075f, 0f), new Vector3(0.16f, 0.035f, 0.03f), Mat("Trim", 0.95f, 0.91f, 0.82f));
            Part(parent, new Vector3(0f, -0.02f, 0f), new Vector3(0.08f, 0.08f, 0.065f), Mat("Trim", 0.95f, 0.91f, 0.82f));
        }

        static void Place(ItemDefinition item, Vector3 position, int count)
        {
            var instance = (GameObject)PrefabUtility.InstantiatePrefab(item.WorldPrefab);
            instance.transform.position = position;
            instance.GetComponent<ItemPickup>().SetCount(count);
            EditorUtility.SetDirty(instance.GetComponent<ItemPickup>());
            PrefabUtility.RecordPrefabInstancePropertyModifications(instance.GetComponent<ItemPickup>());
        }

        // Helpers

        static Transform Group(string name)
        {
            var group = new GameObject(name).transform;
            group.SetParent(level);
            return group;
        }

        static Transform Child(string name, Transform parent, Vector3 localPosition)
        {
            var child = new GameObject(name).transform;
            child.SetParent(parent, false);
            child.localPosition = localPosition;
            return child;
        }

        static GameObject Box(string name, Transform parent, Vector3 center, Vector3 size, Material material, bool solid = true, bool isStatic = true)
        {
            var box = GameObject.CreatePrimitive(PrimitiveType.Cube);
            box.name = name;
            box.transform.SetParent(parent);
            box.transform.position = center;
            box.transform.localScale = size;
            box.GetComponent<Renderer>().sharedMaterial = material;
            if (!solid) Object.DestroyImmediate(box.GetComponent<Collider>());
            box.isStatic = isStatic;
            return box;
        }

        static GameObject Cylinder(string name, Transform parent, Vector3 center, Vector3 size, Material material)
        {
            var cylinder = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            Object.DestroyImmediate(cylinder.GetComponent<Collider>());
            cylinder.name = name;
            cylinder.transform.SetParent(parent);
            cylinder.transform.position = center;
            cylinder.transform.localScale = new Vector3(size.x, size.y / 2f, size.z);
            cylinder.GetComponent<Renderer>().sharedMaterial = material;
            return cylinder;
        }

        static Transform Part(Transform parent, Vector3 localPosition, Vector3 size, Material material)
        {
            var part = GameObject.CreatePrimitive(PrimitiveType.Cube);
            Object.DestroyImmediate(part.GetComponent<Collider>());
            part.name = "Part";
            part.transform.SetParent(parent, false);
            part.transform.localPosition = localPosition;
            part.transform.localScale = size;
            part.GetComponent<Renderer>().sharedMaterial = material;
            return part.transform;
        }

        static void Table(Transform parent, Vector3 floorCenter, Vector3 size, Material material)
        {
            Box("TableTop", parent, floorCenter + Vector3.up * (size.y - 0.04f), new Vector3(size.x, 0.08f, size.z), material);
            for (int i = 0; i < 4; i++)
            {
                float x = (i % 2 == 0 ? -1f : 1f) * (size.x / 2f - 0.08f);
                float z = (i < 2 ? -1f : 1f) * (size.z / 2f - 0.08f);
                Box("TableLeg", parent, floorCenter + new Vector3(x, (size.y - 0.08f) / 2f, z), new Vector3(0.08f, size.y - 0.08f, 0.08f), material);
            }
        }

        static Material Mat(string name, float r, float g, float b, float smoothness = 0.08f)
        {
            string path = Root + "/Materials/" + name + ".mat";
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material == null)
            {
                material = new Material(Shader.Find("Universal Render Pipeline/Lit"));
                AssetDatabase.CreateAsset(material, path);
            }
            material.SetColor("_BaseColor", new Color(r, g, b));
            material.SetFloat("_Smoothness", smoothness);
            material.enableInstancing = true;
            EditorUtility.SetDirty(material);
            return material;
        }

        static void Assign(Object target, params (string field, Object value)[] values)
        {
            var serialized = new SerializedObject(target);
            foreach (var (field, value) in values)
            {
                var property = serialized.FindProperty(field);
                if (property == null || value == null) throw new System.InvalidOperationException($"{target.GetType().Name}.{field} could not be assigned");
                property.objectReferenceValue = value;
            }
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        static void SetMask(Object target, string field, int mask)
        {
            var serialized = new SerializedObject(target);
            serialized.FindProperty(field).intValue = mask;
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }
    }
}
