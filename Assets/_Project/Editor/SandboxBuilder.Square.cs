using System.Linq;
using UnityEngine;

namespace MareaBaja.EditorTools
{
    /// <summary>Details of the plaza, the hill and the two avenues.</summary>
    public static partial class SandboxBuilder
    {
        // Avenues

        static void DetailAvenues()
        {
            var rubber = Mat("HairBlack", 0.12f, 0.10f, 0.10f);
            var metal = Mat("Metal", 0.24f, 0.27f, 0.29f);
            bool Rusty(string name) => name.Contains("rust");
            bool Clean(string name) => !name.Contains("rust");

            // Power lines on the far side of both streets, and a wire for every house
            void Line(float x, float houses, params float[] spots)
            {
                for (int i = 0; i < spots.Length; i++)
                {
                    var foot = new Vector3(x, 0f, spots[i]);
                    ArtLibrary.Spawn("modular_electricity_poles", corners, foot - Vector3.up * 0.15f, 0f, 1.05f, name => name.StartsWith("preset_01"));
                    Solid(foot + Vector3.up * 2f, new Vector3(0.3f, 4f, 0.3f));
                    if (i + 1 < spots.Length)
                    {
                        var next = new Vector3(x, 0f, spots[i + 1]);
                        for (int wire = 0; wire < 3; wire++) Wire(rubber, foot + new Vector3(-0.52f + wire * 0.52f, 6.15f, 0f), next + new Vector3(-0.52f + wire * 0.52f, 6.15f, 0f), 0.5f + wire * 0.07f);
                        Wire(rubber, foot + Vector3.up * 4.3f, next + Vector3.up * 4.3f, 0.6f, 0.022f);
                    }
                }
                foreach (float z in new[] { -14f, 0f, 13f, 28f })
                {
                    float nearest = spots.OrderBy(s => Mathf.Abs(s - z)).First();
                    Wire(rubber, new Vector3(x, 5.9f, nearest), new Vector3(houses, 3.85f, z + 1.6f), 0.35f, 0.011f);
                }
            }
            Line(-42.5f, -30.05f, -20f, -6f, 9.5f, 20.5f, 34f);
            Line(42.5f, 30.05f, -20f, -6.5f, 6.5f, 20f, 34.5f);

            // Every house of the avenues: pots, a mat, the number, the air conditioning and the electric meter
            foreach (float side in new[] { -1f, 1f })
            {
                float wall = side * 30f, yaw = side < 0f ? -90f : 90f;
                var outside = Vector3.right * side;
                foreach (float z in new[] { -14f, 0f, 13f, 28f })
                {
                    Pot(new Vector3(wall + side * 0.3f, Curb, z - 0.95f), 1.15f, chance.Next(4));
                    Pot(new Vector3(wall + side * 0.3f, Curb, z + 0.95f), Between(0.9f, 1.2f), chance.Next(4));
                    bag.Box(Mat("DoorMat", 0.46f, 0.34f, 0.22f), new Vector3(wall + side * 0.55f, Curb + 0.012f, z), new Vector3(0.5f, 0.02f, 0.85f), Quaternion.identity);
                    bag.Box(Mat("BoatBlue", 0.14f, 0.34f, 0.56f, 0.4f), new Vector3(wall + side * 0.03f, 1.95f, z + 0.82f), new Vector3(0.03f, 0.18f, 0.26f), Quaternion.identity);
                    bag.Box(Mat("Trim", 0.95f, 0.91f, 0.82f), new Vector3(wall + side * 0.05f, 1.95f, z + 0.82f), new Vector3(0.012f, 0.1f, 0.14f), Quaternion.identity);
                    StreetProp(corners, "exterior_aircon_unit", new Vector3(wall + side * 0.22f, 2.72f, z - 3f), yaw, solid: false, part: name => name.Contains("rust") == (z < 5f));
                    var meter = new Vector3(wall + side * 0.06f, 1.45f, z + 3.55f);
                    StreetProp(corners, "power_box_01", meter, yaw, 0.75f, solid: false);
                    bag.Tube(metal, new[] { meter + Vector3.up * 0.45f, meter + Vector3.up * 2.35f }, 0.02f, 6);
                }
                StreetProp(corners, "metal_trash_can", new Vector3(wall + side * 0.5f, Curb, 6.3f), 30f, part: Clean);
                StreetProp(corners, "metal_trash_can", new Vector3(wall + side * 0.5f, Curb, 21.2f), 80f, part: Rusty);
                StreetProp(corners, "trashbag", new Vector3(wall + side * 0.55f, Curb - 0.02f, 7.1f), 40f, 0.9f);
                StreetProp(corners, "water_manhole_cover", new Vector3(side * 37.4f, -0.06f, -8f), 12f, solid: false);
                StreetProp(corners, "utility_box_02", new Vector3(side * 42.6f, 0f, -12.6f), side < 0f ? 90f : -90f);
            }
            Bicycle(new Vector3(-30.42f, Curb, 9.4f), 0f, Mat("TaxiRed", 0.80f, 0.20f, 0.16f));
            Bicycle(new Vector3(30.42f, Curb, 24.6f), 180f, Mat("BoatTeal", 0.10f, 0.46f, 0.46f, 0.4f));
            StreetProp(corners, "covered_car", new Vector3(-33.9f, 0f, 27f), 0f);

            // On the flat roofs: water tanks, dishes and antennas
            void Tank(Vector3 foot)
            {
                foreach (float x in new[] { -0.45f, 0.45f }) foreach (float z in new[] { -0.45f, 0.45f }) Beam(metal, foot + new Vector3(x, 0f, z), foot + new Vector3(x, 0.55f, z), 0.07f);
                bag.Lathe(foot + Vector3.up * 0.55f, Quaternion.identity, new[] { (0f, 0f), (0.62f, 0f), (0.66f, 0.12f), (0.66f, 1f), (0.55f, 1.16f), (0.2f, 1.24f), (0.2f, 1.32f), (0f, 1.32f) }, 16, Mat("TankBlack", 0.07f, 0.075f, 0.085f, 0.4f));
            }
            void Dish(Vector3 foot, float yaw)
            {
                var look = Quaternion.Euler(0f, yaw, 0f);
                bag.Tube(metal, new[] { foot, foot + Vector3.up * 0.7f }, 0.03f, 6);
                bag.Lathe(foot + Vector3.up * 0.8f, look * Quaternion.Euler(50f, 0f, 0f), new[] { (0f, 0f), (0.26f, 0.05f), (0.45f, 0.17f), (0.26f, 0.07f), (0f, 0.02f) }, 14, Mat("DishGray", 0.72f, 0.73f, 0.72f, 0.3f));
                bag.Tube(metal, new[] { foot + Vector3.up * 0.8f, foot + Vector3.up * 0.8f + look * Quaternion.Euler(50f, 0f, 0f) * Vector3.up * 0.42f }, 0.01f, 5);
            }
            void Antenna(Vector3 foot, float yaw)
            {
                var look = Quaternion.Euler(0f, yaw, 0f);
                bag.Tube(metal, new[] { foot, foot + Vector3.up * 2.2f }, 0.02f, 5);
                bag.Tube(metal, new[] { foot + Vector3.up * 2.1f - look * Vector3.forward * 0.5f, foot + Vector3.up * 2.1f + look * Vector3.forward * 0.5f }, 0.012f, 4);
                for (int i = 0; i < 6; i++) bag.Tube(metal, new[] { foot + Vector3.up * 2.1f + look * new Vector3(-0.34f + i * 0.04f, 0f, -0.45f + i * 0.18f), foot + Vector3.up * 2.1f + look * new Vector3(0.34f - i * 0.04f, 0f, -0.45f + i * 0.18f) }, 0.007f, 4);
            }
            Tank(new Vector3(-25f, 6.72f, 2.4f));
            Dish(new Vector3(-29f, 6.7f, -3.4f), 200f);
            Antenna(new Vector3(-28f, 6.7f, 3.8f), 40f);
            Tank(new Vector3(25f, 4.52f, -2f));
            Dish(new Vector3(29f, 4.5f, 3.2f), 170f);
            Tank(new Vector3(25f, 6.52f, 15f));
            Antenna(new Vector3(28.6f, 6.5f, 9.4f), 120f);
            Dish(new Vector3(28.8f, 6.5f, 16.6f), 190f);
            Tank(new Vector3(36f, 6.92f, -37.4f));
            Dish(new Vector3(29f, 6.9f, -34f), 180f);

            // A turtle swims on the blue wall that closes the view of the west avenue.
            Mural("Turtle", new Vector3(-26.5f, 3.5f, -4.67f), Vector3.back, 5.7f, 3.8f);

            DetailYards();
        }

        static void DetailYards()
        {
            // Plants climb on the back walls that look at the yards.
            int color = 0;
            foreach (float x in new[] { -18f, 18f })
            {
                foreach (float z in new[] { -17f, -12.5f, -1.5f, 3.2f, 12f, 17f, 25f, 30.5f })
                {
                    foreach (var direction in new[] { Vector3.left, Vector3.right })
                    {
                        if (!Physics.Raycast(new Vector3(x, 2.3f, z), direction, out var wall, 9f, ~0, QueryTriggerInteraction.Ignore) || (wall.collider.name != "Body" && !wall.collider.name.Contains("Wall"))) continue;
                        color++;
                        Creeper(wall.point + Vector3.up * Between(0.1f, 0.7f), -direction, Between(1.6f, 2.8f), Between(1.3f, 2.2f), color % 4);
                    }
                }
            }
            var wood = Mat("PalletWood", 0.62f, 0.48f, 0.32f);
            var soil = Mat("Soil", 0.20f, 0.14f, 0.10f);
            var green = Green;
            var fruits = new[] { Mat("Tomato", 0.84f, 0.16f, 0.10f, 0.5f), Mat("ContainerOrange", 0.88f, 0.48f, 0.20f) };
            foreach (float side in new[] { -1f, 1f })
            {
                // Vegetable patch
                var patch = new Vector3(side * 18.4f, 0f, 21.5f);
                for (int row = 0; row < 3; row++)
                {
                    var middle = patch + new Vector3(0f, 0.06f, row * 0.95f);
                    bag.Box(soil, middle, new Vector3(3.4f, 0.18f, 0.55f), Quaternion.identity, new Vector3(3.2f, 0.18f, 0.3f));
                    for (float x = -1.5f; x <= 1.5f; x += 0.42f)
                    {
                        var root = middle + new Vector3(x, 0.08f, 0f);
                        float tall = row == 1 ? 0.75f : 0.3f;
                        if (row == 1) bag.Tube(wood, new[] { root, root + Vector3.up * 0.95f }, 0.012f, 5);
                        for (int i = 0; i < 9; i++)
                        {
                            var out1 = Quaternion.Euler(0f, i * 137.5f, 0f) * new Vector3(0f, 0.3f, 1f);
                            var from = root + Vector3.up * tall * (row == 1 ? i / 9f : 0f);
                            bag.Leaf(green, from, from + out1 * 0.2f, Vector3.Cross(Vector3.up, out1), 0.11f, Vector3.up, 0f, 0.25f, Between(0.4f, 1f), 0.3f);
                        }
                        if (row == 1) for (int i = 0; i < 2; i++) bag.Ball(fruits[side < 0f ? 0 : 1], root + new Vector3(Between(-0.09f, 0.09f), Between(0.3f, 0.7f), Between(-0.09f, 0.09f)), 0.045f, 6);
                    }
                }
                // A barbecue made from half a barrel
                var grill = new Vector3(side * 21.2f, 0f, 17.4f);
                var iron = Mat("Iron", 0.07f, 0.07f, 0.075f, 0.4f);
                bag.Lathe(grill + new Vector3(-0.45f, 0.72f, 0f), Quaternion.Euler(0f, 0f, -90f), new[] { (0f, 0f), (0.28f, 0f), (0.28f, 0.9f), (0f, 0.9f) }, 14, iron);
                foreach (float x in new[] { -0.36f, 0.36f }) for (int s = -1; s <= 1; s += 2) Beam(iron, grill + new Vector3(x, 0.6f, s * 0.1f), grill + new Vector3(x, 0f, s * 0.28f), 0.035f);
                bag.Tube(iron, new[] { grill + new Vector3(0.3f, 0.95f, 0f), grill + new Vector3(0.3f, 1.6f, 0f) }, 0.05f, 8);
                Solid(grill + Vector3.up * 0.5f, new Vector3(1f, 1f, 0.6f));
                StreetProp(corners, "plastic_monobloc_chair_01", grill + new Vector3(side * -1.5f, 0f, 0.5f), 120f * side);
                StreetProp(corners, "plastic_monobloc_chair_01", grill + new Vector3(side * -1.2f, 0f, -0.9f), 60f * side);
                StreetProp(corners, "old_tyre", new Vector3(side * 20.9f, 0f, 9.6f), 15f);
                StreetProp(corners, "plastic_crate_02", new Vector3(side * 15.1f, 0f, 18.6f), 25f);
            }
        }

        // Hill

        static void DetailHill()
        {
            var cream = Mat("Trim", 0.95f, 0.91f, 0.82f);
            var metal = Mat("Metal", 0.24f, 0.27f, 0.29f);
            // Flowers fall over the stone wall.
            int color = 0;
            foreach (var (z, width, fall) in new[] { (-9.5f, 3.4f, 1.9f), (-3.6f, 2.6f, 1.4f), (8.6f, 3.6f, 2.2f), (14.6f, 2.8f, 1.6f), (19.6f, 3.2f, 2.3f), (30.6f, 3.4f, 1.8f) })
            {
                Creeper(new Vector3(-46.98f, TerraceHeight + 0.05f, z), Vector3.right, width, fall, color++ % 2 == 0 ? 0 : color % 3);
            }
            // Pots between the railing and the walk, out of the way of the lookout
            foreach (float z in new[] { -10.6f, -7.2f, -1f, 7.2f, 10.2f, 13f, 17.8f, 20.8f, 31.6f, 33.2f }) Pot(new Vector3(-47.45f, TerraceHeight, z), Between(0.95f, 1.3f), chance.Next(4));
            foreach (float z in new[] { -5.5f, 5.5f, 16.5f })
            {
                for (int s = -1; s <= 1; s += 2) Pot(new Vector3(-50.08f, TerraceHeight, z + s * 0.95f), 1.1f, chance.Next(4));
                bag.Box(Mat("DoorMat", 0.46f, 0.34f, 0.22f), new Vector3(-49.85f, TerraceHeight + 0.012f, z), new Vector3(0.5f, 0.02f, 0.85f), Quaternion.identity);
                StreetProp(corners, "exterior_aircon_unit", new Vector3(-50.18f, TerraceHeight + 2.7f, z - 3f), 90f, solid: false, part: name => name.Contains("rust") == (z > 5f));
            }
            // Lights along the whole lookout
            float high = TerraceHeight + 4.5f;
            Garland(new Vector3(-50.2f, high, 0.3f), new Vector3(-50.2f, high, 22.3f), 1f);
            Garland(new Vector3(-50.2f, high, 22.3f), new Vector3(-55.3f, TerraceHeight + 3.2f, 31.6f), 0.7f);
            Garland(new Vector3(-50.2f, high, 22.3f), new Vector3(-47.1f, TerraceHeight + 2.6f, 33.9f), 0.8f);
            bag.Tube(cream, new[] { new Vector3(-47.1f, TerraceHeight, 33.9f), new Vector3(-47.1f, TerraceHeight + 2.7f, 33.9f) }, 0.05f, 7);
            Garland(new Vector3(-50.2f, high, 0.3f), new Vector3(-50.3f, TerraceHeight + 3.2f, -9.4f), 0.6f);

            // Coin telescope that looks at the sea
            var foot = new Vector3(-47.65f, TerraceHeight, 24.9f + 6.3f);
            var teal = Mat("BoatTeal", 0.10f, 0.46f, 0.46f, 0.4f);
            bag.Lathe(foot, Quaternion.identity, new[] { (0.24f, 0f), (0.2f, 0.07f), (0.07f, 0.1f), (0.06f, 1.15f), (0f, 1.15f) }, 12, teal);
            var aim = Quaternion.Euler(-4f, 48f, 0f);
            bag.Box(teal, foot + Vector3.up * 1.28f, new Vector3(0.24f, 0.26f, 0.3f), aim);
            for (int s = -1; s <= 1; s += 2)
            {
                bag.Tube(teal, new[] { foot + Vector3.up * 1.32f + aim * new Vector3(s * 0.075f, 0f, -0.22f), foot + Vector3.up * 1.32f + aim * new Vector3(s * 0.075f, 0f, 0.44f) }, 0.065f, 10, 0.085f);
                bag.Disc(Mat("CarGlass", 0.05f, 0.07f, 0.08f, 0.92f), foot + Vector3.up * 1.32f + aim * new Vector3(s * 0.075f, 0f, 0.445f), aim * Vector3.forward, 0.08f, 12);
            }
            Solid(foot + Vector3.up * 0.75f, new Vector3(0.4f, 1.5f, 0.4f));

            // The bay, painted on the yellow house next to the lookout
            Mural("Harbor", new Vector3(-53.4f, TerraceHeight + 3.2f, 21.17f), Vector3.forward, 4.7f, 4.7f);
            StreetProp(corners, "outdoor_table_chair_set_01", new Vector3(-56.6f, TerraceHeight, 27.9f), 15f);

            // Stairs: a low wall with plants on each side
            foreach (float z in new[] { 4f, 24f })
            {
                for (int s = -1; s <= 1; s += 2)
                {
                    var side = new Vector3(-43.1f, 0f, z + s * 1.75f);
                    bag.Box(Mat("Plinth", 0.45f, 0.42f, 0.40f), side + Vector3.up * 0.22f, new Vector3(1.9f, 0.5f, 0.6f), Quaternion.identity);
                    Flowers(side + Vector3.up * 0.46f, Quaternion.identity, 1.7f, 0.42f, 0.42f, 34, s < 0 ? 0 : 2);
                }
            }
            foreach (float z in new[] { -16f, 14f, 33f })
            {
                for (int i = 0; i < 7; i++) Flowers(new Vector3(-44.4f, 0f, z) + Quaternion.Euler(0f, i * 51f, 0f) * Vector3.forward * 0.62f, Quaternion.identity, 0.45f, 0.45f, 0.26f, 8, i % 4);
            }
            bag.Tube(metal, new[] { new Vector3(-42.35f, 0f, 22.2f), new Vector3(-42.35f, 2.3f, 22.2f) }, 0.035f, 7);
            bag.Box(teal, new Vector3(-42.35f, 2.05f, 22.2f), new Vector3(0.05f, 0.34f, 1.15f), Quaternion.identity);
            bag.Box(cream, new Vector3(-42.31f, 2.05f, 22.2f), new Vector3(0.02f, 0.05f, 0.75f), Quaternion.identity);
            for (int s = -1; s <= 1; s += 2) bag.Box(cream, new Vector3(-42.31f, 2.05f + s * 0.06f, 22.52f), new Vector3(0.02f, 0.04f, 0.22f), Quaternion.Euler(s * 38f, 0f, 0f));
        }

        // Plaza

        static void DetailPlaza()
        {
            var cream = Mat("Trim", 0.95f, 0.91f, 0.82f);
            var red = Mat("AwningRed", 0.82f, 0.30f, 0.26f);
            var blue = Mat("WallBlue", 0.45f, 0.62f, 0.74f);
            var stone = Mat("Concrete", 0.56f, 0.56f, 0.54f);
            var iron = Mat("Iron", 0.07f, 0.07f, 0.075f, 0.4f);
            var brass = Mat("GoodsYellow", 0.95f, 0.74f, 0.28f);
            var teal = Mat("DoorTeal", 0.16f, 0.48f, 0.48f);

            // Bandstand
            Erase("Bandstand", "Canopy", "Base");
            var middle = new Vector3(0f, Curb, -43.5f);
            var turn = Quaternion.Euler(0f, 15f, 0f);
            bag.Lathe(middle, turn, new[] { (3.05f, 0f), (3.05f, 0.12f), (2.8f, 0.12f), (2.8f, 0.26f), (0f, 0.26f) }, 12, stone);
            bag.Ring(middle + Vector3.up * 0.265f, 1.2f, 1.5f, 24, Mat("MosaicTeal", 0.10f, 0.40f, 0.42f, 0.4f));
            bag.Ring(middle + Vector3.up * 0.265f, 0f, 0.5f, 12, red, cream);
            bag.Lathe(middle, turn, new[] { (3.25f, 2.95f), (3.25f, 3.1f), (2.75f, 3.45f), (1.75f, 3.95f), (0.75f, 4.3f), (0.42f, 4.38f), (0.42f, 4.7f), (0f, 5.1f) }, 12, red, cream);
            bag.Lathe(middle, turn, new[] { (0f, 4.2f), (1.7f, 3.85f), (3.22f, 2.96f) }, 12, Mat("BoatInside", 0.66f, 0.50f, 0.33f));
            bag.Ball(brass, middle + Vector3.up * 5.18f, 0.13f, 10);
            for (int i = 0; i < 12; i++)
            {
                var edge = middle + Quaternion.Euler(0f, i * 30f, 0f) * Vector3.forward * 3.05f + Vector3.up * 2.86f;
                bag.Ball(Bulb, edge, 0.055f, 6);
            }
            for (int i = 0; i < 6; i++)
            {
                // Two sides stay open: towards the street and towards the church.
                var heading = Quaternion.Euler(0f, 60f + i * 60f, 0f);
                Vector3 a = middle + Quaternion.Euler(0f, 30f + i * 60f, 0f) * Vector3.forward * 2.4f, b = middle + Quaternion.Euler(0f, 90f + i * 60f, 0f) * Vector3.forward * 2.4f;
                for (int s = 0; s < 2; s++)
                {
                    var post = s == 0 ? a : b;
                    var inwards = (s == 0 ? b - a : a - b).normalized;
                    Beam(cream, post + Vector3.up * 2.35f, post + inwards * 0.5f + Vector3.up * 2.85f, 0.07f);
                }
                if (i == 2 || i == 5) continue;
                foreach (float y in new[] { 0.42f, 1.05f }) Beam(cream, a + Vector3.up * y, b + Vector3.up * y, 0.08f);
                for (int k = 1; k < 12; k++) Beam(cream, Vector3.Lerp(a, b, k / 12f) + Vector3.up * 0.42f, Vector3.Lerp(a, b, k / 12f) + Vector3.up * 1.05f, 0.035f);
                Solid((a + b) * 0.5f + Vector3.up * 0.65f, new Vector3(Vector3.Distance(a, b), 1f, 0.1f), heading.eulerAngles.y);
            }

            // Star of tiles on the ground, all around it
            var wine = Mat("MosaicWine", 0.48f, 0.16f, 0.13f, 0.35f);
            var sea = Mat("MosaicTeal", 0.10f, 0.40f, 0.42f, 0.4f);
            bag.Ring(middle + Vector3.up * 0.006f, 3.5f, 3.72f, 48, wine);
            bag.Ring(middle + Vector3.up * 0.006f, 4.75f, 4.9f, 48, sea);
            for (int i = 0; i < 16; i++)
            {
                var point = Quaternion.Euler(0f, i * 22.5f, 0f);
                Vector3 At(float x, float z) => middle + point * new Vector3(x, 0.007f, z);
                bag.Sheet(i % 2 == 0 ? wine : sea, At(-0.34f, 3.75f), At(0.34f, 3.75f), At(0.02f, i % 2 == 0 ? 4.72f : 4.4f), At(-0.02f, i % 2 == 0 ? 4.72f : 4.4f), middle + Vector3.down);
            }

            // Party flags and lights from the roof to every lamp
            var top = middle + Vector3.up * 4.62f;
            foreach (var lamp in new[] { new Vector3(-4.96f, Curb + 4.35f, -48f), new Vector3(4.96f, Curb + 4.35f, -48f), new Vector3(-4.96f, Curb + 4.35f, -38.5f), new Vector3(4.96f, Curb + 4.35f, -38.5f), new Vector3(-12.4f, Curb + 4.35f, -42f), new Vector3(12.4f, Curb + 4.35f, -42f) })
            {
                Pennants(top, lamp, 0.45f);
            }
            Garland(new Vector3(-12.4f, Curb + 4.3f, -42f), new Vector3(-4.96f, Curb + 4.3f, -38.5f), 0.5f);
            Garland(new Vector3(-4.96f, Curb + 4.3f, -38.5f), new Vector3(4.96f, Curb + 4.3f, -38.5f), 0.55f);
            Garland(new Vector3(4.96f, Curb + 4.3f, -38.5f), new Vector3(12.4f, Curb + 4.3f, -42f), 0.5f);

            DetailChurch(cream, blue, stone, iron, brass);
            DetailMarket(cream);

            // Flower beds around the trees
            foreach (float x in new[] { -8f, 8f })
            {
                for (int i = 0; i < 4; i++)
                {
                    var side = Quaternion.Euler(0f, i * 90f, 0f);
                    Flowers(new Vector3(x, Curb + 0.42f, -37.5f) + side * Vector3.forward * 0.48f, side, 1.2f, 0.34f, 0.34f, 24, (i + (x < 0f ? 0 : 2)) % 4);
                }
                bag.Lathe(new Vector3(x, Curb, -49.5f), Quaternion.identity, new[] { (1.15f, 0f), (1.15f, 0.3f), (0.95f, 0.3f), (0.95f, 0.2f), (0f, 0.2f) }, 16, stone);
                Solid(new Vector3(x, Curb + 0.15f, -49.5f), new Vector3(1.9f, 0.3f, 1.9f));
                for (int i = 0; i < 9; i++) Flowers(new Vector3(x, Curb + 0.2f, -49.5f) + Quaternion.Euler(0f, i * 40f, 0f) * Vector3.forward * 0.68f, Quaternion.identity, 0.4f, 0.4f, 0.32f, 9, i % 4);
                // Litter bin next to each bench
                var bin = new Vector3(x, Curb, -41.7f);
                bag.Lathe(bin, Quaternion.identity, new[] { (0.2f, 0.12f), (0.24f, 0.78f), (0.21f, 0.78f), (0.19f, 0.3f) }, 12, teal);
                bag.Tube(iron, new[] { bin, bin + Vector3.up * 0.2f }, 0.06f, 8);
                Solid(bin + Vector3.up * 0.4f, new Vector3(0.45f, 0.8f, 0.45f));
                Bench(corners, new Vector3(x * 0.55f, Curb, -36f), 0f);
            }

            // Posts that keep the cars out
            for (float x = -22f; x <= 22f; x += 2.2f)
            {
                if (Mathf.Abs(Mathf.Abs(x) - 5.25f) < 1.4f || (x > -19f && x < -8.4f)) continue;
                var foot = new Vector3(x, Curb, -33.3f);
                bag.Lathe(foot, Quaternion.identity, new[] { (0.1f, 0f), (0.085f, 0.1f), (0.07f, 0.62f), (0.09f, 0.66f), (0.075f, 0.74f), (0f, 0.8f) }, 10, iron);
                Solid(foot + Vector3.up * 0.4f, new Vector3(0.18f, 0.8f, 0.18f));
            }

            // In front of the police station: notice board, flower pots and a bench
            var board = new Vector3(15.55f, Curb, -47.6f);
            foreach (float z in new[] { -0.6f, 0.6f }) bag.Box(iron, board + new Vector3(0f, 0.95f, z), new Vector3(0.06f, 1.9f, 0.06f), Quaternion.identity);
            bag.Box(Mat("DoorBrown", 0.40f, 0.26f, 0.20f), board + Vector3.up * 1.45f, new Vector3(0.06f, 0.9f, 1.3f), Quaternion.identity);
            var papers = new[] { cream, brass, blue, cream, red, cream };
            for (int i = 0; i < 6; i++) bag.Box(papers[i], board + new Vector3(-0.04f, 1.26f + (i % 2) * 0.38f, -0.44f + (i / 2) * 0.42f), new Vector3(0.012f, 0.3f, 0.24f), Quaternion.Euler(Between(-5f, 5f), 0f, 0f));
            for (int s = -1; s <= 1; s += 2) Pot(new Vector3(15.6f, Curb, -43f + s * 1.1f), 1.3f, 1);
            foreach (var (place, yaw) in new[] { (new Vector3(-33f, Curb, -32.6f), 0f), (new Vector3(33f, Curb, -32.6f), 0f) })
            {
                for (int s = -1; s <= 1; s += 2) Pot(place + new Vector3(s * 1.05f, 0f, -0.1f), 1.15f, chance.Next(4));
            }
            Bicycle(new Vector3(11.9f, Curb, -46.9f), 90f, Mat("GoodsYellow", 0.95f, 0.74f, 0.28f));
        }

        static void DetailChurch(Material cream, Material blue, Material stone, Material iron, Material brass)
        {
            Vector3 At(float x, float y, float z) => new Vector3(x, Curb + y, -53f + z);
            // Arch over the door and round windows instead of square ones
            for (int k = 0; k < 2; k++)
            {
                bag.Tube(k == 0 ? blue : cream, Enumerable.Range(0, 13).Select(i => At(Mathf.Cos(i * Mathf.PI / 12f) * (1.12f + k * 0.2f), 3.35f + Mathf.Sin(i * Mathf.PI / 12f) * (0.72f + k * 0.16f), 0.1f)).ToArray(), 0.1f, 8);
            }
            Erase("Church", "RoseWindow");
            var panes = new[] { Mat("GlassRed", 0.66f, 0.10f, 0.12f, 0.8f), Mat("GlassBlue", 0.10f, 0.26f, 0.58f, 0.8f), Mat("GlassGold", 0.84f, 0.56f, 0.18f, 0.7f), Mat("GlassGreen", 0.12f, 0.42f, 0.28f, 0.8f) };
            for (int i = 0; i < 6; i++)
            {
                Vector3 Edge(float step) => At(Mathf.Cos(step * Mathf.PI / 6f) * 1.06f, 3.38f + Mathf.Sin(step * Mathf.PI / 6f) * 0.68f, 0.07f);
                bag.Sheet(panes[i % 4], At(-0.01f, 3.38f, 0.07f), At(0.01f, 3.38f, 0.07f), Edge(i), Edge(i + 1f), At(0f, 3.5f, -1f));
                Beam(cream, At(0f, 3.38f, 0.085f), Edge(i), 0.035f);
            }
            var rose = At(0f, 5.6f, 0.08f);
            bag.Lathe(rose, Quaternion.Euler(90f, 0f, 0f), new[] { (0.72f, 0f), (0.72f, 0.1f), (0.6f, 0.1f), (0.6f, 0.03f) }, 24, cream);
            bag.Lathe(rose, Quaternion.Euler(90f, 0f, 0f), new[] { (0.6f, 0.035f), (0.17f, 0.035f) }, 12, panes);
            bag.Lathe(rose, Quaternion.Euler(90f, 0f, 0f), new[] { (0.17f, 0.05f), (0f, 0.06f) }, 12, panes[2]);
            // Cross
            var cross = new Vector3(0f, Curb + 9.25f, -53.14f);
            bag.Box(iron, cross + Vector3.up * 0.55f, new Vector3(0.11f, 1.3f, 0.11f), Quaternion.identity);
            bag.Box(iron, cross + Vector3.up * 0.78f, new Vector3(0.7f, 0.11f, 0.11f), Quaternion.identity);
            for (int s = -1; s <= 1; s += 2)
            {
                // Open bell towers with a bell each
                var bell = At(s * 4.1f, 7.1f, 1.2f);
                bag.Box(Mat("FrameDark", 0.10f, 0.13f, 0.13f, 0.35f), bell + new Vector3(0f, 0.28f, -0.03f), new Vector3(0.9f, 1.4f, 0.04f), Quaternion.identity);
                bag.Tube(cream, Enumerable.Range(0, 11).Select(i => bell + new Vector3(Mathf.Cos(i * Mathf.PI / 10f) * 0.5f, 0.92f + Mathf.Sin(i * Mathf.PI / 10f) * 0.4f, 0f)).ToArray(), 0.07f, 7);
                foreach (float x in new[] { -0.5f, 0.5f }) bag.Box(cream, bell + new Vector3(x, 0.25f, 0f), new Vector3(0.14f, 1.4f, 0.12f), Quaternion.identity);
                bag.Box(cream, bell + new Vector3(0f, -0.47f, 0.06f), new Vector3(1.3f, 0.12f, 0.28f), Quaternion.identity);
                bag.Lathe(bell + new Vector3(0f, 0.05f, 0.08f), Quaternion.identity, new[] { (0.3f, 0f), (0.27f, 0.07f), (0.19f, 0.25f), (0.16f, 0.42f), (0.06f, 0.5f), (0f, 0.52f) }, 14, brass);
                // Flower beds and a lantern on each side of the steps
                var bed = At(s * 3.4f, 0f, 1.5f);
                bag.Box(stone, bed + Vector3.up * 0.15f, new Vector3(2f, 0.3f, 0.7f), Quaternion.identity);
                Flowers(bed + Vector3.up * 0.3f, Quaternion.identity, 1.8f, 0.5f, 0.4f, 44, s < 0 ? 3 : 1);
                Solid(bed + Vector3.up * 0.2f, new Vector3(2f, 0.4f, 0.7f));
                bag.Box(iron, At(s * 1.34f, 2.95f, 0.2f), new Vector3(0.16f, 0.3f, 0.16f), Quaternion.identity);
                bag.Box(Bulb, At(s * 1.34f, 2.93f, 0.2f), new Vector3(0.12f, 0.2f, 0.18f), Quaternion.identity);
                foreach (float y in new[] { 3.1f, 5.9f }) bag.Box(blue, At(s * 4.1f, y, 0.2f), new Vector3(2.02f, 0.14f, 2.02f), Quaternion.identity);
            }
            bag.Box(stone, At(0f, 0.05f, 1.75f), new Vector3(4.6f, 0.1f, 0.6f), Quaternion.identity);
        }

        static void DetailMarket(Material cream)
        {
            var straw = Mat("Straw", 0.80f, 0.66f, 0.42f);
            var goods = new[] { Mat("Orange", 0.95f, 0.46f, 0.08f, 0.4f), Mat("Tomato", 0.84f, 0.16f, 0.10f, 0.5f), Mat("Lime", 0.42f, 0.62f, 0.14f, 0.4f), Mat("Mango", 0.96f, 0.66f, 0.16f, 0.4f), Mat("Plum", 0.38f, 0.14f, 0.32f, 0.4f) };
            Erase("Stall", "Fruit", "Crate");
            var stalls = level.GetComponentsInChildren<Transform>(true).Where(t => t.name == "Stall").OrderByDescending(t => t.position.z).ToArray();
            for (int i = 0; i < stalls.Length; i++)
            {
                var turn = stalls[i].rotation;
                var origin = stalls[i].position;
                Vector3 At(float x, float y, float z) => origin + turn * new Vector3(x, y, z);
                // Tilted boxes full of fruit on the counter
                for (int k = 0; k < 4; k++)
                {
                    if (i == 1 && k == 0) continue;
                    Crate(At(-1.2f + k * 0.8f, 0.97f, 0.82f), 90f, new Vector3(0.62f, 0.16f, 0.66f), goods[(k + i * 2) % goods.Length]);
                    bag.Box(cream, At(-1.2f + k * 0.8f, 1.16f, 1.16f), new Vector3(0.18f, 0.12f, 0.012f), turn);
                }
                // Baskets on the ground
                for (int k = 0; k < 2; k++)
                {
                    var basket = At(-1.2f + k * 0.75f, 0f, 1.62f);
                    bag.Lathe(basket, Quaternion.identity, new[] { (0.2f, 0f), (0.29f, 0.26f), (0.31f, 0.26f), (0.31f, 0.3f), (0.26f, 0.3f) }, 12, straw);
                    for (int n = 0; n < 12; n++) bag.Ball(goods[(k * 2 + i + 1) % goods.Length], basket + Quaternion.Euler(0f, n * 137.5f, 0f) * Vector3.forward * 0.21f * Mathf.Sqrt(n / 12f) + Vector3.up * (0.34f - n * 0.006f), 0.075f, 7);
                    Solid(basket + Vector3.up * 0.18f, new Vector3(0.55f, 0.36f, 0.55f));
                }
                Crate(At(1.15f, 0f, 1.62f), 90f + Between(-8f, 8f), new Vector3(0.5f, 0.4f, 0.7f), goods[(i + 3) % goods.Length]);
                Solid(At(1.15f, 0.25f, 1.62f), new Vector3(0.6f, 0.5f, 0.75f), 90f);
                // Bananas and garlic hang from the roof, and a scale
                for (int k = 0; k < 3; k++)
                {
                    var hook = At(-1.1f + k * 1.1f, 2.3f, 1.05f);
                    bag.Tube(Mat("Rope", 0.72f, 0.62f, 0.44f), new[] { hook + Vector3.up * 0.25f, hook }, 0.008f, 4);
                    if (k == 1)
                    {
                        bag.Ball(cream, hook + Vector3.down * 0.06f, 0.09f, 10);
                        bag.Lathe(hook + Vector3.down * 0.46f, Quaternion.identity, new[] { (0.07f, 0f), (0.19f, 0.07f) }, 14, Mat("Chrome", 0.70f, 0.72f, 0.74f, 0.85f));
                        for (int s = -1; s <= 1; s += 2) bag.Tube(Mat("Metal", 0.24f, 0.27f, 0.29f), new[] { hook + Vector3.down * 0.14f, hook + new Vector3(s * 0.17f, -0.39f, 0f) }, 0.005f, 4);
                        continue;
                    }
                    for (int n = 0; n < 9; n++)
                    {
                        var heading = Quaternion.Euler(0f, n * 40f, 0f);
                        var from = hook + Vector3.down * (0.04f + (n % 3) * 0.07f);
                        bag.Tube(Mat("Banana", 0.95f, 0.80f, 0.20f, 0.35f), new[] { from, from + heading * new Vector3(0f, -0.02f, 0.09f), from + heading * new Vector3(0f, -0.1f, 0.13f), from + heading * new Vector3(0f, -0.17f, 0.1f) }, 0.022f, 6, 0.01f);
                    }
                }
                Garland(At(-1.65f, 2.5f, 1.5f), At(1.65f, 2.5f, 1.5f), 0.12f, 0.42f);
            }
        }
    }
}
