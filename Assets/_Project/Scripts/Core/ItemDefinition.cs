using UnityEngine;

namespace MareaBaja.Core
{
    public enum ItemKind
    {
        Supply,
        Ingredient,
        Additive,
        Loose,
        Packed,
        Seed,
        Tool
    }

    /// <summary>What a tool is good for.</summary>
    public enum ToolUse
    {
        None,
        Fertilizer,
        Booster,
        Sprinkler,
        Rack,
        ChestExtension
    }

    /// <summary>What a product does to whoever takes it. Pure comedy.</summary>
    public enum ProductEffect
    {
        Relax,
        Colors,
        Fast,
        Glow,
        Bubbles,
        Ember,
        Inflate
    }

    /// <summary>Static data of an item: what it is called, how it stacks and how it looks.</summary>
    [CreateAssetMenu(menuName = "Marea Baja/Item", fileName = "Item")]
    public sealed class ItemDefinition : ScriptableObject
    {
        [SerializeField] string displayName = "Objeto";
        [SerializeField, Min(1)] int maxStack = 10;
        [SerializeField] Color color = Color.white;
        [SerializeField] GameObject worldPrefab;
        [SerializeField] ItemKind kind;
        [SerializeField] ToolUse tool;

        [Header("Products only")]
        [SerializeField] string productName;
        [SerializeField, Tooltip("Multiplies what customers pay.")] float value = 1f;
        [SerializeField] ProductEffect effect;
        [SerializeField, Tooltip("What loose product becomes once bagged.")] ItemDefinition packedForm;

        public string DisplayName => Words.Of(displayName);
        public int MaxStack => maxStack;
        public Color Color => color;
        public GameObject WorldPrefab => worldPrefab;
        public ItemKind Kind => kind;
        public ToolUse Tool => tool;
        public string ProductName => Words.Of(string.IsNullOrEmpty(productName) ? displayName : productName);
        public float Value => value;
        public ProductEffect Effect => effect;
        public ItemDefinition PackedForm => packedForm;

        /// <summary>Products show quality and additive, and the police take them away.</summary>
        public bool IsProduct => kind == ItemKind.Loose || kind == ItemKind.Packed;

        public void Configure(string itemName, int stackLimit, Color itemColor, GameObject prefab, ItemKind itemKind = ItemKind.Supply)
        {
            displayName = itemName;
            maxStack = Mathf.Max(1, stackLimit);
            color = itemColor;
            worldPrefab = prefab;
            kind = itemKind;
        }

        public void ConfigureTool(ToolUse use) => tool = use;

        public void ConfigureProduct(string shortName, float priceFactor, ProductEffect productEffect, ItemDefinition bagged)
        {
            productName = shortName;
            value = priceFactor;
            effect = productEffect;
            packedForm = bagged;
        }
    }
}
