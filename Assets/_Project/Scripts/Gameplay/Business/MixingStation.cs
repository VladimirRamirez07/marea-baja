using MareaBaja.Core;
using UnityEngine;

namespace MareaBaja.Gameplay
{
    /// <summary>The pot where algae, and an optional additive, become loose product.</summary>
    public sealed class MixingStation : MonoBehaviour, IInteractable, IPlayerModal
    {
        const int SmallPotYield = 2;
        const int BigPotYield = 3;

        [SerializeField] ItemDefinition baseIngredient;
        [SerializeField] ItemDefinition product;
        [SerializeField] ItemDefinition[] additives;
        [SerializeField] Transform spoon;
        [SerializeField] Renderer liquid;
        [SerializeField] GameObject bigPot;

        Interactor worker;
        ItemDefinition additive;
        string prompt = string.Empty;

        public MixingSession Session { get; private set; }
        public bool UsesCursor => false;
        public string Prompt => prompt;
        public string Title => additive != null ? $"{product.DisplayName} con {additive.DisplayName}" : product.DisplayName;

        public void Configure(ItemDefinition ingredient, ItemDefinition result, ItemDefinition[] extras, Transform stirrer, Renderer contents, GameObject upgradeVisual)
        {
            baseIngredient = ingredient;
            product = result;
            additives = extras;
            spoon = stirrer;
            liquid = contents;
            bigPot = upgradeVisual;
        }

        public bool CanInteract(Interactor interactor)
        {
            if (Session != null) return false;

            var hotbar = interactor.Inventory.Hotbar;
            if (hotbar.CountOf(baseIngredient) == 0)
            {
                prompt = $"Necesitas {baseIngredient.DisplayName}";
                return false;
            }

            var extra = SelectedAdditive(hotbar);
            prompt = extra != null ? $"Mezclar {product.DisplayName} con {extra.DisplayName}" : $"Mezclar {product.DisplayName}";
            return true;
        }

        public void Interact(Interactor interactor)
        {
            var hotbar = interactor.Inventory.Hotbar;
            worker = interactor;
            additive = SelectedAdditive(hotbar);
            hotbar.TakeOne(baseIngredient);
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
            var selected = hotbar.Selected.Item;
            return selected != null && System.Array.IndexOf(additives, selected) >= 0 ? selected : null;
        }

        void SetLiquidColor(Color color)
        {
            var block = new MaterialPropertyBlock();
            block.SetColor("_BaseColor", color);
            liquid.SetPropertyBlock(block);
        }
    }
}
