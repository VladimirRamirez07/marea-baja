using UnityEngine;

namespace MareaBaja.Gameplay
{
    /// <summary>A spot of the neighborhood where people spend time.</summary>
    public sealed class Place : MonoBehaviour
    {
        [SerializeField] string id;
        [SerializeField] string label;
        [SerializeField, Tooltip("People disappear inside when they arrive.")] bool indoors;

        public string Id => id;
        public string Label => label;
        public bool IsIndoors => indoors;

        public void Configure(string placeId, string placeLabel, bool isIndoors)
        {
            id = placeId;
            label = placeLabel;
            indoors = isIndoors;
        }
    }
}
