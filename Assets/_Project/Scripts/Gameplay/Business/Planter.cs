using MareaBaja.Core;
using UnityEngine;

namespace MareaBaja.Gameplay
{
    /// <summary>A pot where a moon herb grows: plant a seed, give it water and collect the leaves.</summary>
    public sealed class Planter : MonoBehaviour, IInteractable
    {
        const string PlantName = "Hierba lunar";

        [SerializeField] TownDirectory town;
        [SerializeField] ItemDefinition seed;
        [SerializeField] ItemDefinition leaf;
        [SerializeField, Tooltip("From sprout to ripe.")] GameObject[] stages;
        [SerializeField] Renderer soil;

        static readonly int BaseColor = Shader.PropertyToID("_BaseColor");
        static readonly Color DrySoil = new Color(0.42f, 0.30f, 0.20f);
        static readonly Color WetSoil = new Color(0.16f, 0.10f, 0.07f);

        MaterialPropertyBlock soilColor;
        string prompt = string.Empty;
        int shown = -2;

        public PlantGrowth Plant { get; } = new PlantGrowth();
        public string Prompt => prompt;

        public void Configure(ItemDefinition seedItem, ItemDefinition leafItem, GameObject[] plantStages, Renderer earth)
        {
            seed = seedItem;
            leaf = leafItem;
            stages = plantStages;
            soil = earth;
        }

        void Update() => Refresh();

        void Refresh()
        {
            double now = town.Clock.TotalMinutes;
            Plant.Advance(now);
            int stage = !Plant.IsPlanted ? -1 : Plant.IsRipe ? stages.Length - 1 : Mathf.Min(stages.Length - 2, (int)(Plant.Progress * (stages.Length - 1)));
            bool dry = !Plant.IsPlanted || Plant.IsDry(now);
            int look = stage * 2 + (dry ? 1 : 0);
            if (look == shown) return;
            shown = look;
            for (int i = 0; i < stages.Length; i++) stages[i].SetActive(i == stage);
            // Thirsty plants hang down a little.
            if (stage >= 0) stages[stage].transform.localScale = dry && !Plant.IsRipe ? new Vector3(1.08f, 0.82f, 1.08f) : Vector3.one;
            soilColor ??= new MaterialPropertyBlock();
            soilColor.SetColor(BaseColor, dry ? DrySoil : WetSoil);
            soil.SetPropertyBlock(soilColor);
        }

        public bool CanInteract(Interactor interactor)
        {
            double now = town.Clock.TotalMinutes;
            if (!Plant.IsPlanted)
            {
                bool hasSeed = interactor.Inventory.Hotbar.CountOf(seed) > 0;
                prompt = hasSeed ? "Sembrar hierba lunar" : "Necesitas una semilla lunar (las vende Yuli)";
                return hasSeed;
            }
            if (Plant.IsRipe)
            {
                prompt = $"Cosechar {PlantName.ToLowerInvariant()}";
                return true;
            }
            string progress = $"{PlantName}: {Mathf.FloorToInt((float)Plant.Progress * 100f)}%";
            if (Plant.IsDry(now))
            {
                prompt = $"Regar ({progress})";
                return true;
            }
            prompt = $"{progress}, tiene agua";
            return false;
        }

        public void Interact(Interactor interactor)
        {
            double now = town.Clock.TotalMinutes;
            if (!Plant.IsPlanted)
            {
                interactor.Inventory.Hotbar.TakeOne(seed);
                Plant.Plant(now);
                TownAudio.PlayAt(Sound.Plant, transform.position);
                interactor.Messages.Post("Sembrada. Ahora necesita agua");
            }
            else if (Plant.IsRipe)
            {
                int amount = Plant.Collect();
                TownAudio.PlayAt(Sound.Harvest, transform.position);
                interactor.Inventory.Give(leaf, amount);
                // From the first harvest on, the neighbors ask for it.
                interactor.Enterprise.Open(Unlock.Bruma);
                interactor.Messages.Post($"+{amount} {leaf.DisplayName}");
            }
            else
            {
                Plant.Water(now);
                TownAudio.PlayAt(Sound.Water, transform.position);
            }
            Refresh();
        }
    }
}
