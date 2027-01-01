using System;
using MareaBaja.Core;
using UnityEngine;

namespace MareaBaja.Gameplay
{
    /// <summary>A kind of plant: what is sown, what comes out and how it looks while it grows.</summary>
    [Serializable]
    public struct Strain
    {
        public string plantName;
        public ItemDefinition seed;
        public ItemDefinition leaf;
        public float growMinutes;
        [Tooltip("The first harvest makes the neighbors ask for its product.")] public Unlock opens;
        [Tooltip("From sprout to ripe.")] public GameObject[] stages;
    }

    /// <summary>A pot: plant a seed, give it water and collect the leaves. What the player holds decides what happens.</summary>
    public sealed class Planter : MonoBehaviour, IInteractable
    {
        [SerializeField] TownDirectory town;
        [SerializeField] Strain[] strains = Array.Empty<Strain>();
        [SerializeField] Renderer soil;
        [SerializeField] GameObject sprinkler;

        static readonly int BaseColor = Shader.PropertyToID("_BaseColor");
        static readonly Color DrySoil = new Color(0.42f, 0.30f, 0.20f);
        static readonly Color WetSoil = new Color(0.16f, 0.10f, 0.07f);

        MaterialPropertyBlock soilColor;
        string prompt = string.Empty;
        int shown = -2;
        int strain;

        public PlantGrowth Plant { get; } = new PlantGrowth();
        public string Prompt => prompt;

        Strain Current => strains[strain];

        public void Configure(Strain[] kinds, Renderer earth, GameObject waterRing)
        {
            strains = kinds;
            soil = earth;
            sprinkler = waterRing;
        }

        public SavedPlant Capture(string key) => Plant.Capture(key, Current.seed.name);

        public void Restore(SavedPlant saved)
        {
            strain = Mathf.Max(0, Array.FindIndex(strains, kind => kind.seed.name == saved.seed));
            Plant.Restore(saved);
        }

        void Update() => Refresh();

        void Refresh()
        {
            double now = town.Clock.TotalMinutes;
            Plant.Advance(now);
            var stages = Current.stages;
            int stage = !Plant.IsPlanted ? -1 : Plant.IsRipe ? stages.Length - 1 : Mathf.Min(stages.Length - 2, (int)(Plant.Progress * (stages.Length - 1)));
            bool dry = Plant.IsPlanted ? Plant.IsDry(now) : !Plant.HasSprinkler;
            int look = (strain * 10 + stage) * 4 + (dry ? 1 : 0) + (Plant.HasSprinkler ? 2 : 0);
            if (look == shown) return;
            shown = look;
            for (int kind = 0; kind < strains.Length; kind++)
            {
                for (int i = 0; i < strains[kind].stages.Length; i++) strains[kind].stages[i].SetActive(kind == strain && i == stage);
            }
            // Thirsty plants hang down a little.
            if (stage >= 0) stages[stage].transform.localScale = dry && !Plant.IsRipe ? new Vector3(1.08f, 0.82f, 1.08f) : Vector3.one;
            sprinkler.SetActive(Plant.HasSprinkler);
            soilColor ??= new MaterialPropertyBlock();
            soilColor.SetColor(BaseColor, dry ? DrySoil : WetSoil);
            soil.SetPropertyBlock(soilColor);
        }

        /// <summary>The seed in the hand, or else the first one in the pockets.</summary>
        int SeedToSow(Hotbar hotbar)
        {
            int held = Array.FindIndex(strains, kind => kind.seed == hotbar.Held.Item);
            return held >= 0 ? held : Array.FindIndex(strains, kind => hotbar.CountOf(kind.seed) > 0);
        }

        ToolUse ToolFor(Hotbar hotbar)
        {
            var tool = hotbar.Held.Item != null ? hotbar.Held.Item.Tool : ToolUse.None;
            bool useful = tool == ToolUse.Sprinkler ? !Plant.HasSprinkler : tool == ToolUse.Fertilizer ? Plant.CanFertilize : tool == ToolUse.Booster && Plant.CanBoost;
            return useful ? tool : ToolUse.None;
        }

        public bool CanInteract(Interactor interactor)
        {
            double now = town.Clock.TotalMinutes;
            var hotbar = interactor.Inventory.Hotbar;
            string plant = Words.Of(Current.plantName);
            switch (ToolFor(hotbar))
            {
                case ToolUse.Sprinkler:
                    prompt = Words.Of("Instalar regador automático");
                    return true;
                case ToolUse.Fertilizer:
                    prompt = Words.Say($"Abonar {plant.ToLowerInvariant()} (mejor calidad)");
                    return true;
                case ToolUse.Booster:
                    prompt = Words.Say($"Acelerar {plant.ToLowerInvariant()} (crece la mitad, baja la calidad)");
                    return true;
            }

            if (!Plant.IsPlanted)
            {
                int seed = SeedToSow(hotbar);
                prompt = seed >= 0 ? Words.Say($"Sembrar {Words.Of(strains[seed].plantName).ToLowerInvariant()}") : Words.Of("Necesitas una semilla (las vende Vilma, en la ferretería)");
                return seed >= 0;
            }
            if (Plant.IsRipe)
            {
                prompt = Words.Say($"Cosechar {plant.ToLowerInvariant()}");
                return true;
            }
            string progress = $"{plant}: {Mathf.FloorToInt((float)Plant.Progress * 100f)}%";
            if (Plant.IsFertilized) progress += Words.Of(", abonada");
            if (Plant.IsBoosted) progress += Words.Of(", acelerada");
            if (Plant.IsDry(now))
            {
                prompt = Words.Say($"Regar ({progress})");
                return true;
            }
            prompt = Plant.HasSprinkler ? Words.Say($"{progress}, se riega sola") : Words.Say($"{progress}, tiene agua");
            return false;
        }

        public void Interact(Interactor interactor)
        {
            double now = town.Clock.TotalMinutes;
            var hotbar = interactor.Inventory.Hotbar;
            var tool = ToolFor(hotbar);
            if (tool != ToolUse.None) UseTool(tool, interactor, now);
            else if (!Plant.IsPlanted) Sow(interactor, now);
            else if (Plant.IsRipe) Harvest(interactor);
            else
            {
                Plant.Water(now);
                TownAudio.PlayAt(Sound.Water, transform.position);
            }
            Refresh();
        }

        void UseTool(ToolUse tool, Interactor interactor, double now)
        {
            interactor.Inventory.Hotbar.TakeOne(interactor.Inventory.Hotbar.Held.Item);
            if (tool == ToolUse.Sprinkler)
            {
                Plant.InstallSprinkler(now);
                TownAudio.PlayAt(Sound.Press, transform.position, 0.7f);
                interactor.Messages.Post(Words.Of("Regador instalado. Esta maceta ya no se seca"));
                return;
            }
            TownAudio.PlayAt(Sound.Plant, transform.position);
            if (tool == ToolUse.Fertilizer) Plant.Fertilize();
            else Plant.Boost(now);
        }

        void Sow(Interactor interactor, double now)
        {
            int seed = SeedToSow(interactor.Inventory.Hotbar);
            if (seed < 0) return;
            strain = seed;
            interactor.Inventory.Hotbar.TakeOne(Current.seed);
            Plant.Plant(now, Current.growMinutes);
            TownAudio.PlayAt(Sound.Plant, transform.position);
            interactor.Messages.Post(Plant.HasSprinkler ? Words.Of("Sembrada. El regador se encarga del agua") : Words.Of("Sembrada. Ahora necesita agua"));
        }

        void Harvest(Interactor interactor)
        {
            var leaves = new ItemKey(Current.leaf, Plant.Quality);
            int amount = Plant.Collect();
            TownAudio.PlayAt(Sound.Harvest, transform.position);
            interactor.Inventory.Give(leaves, amount);
            // From the first harvest on, the neighbors ask for it.
            bool isNew = !interactor.Enterprise.IsUnlocked(Current.opens);
            interactor.Enterprise.Open(Current.opens);
            interactor.Messages.Post(isNew ? Words.Say($"+{amount} {leaves.DisplayName}. Nueva receta en tu olla") : $"+{amount} {leaves.DisplayName}");
        }
    }
}
