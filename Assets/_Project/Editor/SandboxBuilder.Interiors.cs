using System.Collections.Generic;
using System.Linq;
using MareaBaja.Core;
using MareaBaja.Gameplay;
using UnityEditor;
using UnityEngine;

namespace MareaBaja.EditorTools
{
    /// <summary>Places of Ladrillal that the player can own: the warehouse, the grow room and a motel room.</summary>
    public static partial class SandboxBuilder
    {
        const int MotelRent = 80;
        const int GrowRoomPrice = 350;
        const int WarehousePrice = 900;

        // Shared pieces

        static Bounds Area(Site site, Vector3 from, Vector3 to)
        {
            var area = new Bounds(site.At(from.x, from.y, from.z), Vector3.zero);
            area.Encapsulate(site.At(to.x, to.y, to.z));
            return area;
        }

        /// <summary>A hinged door with its hinge on the left. Nobody gets in until the place is bought.</summary>
        static Property HouseDoor(Site site, float left, float floor, float width, float height, Material paint, float depth = -0.1f)
        {
            var hinge = new GameObject("Hinge").transform;
            hinge.SetParent(site.Root);
            hinge.SetPositionAndRotation(site.At(left, floor, depth), site.Turn * Quaternion.Euler(0f, 90f, 0f));
            var door = hinge.gameObject.AddComponent<Door>();
            var panel = Box("Panel", hinge, site.At(left + width * 0.5f, floor + height * 0.5f, depth), new Vector3(width - 0.03f, height - 0.02f, 0.07f), paint, isStatic: false);
            panel.transform.rotation = site.Turn;
            var knob = Box("Knob", hinge, site.At(left + width - 0.11f, floor + 1.0f, depth), new Vector3(0.07f, 0.07f, 0.2f), Mat("GoodsYellow", 0.95f, 0.74f, 0.28f), solid: false, isStatic: false);
            knob.transform.rotation = site.Turn;
            for (int s = -1; s <= 1; s += 2)
            {
                foreach (var (y, h) in new[] { (0.30f, 0.40f), (0.72f, 0.36f) })
                {
                    var inset = Box("Inset", hinge, site.At(left + width * 0.5f, floor + height * y, depth + s * 0.04f), new Vector3(width * 0.66f, height * h, 0.02f), paint, solid: false, isStatic: false);
                    inset.transform.rotation = site.Turn;
                }
            }
            var property = panel.AddComponent<Property>();
            property.Configure("Local", "Comprar", 0, false, Unlock.None, default, door);
            return property;
        }

        static Property Describe(Property property, string label, string action, int price, bool bank, Unlock unlock, Bounds inside)
        {
            MonoBehaviour door = property.GetComponentInParent<Door>();
            if (door == null) door = property.GetComponentInParent<RollDoor>();
            property.Configure(label, action, price, bank, unlock, inside, door);
            return property;
        }

        static GameObject Spot(Site site, float x, float y, float z, Color color, float intensity, float range, float angle = 130f)
        {
            var light = new GameObject("RoomLight").AddComponent<Light>();
            light.transform.SetParent(site.Root);
            light.transform.SetPositionAndRotation(site.At(x, y, z), Quaternion.Euler(90f, 0f, 0f));
            // A very wide lamp also lights the ceiling.
            light.type = angle >= 150f ? LightType.Point : LightType.Spot;
            if (light.type == LightType.Spot)
            {
                light.spotAngle = angle;
                light.innerSpotAngle = angle * 0.5f;
            }
            light.color = color;
            light.intensity = intensity;
            light.range = range;
            light.gameObject.SetActive(false);
            return light.gameObject;
        }

        static void LightRoom(Site site, Vector3 center, params GameObject[] lights)
        {
            var room = new GameObject("Room Lights");
            room.transform.SetParent(site.Root);
            room.transform.position = site.At(center.x, center.y, center.z);
            room.AddComponent<InteriorLights>().Configure(lights);
        }

        static void StorageChest(Site site, float x, float floor, float z, float turn)
        {
            var chest = new GameObject("Chest").transform;
            chest.SetParent(site.Root);
            chest.SetPositionAndRotation(site.At(x, floor, z), site.Turn * Quaternion.Euler(0f, turn, 0f));
            var wood = Mat("Wood", 0.52f, 0.37f, 0.25f);
            Part(chest, new Vector3(0f, 0.25f, 0f), new Vector3(0.65f, 0.5f, 1.1f), Mat("DoorBrown", 0.40f, 0.26f, 0.20f));
            var body = chest.gameObject.AddComponent<BoxCollider>();
            body.center = new Vector3(0f, 0.3f, 0f);
            body.size = new Vector3(0.67f, 0.62f, 1.12f);
            var lid = Child("Lid", chest, new Vector3(-0.32f, 0.5f, 0f));
            Part(lid, new Vector3(0.32f, 0.07f, 0f), new Vector3(0.69f, 0.14f, 1.14f), wood);
            Part(lid, new Vector3(0.67f, 0.02f, 0f), new Vector3(0.05f, 0.14f, 0.16f), Mat("GoodsYellow", 0.95f, 0.74f, 0.28f));
            Assign(chest.gameObject.AddComponent<StorageBox>(), ("lid", lid), ("extension", ChestExtension(chest)));
        }

        static void Bedroom(Site site, float x, float floor, float z, Material cloth)
        {
            var bed = new GameObject("Bed").transform;
            bed.SetParent(site.Root);
            bed.SetPositionAndRotation(site.At(x, floor, z), site.Turn);
            bed.gameObject.AddComponent<Bed>();
            Part(bed, new Vector3(0f, 0.22f, 0f), new Vector3(1.5f, 0.36f, 2.1f), Mat("DoorBrown", 0.40f, 0.26f, 0.20f));
            Part(bed, new Vector3(0f, 0.48f, 0.02f), new Vector3(1.46f, 0.2f, 2.04f), Mat("Trim", 0.95f, 0.91f, 0.82f));
            Part(bed, new Vector3(0f, 0.53f, 0.28f), new Vector3(1.52f, 0.16f, 1.5f), cloth);
            Part(bed, new Vector3(0f, 0.75f, -1.06f), new Vector3(1.6f, 1.0f, 0.08f), Mat("DoorBrown", 0.40f, 0.26f, 0.20f));
            for (int s = -1; s <= 1; s += 2) Part(bed, new Vector3(s * 0.36f, 0.64f, -0.78f), new Vector3(0.6f, 0.14f, 0.38f), Mat("Trim", 0.95f, 0.91f, 0.82f)).localRotation = Quaternion.Euler(-14f, s * 3f, 0f);
            var body = bed.gameObject.AddComponent<BoxCollider>();
            body.center = new Vector3(0f, 0.34f, 0f);
            body.size = new Vector3(1.52f, 0.68f, 2.12f);
        }

        static void WorkTable(Site site, float x, float z, float width, float depth, float height, Material top)
        {
            var steel = Mat("Steel", 0.62f, 0.66f, 0.70f, 0.45f);
            site.Solid("TableTop", x, height - 0.03f, z, width, 0.06f, depth, top);
            site.Detail(steel, x, 0.3f, z, width - 0.1f, 0.03f, depth - 0.1f);
            for (int i = 0; i < 4; i++) site.Detail(steel, x + (i % 2 == 0 ? 1f : -1f) * (width * 0.5f - 0.06f), height * 0.5f, z + (i < 2 ? 1f : -1f) * (depth * 0.5f - 0.06f), 0.06f, height, 0.06f);
        }

        /// <summary>Metal shelves with crates, bottles and boxes.</summary>
        static void Rack(Site site, float x, float z, float length, int seed, bool sideways = false)
        {
            var steel = Mat("RackSteel", 0.26f, 0.28f, 0.30f, 0.4f);
            var random = new System.Random(seed);
            float Range(float from, float to) => from + (float)random.NextDouble() * (to - from);
            var bins = new[] { Mat("BinGray", 0.62f, 0.66f, 0.68f), Mat("PoliceNavy", 0.16f, 0.22f, 0.36f), Mat("BinGreen", 0.30f, 0.38f, 0.26f), Mat("Cardboard", 0.62f, 0.45f, 0.28f), Mat("Cardboard", 0.62f, 0.45f, 0.28f), Mat("DoorTeal", 0.16f, 0.48f, 0.48f) };
            void Put(Material material, float along, float y, float across, float l, float h, float d)
            {
                if (sideways) site.Detail(material, x + across, y, z + along, d, h, l);
                else site.Detail(material, x + along, y, z + across, l, h, d);
            }
            const float deep = 0.7f, tall = 2.5f;
            for (int i = 0; i < 4; i++) Put(steel, (i % 2 == 0 ? 1f : -1f) * length * 0.5f, tall * 0.5f, (i < 2 ? 1f : -1f) * deep * 0.5f, 0.06f, tall, 0.06f);
            for (int level = 0; level < 4; level++)
            {
                float y = 0.18f + level * 0.74f;
                Put(steel, 0f, y, 0f, length, 0.05f, deep);
                for (float at = -length * 0.5f + 0.12f; at < length * 0.5f - 0.3f;)
                {
                    float w = Range(0.28f, 0.52f), h = Range(0.2f, 0.42f);
                    if (at + w > length * 0.5f - 0.05f) break;
                    if (random.NextDouble() < 0.24)
                    {
                        // A group of bottles
                        for (int b = 0; b < 3; b++)
                        {
                            var foot = sideways ? site.At(x + Range(-0.15f, 0.15f), y + 0.03f, z + at + 0.08f + b * 0.15f) : site.At(x + at + 0.08f + b * 0.15f, y + 0.03f, z + Range(-0.15f, 0.15f));
                            var paint = b == 1 ? Mat("BottleBrown", 0.34f, 0.17f, 0.08f, 0.8f) : Mat("Trim", 0.95f, 0.91f, 0.82f);
                            bag.Tube(paint, new[] { foot, foot + Vector3.up * 0.2f }, 0.055f, 9);
                            bag.Tube(paint, new[] { foot + Vector3.up * 0.2f, foot + Vector3.up * 0.28f }, 0.055f, 9, 0.02f);
                        }
                        at += 0.5f;
                        continue;
                    }
                    var bin = bins[random.Next(bins.Length)];
                    Put(bin, at + w * 0.5f, y + 0.03f + h * 0.5f, 0f, w, h, 0.5f);
                    if (bin.name != "Cardboard") Put(bin, at + w * 0.5f, y + 0.03f + h, 0f, w + 0.03f, 0.03f, 0.54f);
                    else Put(Mat("Tape", 0.76f, 0.62f, 0.42f), at + w * 0.5f, y + 0.032f + h * 0.5f, 0f, 0.05f, h + 0.004f, 0.504f);
                    at += w + 0.07f;
                }
            }
            var body = new GameObject("RackBody").AddComponent<BoxCollider>();
            body.transform.SetParent(site.Root);
            body.transform.SetPositionAndRotation(site.At(x, tall * 0.5f, z), site.Turn);
            body.size = sideways ? new Vector3(deep, tall, length) : new Vector3(length, tall, deep);
        }

        static void Pallet(Site site, float x, float z, int boxes)
        {
            var wood = Mat("PalletWood", 0.60f, 0.47f, 0.32f);
            for (int i = 0; i < 6; i++) site.Detail(wood, x - 0.5f + i * 0.2f, 0.13f, z, 0.15f, 0.025f, 1.0f);
            for (int i = -1; i <= 1; i++) site.Detail(wood, x, 0.07f, z + i * 0.42f, 1.15f, 0.1f, 0.09f);
            var body = new GameObject("PalletBody").AddComponent<BoxCollider>();
            body.transform.SetParent(site.Root);
            float height = boxes > 3 ? 1.0f : 0.6f;
            body.transform.SetPositionAndRotation(site.At(x, height * 0.5f, z), site.Turn);
            body.size = new Vector3(1.15f, height, 1.0f);
            for (int i = 0; i < boxes; i++)
            {
                var spot = site.At(x + (i % 2 == 0 ? -0.27f : 0.27f), 0.145f + i / 4 * 0.44f, z + (i % 4 < 2 ? -0.24f : 0.24f));
                ArtLibrary.Spawn("cardboard_box_01", site.Root, spot, i * 90f + 4f * (i % 3), 1.25f);
            }
        }

        static void Flask(Site site, float x, float y, float z, float size, Color liquid)
        {
            var glass = Mat("FlaskGlass", 0.75f, 0.88f, 0.90f, 0.95f);
            var fill = Mat("Liquid-" + ColorUtility.ToHtmlStringRGB(liquid), liquid.r, liquid.g, liquid.b, 0.85f);
            var foot = site.At(x, y, z);
            bag.Tube(fill, new[] { foot, foot + Vector3.up * size * 0.5f }, size * 0.42f, 12, size * 0.27f);
            bag.Tube(glass, new[] { foot + Vector3.up * size * 0.5f, foot + Vector3.up * size * 0.8f }, size * 0.27f, 12, size * 0.13f);
            bag.Tube(glass, new[] { foot + Vector3.up * size * 0.8f, foot + Vector3.up * size * 1.2f }, size * 0.13f, 10);
            bag.Tube(glass, new[] { foot + Vector3.up * size * 1.18f, foot + Vector3.up * size * 1.24f }, size * 0.17f, 10);
        }

        // Warehouse

        static void BuildLaboratory(Site site, Goods goods, float wide, float depth, float wall, float rise, Property property)
        {
            var dark = Mat("FrameDark", 0.10f, 0.13f, 0.13f, 0.35f);
            var beam = Mat("RackSteel", 0.26f, 0.28f, 0.30f, 0.4f);
            var steel = Mat("Steel", 0.62f, 0.66f, 0.70f, 0.45f);
            var wood = Mat("Wood", 0.52f, 0.37f, 0.25f);
            Describe(property, "Bodega de ladrillo", "Comprar", WarehousePrice, true, Unlock.None, Area(site, new Vector3(-wide + 0.2f, -0.2f, -0.35f), new Vector3(wide - 0.2f, wall, -depth + 0.2f)));

            // Roof structure
            for (int i = 0; i < 4; i++)
            {
                float z = -1.4f - i * 2.9f;
                for (int s = -1; s <= 1; s += 2)
                {
                    float cx = s * wide * 0.5f, half = wide * 0.5f - 0.15f;
                    site.Beam(beam, new Vector3(cx - half, wall - 0.1f, z), new Vector3(cx + half, wall - 0.1f, z), 0.16f);
                    site.Beam(beam, new Vector3(cx, wall - 0.1f, z), new Vector3(cx, wall + rise - 0.25f, z), 0.1f);
                    for (int k = -1; k <= 1; k += 2)
                    {
                        site.Beam(beam, new Vector3(cx + k * half, wall - 0.05f, z), new Vector3(cx, wall + rise - 0.2f, z), 0.13f);
                        site.Beam(beam, new Vector3(cx + k * half * 0.5f, wall - 0.1f, z), new Vector3(cx + k * half * 0.5f, wall + rise * 0.45f, z), 0.07f);
                        site.Beam(beam, new Vector3(cx, wall - 0.1f, z), new Vector3(cx + k * half * 0.5f, wall + rise * 0.45f, z), 0.07f);
                    }
                }
                site.Solid("Column", 0f, wall * 0.5f, z, 0.2f, wall, 0.2f, beam);
            }

            // Fluorescent lamps
            var tube = ArtLibrary.Tube("StorePanel", new Color(0.92f, 1f, 0.97f), always: 0.4f);
            var lights = new List<GameObject>();
            foreach (float x in new[] { -6.6f, -2.6f, 2.6f, 6.6f })
            {
                foreach (float z in new[] { -3.2f, -8.3f })
                {
                    site.Detail(dark, x, 3.95f, z, 0.3f, 0.09f, 1.9f);
                    for (int s = -1; s <= 1; s += 2) site.Detail(tube, x + s * 0.07f, 3.89f, z, 0.05f, 0.05f, 1.8f);
                    for (int s = -1; s <= 1; s += 2) site.Detail(dark, x, 4.25f, z + s * 0.8f, 0.015f, 0.6f, 0.015f);
                }
                foreach (float z in new[] { -3.2f, -8.3f }) lights.Add(Spot(site, x, 3.3f, z, new Color(0.88f, 1f, 0.95f), 9f, 9f, 150f));
            }

            // Shelves in the middle, as an island
            Rack(site, 0.9f, -4.4f, 3.6f, 1, sideways: true);
            Rack(site, 1.75f, -4.4f, 3.6f, 2, sideways: true);
            Rack(site, 7.0f, -10.75f, 4.0f, 3);
            Rack(site, 2.6f, -10.75f, 4.0f, 4);

            // Laboratory table with glassware
            WorkTable(site, -5.2f, -10.6f, 4.6f, 0.95f, 0.92f, steel);
            WorkTable(site, -1.5f, -10.6f, 2.4f, 0.95f, 0.92f, wood);
            var colors = new[] { new Color(0.30f, 0.72f, 0.92f), new Color(0.95f, 0.55f, 0.66f), new Color(0.98f, 0.82f, 0.35f), new Color(0.45f, 0.88f, 0.70f) };
            for (int i = 0; i < 7; i++) Flask(site, -7.1f + i * 0.52f, 0.92f, -10.75f + (i % 2) * 0.28f, 0.17f + (i % 3) * 0.05f, colors[i % colors.Length]);
            site.Detail(dark, -3.5f, 0.94f, -10.7f, 0.35f, 0.03f, 0.25f);
            site.Detail(steel, -3.62f, 1.3f, -10.7f, 0.02f, 0.75f, 0.02f);
            Flask(site, -3.4f, 1.15f, -10.7f, 0.2f, colors[0]);
            site.Detail(steel, -3.5f, 1.32f, -10.7f, 0.26f, 0.02f, 0.02f);
            for (int i = 0; i < 6; i++)
            {
                var foot = site.At(-2.2f + i * 0.09f, 0.95f, -10.7f);
                bag.Tube(Mat("FlaskGlass", 0.75f, 0.88f, 0.90f, 0.95f), new[] { foot, foot + Vector3.up * 0.2f }, 0.022f, 8);
            }
            site.Detail(wood, -1.97f, 1.0f, -10.7f, 0.62f, 0.04f, 0.1f);
            // Desk lamp
            site.Detail(dark, -0.9f, 0.94f, -10.8f, 0.18f, 0.03f, 0.18f);
            site.Beam(dark, new Vector3(-0.9f, 0.94f, -10.8f), new Vector3(-1.05f, 1.35f, -10.75f), 0.025f);
            site.Beam(dark, new Vector3(-1.05f, 1.35f, -10.75f), new Vector3(-0.85f, 1.45f, -10.5f), 0.025f);
            site.Detail(ArtLibrary.Tube("DeskLamp", new Color(1f, 0.62f, 0.28f), always: 0.38f), -0.84f, 1.41f, -10.47f, 0.13f, 0.04f, 0.13f);
            lights.Add(Spot(site, -0.84f, 1.45f, -10.45f, new Color(1f, 0.70f, 0.38f), 7f, 3f, 120f));

            // Industrial pot: three mixes at once
            var pot = site.At(-wide + 0.95f, 0f, -6.6f);
            BuildMixingStation(site.Root, goods, pot, batches: 3);
            foreach (float z in new[] { -5.0f, -4.0f })
            {
                var foot = site.At(-wide + 0.8f, 0f, z);
                bag.Tube(steel, new[] { foot + Vector3.up * 0.35f, foot + Vector3.up * 1.9f }, 0.42f, 18);
                bag.Tube(steel, new[] { foot + Vector3.up * 1.9f, foot + Vector3.up * 2.15f }, 0.42f, 18, 0.12f);
                bag.Tube(steel, new[] { foot + Vector3.up * 0.35f, foot + Vector3.up * 0.1f }, 0.42f, 18, 0.15f);
                for (int i = 0; i < 3; i++) bag.Box(beam, foot + Quaternion.Euler(0f, i * 120f, 0f) * new Vector3(0.36f, 0.2f, 0f), new Vector3(0.05f, 0.4f, 0.05f), Quaternion.identity);
                bag.Tube(beam, new[] { foot + Vector3.up * 2.12f, foot + Vector3.up * 2.9f, site.At(-wide + 0.3f, 2.9f, z) }, 0.05f, 8);
                site.Solid("TankBody", -wide + 0.8f, 1.1f, z, 0.84f, 2.2f, 0.84f, steel).GetComponent<MeshRenderer>().enabled = false;
            }
            bag.Tube(beam, new[] { site.At(-wide + 0.3f, 2.9f, -3.2f), site.At(-wide + 0.3f, 2.9f, -7.4f), site.At(-wide + 0.3f, 1.5f, -7.4f) }, 0.05f, 8);

            BuildPackingStation(site.Root, goods, site.At(wide - 0.95f, 0f, -6.4f), bags: 5);
            StorageChest(site, wide - 0.6f, 0f, -3.6f, 180f);
            StorageChest(site, wide - 0.6f, 0f, -2.3f, 180f);

            Pallet(site, 3.9f, -2.1f, 7);
            Pallet(site, 5.3f, -2.2f, 3);
            Pallet(site, -1.6f, -2.0f, 5);
            ArtLibrary.Spawn("barrel_03", site.Root, site.At(3.5f, 0f, -7.9f), 20f);
            ArtLibrary.Spawn("barrel_03", site.Root, site.At(4.2f, 0f, -8.1f), 90f);
            ArtLibrary.Spawn("plastic_crate_02", site.Root, site.At(5.3f, 0.6f, -2.2f), 100f);
            ArtLibrary.Spawn("trashbag", site.Root, site.At(-8.3f, 0f, -9.3f), 20f);
            foreach (float x in new[] { -3.3f, 5.0f })
            {
                site.Detail(Mat("GoodsYellow", 0.95f, 0.74f, 0.28f), x, 2.2f, -depth + 0.32f, 0.42f, 0.55f, 0.02f);
                site.Detail(Mat("HairBlack", 0.12f, 0.10f, 0.10f), x, 2.28f, -depth + 0.335f, 0.05f, 0.2f, 0.01f);
                site.Detail(Mat("HairBlack", 0.12f, 0.10f, 0.10f), x, 2.1f, -depth + 0.335f, 0.05f, 0.05f, 0.01f);
            }
            foreach (float x in new[] { -4.6f, 4.6f }) Hum(site.Root, site.At(x, 3.9f, -5.7f), Sound.LampHum, 0.3f, 10f);
            LightRoom(site, new Vector3(0f, 1f, -depth * 0.5f), lights.ToArray());
        }

        // Grow room

        static void BuildGrowRoom(Goods goods)
        {
            var group = Group("Grow Room");
            var site = new Site(group, "Brick Shed", new Vector3(140f, 0.04f, 27.4f), 180f);
            var wood = Mat("Wood", 0.52f, 0.37f, 0.25f);
            var beam = Mat("DoorBrown", 0.40f, 0.26f, 0.20f);
            var stone = Mat("Concrete", 0.56f, 0.56f, 0.54f);
            var dark = Mat("FrameDark", 0.10f, 0.13f, 0.13f, 0.35f);
            var steel = Mat("Steel", 0.62f, 0.66f, 0.70f, 0.45f);
            const float width = 9f, depth = 6.6f, height = 3.1f, thick = 0.25f;
            void Wall(float x0, float x1, float y0, float y1, float z0, float z1) => site.Solid("Brick", (x0 + x1) * 0.5f, (y0 + y1) * 0.5f, (z0 + z1) * 0.5f, x1 - x0, y1 - y0, z1 - z0, RedBrick);
            site.Solid("ShedFloor", 0f, 0f, -depth * 0.5f, width, 0.06f, depth, stone);
            Wall(-4.5f, 4.5f, 0f, height, -depth, -depth + thick);
            Wall(-4.5f, -4.5f + thick, 0f, height, -depth + thick, 0f);
            Wall(4.5f - thick, 4.5f, 0f, height, -depth + thick, 0f);
            Wall(-4.25f, -0.55f, 0f, height, -thick, 0f);
            Wall(0.55f, 4.25f, 0f, height, -thick, 0f);
            Wall(-0.55f, 0.55f, 2.2f, height, -thick, 0f);
            site.Detail(stone, 0f, 2.3f, 0.04f, 1.5f, 0.22f, 0.12f);
            site.Solid("Roof", 0f, height + 0.05f, -depth * 0.5f, width + 0.5f, 0.1f, depth + 0.5f, wood);
            for (int s = -1; s <= 1; s += 2)
            {
                site.Detail(Mat("RoofShingle", 0.30f, 0.29f, 0.30f), 0f, height + 0.72f, -depth * 0.5f + s * 1.78f, width + 0.7f, 0.12f, 3.95f, pitch: s * 19f);
                var inside = site.At(0f, height + 0.3f, -depth * 0.5f);
                float x = s * width * 0.5f;
                bag.Sheet(RedBrick, site.At(x, height + 0.08f, 0f), site.At(x, height + 0.08f, -depth), site.At(x, height + 1.22f, -depth * 0.5f - 0.01f), site.At(x, height + 1.22f, -depth * 0.5f + 0.01f), inside);
            }
            foreach (float x in new[] { -2.4f, 2.4f })
            {
                site.Window("SteelWindow", x, 2.1f, -depth, 1.9f, 0.9f);
                site.Detail(Mat("FrostGlass", 0.60f, 0.70f, 0.70f, 0.6f), x, 2.1f, -depth + thick + 0.01f, 1.9f, 0.9f, 0.02f);
                for (int i = -1; i <= 1; i++) site.Detail(dark, x + i * 0.48f, 2.1f, -depth + thick + 0.03f, 0.04f, 0.94f, 0.03f);
                foreach (float y in new[] { 1.64f, 2.1f, 2.56f }) site.Detail(dark, x, y, -depth + thick + 0.03f, 1.94f, 0.04f, 0.03f);
            }
            // Timber frame
            for (int i = 0; i < 8; i++) site.Detail(beam, 0f, height - 0.12f, -0.5f - i * 0.8f, width - thick * 2f, 0.2f, 0.09f);
            foreach (float x in new[] { -4.19f, 4.19f })
            {
                for (int i = 0; i < 5; i++) site.Detail(beam, x, height * 0.5f, -0.4f - i * 1.45f, 0.1f, height, 0.12f);
                site.Detail(beam, x, 1.5f, -depth * 0.5f, 0.08f, 0.1f, depth - 0.5f);
            }
            for (int i = 0; i < 5; i++) site.Detail(beam, -4.1f + i * 2.05f, height * 0.5f, -depth + thick + 0.05f, 0.12f, height, 0.1f);

            var property = HouseDoor(site, -0.53f, 0.04f, 1.06f, 2.15f, Mat("DumpsterGreen", 0.20f, 0.40f, 0.30f));
            Describe(property, "Cuarto de cultivo", "Comprar", GrowRoomPrice, true, Unlock.Garden, Area(site, new Vector3(-4.25f, -0.2f, -0.3f), new Vector3(4.25f, height, -depth + thick)));

            // Two benches with pots under purple lamps
            var lamp = ArtLibrary.Tube("GrowLamp", new Color(0.62f, 0.16f, 1f), always: 0.42f);
            var lights = new List<GameObject>();
            var stages = HerbMeshes();
            var others = new[] { BubbleFlower(), EmberCactus(), BalloonPumpkin() };
            foreach (float x in new[] { -2.2f, 2.2f })
            {
                WorkTable(site, x, -2.9f, 3.5f, 0.95f, 0.72f, wood);
                for (int i = 0; i < 3; i++) Pot(site, x - 1.12f + i * 1.12f, 0.72f, -2.9f, stages, others, goods);
                site.Detail(dark, x, 2.28f, -2.9f, 2.9f, 0.13f, 0.62f);
                for (int i = 0; i < 2; i++) site.Detail(lamp, x - 0.7f + i * 1.4f, 2.2f, -2.9f, 1.25f, 0.03f, 0.48f);
                foreach (float end in new[] { -1.2f, 1.2f }) for (int s = -1; s <= 1; s += 2) site.Beam(steel, new Vector3(x + end, 2.34f, -2.9f + s * 0.2f), new Vector3(x + end, height - 0.1f, -2.9f), 0.015f);
                Hum(site.Root, site.At(x, 2.2f, -2.9f), Sound.LampHum, 0.25f, 6f);
                lights.Add(Spot(site, x - 0.8f, 2.15f, -2.9f, new Color(0.72f, 0.40f, 1f), 4.5f, 4f, 140f));
                lights.Add(Spot(site, x + 0.8f, 2.15f, -2.9f, new Color(0.72f, 0.40f, 1f), 4.5f, 4f, 140f));
            }
            lights.Add(Spot(site, 0f, 2.6f, -4.7f, new Color(1f, 0.78f, 0.55f), 3.5f, 6f, 150f));
            foreach (float x in new[] { -2.9f, 2.9f }) lights.Add(Spot(site, x, 1.9f, -4.7f, new Color(0.62f, 0.34f, 1f), 3.5f, 6f, 150f));
            site.Detail(ArtLibrary.Tube("DeskLamp", new Color(1f, 0.62f, 0.28f), always: 0.38f), 0f, 2.88f, -4.7f, 0.16f, 0.07f, 0.16f);
            lights.Add(Spot(site, 1.9f, 2.45f, -1.35f, new Color(1f, 0.78f, 0.55f), 3f, 4.5f, 150f));
            site.Detail(ArtLibrary.Tube("DeskLamp", new Color(1f, 0.62f, 0.28f), always: 0.38f), 1.9f, 2.88f, -1.35f, 0.16f, 0.07f, 0.16f);

            // Seedlings that are always there, on wire shelves at the back
            foreach (float x in new[] { -2.9f, 2.9f })
            {
                for (int level = 0; level < 2; level++)
                {
                    float y = 0.35f + level * 0.72f;
                    site.Detail(steel, x, y, -5.95f, 2.3f, 0.03f, 0.55f);
                    site.Detail(dark, x, y + 0.04f, -5.95f, 2.1f, 0.05f, 0.45f);
                    for (int i = 0; i < 5; i++) SmallPot(site, x - 0.88f + i * 0.44f, y + 0.07f, -5.95f, level == 0 ? null : stages[i % 2], i);
                }
                for (int i = 0; i < 4; i++) site.Detail(steel, x + (i % 2 == 0 ? 1.15f : -1.15f), 0.75f, -5.95f + (i < 2 ? 0.26f : -0.26f), 0.035f, 1.5f, 0.035f);
                var body = new GameObject("ShelfBody").AddComponent<BoxCollider>();
                body.transform.SetParent(site.Root);
                body.transform.SetPositionAndRotation(site.At(x, 0.75f, -5.95f), site.Turn);
                body.size = new Vector3(2.35f, 1.5f, 0.58f);
            }

            // Ventilation, water and soil
            bag.Tube(Mat("Duct", 0.55f, 0.57f, 0.58f, 0.6f), new[] { site.At(-3.9f, 2.75f, -0.7f), site.At(-3.9f, 2.72f, -3f), site.At(-3.8f, 2.7f, -4.8f), site.At(-3.2f, 2.65f, -5.6f), site.At(-2.9f, 2.65f, -6.3f) }, 0.15f, 12);
            for (int i = 0; i < 9; i++) bag.Tube(Mat("Duct", 0.55f, 0.57f, 0.58f, 0.6f), new[] { site.At(-3.9f, 2.74f, -0.8f - i * 0.42f), site.At(-3.9f, 2.74f, -0.86f - i * 0.42f) }, 0.165f, 12);
            site.Detail(steel, 0f, 2.3f, -depth + thick + 0.06f, 0.7f, 0.7f, 0.1f);
            bag.Disc(dark, site.At(0f, 2.3f, -depth + thick + 0.115f), site.Facing(0f, 0f, 1f), 0.3f);
            for (int i = 0; i < 4; i++) site.Detail(steel, 0f, 2.3f, -depth + thick + 0.125f, 0.07f, 0.56f, 0.01f, roll: i * 45f);
            site.Solid("WaterTank", 3.75f, 0.55f, -0.75f, 0.75f, 1.1f, 0.75f, Mat("BinGray", 0.62f, 0.66f, 0.68f));
            site.Detail(Mat("PoolWater", 0.10f, 0.62f, 0.72f, 0.95f), 3.75f, 1.105f, -0.75f, 0.64f, 0.01f, 0.64f);
            bag.Tube(steel, new[] { site.At(4.1f, 1.7f, -0.75f), site.At(3.85f, 1.7f, -0.75f), site.At(3.78f, 1.5f, -0.75f) }, 0.025f, 8);
            for (int i = 0; i < 3; i++) site.Detail(Mat("SoilBag", 0.72f, 0.64f, 0.48f), -3.7f, 0.12f + i * 0.19f, -0.85f + i * 0.04f, 0.75f, 0.18f, 0.5f);
            for (int i = 0; i < 3; i++) site.Detail(Mat("TreeLeaf", 0.24f, 0.50f, 0.28f), -3.7f, 0.125f + i * 0.19f, -0.85f + i * 0.04f, 0.4f, 0.185f, 0.505f);
            WateringCan(site, 0.2f, 0.03f, -4.4f);
            StorageChest(site, 0f, 0.03f, -5.9f, -90f);
            BuildDryingRack(site, goods, 1.95f, 0.03f, -0.62f, 180f);
            Hum(site.Root, site.At(0f, 2.3f, -depth + 0.4f), Sound.Fan, 0.5f, 9f);
            LightRoom(site, new Vector3(0f, 1f, -depth * 0.5f), lights.ToArray());

            // Stepping stones from the street, between two gardens
            for (int i = 0; i < 11; i++) bag.Box(stone, new Vector3(140f + (i % 2) * 0.16f - 0.08f, 0.05f, 13.6f + i * 1.28f), new Vector3(0.95f, 0.06f, 0.8f), Quaternion.Euler(0f, i * 17f % 14f - 7f, 0f));
            var wallLamp = ArtLibrary.Tube("DeskLamp", new Color(1f, 0.62f, 0.28f), always: 0.38f);
            site.Detail(dark, 0.95f, 2.15f, 0.08f, 0.14f, 0.2f, 0.16f);
            site.Detail(wallLamp, 0.95f, 2.03f, 0.1f, 0.1f, 0.05f, 0.1f);
        }

        static void WateringCan(Site site, float x, float y, float z)
        {
            var green = Mat("CanGreen", 0.20f, 0.55f, 0.26f, 0.4f);
            var foot = site.At(x, y, z);
            bag.Tube(green, new[] { foot, foot + Vector3.up * 0.26f }, 0.13f, 12, 0.11f);
            bag.Tube(green, new[] { site.At(x + 0.1f, y + 0.06f, z), site.At(x + 0.34f, y + 0.28f, z) }, 0.025f, 8);
            bag.Tube(green, new[] { site.At(x + 0.33f, y + 0.27f, z), site.At(x + 0.37f, y + 0.31f, z) }, 0.03f, 8, 0.06f);
            bag.Tube(green, new[] { site.At(x - 0.11f, y + 0.06f, z), site.At(x - 0.22f, y + 0.18f, z), site.At(x - 0.14f, y + 0.34f, z), site.At(x + 0.06f, y + 0.34f, z), site.At(x + 0.08f, y + 0.25f, z) }, 0.014f, 6);
        }

        static void SmallPot(Site site, float x, float y, float z, Mesh[] plant, int index)
        {
            var clay = Mat("Clay", 0.66f, 0.34f, 0.20f);
            var foot = site.At(x, y, z);
            bag.Tube(index % 2 == 0 ? clay : Mat("PotBlack", 0.07f, 0.07f, 0.075f, 0.3f), new[] { foot, foot + Vector3.up * 0.2f }, 0.10f, 12, 0.135f);
            bag.Tube(Mat("Soil", 0.16f, 0.10f, 0.07f), new[] { foot + Vector3.up * 0.18f, foot + Vector3.up * 0.185f }, 0.13f, 12, 0.005f);
            if (plant == null) return;
            var herb = HerbObject("Seedling", site.Root, plant);
            herb.transform.SetPositionAndRotation(foot + Vector3.up * 0.18f, Quaternion.Euler(0f, index * 77f, 0f));
        }

        static void Pot(Site site, float x, float y, float z, Mesh[][] stages, PlantLook[] others, Goods goods)
        {
            var pot = new GameObject("Planter").transform;
            pot.SetParent(site.Root);
            pot.SetPositionAndRotation(site.At(x, y, z), site.Turn * Quaternion.Euler(0f, x * 50f, 0f));
            var black = Mat("PotBlack", 0.07f, 0.07f, 0.075f, 0.3f);
            bag.Tube(black, new[] { pot.position, pot.position + Vector3.up * 0.34f }, 0.17f, 16, 0.225f);
            bag.Tube(black, new[] { pot.position + Vector3.up * 0.31f, pot.position + Vector3.up * 0.36f }, 0.24f, 16);
            var soil = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            Object.DestroyImmediate(soil.GetComponent<Collider>());
            soil.name = "Soil";
            soil.transform.SetParent(pot, false);
            soil.transform.localPosition = new Vector3(0f, 0.315f, 0f);
            soil.transform.localScale = new Vector3(0.44f, 0.01f, 0.44f);
            soil.GetComponent<Renderer>().sharedMaterial = Mat("PlanterSoil", 0.42f, 0.30f, 0.20f);
            var body = pot.gameObject.AddComponent<CapsuleCollider>();
            body.center = new Vector3(0f, 0.5f, 0f);
            body.height = 1.1f;
            body.radius = 0.25f;

            var plants = new GameObject[stages.Length];
            for (int i = 0; i < stages.Length; i++)
            {
                plants[i] = HerbObject("Stage " + i, pot, stages[i]);
                plants[i].transform.localPosition = new Vector3(0f, 0.32f, 0f);
                plants[i].SetActive(false);
            }
            var strains = goods.Strains.ToArray();
            strains[0].stages = plants;
            for (int kind = 0; kind < others.Length; kind++)
            {
                strains[kind + 1].stages = others[kind].Stages.Select((meshes, i) =>
                {
                    var plant = PlantObject($"{goods.Strains[kind + 1].plantName} {i}", pot, meshes, others[kind].Materials);
                    plant.transform.localPosition = new Vector3(0f, 0.32f, 0f);
                    plant.SetActive(false);
                    return plant;
                }).ToArray();
            }
            pot.gameObject.AddComponent<Planter>().Configure(strains, soil.GetComponent<Renderer>(), PotSprinkler(pot));
        }

        static GameObject HerbObject(string name, Transform parent, Mesh[] parts)
        {
            var leaf = Mat("HerbLeaf", 0.07f, 0.34f, 0.17f, 0.25f);
            leaf.SetFloat("_Cull", 0f);
            // A soft green of its own, so the purple lamps do not wash it out.
            leaf.EnableKeyword("_EMISSION");
            leaf.SetColor("_EmissionColor", new Color(0.02f, 0.30f, 0.12f));
            var vein = ArtLibrary.Tube("HerbVein", new Color(0.10f, 0.85f, 0.55f), always: 0.16f);
            var bud = ArtLibrary.Tube("HerbBud", new Color(0.40f, 0.95f, 1f), always: 0.35f);
            var herb = new GameObject(name);
            herb.transform.SetParent(parent, false);
            for (int i = 0; i < parts.Length; i++)
            {
                if (parts[i] == null) continue;
                var piece = new GameObject("Part");
                piece.transform.SetParent(herb.transform, false);
                piece.AddComponent<MeshFilter>().sharedMesh = parts[i];
                piece.AddComponent<MeshRenderer>().sharedMaterial = i == 0 ? leaf : i == 1 ? vein : bud;
            }
            return herb;
        }

        /// <summary>An invented plant: long leaves with glowing veins and, once ripe, lights like little moons.</summary>
        static Mesh[][] HerbMeshes()
        {
            var tall = new[] { 0.10f, 0.28f, 0.52f, 0.72f };
            var reach = new[] { 0.11f, 0.22f, 0.32f, 0.36f };
            var nodes = new[] { 1, 3, 5, 7 };
            var stages = new Mesh[4][];
            for (int stage = 0; stage < 4; stage++)
            {
                List<Vector3> leaf = new List<Vector3>(), vein = new List<Vector3>(), bud = new List<Vector3>();
                List<int> leafFaces = new List<int>(), veinFaces = new List<int>(), budFaces = new List<int>();
                void Quad(List<Vector3> points, List<int> faces, Vector3 a, Vector3 b, Vector3 c, Vector3 d)
                {
                    int first = points.Count;
                    points.AddRange(new[] { a, b, c, d });
                    faces.AddRange(new[] { first, first + 1, first + 2, first, first + 2, first + 3 });
                }
                void Moon(Vector3 center, float size)
                {
                    var tips = new[] { Vector3.up * 1.3f, Vector3.right, Vector3.forward, Vector3.left, Vector3.back, Vector3.down * 1.1f };
                    int first = bud.Count;
                    bud.AddRange(tips.Select(tip => center + tip * size));
                    for (int i = 0; i < 4; i++)
                    {
                        int a = first + 1 + i, b = first + 1 + (i + 1) % 4;
                        budFaces.AddRange(new[] { first, b, a, first + 5, a, b });
                    }
                }
                float stem = 0.006f + stage * 0.003f;
                for (int i = 0; i < 4; i++)
                {
                    Vector3 Corner(int k, float y, float r) => Quaternion.Euler(0f, k * 90f, 0f) * new Vector3(r, y, r);
                    Quad(leaf, leafFaces, Corner(i, 0f, stem), Corner(i, tall[stage], stem * 0.5f), Corner(i + 1, tall[stage], stem * 0.5f), Corner(i + 1, 0f, stem));
                }
                for (int node = 0; node < nodes[stage]; node++)
                {
                    float t = (node + 1f) / nodes[stage], y = tall[stage] * (0.25f + 0.72f * t), length = reach[stage] * (1.08f - 0.62f * t);
                    int leaves = stage == 0 ? 3 : 4;
                    for (int k = 0; k < leaves; k++)
                    {
                        var turn = Quaternion.Euler(0f, k * 360f / leaves + node * 47f, 0f);
                        const int pieces = 6;
                        Vector3 Spine(float s) => turn * new Vector3(0f, y + Mathf.Sin(s * Mathf.PI * 0.62f) * length * 0.34f - s * s * length * 0.30f, s * length);
                        float Wide(float s) => length * 0.20f * Mathf.Sin(Mathf.PI * Mathf.Pow(Mathf.Clamp01(s), 0.72f)) + 0.002f;
                        var across = turn * Vector3.right;
                        for (int p = 0; p < pieces; p++)
                        {
                            float s0 = p / (float)pieces, s1 = (p + 1f) / pieces;
                            Vector3 a = Spine(s0), b = Spine(s1);
                            for (int side = -1; side <= 1; side += 2)
                            {
                                // The edge has soft waves and the blade folds along the middle.
                                Vector3 ea = a + across * side * Wide(s0) + Vector3.up * Wide(s0) * 0.35f, eb = b + across * side * Wide(s1) * (p % 2 == 0 ? 1.12f : 0.94f) + Vector3.up * Wide(s1) * 0.35f;
                                if (side > 0) Quad(leaf, leafFaces, a, b, eb, ea);
                                else Quad(leaf, leafFaces, a, ea, eb, b);
                            }
                            float line = 0.0035f * (1f - s0 * 0.6f);
                            Quad(vein, veinFaces, a + Vector3.up * 0.003f - across * line, b + Vector3.up * 0.003f - across * line, b + Vector3.up * 0.003f + across * line, a + Vector3.up * 0.003f + across * line);
                        }
                        if (stage == 3 && node >= 2 && k % 2 == node % 2) Moon(Spine(0.30f) + Vector3.up * 0.028f, 0.017f);
                    }
                }
                if (stage == 3)
                {
                    for (int i = 0; i < 9; i++) Moon(Quaternion.Euler(0f, i * 137f, 0f) * new Vector3(0.012f + 0.022f * (1f - i / 9f), tall[stage] - 0.04f + i * 0.017f, 0f), 0.022f - i * 0.0013f);
                }
                stages[stage] = new[] { Save($"Herb-{stage}-leaf", leaf, leafFaces), Save($"Herb-{stage}-vein", vein, veinFaces), stage == 3 ? Save("Herb-3-bud", bud, budFaces) : null };
            }
            return stages;
        }

        // Motel room

        /// <summary>Ground floor of the motel with one room open. Coordinates of the motel front.</summary>
        static void BuildMotelRoom(Site site, float width, float depth, Material outside)
        {
            const float left = 3.55f, right = 7.45f, ceiling = 2.95f, thick = 0.16f;
            var wall = Mat("MotelWall", 0.80f, 0.70f, 0.56f);
            var wood = Mat("DoorBrown", 0.40f, 0.26f, 0.20f);
            var trim = Mat("Trim", 0.95f, 0.91f, 0.82f);
            var dark = Mat("FrameDark", 0.10f, 0.13f, 0.13f, 0.35f);
            void Block(string name, float x0, float x1, float y0, float y1, float z0, float z1, Material material) => site.Solid(name, (x0 + x1) * 0.5f, (y0 + y1) * 0.5f, (z0 + z1) * 0.5f, x1 - x0, y1 - y0, z1 - z0, material);
            Block("MotelBlock", -width * 0.5f, left, -0.2f, ceiling, -depth, 0f, outside);
            Block("MotelBlock", right, width * 0.5f, -0.2f, ceiling, -depth, 0f, outside);
            Block("MotelBlock", left, right, -0.2f, ceiling, -depth, -depth + thick, outside);
            Block("MotelBlock", left, 4.3f, -0.2f, ceiling, -thick, 0f, outside);
            Block("MotelBlock", 5.3f, 5.65f, -0.2f, ceiling, -thick, 0f, outside);
            Block("MotelBlock", 7.2f, right, -0.2f, ceiling, -thick, 0f, outside);
            Block("MotelBlock", 4.3f, 5.3f, 2.12f, ceiling, -thick, 0f, outside);
            Block("MotelBlock", 5.65f, 7.2f, -0.2f, 0.95f, -thick, 0f, outside);
            Block("MotelBlock", 5.65f, 7.2f, 2.15f, ceiling, -thick, 0f, outside);
            site.Solid("RoomFloor", 5.5f, -0.02f, -depth * 0.5f, right - left, 0.12f, depth - 0.1f, Mat("Carpet", 0.34f, 0.18f, 0.16f, 0.02f));
            // Painted walls and ceiling
            site.Detail(wall, left + 0.01f, ceiling * 0.5f, -depth * 0.5f, 0.02f, ceiling, depth - 0.3f);
            site.Detail(wall, right - 0.01f, ceiling * 0.5f, -depth * 0.5f, 0.02f, ceiling, depth - 0.3f);
            site.Detail(wall, 5.5f, ceiling * 0.5f, -depth + thick + 0.01f, right - left, ceiling, 0.02f);
            site.Detail(trim, 5.5f, ceiling - 0.01f, -depth * 0.5f, right - left, 0.02f, depth - 0.3f);
            foreach (float x in new[] { left + 0.03f, right - 0.03f })
            {
                site.Detail(wood, x, 0.11f, -depth * 0.5f, 0.03f, 0.12f, depth - 0.35f);
                site.Detail(wood, x, 1.0f, -depth * 0.5f, 0.03f, 0.05f, depth - 0.35f);
            }

            var pane = site.Solid("StoreGlass", 6.425f, 1.55f, -thick * 0.5f, 1.55f, 1.2f, 0.03f, StoreGlass());
            pane.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            foreach (float x in new[] { 5.68f, 6.425f, 7.17f }) site.Detail(trim, x, 1.55f, 0f, 0.07f, 1.26f, 0.14f);
            foreach (float y in new[] { 0.95f, 2.15f }) site.Detail(trim, 6.425f, y, 0f, 1.62f, 0.08f, 0.18f);
            for (int i = 0; i < 9; i++)
            {
                foreach (float x in new[] { 5.52f, 6.92f }) site.Detail(Mat("CurtainTeal", 0.22f, 0.42f, 0.42f), x + i * 0.05f, 1.5f, -thick - 0.06f - (i % 2) * 0.03f, 0.05f, 1.6f, 0.03f);
            }
            site.Detail(dark, 6.42f, 2.34f, -thick - 0.07f, 1.95f, 0.03f, 0.03f);

            var property = HouseDoor(site, 4.31f, 0.045f, 0.98f, 2.06f, Mat("DoorTeal", 0.16f, 0.48f, 0.48f));
            Describe(property, "Cuarto 5 del motel", "Alquilar", MotelRent, false, Unlock.None, Area(site, new Vector3(left, -0.2f, -thick), new Vector3(right, ceiling, -depth + thick)));
            site.Detail(Mat("GoodsYellow", 0.95f, 0.74f, 0.28f), 5.47f, 1.6f, 0.02f, 0.14f, 0.18f, 0.02f);

            const float floor = 0.04f;
            Bedroom(site, 6.45f, floor, -5.15f, Mat("MotelCover", 0.68f, 0.34f, 0.20f));
            foreach (float x in new[] { 5.35f })
            {
                site.Solid("Nightstand", x, floor + 0.27f, -6.0f, 0.5f, 0.54f, 0.45f, wood);
                var foot = site.At(x, floor + 0.54f, -6.0f);
                bag.Tube(dark, new[] { foot, foot + Vector3.up * 0.2f }, 0.06f, 10, 0.02f);
                bag.Tube(ArtLibrary.Tube("DeskLamp", new Color(1f, 0.62f, 0.28f), always: 0.38f), new[] { foot + Vector3.up * 0.2f, foot + Vector3.up * 0.4f }, 0.15f, 14, 0.09f);
            }
            // Dresser with an old television
            site.Solid("Dresser", 3.9f, floor + 0.38f, -3.6f, 0.5f, 0.76f, 1.5f, wood);
            for (int i = 0; i < 4; i++) site.Detail(Mat("Wood", 0.52f, 0.37f, 0.25f), 4.16f, floor + 0.22f + i / 2 * 0.33f, -3.97f + i % 2 * 0.74f, 0.02f, 0.28f, 0.68f);
            site.Solid("Television", 3.9f, floor + 1.02f, -3.6f, 0.45f, 0.5f, 0.68f, dark);
            site.Detail(ArtLibrary.Tube("TvScreen", new Color(0.14f, 0.34f, 0.72f), always: 0.12f), 4.13f, floor + 1.04f, -3.65f, 0.02f, 0.38f, 0.48f);
            StorageChest(site, 3.95f, floor, -1.75f, 0f);
            // Bathroom door, picture, air conditioning and a table by the window
            site.Detail(trim, 4.2f, floor + 1.03f, -depth + thick + 0.03f, 0.85f, 2.06f, 0.05f);
            site.Detail(Mat("GoodsYellow", 0.95f, 0.74f, 0.28f), 4.52f, floor + 1.0f, -depth + thick + 0.08f, 0.05f, 0.05f, 0.06f);
            site.Detail(wood, 6.45f, 1.85f, -depth + thick + 0.03f, 1.1f, 0.62f, 0.04f);
            site.Detail(Mat("WallBlue", 0.45f, 0.62f, 0.74f), 6.45f, 1.93f, -depth + thick + 0.055f, 0.98f, 0.34f, 0.01f);
            site.Detail(Mat("Sand", 0.86f, 0.77f, 0.58f), 6.45f, 1.67f, -depth + thick + 0.055f, 0.98f, 0.18f, 0.01f);
            site.Solid("RoomTable", 6.85f, floor + 0.36f, -0.95f, 0.7f, 0.72f, 0.7f, wood);
            ArtLibrary.Spawn("plastic_monobloc_chair_01", site.Root, site.At(6.1f, floor, -1.5f), 130f);
            LightRoom(site, new Vector3(5.5f, 1f, -3f), Spot(site, 5.5f, 2.3f, -2.3f, new Color(1f, 0.80f, 0.56f), 3.2f, 6f, 150f), Spot(site, 5.5f, 1.8f, -5.2f, new Color(1f, 0.72f, 0.46f), 2.6f, 6f, 150f));
            site.Detail(ArtLibrary.Tube("DeskLamp", new Color(1f, 0.62f, 0.28f), always: 0.38f), 5.5f, ceiling - 0.05f, -3.4f, 0.34f, 0.06f, 0.34f);
        }
    }
}
