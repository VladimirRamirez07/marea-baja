using MareaBaja.Core;
using UnityEngine;

namespace MareaBaja.Gameplay
{
    /// <summary>Suggests the next step of the business from what the player carries.</summary>
    public sealed class Objective : MonoBehaviour
    {
        [SerializeField] PlayerInventory inventory;
        [SerializeField] TownDirectory town;
        [SerializeField] ItemDefinition ingredient;
        [SerializeField] ItemDefinition bag;
        [SerializeField] ItemDefinition looseProduct;
        [SerializeField] ItemDefinition packedProduct;

        public string Current
        {
            get
            {
                Customer urgent = null;
                foreach (var neighbor in town.Neighbors)
                {
                    if (neighbor.Order != null && (urgent == null || neighbor.Order.Deadline < urgent.Order.Deadline)) urgent = neighbor;
                }
                if (urgent == null) return NextStep;
                return $"{NextStep}\nPedido de {urgent.Profile.displayName}: {urgent.Order.Summary}, antes de las {GameClock.Format(urgent.Order.Deadline)}";
            }
        }

        string NextStep
        {
            get
            {
                var hotbar = inventory.Hotbar;
                if (hotbar.CountOf(packedProduct) > 0) return "Vende a los vecinos de la calle";
                if (hotbar.CountOf(looseProduct) > 0)
                {
                    return hotbar.CountOf(bag) > 0 ? "Empaca en la prensa de tu cuarto" : "Compra bolsas en la pulpería";
                }
                return hotbar.CountOf(ingredient) > 0
                    ? "Mezcla en la olla de tu cuarto"
                    : "Consigue alga: en tu mesa o en la pulpería";
            }
        }
    }
}
