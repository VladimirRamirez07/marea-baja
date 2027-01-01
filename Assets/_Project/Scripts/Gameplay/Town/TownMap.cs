using UnityEngine;

namespace MareaBaja.Gameplay
{
    /// <summary>A town with its districts and the area that its phone map covers.</summary>
    public sealed class TownArea
    {
        public readonly string Name;

        /// <summary>World area of the map: x is east and y is north.</summary>
        public readonly Rect Area;

        public readonly (string name, Vector2 center)[] Districts;

        public TownArea(string name, Rect area, params (string name, Vector2 center)[] districts)
        {
            Name = name;
            Area = area;
            Districts = districts;
        }

        /// <summary>From 0 to 1 on both axes, with the origin at the top left.</summary>
        public Vector2 ToMap(float x, float z) => new Vector2((x - Area.x) / Area.width, 1f - (z - Area.y) / Area.height);

        public bool Contains(Vector3 position) => Area.Contains(new Vector2(position.x, position.z));
    }

    /// <summary>Puerto Calma by the sea and Ladrillal on the other side of the river.</summary>
    public static class TownMap
    {
        const float MiddleOfBridge = 82f;

        public static readonly TownArea PuertoCalma = new TownArea("Puerto Calma", new Rect(-60f, -62f, 120f, 146f),
            ("Calle Central", new Vector2(0f, 8f)),
            ("Plaza Central", new Vector2(0f, -47f)),
            ("El Mirador", new Vector2(-45f, 22f)),
            ("El Astillero", new Vector2(45f, 27f)),
            ("El Malecón", new Vector2(0f, 42f)),
            ("El Muelle", new Vector2(0f, 74f)));

        public static readonly TownArea Ladrillal = new TownArea("Ladrillal", new Rect(97f, -95f, 136f, 165.5f),
            ("El Centro", new Vector2(158f, -12f)),
            ("Las Bodegas", new Vector2(112f, 14f)),
            ("El Motel", new Vector2(128f, -47f)),
            ("Comisaría", new Vector2(177f, -46f)),
            ("Las Casitas", new Vector2(177f, 24f)));

        public static TownArea At(Vector3 position) => position.x > MiddleOfBridge ? Ladrillal : PuertoCalma;

        public static string DistrictAt(Vector3 position)
        {
            if (position.x > 102f) return InLadrillal(position);
            if (position.x > 59f) return "Puente del Río Viejo";
            if (position.z > 50f) return "El Muelle";
            if (position.z < -21f) return "Plaza Central";
            if (position.z > 36f) return "El Malecón";
            if (position.x < -20f) return "El Mirador";
            return position.x > 20f ? "El Astillero" : "Calle Central";
        }

        static string InLadrillal(Vector3 position)
        {
            if (position.x > 196f || (position.x > 122f && position.z > 7f)) return "Las Casitas";
            if (position.z < -30.5f) return position.x < 158f ? "El Motel" : "Comisaría";
            return position.x < 122f && position.z > -23.5f ? "Las Bodegas" : "Centro de Ladrillal";
        }
    }
}
