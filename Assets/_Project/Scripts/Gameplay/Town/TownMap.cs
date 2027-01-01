using UnityEngine;

namespace MareaBaja.Gameplay
{
    /// <summary>Districts of Puerto Calma and the area that the phone map covers.</summary>
    public static class TownMap
    {
        /// <summary>World area of the map: x is east and y is north.</summary>
        public static readonly Rect Area = new Rect(-60f, -62f, 120f, 146f);

        public static readonly (string name, Vector2 center)[] Districts =
        {
            ("Calle Central", new Vector2(0f, 8f)),
            ("Plaza Central", new Vector2(0f, -47f)),
            ("El Mirador", new Vector2(-45f, 22f)),
            ("El Astillero", new Vector2(45f, 27f)),
            ("El Malecón", new Vector2(0f, 42f)),
            ("El Muelle", new Vector2(0f, 74f))
        };

        public static string DistrictAt(Vector3 position)
        {
            if (position.z > 50f) return "El Muelle";
            if (position.z < -21f) return "Plaza Central";
            if (position.z > 36f) return "El Malecón";
            if (position.x < -20f) return "El Mirador";
            return position.x > 20f ? "El Astillero" : "Calle Central";
        }

        /// <summary>From 0 to 1 on both axes, with the origin at the top left.</summary>
        public static Vector2 ToMap(float x, float z) => new Vector2((x - Area.x) / Area.width, 1f - (z - Area.y) / Area.height);
    }
}
