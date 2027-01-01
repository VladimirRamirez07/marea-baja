using MareaBaja.Core;
using UnityEngine;

namespace MareaBaja.Gameplay
{
    /// <summary>The pot where algae, and an optional additive, become loose product.</summary>
    public sealed class MixingStation : MonoBehaviour, IInteractable, IPlayerModal
    {
        const int SmallPotYield = 2;
        const int BigPotYield = 3;

        [SerializeField] ProductLine[] recipes;
        [SerializeField] Transform spoon;
        [SerializeField] Renderer liquid;
        [SerializeField] GameObject bigPot;

        Interactor worker;
        ItemDefinition product;
        ItemDefinition additive;
        string prompt = string.Empty;

        public MixingSession Session { get; private set; }
        public bool UsesCursor => false;
        public string Prompt => prompt;
        public string Title => additive != null ? $"{product.DisplayName} con {additive.DisplayName}" : product.DisplayName;

        public void Configure(ProductLine[] lines, Transform stirrer, Renderer contents, GameObject upgradeVisual)
        {
            recipes = lines;
            spoon = stirrer;
            liquid = contents;
            bigPot = upgradeVisual;
        }

        public bool CanInteract(Interactor interactor)
        {
            if (Session != null) return false;

            var hotbar = interactor.Inventory.Hotbar;
            if (!TryFindRecipe(hotbar, out var recipe))
            {
                prompt = $"Necesitas {recipes[0].ingredient.DisplayName}";
                return false;
            }

            var extra = SelectedAdditive(hotbar);
            prompt = extra != null ? $"Mezclar {recipe.loose.DisplayName} con {extra.DisplayName}" : $"Mezclar {recipe.loose.DisplayName}";
            return true;
        }

        public void Interact(Interactor interactor)
        {
            var hotbar = interactor.Inventory.Hotbar;
            worker = interactor;
            TryFindRecipe(hotbar, out var recipe);
            product = recipe.loose;
            additive = SelectedAdditive(hotbar);
            hotbar.TakeOne(recipe.ingredient);
            if (additive != null) hotbar.TakeOne(additive);

            Session = new MixingSession(Random.Range(0, int.MaxValue));
            SetLiquidColor(additive != null ? Color.Lerp(product.Color, additive.Color, 0.55f) : product.Color);
            interactor.Input.OpenModal(this);
        }

        public void Tick(ModalInput input)
        {
            Session.Advance(Time.deltaTime);
            spoon.Rotate(0f, 220f * Time.deltaTime, 0f, Space.World);
            if (input.Confirm) Session.Stop();
            if (Session.IsFinished) worker.Input.CloseModal();
        }

        public void OnClosed()
        {
            Session.Abandon();
            int amount = worker.Wallet.HasBigPot ? BigPotYield : SmallPotYield;
            var result = new ItemKey(product, Session.Quality, additive);
            worker.Inventory.Give(result, amount);
            worker.Messages.Post($"+{amount} {result.DisplayName}");
            Session = null;
        }

        void Update()
        {
            if (bigPot != null && worker != null && worker.Wallet.HasBigPot && !bigPot.activeSelf) bigPot.SetActive(true);
        }

        ItemDefinition SelectedAdditive(Hotbar hotbar)
        {
            var selected = hotbar.Held.Item;
            return selected != null && selected.Kind == ItemKind.Additive ? selected : null;
        }

        /// <summary>The ingredient in the hand decides the product. Otherwise, the first one available.</summary>
        bool TryFindRecipe(Hotbar hotbar, out ProductLine recipe)
        {
            var held = hotbar.Held.Item;
            foreach (var line in recipes)
            {
                recipe = line;
                if (held != null && held == line.ingredient) return true;
            }
            foreach (var line in recipes)
            {
                recipe = line;
                if (hotbar.CountOf(line.ingredient) > 0) return true;
            }
            recipe = default;
            return false;
        }

        void SetLiquidColor(Color color)
        {
            var block = new MaterialPropertyBlock();
            block.SetColor("_BaseColor", color);
            liquid.SetPropertyBlock(block);
        }
    }
}
