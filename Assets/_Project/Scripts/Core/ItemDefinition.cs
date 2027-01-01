using UnityEngine;

namespace MareaBaja.Core
{
    /// <summary>Static data of an item: what it is called, how it stacks and how it looks.</summary>
    [CreateAssetMenu(menuName = "Marea Baja/Item", fileName = "Item")]
    public sealed class ItemDefinition : ScriptableObject
    {
        [SerializeField] string displayName = "Objeto";
        [SerializeField, Min(1)] int maxStack = 10;
        [SerializeField] Color color = Color.white;
        [SerializeField] GameObject worldPrefab;
        [SerializeField, Tooltip("Show quality and additive in the name.")] bool hasQuality;
        [SerializeField, Tooltip("The police take it away.")] bool illegal;

        public string DisplayName => displayName;
        public int MaxStack => maxStack;
        public Color Color => color;
        public GameObject WorldPrefab => worldPrefab;
        public bool HasQuality => hasQuality;
        public bool IsIllegal => illegal;

        public void Configure(string itemName, int stackLimit, Color itemColor, GameObject prefab, bool showQuality = false, bool isIllegal = false)
        {
            displayName = itemName;
            maxStack = Mathf.Max(1, stackLimit);
            color = itemColor;
            worldPrefab = prefab;
            hasQuality = showQuality;
            illegal = isIllegal;
        }
    }
}
