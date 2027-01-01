using System.Collections.Generic;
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
        [SerializeField, Min(1), Tooltip("How many ingredients fit at once.")] int batches = 1;

        Interactor worker;
        ItemDefinition product;
        ItemDefinition additive;
        int doses = 1;
        float ingredients;
        AudioSource boiling;
        string prompt = string.Empty;

        public MixingSession Session { get; private set; }
        public bool UsesCursor => false;
        public string Prompt => prompt;
        public string Title => additive != null ? Words.Say($"{product.DisplayName} con {additive.DisplayName}") : product.DisplayName;

        public void Configure(ProductLine[] lines, Transform stirrer, Renderer contents, GameObject upgradeVisual, int capacity = 1)
        {
            recipes = lines;
            spoon = stirrer;
            liquid = contents;
            bigPot = upgradeVisual;
            batches = capacity;
        }

        public bool CanInteract(Interactor interactor)
        {
            if (Session != null) return false;

            var hotbar = interactor.Inventory.Hotbar;
            var available = AvailableRecipes(hotbar);
            if (available.Count == 0)
            {
                prompt = Words.Say($"Necesitas {recipes[0].ingredient.DisplayName}");
                return false;
            }

            var extra = SelectedAdditive(hotbar);
            string what = available.Count == 1 ? Words.Say($"Mezclar {available[0].loose.DisplayName}") : Words.Of("Mezclar");
            prompt = extra != null ? Words.Say($"{what} con {extra.DisplayName}") : what;
            return true;
        }

        public void Interact(Interactor interactor)
        {
            var available = AvailableRecipes(interactor.Inventory.Hotbar);
            if (available.Count == 1)
            {
                Begin(available[0], interactor);
                return;
            }

            var choice = new SimpleDialogue(Words.Of("Olla"), interactor.Input);
            var answers = new List<DialogueOption>();
            foreach (var recipe in available) answers.Add(new DialogueOption(recipe.loose.DisplayName, true, () => Begin(recipe, interactor)));
            answers.Add(choice.Close(Words.Of("Nada por ahora")));
            choice.Say(Words.Of("¿Qué preparas?"), answers.ToArray());
            interactor.Input.OpenModal(choice);
        }

        void Begin(ProductLine recipe, Interactor interactor)
        {
            var hotbar = interactor.Inventory.Hotbar;
            worker = interactor;
            product = recipe.loose;
            additive = SelectedAdditive(hotbar);
            doses = Mathf.Min(batches, hotbar.CountOf(recipe.ingredient));
            if (additive != null) doses = Mathf.Min(doses, hotbar.CountOf(additive));
            ingredients = 0f;
            for (int i = 0; i < doses; i++)
            {
                ingredients += (float)hotbar.TakeOne(recipe.ingredient).Quality / doses;
                if (additive != null) hotbar.TakeOne(additive);
            }

            Session = new MixingSession(Random.Range(0, int.MaxValue));
            SetLiquidColor(additive != null ? Color.Lerp(product.Color, additive.Color, 0.55f) : product.Color);
            if (boiling == null) boiling = TownAudio.Loop(Sound.Bubbles, liquid.transform, 0.6f, 12f);
            else boiling.Play();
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
            if (boiling != null) boiling.Stop();
            var quality = Session.QualityWith(ingredients);
            TownAudio.Play(quality == Quality.Low ? Sound.MixBad : Sound.MixGood, 0.7f);
            int amount = doses * (worker.Wallet.HasBigPot ? BigPotYield : SmallPotYield);
            var result = new ItemKey(product, quality, additive);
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

        List<ProductLine> AvailableRecipes(Hotbar hotbar)
        {
            var available = new List<ProductLine>();
            foreach (var line in recipes)
            {
                if (hotbar.CountOf(line.ingredient) > 0) available.Add(line);
            }
            return available;
        }

        void SetLiquidColor(Color color)
        {
            var block = new MaterialPropertyBlock();
            block.SetColor("_BaseColor", color);
            liquid.SetPropertyBlock(block);
        }
    }
}
