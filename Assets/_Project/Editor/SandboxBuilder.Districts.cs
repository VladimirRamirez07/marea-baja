using System.IO;
using System.Linq;
using MareaBaja.Core;
using MareaBaja.Gameplay;
using UnityEditor;
using UnityEngine;

namespace MareaBaja.EditorTools
{
    /// <summary>The districts around the main street, the rain and the map of the phone.</summary>
    public static partial class SandboxBuilder
    {
        const float TerraceHeight = 3.5f;
        const float TerraceEdge = -47.05f;

        static void BuildDistricts(Goods goods)
        {
            BuildRoads();
            BuildPlaza(goods);
            BuildHill();
            BuildShipyard();
            BuildBeach();
            BuildBusLine();
            BuildHorizon();
        }

        /// <summary>Builds something at the origin, facing north, and then moves it to its place.</summary>
        static Transform Assembly(Transform parent, string name, Vector3 position, float yaw, System.Action<Transform> build)
        {
            var root = new GameObject(name).transform;
            root.SetParent(parent);
            build(root);
            root.SetPositionAndRotation(position, Quaternion.Euler(0f, yaw, 0f));
            return root;
        }

        static void BuildRoads()
        {
            var group = Group("Roads");
            var asphalt = Mat("Asphalt", 0.27f, 0.28f, 0.30f);
            var walk = Mat("Sidewalk", 0.66f, 0.63f, 0.58f);
            var paint = Mat("RoadPaint", 0.90f, 0.84f, 0.62f);
            var metal = Mat("Metal", 0.24f, 0.27f, 0.29f);

            Box("Road", group, new Vector3(0f, -0.25f, -27f), new Vector3(79f, 0.5f, 7f), asphalt);
            Box("Sidewalk", group, new Vector3(0f, Curb - 0.25f, -31.75f), new Vector3(84f, 0.5f, 2.5f), walk);
            for (float x = -28f; x <= 28f; x += 5.6f) Box("Line", group, new Vector3(x, 0.005f, -27f), new Vector3(2f, 0.01f, 0.15f), paint, solid: false);
            for (int s = -1; s <= 1; s += 2)
            {
                Box("Sidewalk", group, new Vector3(s * 19.5f, Curb - 0.25f, -22.25f), new Vector3(26f, 0.5f, 2.5f), walk);
                Box("Road", group, new Vector3(s * 36f, -0.25f, 6.4f), new Vector3(7f, 0.5f, 59.8f), asphalt);
                Box("Sidewalk", group, new Vector3(s * 31.25f, Curb - 0.25f, 7.65f), new Vector3(2.5f, 0.5f, 57.3f), walk);
                // On the east side the avenue goes on towards the bridge.
                if (s < 0) Box("Sidewalk", group, new Vector3(-40.75f, Curb - 0.25f, 2.9f), new Vector3(2.5f, 0.5f, 66.8f), walk);
                else Box("Sidewalk", group, new Vector3(40.75f, Curb - 0.25f, 6.4f), new Vector3(2.5f, 0.5f, 59.8f), walk);
                for (float z = -19f; z < 35f; z += 5f) Box("Line", group, new Vector3(s * 36f, 0.005f, z), new Vector3(0.15f, 0.01f, 2f), paint, solid: false);

                foreach (float z in new[] { -12f, 4f, 20f, 34f }) LampPost(group, new Vector3(s * 32.9f, Curb, z), metal, s);
                foreach (float x in new[] { 12f, 26f })
                {
                    Assembly(group, "Avenue Lamp", new Vector3(s * x, Curb, -22.9f), 90f, root => LampPost(root, Vector3.zero, metal, 1f));
                }
            }

            Car(group, new Vector3(13.5f, 0f, -24.6f), 90f, Mat("TaxiRed", 0.80f, 0.20f, 0.16f), taxi: true);
            Car(group, new Vector3(-20f, 0f, -24.6f), 90f, Mat("WallMint", 0.55f, 0.78f, 0.68f));
            Car(group, new Vector3(-38.4f, 0f, 2f), 0f, Mat("WallYellow", 0.93f, 0.76f, 0.42f));
            Car(group, new Vector3(33.7f, 0f, 9f), 180f, Mat("WallBlue", 0.45f, 0.62f, 0.74f));
            Car(group, new Vector3(-2.75f, 0f, 14.5f), 0f, Mat("CarGray", 0.42f, 0.43f, 0.42f));
        }

        /// <summary>A house with its front at the given point. Windows on the front and the back, and a sloped or flat roof.</summary>
        static void House(Transform parent, string name, Vector3 front, float yaw, float width, float height, float depth, Material wall, bool sloped, Material roof = null)
        {
            Assembly(parent, name, front, yaw, root =>
            {
                var trim = Mat("Trim", 0.95f, 0.91f, 0.82f);
                var glass = Mat("Glass", 0.20f, 0.32f, 0.38f, 0.8f);
                Box("Body", root, new Vector3(0f, height / 2f - 0.1f, -depth / 2f), new Vector3(width, height + 0.2f, depth), wall);
                Box("Plinth", root, new Vector3(0f, 0.25f, -depth / 2f), new Vector3(width + 0.1f, 0.6f, depth + 0.1f), Mat("Plinth", 0.45f, 0.42f, 0.40f));

                if (sloped)
                {
                    var zinc = roof != null ? roof : Mat("RoofZinc", 0.56f, 0.60f, 0.62f);
                    for (int s = -1; s <= 1; s += 2)
                    {
                        float slope = depth / 2f + 0.5f;
                        var side = Box("Roof", root, new Vector3(0f, height + 0.62f, -depth / 2f + s * slope * 0.48f), new Vector3(width + 0.6f, 0.14f, slope * 1.05f), zinc);
                        side.transform.rotation = Quaternion.Euler(s * 20f, 0f, 0f);
                        Box("Gable", root, new Vector3(s * (width / 2f - 0.1f), height + 0.3f, -depth / 2f), new Vector3(0.2f, 0.6f, depth * 0.62f), wall, solid: false);
                    }
                }
                else
                {
                    Box("Parapet", root, new Vector3(0f, height + 0.15f, -depth / 2f), new Vector3(width + 0.3f, 0.3f, depth + 0.3f), trim);
                    Box("RoofTop", root, new Vector3(0f, height + 0.29f, -depth / 2f), new Vector3(width - 0.3f, 0.06f, depth - 0.3f), Mat("RoofFlat", 0.55f, 0.50f, 0.46f), solid: false);
                }

                int floors = Mathf.Max(1, Mathf.FloorToInt(height / 2.9f));
                int columns = Mathf.Max(2, Mathf.FloorToInt(width / 2.6f));
                for (int f = 0; f < floors; f++)
                {
                    for (int c = 0; c < columns; c++)
                    {
                        float x = (c - (columns - 1) / 2f) * 2.6f;
                        float y = 1.6f + f * 2.7f;
                        Box("BackWindow", root, new Vector3(x, y, -depth), new Vector3(1.1f, 1.1f, 0.1f), glass, solid: false);
                        bool isDoor = f == 0 && (columns % 2 == 1 ? c == columns / 2 : false);
                        if (isDoor) continue;
                        if (f == 0 && columns % 2 == 0 && Mathf.Abs(x) < 2.6f) x = Mathf.Sign(x) * 1.75f;
                        Box("WindowFrame", root, new Vector3(x, y, 0f), new Vector3(1.3f, 1.3f, 0.14f), trim, solid: false);
                        Box("Window", root, new Vector3(x, y, 0f), new Vector3(1.1f, 1.1f, 0.18f), glass, solid: false);
                    }
                }
                Box("DoorFrame", root, new Vector3(0f, 1.1f, 0f), new Vector3(1.2f, 2.25f, 0.14f), trim);
                Box("Door", root, new Vector3(0f, 1.03f, 0f), new Vector3(0.96f, 2.1f, 0.2f), Mat("DoorBrown", 0.40f, 0.26f, 0.20f));
            });
        }

        static void Tree(Transform parent, Vector3 position, float size = 1f) => Plant(parent, position, size, isPalm: false);

        static void Bench(Transform parent, Vector3 position, float yaw)
        {
            Assembly(parent, "Bench", position, yaw, root =>
            {
                var wood = Mat("Wood", 0.52f, 0.37f, 0.25f);
                var metal = Mat("Metal", 0.24f, 0.27f, 0.29f);
                Box("Seat", root, new Vector3(0f, 0.45f, 0f), new Vector3(1.8f, 0.08f, 0.5f), wood);
                Box("Back", root, new Vector3(0f, 0.8f, -0.24f), new Vector3(1.8f, 0.35f, 0.06f), wood);
                for (int s = -1; s <= 1; s += 2) Box("Leg", root, new Vector3(s * 0.7f, 0.2f, 0f), new Vector3(0.1f, 0.42f, 0.4f), metal);
            });
        }

        // Plaza

        static void BuildPlaza(Goods goods)
        {
            var group = Group("Plaza");
            var tile = Mat("PlazaTile", 0.78f, 0.60f, 0.47f);
            var trim = Mat("Trim", 0.95f, 0.91f, 0.82f);
            var metal = Mat("Metal", 0.24f, 0.27f, 0.29f);
            Box("Plaza", group, new Vector3(0f, Curb - 0.25f, -46f), new Vector3(47f, 0.5f, 26f), tile);

            BuildChurch(group);
            BuildBandstand(group, new Vector3(0f, Curb, -43.5f));
            BuildMarket(group, goods);
            BuildPoliceStation(group);

            House(group, "West Corner", new Vector3(-33f, Curb, -33f), 0f, 12f, 4.4f, 8f, Mat("WallMint", 0.55f, 0.78f, 0.68f), sloped: true);
            House(group, "East Corner", new Vector3(33f, Curb, -33f), 0f, 12f, 6.6f, 8f, Mat("WallYellow", 0.93f, 0.76f, 0.42f), sloped: false);
            foreach (float x in new[] { -8f, 8f })
            {
                Tree(group, new Vector3(x, Curb, -37.5f));
                Tree(group, new Vector3(x, Curb, -49.5f), 1.2f);
                Bench(group, new Vector3(x, Curb, -43.5f), x < 0f ? 90f : -90f);
                LampPost(group, new Vector3(x * 0.62f, Curb, -48f), metal, x < 0f ? 1f : -1f);
                LampPost(group, new Vector3(x * 0.62f, Curb, -38.5f), metal, x < 0f ? 1f : -1f);
                LampPost(group, new Vector3(x * 1.55f, Curb, -42f), metal, x < 0f ? -1f : 1f);
                Box("Planter", group, new Vector3(x, Curb + 0.2f, -37.5f), new Vector3(1.4f, 0.45f, 1.4f), trim);
            }
        }

        static void BuildChurch(Transform plaza)
        {
            Assembly(plaza, "Church", new Vector3(0f, Curb, -53f), 0f, root =>
            {
                var white = Mat("ChurchWhite", 0.95f, 0.93f, 0.88f);
                var blue = Mat("WallBlue", 0.45f, 0.62f, 0.74f);
                var zinc = Mat("RoofZinc", 0.56f, 0.60f, 0.62f);
                var glass = Mat("Glass", 0.20f, 0.32f, 0.38f, 0.8f);
                Box("Body", root, new Vector3(0f, 2.9f, -3f), new Vector3(9f, 6f, 6f), white);
                for (int s = -1; s <= 1; s += 2)
                {
                    var side = Box("Roof", root, new Vector3(s * 2.35f, 7f, -3f), new Vector3(5.6f, 0.16f, 6.6f), zinc);
                    side.transform.rotation = Quaternion.Euler(0f, 0f, s * -26f);
                    Box("Tower", root, new Vector3(s * 4.1f, 4.2f, 0.2f), new Vector3(1.9f, 8.6f, 1.9f), white);
                    Box("TowerTrim", root, new Vector3(s * 4.1f, 8.6f, 0.2f), new Vector3(2.15f, 0.25f, 2.15f), blue, solid: false);
                    Box("Belfry", root, new Vector3(s * 4.1f, 7.5f, 0.2f), new Vector3(1.94f, 1.2f, 0.9f), glass, solid: false);
                    var cap = Box("Spire", root, new Vector3(s * 4.1f, 9.1f, 0.2f), new Vector3(1.3f, 1.3f, 1.3f), blue, solid: false);
                    cap.transform.rotation = Quaternion.Euler(45f, 0f, 45f);
                    Box("SideWindow", root, new Vector3(s * 1.95f, 2.2f, 0f), new Vector3(0.8f, 2f, 0.16f), glass, solid: false);
                }
                var pediment = Box("Pediment", root, new Vector3(0f, 6f, -0.14f), new Vector3(4.6f, 4.6f, 0.3f), white, solid: false);
                pediment.transform.rotation = Quaternion.Euler(0f, 0f, 45f);
                var rose = Box("RoseWindow", root, new Vector3(0f, 5.6f, 0.06f), new Vector3(1.1f, 1.1f, 0.1f), glass, solid: false);
                rose.transform.rotation = Quaternion.Euler(0f, 0f, 45f);
                Box("DoorFrame", root, new Vector3(0f, 1.7f, 0f), new Vector3(2.3f, 3.4f, 0.16f), blue);
                Box("Door", root, new Vector3(0f, 1.55f, 0f), new Vector3(1.9f, 3.1f, 0.24f), Mat("DoorBrown", 0.40f, 0.26f, 0.20f));
                Box("Step", root, new Vector3(0f, 0.08f, 0.9f), new Vector3(4f, 0.2f, 1.2f), Mat("Sidewalk", 0.66f, 0.63f, 0.58f));
            });
        }

        static void BuildBandstand(Transform plaza, Vector3 position)
        {
            Assembly(plaza, "Bandstand", position, 0f, root =>
            {
                var trim = Mat("Trim", 0.95f, 0.91f, 0.82f);
                var red = Mat("AwningRed", 0.82f, 0.30f, 0.26f);
                Cylinder("Base", root, new Vector3(0f, 0.12f, 0f), new Vector3(5.6f, 0.13f, 5.6f), Mat("Sidewalk", 0.66f, 0.63f, 0.58f));
                for (int i = 0; i < 6; i++)
                {
                    var direction = Quaternion.Euler(0f, 30f + i * 60f, 0f) * Vector3.forward * 2.4f;
                    Box("Post", root, direction + Vector3.up * 1.6f, new Vector3(0.16f, 2.8f, 0.16f), trim);
                }
                for (int i = 0; i < 4; i++)
                {
                    float w = 6f - i * 1.5f;
                    Cylinder("Canopy", root, new Vector3(0f, 3.05f + i * 0.32f, 0f), new Vector3(w, 0.16f, w), i % 2 == 0 ? red : trim);
                }
            });
        }

        static void BuildMarket(Transform plaza, Goods goods)
        {
            var colors = new[] { Mat("AwningRed", 0.82f, 0.30f, 0.26f), Mat("DoorTeal", 0.16f, 0.48f, 0.48f), Mat("GoodsYellow", 0.95f, 0.74f, 0.28f) };
            for (int i = 0; i < 3; i++) Stall(plaza, new Vector3(-17f, Curb, -37.5f - i * 4.6f), colors[i], i);

            var keeper = new GameObject("Don Chepe").transform;
            keeper.SetParent(plaza);
            keeper.SetPositionAndRotation(new Vector3(-17.6f, Curb, -42.1f), Quaternion.Euler(0f, 90f, 0f));
            Character(keeper, new Look
            {
                Skin = Mat("SkinTan", 0.72f, 0.49f, 0.35f), Shirt = Mat("ChurchWhite", 0.95f, 0.93f, 0.88f), Legs = Mat("Khaki", 0.74f, 0.66f, 0.50f),
                Hair = Mat("HairGray", 0.72f, 0.72f, 0.74f), Style = HairStyle.StrawHat, Width = 1.2f
            });
            // The basket is part of the shop, so the stall can be used from any angle.
            Box("Basket", keeper, new Vector3(-16.2f, Curb + 1.12f, -41.3f), new Vector3(0.5f, 0.3f, 0.6f), Mat("Wood", 0.52f, 0.37f, 0.25f), isStatic: false);
            keeper.gameObject.AddComponent<Shop>().Configure("Don Chepe", new[]
            {
                new ShopOffer { item = goods.Brisa.ingredient, count = 1, price = 4 },
                new ShopOffer { item = goods.Bags, count = 10, price = 2 },
                new ShopOffer { item = goods.Coconut, count = 1, price = 2 },
                new ShopOffer { item = goods.Mint, count = 1, price = 1 },
                new ShopOffer { item = goods.Syrup, count = 1, price = 1 },
                new ShopOffer { item = goods.Coral.ingredient, count = 1, price = 9, requires = Unlock.Coral },
                new ShopOffer { item = goods.Trueno.ingredient, count = 1, price = 15, requires = Unlock.Trueno }
            }, goods.Brisa.ingredient, goods.Bags);
        }

        static void Stall(Transform plaza, Vector3 position, Material color, int variant)
        {
            Assembly(plaza, "Stall", position, 90f, root =>
            {
                var wood = Mat("Wood", 0.52f, 0.37f, 0.25f);
                var trim = Mat("Trim", 0.95f, 0.91f, 0.82f);
                var fruit = new[] { Mat("GoodsYellow", 0.95f, 0.74f, 0.28f), Mat("AwningRed", 0.82f, 0.30f, 0.26f), Mat("TreeLeaf", 0.24f, 0.50f, 0.28f), Mat("ContainerOrange", 0.88f, 0.48f, 0.20f) };
                Box("Counter", root, new Vector3(0f, 0.48f, 0.8f), new Vector3(3.4f, 0.96f, 0.8f), wood);
                for (int i = 0; i < 4; i++)
                {
                    Box("Post", root, new Vector3(i % 2 == 0 ? 1.65f : -1.65f, 1.3f, i < 2 ? 1.1f : -1.1f), new Vector3(0.1f, 2.6f, 0.1f), wood);
                }
                for (int i = 0; i < 5; i++)
                {
                    var strip = Box("Awning", root, new Vector3(-1.44f + i * 0.72f, 2.62f, 0.15f), new Vector3(0.72f, 0.06f, 3.1f), i % 2 == 0 ? color : trim);
                    strip.transform.rotation = Quaternion.Euler(9f, 0f, 0f);
                }
                for (int i = 0; i < 9; i++)
                {
                    if (i % 3 == 2 && variant == 1) continue;
                    Box("Fruit", root, new Vector3(-1.4f + i * 0.35f, 1.04f, 0.72f + (i % 2) * 0.18f), Vector3.one * 0.17f, fruit[(i / 2 + variant) % fruit.Length], solid: false);
                }
                Box("Crate", root, new Vector3(1.1f, 0.25f, 1.65f), new Vector3(0.8f, 0.5f, 0.55f), wood);
            });
        }

        static void BuildPoliceStation(Transform plaza)
        {
            House(plaza, "Police Station", new Vector3(16f, Curb, -43f), -90f, 12f, 4.6f, 7f, Mat("PoliceWall", 0.72f, 0.78f, 0.86f), sloped: false);
            Assembly(plaza, "Police Sign", new Vector3(15.9f, Curb, -43f), -90f, root =>
            {
                Box("Sign", root, new Vector3(0f, 3.5f, 0f), new Vector3(3.2f, 0.8f, 0.16f), Mat("PoliceNavy", 0.16f, 0.22f, 0.36f), solid: false);
                var star = Mat("GoodsYellow", 0.95f, 0.74f, 0.28f);
                for (int i = 0; i < 2; i++)
                {
                    var half = Box("Star", root, new Vector3(0f, 3.5f, 0.09f), new Vector3(0.42f, 0.42f, 0.06f), star, solid: false);
                    half.transform.rotation = Quaternion.Euler(0f, 0f, i * 45f);
                }
                Box("FlagPole", root, new Vector3(3.6f, 3f, 1.6f), new Vector3(0.1f, 6f, 0.1f), Mat("Steel", 0.62f, 0.66f, 0.70f, 0.45f));
                Box("Flag", root, new Vector3(4.25f, 5.5f, 1.6f), new Vector3(1.2f, 0.8f, 0.04f), Mat("DoorTeal", 0.16f, 0.48f, 0.48f), solid: false);
            });
            Car(plaza, new Vector3(19f, 0f, -24.6f), 90f, Mat("PoliceNavy", 0.16f, 0.22f, 0.36f), taxi: true);
        }

        // Hill

        static void BuildHill()
        {
            var group = Group("Mirador");
            var grass = Mat("Grass", 0.46f, 0.60f, 0.34f);
            var stone = Mat("Plinth", 0.45f, 0.42f, 0.40f);
            var walk = Mat("Sidewalk", 0.66f, 0.63f, 0.58f);
            var trim = Mat("Trim", 0.95f, 0.91f, 0.82f);
            Box("Grass", group, new Vector3(-50.5f, -0.52f, 5f), new Vector3(17f, 1f, 74f), grass, solid: false);
            Box("Grass", group, new Vector3(-18.3f, -0.52f, 7f), new Vector3(9.5f, 1f, 56f), grass, solid: false);

            Box("Terrace", group, new Vector3(-53f, TerraceHeight / 2f - 0.1f, 11f), new Vector3(12f, TerraceHeight + 0.1f, 46f), stone);
            Box("TerracePath", group, new Vector3(-48.7f, TerraceHeight - 0.05f, 11f), new Vector3(3.4f, 0.1f, 46f), walk);

            float[] stairs = { 4f, 24f };
            const int steps = 14;
            foreach (float z in stairs)
            {
                for (int i = 0; i < steps; i++)
                {
                    float top = (i + 1) * TerraceHeight / steps;
                    Box("Step", group, new Vector3(-42.18f - i * 0.36f, top / 2f, z), new Vector3(0.36f, top, 2.4f), walk);
                }
                for (int s = -1; s <= 1; s += 2)
                {
                    var rail = Box("StairRail", group, new Vector3(-44.5f, TerraceHeight / 2f + 1f, z + s * 1.25f), new Vector3(6.1f, 0.1f, 0.1f), trim, solid: false);
                    rail.transform.rotation = Quaternion.Euler(0f, 0f, -34.8f);
                }
            }

            void Rail(float from, float to)
            {
                float length = to - from;
                Box("Rail", group, new Vector3(TerraceEdge, TerraceHeight + 0.95f, (from + to) / 2f), new Vector3(0.1f, 0.1f, length), trim);
                int posts = Mathf.CeilToInt(length / 1.6f);
                for (int i = 0; i <= posts; i++) Box("RailPost", group, new Vector3(TerraceEdge, TerraceHeight + 0.47f, from + length * i / posts), new Vector3(0.1f, 0.95f, 0.1f), trim);
            }
            Rail(-12f, 2.8f);
            Rail(5.2f, 22.8f);
            Rail(25.2f, 34f);

            House(group, "Hill A", new Vector3(-50.4f, TerraceHeight, -5.5f), 90f, 8.5f, 3.4f, 6f, Mat("WallCoral", 0.90f, 0.53f, 0.42f), sloped: true);
            House(group, "Hill B", new Vector3(-50.4f, TerraceHeight, 5.5f), 90f, 9f, 3.4f, 6f, Mat("WallLilac", 0.68f, 0.58f, 0.74f), sloped: true);
            House(group, "Hill C", new Vector3(-50.4f, TerraceHeight, 16.5f), 90f, 9f, 5.9f, 6f, Mat("WallYellow", 0.93f, 0.76f, 0.42f), sloped: true);
            Bench(group, new Vector3(-53f, TerraceHeight, 26f), 90f);
            Bench(group, new Vector3(-53f, TerraceHeight, 30f), 90f);
            Tree(group, new Vector3(-55.5f, TerraceHeight, 23.8f));
            Tree(group, new Vector3(-55.5f, TerraceHeight, 32f), 1.2f);
            var metal = Mat("Metal", 0.24f, 0.27f, 0.29f);
            LampPost(group, new Vector3(-50.2f, TerraceHeight, 0.3f), metal, 1f);
            LampPost(group, new Vector3(-50.2f, TerraceHeight, 22.3f), metal, 1f);

            House(group, "West A", new Vector3(-30f, Curb, -14f), -90f, 9f, 4.2f, 7f, Mat("WallLilac", 0.68f, 0.58f, 0.74f), sloped: true);
            House(group, "West B", new Vector3(-30f, Curb, 0f), -90f, 9f, 6.4f, 7f, Mat("WallBlue", 0.45f, 0.62f, 0.74f), sloped: false);
            House(group, "West C", new Vector3(-30f, Curb, 13f), -90f, 10f, 4.2f, 7f, Mat("WallSand", 0.84f, 0.72f, 0.58f), sloped: true);
            House(group, "West D", new Vector3(-30f, Curb, 28f), -90f, 10f, 4.4f, 7f, Mat("WallMint", 0.55f, 0.78f, 0.68f), sloped: true);

            // Back yards between the two streets: shortcuts and places to hide.
            Yard(group, -1f);
            foreach (float z in new[] { -16f, 14f, 33f }) Tree(group, new Vector3(-44.4f, 0f, z));
        }

        static void Yard(Transform group, float side)
        {
            var wood = Mat("Wood", 0.52f, 0.37f, 0.25f);
            var cloth = new[] { Mat("AwningRed", 0.82f, 0.30f, 0.26f), Mat("Trim", 0.95f, 0.91f, 0.82f), Mat("DoorTeal", 0.16f, 0.48f, 0.48f), Mat("GoodsYellow", 0.95f, 0.74f, 0.28f) };
            foreach (float z in new[] { -12f, 14f, 30f })
            {
                float x = side * 18f;
                for (int s = -1; s <= 1; s += 2) Box("LinePost", group, new Vector3(x, 1.1f, z + s * 2.2f), new Vector3(0.1f, 2.2f, 0.1f), wood);
                Box("Rope", group, new Vector3(x, 2.1f, z), new Vector3(0.03f, 0.03f, 4.4f), cloth[1], solid: false);
                for (int i = 0; i < 4; i++)
                {
                    Box("Laundry", group, new Vector3(x, 1.68f - (i % 2) * 0.08f, z - 1.5f + i), new Vector3(0.04f, 0.8f + (i % 2) * 0.16f, 0.65f), cloth[(i + (int)Mathf.Abs(z)) % cloth.Length], solid: false);
                }
            }
            Dumpster(group, new Vector3(side * 21.6f, 0f, 7f), Mat("DumpsterGreen", 0.20f, 0.40f, 0.30f), Mat("Metal", 0.24f, 0.27f, 0.29f));
            Box("Crate", group, new Vector3(side * 15f, 0.45f, 22f), new Vector3(1f, 1f, 1f), wood);
            Box("Crate", group, new Vector3(side * 15.2f, 0.35f, 20.9f), new Vector3(0.8f, 0.8f, 0.8f), wood);
            Cylinder("WaterTank", group, new Vector3(side * 15f, 0.9f, -1f), new Vector3(1.5f, 0.95f, 1.5f), Mat("HairBlack", 0.12f, 0.10f, 0.10f));
            Tree(group, new Vector3(side * 20.5f, 0f, -3f));
            Tree(group, new Vector3(side * 16f, 0f, 26f), 0.9f);
        }

        // Shipyard

        static void BuildShipyard()
        {
            var group = Group("Astillero");
            var concrete = Mat("Concrete", 0.56f, 0.56f, 0.54f);
            var steel = Mat("Steel", 0.62f, 0.66f, 0.70f, 0.45f);
            var zinc = Mat("RoofZinc", 0.56f, 0.60f, 0.62f);
            var wood = Mat("Wood", 0.52f, 0.37f, 0.25f);
            var yellow = Mat("GoodsYellow", 0.95f, 0.74f, 0.28f);
            var metal = Mat("Metal", 0.24f, 0.27f, 0.29f);
            Box("Yard", group, new Vector3(50.2f, -0.52f, 7.5f), new Vector3(16.5f, 1f, 58f), concrete, solid: false);

            House(group, "East A", new Vector3(30f, Curb, -14f), 90f, 9f, 4.2f, 7f, Mat("WallCoral", 0.90f, 0.53f, 0.42f), sloped: true);
            House(group, "East B", new Vector3(30f, Curb, 0f), 90f, 9f, 4.2f, 7f, Mat("WallSand", 0.84f, 0.72f, 0.58f), sloped: false);
            House(group, "East C", new Vector3(30f, Curb, 13f), 90f, 10f, 6.2f, 7f, Mat("WallMint", 0.55f, 0.78f, 0.68f), sloped: false);
            House(group, "East D", new Vector3(30f, Curb, 28f), 90f, 10f, 4.2f, 7f, Mat("WallBlue", 0.45f, 0.62f, 0.74f), sloped: true);
            Yard(group, 1f);

            Assembly(group, "Warehouse", new Vector3(47f, 0f, -10f), -90f, root =>
            {
                Box("Body", root, new Vector3(0f, 3f, -5f), new Vector3(16f, 6.2f, 10f), zinc);
                for (int s = -1; s <= 1; s += 2)
                {
                    var side = Box("Roof", root, new Vector3(s * 4.1f, 6.9f, -5f), new Vector3(8.6f, 0.16f, 10.6f), Mat("WarehouseRoof", 0.55f, 0.28f, 0.22f));
                    side.transform.rotation = Quaternion.Euler(0f, 0f, s * -11f);
                }
                Box("Shutter", root, new Vector3(-2f, 2f, 0f), new Vector3(5f, 4f, 0.16f), steel);
                for (int i = 1; i < 6; i++) Box("ShutterLine", root, new Vector3(-2f, i * 0.66f, 0.06f), new Vector3(5f, 0.05f, 0.1f), metal, solid: false);
                Box("Door", root, new Vector3(4.6f, 1.05f, 0f), new Vector3(1f, 2.1f, 0.16f), Mat("DoorTeal", 0.16f, 0.48f, 0.48f));
                for (int i = -3; i <= 3; i++) Box("HighWindow", root, new Vector3(i * 2.1f, 5f, 0f), new Vector3(1.2f, 0.7f, 0.1f), Mat("Glass", 0.20f, 0.32f, 0.38f, 0.8f), solid: false);
            });

            var paints = new[] { Mat("ContainerOrange", 0.88f, 0.48f, 0.20f), Mat("DoorTeal", 0.16f, 0.48f, 0.48f), Mat("WallBlue", 0.45f, 0.62f, 0.74f), Mat("AwningRed", 0.82f, 0.30f, 0.26f) };
            Container(group, new Vector3(50f, 0f, 3.5f), 90f, paints[0]);
            Container(group, new Vector3(50.5f, 2.5f, 3.6f), 86f, paints[1]);
            Container(group, new Vector3(54.5f, 0f, 9f), 0f, paints[2]);
            Container(group, new Vector3(54.5f, 2.5f, 9f), 0f, paints[3]);
            Container(group, new Vector3(47.5f, 0f, 20f), 0f, paints[3]);
            Dumpster(group, new Vector3(50.5f, 0f, 7.4f), Mat("DumpsterGreen", 0.20f, 0.40f, 0.30f), metal);

            Assembly(group, "Crane", new Vector3(53f, 0f, 23f), -35f, root =>
            {
                Box("CraneBase", root, new Vector3(0f, 0.5f, 0f), new Vector3(2.4f, 1f, 2.4f), metal);
                Box("CraneMast", root, new Vector3(0f, 6f, 0f), new Vector3(0.9f, 11f, 0.9f), yellow);
                Box("CraneArm", root, new Vector3(0f, 11.3f, 3.4f), new Vector3(0.7f, 0.7f, 12f), yellow, solid: false);
                Box("CraneWeight", root, new Vector3(0f, 10.9f, -2.4f), new Vector3(1.3f, 1.3f, 1.3f), metal, solid: false);
                Box("CraneCabin", root, new Vector3(0.95f, 10f, 0.3f), new Vector3(1.1f, 1.3f, 1.3f), Mat("Glass", 0.20f, 0.32f, 0.38f, 0.8f), solid: false);
                Box("CraneCable", root, new Vector3(0f, 8.6f, 8.4f), new Vector3(0.05f, 5f, 0.05f), metal, solid: false);
                Box("CraneHook", root, new Vector3(0f, 6f, 8.4f), new Vector3(0.4f, 0.5f, 0.4f), metal, solid: false);
            });

            Assembly(group, "Upside Down Boat", new Vector3(47.5f, 0f, 30f), 15f, root =>
            {
                var hull = Mat("BoatBlue", 0.22f, 0.42f, 0.62f);
                for (int s = -1; s <= 1; s += 2) Box("Stand", root, new Vector3(0f, 0.5f, s * 1.8f), new Vector3(2.6f, 1f, 0.2f), wood);
                Box("Hull", root, new Vector3(0f, 1.35f, 0f), new Vector3(2.4f, 0.8f, 6f), hull);
                Box("HullTop", root, new Vector3(0f, 1.95f, 0f), new Vector3(1.6f, 0.5f, 5.4f), hull);
                Box("Keel", root, new Vector3(0f, 2.3f, 0f), new Vector3(0.2f, 0.25f, 5f), Mat("Trim", 0.95f, 0.91f, 0.82f), solid: false);
                Box("Stripe", root, new Vector3(0f, 1.1f, 0f), new Vector3(2.44f, 0.16f, 6.04f), Mat("Trim", 0.95f, 0.91f, 0.82f), solid: false);
            });
            LampPost(group, new Vector3(43.4f, 0f, 16f), metal, 1f);
            LampPost(group, new Vector3(43.4f, 0f, -3f), metal, 1f);
        }

        static void Container(Transform parent, Vector3 position, float yaw, Material paint)
        {
            Assembly(parent, "Container", position, yaw, root =>
            {
                Box("Body", root, new Vector3(0f, 1.25f, 0f), new Vector3(2.4f, 2.5f, 6f), paint);
                for (int i = 0; i < 7; i++) Box("Rib", root, new Vector3(0f, 1.25f, -2.7f + i * 0.9f), new Vector3(2.48f, 2.3f, 0.12f), paint, solid: false);
                for (int s = -1; s <= 1; s += 2) Box("Bar", root, new Vector3(s * 0.4f, 1.25f, 3.02f), new Vector3(0.06f, 2.2f, 0.06f), Mat("Steel", 0.62f, 0.66f, 0.70f, 0.45f), solid: false);
            });
        }

        // Beach

        static void BuildBeach()
        {
            var group = Group("Beach");
            var wood = Mat("Wood", 0.52f, 0.37f, 0.25f);
            var metal = Mat("Metal", 0.24f, 0.27f, 0.29f);
            for (int s = -1; s <= 1; s += 2)
            {
                Box("Boardwalk", group, new Vector3(s * 24.2f, -0.2f, 37.4f), new Vector3(35.4f, 0.46f, 2.1f), wood);
                foreach (float x in new[] { 17f, 29f, 43f }) Palm(group, new Vector3(s * x, 0f, 46f - (x % 3f)));
            }
            var cloths = new[] { Mat("AwningRed", 0.82f, 0.30f, 0.26f), Mat("GoodsYellow", 0.95f, 0.74f, 0.28f), Mat("WallBlue", 0.45f, 0.62f, 0.74f), Mat("DoorTeal", 0.16f, 0.48f, 0.48f) };
            var spots = new[] { new Vector3(19f, 0f, 43f), new Vector3(34f, 0f, 43.5f), new Vector3(-20f, 0f, 43f), new Vector3(-34f, 0f, 44f) };
            for (int i = 0; i < spots.Length; i++)
            {
                var cloth = cloths[i];
                Assembly(group, "Parasol", spots[i], i * 20f, root =>
                {
                    Box("Pole", root, new Vector3(0f, 1.1f, 0f), new Vector3(0.08f, 2.3f, 0.08f), Mat("Trim", 0.95f, 0.91f, 0.82f));
                    Cylinder("Shade", root, new Vector3(0f, 2.2f, 0f), new Vector3(2.8f, 0.06f, 2.8f), cloth);
                    Cylinder("ShadeTop", root, new Vector3(0f, 2.34f, 0f), new Vector3(1.6f, 0.08f, 1.6f), Mat("Trim", 0.95f, 0.91f, 0.82f));
                    Box("Towel", root, new Vector3(1.1f, -0.03f, 0f), new Vector3(0.9f, 0.05f, 1.9f), cloth, solid: false);
                });
            }
            Assembly(group, "Surf Rack", new Vector3(26.5f, 0f, 45.5f), 180f, root =>
            {
                Box("Rack", root, new Vector3(0f, 0.9f, 0f), new Vector3(3f, 0.1f, 0.1f), wood);
                for (int s = -1; s <= 1; s += 2) Box("RackPost", root, new Vector3(s * 1.4f, 0.5f, 0f), new Vector3(0.1f, 1.1f, 0.1f), wood);
                for (int i = 0; i < 4; i++)
                {
                    var board = Box("Surfboard", root, new Vector3(-1.05f + i * 0.7f, 1.05f, 0.14f), new Vector3(0.45f, 2.1f, 0.07f), cloths[i], solid: false);
                    board.transform.rotation = Quaternion.Euler(-8f, 0f, 0f);
                }
            });
            Assembly(group, "Lifeguard", new Vector3(-27f, 0f, 46f), 0f, root =>
            {
                for (int i = 0; i < 4; i++) Box("Leg", root, new Vector3(i % 2 == 0 ? 0.8f : -0.8f, 0.9f, i < 2 ? 0.8f : -0.8f), new Vector3(0.12f, 1.9f, 0.12f), wood);
                Box("Floor", root, new Vector3(0f, 1.9f, 0f), new Vector3(2f, 0.1f, 2f), wood);
                Box("Cabin", root, new Vector3(0f, 2.6f, -0.3f), new Vector3(1.6f, 1.4f, 1.2f), cloths[0]);
                Box("CabinRoof", root, new Vector3(0f, 3.4f, 0f), new Vector3(2.2f, 0.12f, 2.1f), Mat("Trim", 0.95f, 0.91f, 0.82f));
            });
            foreach (float x in new[] { -24f, -13f, 15f, 24f }) Assembly(group, "Beach Lamp", new Vector3(x, 0f, 36f), -90f, root => LampPost(root, Vector3.zero, metal, 1f));
        }

        static void BuildBusLine()
        {
            var group = Group("Bus Line");
            var stops = new[]
            {
                Stop(group, new Vector3(-6.05f, Curb, -6f), 90f),
                Stop(group, new Vector3(-16f, Curb, -32.3f), 0f),
                Stop(group, new Vector3(-41.3f, Curb, 13f), 90f),
                Stop(group, new Vector3(41.3f, Curb, 2f), -90f),
                Stop(group, new Vector3(143f, Curb, -32.3f), 0f)
            };
            string[] names = { "Calle Central", "Plaza Central", "El Mirador", "El Astillero", "Ladrillal" };
            for (int i = 0; i < stops.Length; i++) stops[i].Configure(names[i], stops);
        }

        static BusStop Stop(Transform parent, Vector3 position, float yaw)
        {
            return Assembly(parent, "Bus Stop", position, yaw, root =>
            {
                var metal = Mat("Metal", 0.24f, 0.27f, 0.29f);
                var teal = Mat("DoorTeal", 0.16f, 0.48f, 0.48f);
                var wood = Mat("Wood", 0.52f, 0.37f, 0.25f);
                Box("Back", root, new Vector3(0f, 1.25f, -0.42f), new Vector3(2.4f, 1.5f, 0.06f), Mat("Glass", 0.20f, 0.32f, 0.38f, 0.8f));
                Box("Roof", root, new Vector3(0f, 2.45f, 0f), new Vector3(2.7f, 0.1f, 1.2f), teal);
                Box("Seat", root, new Vector3(0f, 0.45f, -0.18f), new Vector3(2f, 0.08f, 0.4f), wood);
                for (int s = -1; s <= 1; s += 2)
                {
                    Box("Post", root, new Vector3(s * 1.2f, 1.2f, -0.42f), new Vector3(0.1f, 2.5f, 0.1f), metal);
                    Box("Leg", root, new Vector3(s * 0.8f, 0.2f, -0.18f), new Vector3(0.1f, 0.42f, 0.3f), metal);
                }
                Box("Pole", root, new Vector3(1.55f, 1.3f, 0.35f), new Vector3(0.08f, 2.6f, 0.08f), metal);
                Box("Sign", root, new Vector3(1.55f, 2.45f, 0.35f), new Vector3(0.6f, 0.6f, 0.06f), teal);
                Box("SignBus", root, new Vector3(1.55f, 2.47f, 0.35f), new Vector3(0.38f, 0.24f, 0.09f), Mat("Trim", 0.95f, 0.91f, 0.82f), solid: false);
            }).gameObject.AddComponent<BusStop>();
        }

        /// <summary>Green hills that close the view behind the town.</summary>
        static void BuildHorizon()
        {
            var group = Group("Horizon");
            var hills = new GameObject("Hills");
            hills.transform.SetParent(group);
            hills.AddComponent<MeshFilter>().sharedMesh = HillMesh();
            hills.AddComponent<MeshRenderer>().sharedMaterials = new[] { Mat("HillNear", 0.34f, 0.52f, 0.30f), Mat("RiverBank", 0.38f, 0.30f, 0.22f) };
            hills.isStatic = true;
            var fence = Mat("Wood", 0.52f, 0.37f, 0.25f);
            Box("Fence", group, new Vector3(0f, 0.7f, -60f), new Vector3(117f, 1.5f, 0.12f), fence);
            Box("Fence", group, new Vector3(-58.3f, 0.7f, -36f), new Vector3(0.12f, 1.5f, 48f), fence);
            Box("Fence", group, new Vector3(-58.3f, 0.7f, 42f), new Vector3(0.12f, 1.5f, 15f), fence);
            Box("Fence", group, new Vector3(58.3f, 0.7f, -46.6f), new Vector3(0.12f, 1.5f, 26.8f), fence);
            Box("Fence", group, new Vector3(58.3f, 0.7f, 14.6f), new Vector3(0.12f, 1.5f, 70f), fence);
        }

        const float FlatLand = -0.6f;
        const float RiverBed = -3.2f;

        static float RiverDistance(float x, float z) => Mathf.Abs(x - RiverAt(z));

        /// <summary>Height of the land around both towns: flat below them, a river between them and jungle hills behind.</summary>
        static float HillHeight(float x, float z)
        {
            float away = Mathf.Max(-62f - x, x - TownEast - 4f, -64f - z), river = RiverDistance(x, z);
            bool inValley = x > 60.5f && x < 103.5f;
            if (away <= 0f && !inValley) return FlatLand;
            // The road reaches the bridge over a bank that stays below it.
            bool underRoad = away <= 0f && Mathf.Abs(z + 27f) < 10f;
            float land = underRoad ? -0.75f : -0.02f;
            if (away > 0f)
            {
                float rise = Mathf.SmoothStep(0f, 1f, away / 38f);
                float shape = Mathf.PerlinNoise(x * 0.021f + 40f, z * 0.021f + 17f) * 0.75f + Mathf.PerlinNoise(x * 0.06f + 9f, z * 0.06f + 71f) * 0.25f;
                float shore = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(64f, 24f, z));
                float flat = inValley ? land : FlatLand;
                land = Mathf.Lerp(flat, 5f + 24f * shape + away * 0.05f, rise * shore) - (1f - shore) * 1.6f * rise;
                land = Mathf.Lerp(flat, land, Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(15f, 52f, river)));
            }
            if (!inValley) return land;
            if (!underRoad) land += Mathf.PerlinNoise(x * 0.16f, z * 0.16f) * 0.35f * Mathf.InverseLerp(0f, 3f, Mathf.Min(x - 60.5f, 103.5f - x));
            land = Mathf.Lerp(land, RiverBed, Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(44f, 64f, z)));
            return Mathf.Lerp(RiverBed, land, Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(6f, 14f, river)));
        }

        static Mesh HillMesh()
        {
            const string path = Root + "/Scenes/TownMesh-Hills.asset";
            const float north = 68f, south = -190f, rowSize = 4f;
            // Wide columns on the hills and narrow ones along the river.
            var columns = new System.Collections.Generic.List<float>();
            for (float x = -200f; x < 57f; x += 4.6f) columns.Add(x);
            for (float x = 58f; x <= 105f; x += 1.5f) columns.Add(x);
            for (float x = 109f; x <= 370f; x += 4.6f) columns.Add(x);
            int rows = Mathf.RoundToInt((north - south) / rowSize), width = columns.Count;
            var points = new Vector3[width * (rows + 1)];
            for (int r = 0; r <= rows; r++)
            {
                float z = north - r * rowSize, bend = RiverAt(z) - 81.5f;
                for (int c = 0; c < width; c++)
                {
                    // Columns follow the bends, so the banks are smooth.
                    float x = columns[c] + bend * Mathf.Clamp01(1.25f - Mathf.Abs(columns[c] - 81.5f) / 17f);
                    points[r * width + c] = new Vector3(x, HillHeight(x, z), z);
                }
            }
            var green = new System.Collections.Generic.List<int>();
            var soil = new System.Collections.Generic.List<int>();
            for (int r = 0; r < rows; r++)
            {
                for (int c = 0; c + 1 < width; c++)
                {
                    int a = r * width + c, b = a + 1, d = a + width, e = d + 1;
                    if (new[] { a, b, d, e }.All(i => points[i].y == FlatLand)) continue;
                    var middle = (points[a] + points[e]) * 0.5f;
                    (RiverDistance(middle.x, middle.z) < 12.6f ? soil : green).AddRange(new[] { a, b, d, b, e, d });
                }
            }
            var mesh = new Mesh { name = "Hills", subMeshCount = 2 };
            mesh.SetVertices(points);
            mesh.SetTriangles(green, 0);
            mesh.SetTriangles(soil, 1);
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            AssetDatabase.DeleteAsset(path);
            AssetDatabase.CreateAsset(mesh, path);
            return mesh;
        }

        // Rain

        static void Umbrella(Transform body, int index)
        {
            var colors = new[] { Mat("AwningRed", 0.82f, 0.30f, 0.26f), Mat("DoorTeal", 0.16f, 0.48f, 0.48f), Mat("GoodsYellow", 0.95f, 0.74f, 0.28f), Mat("WallLilac", 0.68f, 0.58f, 0.74f), Mat("PoliceNavy", 0.16f, 0.22f, 0.36f) };
            // The pivot is where the hand holds it.
            var umbrella = Child("Umbrella", body, new Vector3(0.12f, 1.16f, 0.33f));
            Part(umbrella, new Vector3(0f, 0.41f, 0f), new Vector3(0.018f, 1.10f, 0.018f), Mat("Metal", 0.24f, 0.27f, 0.29f));
            Part(umbrella, new Vector3(0f, -0.02f, 0f), new Vector3(0.032f, 0.20f, 0.032f), Mat("DoorBrown", 0.40f, 0.26f, 0.20f));
            var tone = colors[index % colors.Length].GetColor("_BaseColor");
            var cloth = Mat("Umbrella" + index % colors.Length, tone.r, tone.g, tone.b, 0.45f);
            cloth.SetFloat("_Cull", 0f);
            var top = Child("Top", umbrella, new Vector3(0f, 0.80f, 0f));
            top.localRotation = Quaternion.Euler(0f, 22.5f, 0f);
            top.gameObject.AddComponent<MeshFilter>().sharedMesh = UmbrellaMesh();
            top.gameObject.AddComponent<MeshRenderer>().sharedMaterial = cloth;

            var bones = body.GetComponentsInChildren<Transform>(true).GroupBy(t => t.name).ToDictionary(g => g.Key, g => g.First());
            var fingers = new[] { "Index", "Middle", "Ring", "Pinky" }.SelectMany(finger => Enumerable.Range(2, 3).Select(joint => bones[$"{finger}{joint}.R"])).ToArray();
            umbrella.gameObject.AddComponent<UmbrellaGrip>().Configure(body, bones["UpperArm.R"], bones["LowerArm.R"], bones["Wrist.R"], bones["Middle1.R"], bones["Thumb1.R"], fingers, 3);
            umbrella.gameObject.SetActive(false);
        }

        static void BuildSmoke(TownDirectory town)
        {
            const string path = Root + "/Materials/Smoke.mat";
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material == null)
            {
                material = new Material(Shader.Find("Universal Render Pipeline/Particles/Unlit"));
                AssetDatabase.CreateAsset(material, path);
            }
            material.SetTexture("_BaseMap", AssetDatabase.GetBuiltinExtraResource<Texture2D>("Default-Particle.psd"));
            material.SetColor("_BaseColor", new Color(0.86f, 0.88f, 0.90f, 0.55f));
            material.SetFloat("_Surface", 1f);
            material.SetFloat("_ZWrite", 0f);
            material.SetFloat("_SrcBlend", (float)UnityEngine.Rendering.BlendMode.SrcAlpha);
            material.SetFloat("_DstBlend", (float)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
            material.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            material.renderQueue = (int)UnityEngine.Rendering.RenderQueue.Transparent;

            var smoke = new GameObject("Smoke").AddComponent<ParticleSystem>();
            smoke.transform.SetParent(town.transform);
            var main = smoke.main;
            main.startSpeed = 0f;
            main.maxParticles = 300;
            main.playOnAwake = false;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            var emission = smoke.emission;
            emission.enabled = false;
            var size = smoke.sizeOverLifetime;
            size.enabled = true;
            size.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.EaseInOut(0f, 0.5f, 1f, 3.6f));
            var color = smoke.colorOverLifetime;
            color.enabled = true;
            var fading = new Gradient();
            fading.SetKeys(new[] { new GradientColorKey(Color.white, 0f) }, new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(0.8f, 0.1f), new GradientAlphaKey(0f, 1f) });
            color.color = fading;
            var slowing = smoke.limitVelocityOverLifetime;
            slowing.enabled = true;
            slowing.limit = 0.08f;
            slowing.dampen = 0.06f;
            var drawing = smoke.GetComponent<ParticleSystemRenderer>();
            drawing.sharedMaterial = material;
            drawing.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            smoke.gameObject.AddComponent<SmokePuffs>();
        }

        static void BuildRain(TownDirectory town, GameObject player)
        {
            const string materialPath = Root + "/Materials/Rain.mat";
            var material = AssetDatabase.LoadAssetAtPath<Material>(materialPath);
            if (material == null)
            {
                material = new Material(AssetDatabase.LoadAssetAtPath<Shader>(Root + "/Shaders/Rain.shader"));
                AssetDatabase.CreateAsset(material, materialPath);
            }

            material.SetColor("_Color", new Color(0.86f, 0.90f, 0.94f, 0.4f));

            var rain = new GameObject("Rain").AddComponent<ParticleSystem>();
            rain.transform.SetParent(town.transform);
            var main = rain.main;
            main.startLifetime = 1.1f;
            main.startSpeed = 0f;
            main.startSize = 0.022f;
            main.maxParticles = 1400;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            var emission = rain.emission;
            emission.rateOverTime = 0f;
            var shape = rain.shape;
            shape.shapeType = ParticleSystemShapeType.Box;
            shape.scale = new Vector3(26f, 1f, 26f);
            var velocity = rain.velocityOverLifetime;
            velocity.enabled = true;
            velocity.space = ParticleSystemSimulationSpace.World;
            velocity.x = new ParticleSystem.MinMaxCurve(-1.4f);
            velocity.y = new ParticleSystem.MinMaxCurve(-15f);
            velocity.z = new ParticleSystem.MinMaxCurve(0.6f);
            // Drops stop on roofs and on the ground, so it stays dry indoors.
            var collision = rain.collision;
            collision.enabled = true;
            collision.type = ParticleSystemCollisionType.World;
            collision.mode = ParticleSystemCollisionMode.Collision3D;
            collision.quality = ParticleSystemCollisionQuality.High;
            collision.lifetimeLoss = 1f;
            collision.bounce = 0f;
            collision.collidesWith = ~((1 << PlayerLayer) | (1 << 2));
            var drawing = rain.GetComponent<ParticleSystemRenderer>();
            drawing.renderMode = ParticleSystemRenderMode.Stretch;
            drawing.lengthScale = 1f;
            drawing.velocityScale = 0.045f;
            drawing.sharedMaterial = material;
            drawing.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;

            var umbrellas = town.Neighbors.SelectMany(n => n.GetComponentsInChildren<Transform>(true)).Where(t => t.name == "Umbrella" || t.name == "Raincoat").Select(t => t.gameObject).ToArray();
            town.gameObject.AddComponent<RainView>().Configure(town, player.GetComponentInChildren<Camera>().transform, rain, umbrellas);
        }

        // Map

        /// <summary>Draws the phone map from the real position of roads and buildings.</summary>
        static Texture2D DrawMap(TownArea town, string file)
        {
            string path = Root + "/UI/" + file + ".png";
            const int scale = 5;
            var area = town.Area;
            int width = Mathf.RoundToInt(area.width * scale);
            int height = Mathf.RoundToInt(area.height * scale);
            var pixels = new Color[width * height];
            for (int i = 0; i < pixels.Length; i++)
            {
                float x = area.x + i % width / (float)scale, z = area.y + i / width / (float)scale;
                bool beach = z > 37f || x < RiverWest - 3.7f;
                bool river = x > 59f && RiverDistance(x, z) < 11f;
                pixels[i] = river ? new Color(0.45f, 0.76f, 0.82f) : beach ? new Color(0.93f, 0.86f, 0.70f) : new Color(0.64f, 0.74f, 0.50f);
            }

            var layers = new (string name, Color color)[]
            {
                ("Sea", new Color(0.45f, 0.76f, 0.82f)), ("Grass", new Color(0.72f, 0.80f, 0.56f)), ("Lawn", new Color(0.72f, 0.80f, 0.56f)), ("Yard", new Color(0.80f, 0.78f, 0.74f)),
                ("Plaza", new Color(0.90f, 0.74f, 0.60f)), ("Terrace", new Color(0.62f, 0.72f, 0.48f)), ("TerracePath", new Color(0.97f, 0.94f, 0.87f)),
                ("Step", new Color(0.97f, 0.94f, 0.87f)), ("Boardwalk", new Color(0.78f, 0.62f, 0.46f)), ("Pier", new Color(0.70f, 0.53f, 0.38f)),
                ("Sidewalk", new Color(0.97f, 0.94f, 0.87f)), ("Road", new Color(0.62f, 0.64f, 0.66f)), ("Body", new Color(0.80f, 0.55f, 0.42f)),
                ("Roof", new Color(0.80f, 0.55f, 0.42f)), ("Brick", new Color(0.72f, 0.38f, 0.30f)), ("LabFloor", new Color(0.72f, 0.38f, 0.30f)), ("ShedFloor", new Color(0.72f, 0.38f, 0.30f)), ("Pool", new Color(0.35f, 0.76f, 0.84f)), ("Base", new Color(0.97f, 0.94f, 0.87f))
            };
            var boxes = level.GetComponentsInChildren<Renderer>().ToLookup(r => r.name);
            foreach (var (name, color) in layers)
            {
                foreach (var box in boxes[name])
                {
                    var bounds = box.bounds;
                    int x0 = Mathf.Clamp(Mathf.RoundToInt((bounds.min.x - area.x) * scale), 0, width);
                    int x1 = Mathf.Clamp(Mathf.RoundToInt((bounds.max.x - area.x) * scale), 0, width);
                    int y0 = Mathf.Clamp(Mathf.RoundToInt((bounds.min.z - area.y) * scale), 0, height);
                    int y1 = Mathf.Clamp(Mathf.RoundToInt((bounds.max.z - area.y) * scale), 0, height);
                    for (int y = y0; y < y1; y++)
                    {
                        for (int x = x0; x < x1; x++) pixels[y * width + x] = color;
                    }
                }
            }

            var texture = new Texture2D(width, height, TextureFormat.RGB24, false);
            texture.SetPixels(pixels);
            File.WriteAllBytes(path, texture.EncodeToPNG());
            Object.DestroyImmediate(texture);
            AssetDatabase.ImportAsset(path);
            var importer = (TextureImporter)AssetImporter.GetAtPath(path);
            importer.npotScale = TextureImporterNPOTScale.None;
            importer.mipmapEnabled = false;
            importer.wrapMode = TextureWrapMode.Clamp;
            importer.SaveAndReimport();
            return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        }
    }
}
