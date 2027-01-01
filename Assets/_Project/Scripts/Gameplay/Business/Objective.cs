using MareaBaja.Core;
using UnityEngine;

namespace MareaBaja.Gameplay
{
    /// <summary>Suggests the next step of the business from what the player carries.</summary>
    public sealed class Objective : MonoBehaviour
    {
        [SerializeField] Interactor player;
        [SerializeField] TownDirectory town;

        public string Current
        {
            get
            {
                string text = NextStep;
                string story = player.Story.Objective;
                if (story.Length > 0) text = $"{story}\n{text}";

                Customer urgent = null;
                foreach (var neighbor in town.Neighbors)
                {
                    if (neighbor.Order != null && (urgent == null || neighbor.Order.Deadline < urgent.Order.Deadline)) urgent = neighbor;
                }
                if (urgent != null) text += Words.Say($"\nPedido de {urgent.Profile.displayName}: {urgent.Order.Summary}, antes de las {GameClock.Format(urgent.Order.Deadline)}");
                return text;
            }
        }

        string NextStep
        {
            get
            {
                var hotbar = player.Inventory.Hotbar;
                if (Has(ItemKind.Packed)) return Words.Of("Negocio: vende a los vecinos");
                if (Has(ItemKind.Loose)) return HasBags(hotbar) ? Words.Of("Negocio: empaca en la prensa de tu cuarto") : Words.Of("Negocio: compra bolsas en la pulpería");
                if (Has(ItemKind.Ingredient)) return Words.Of("Negocio: mezcla en la olla de tu cuarto");
                return Shop.IsBroke(player) ? Words.Of("Negocio: pídele fiado a Doña Mirna") : Words.Of("Negocio: consigue alga en tu mesa o en la pulpería");

                bool Has(ItemKind kind) => hotbar.CountWhere(key => key.Item.Kind == kind) > 0;
            }
        }

        static bool HasBags(Hotbar hotbar) => hotbar.CountWhere(key => key.Item.Kind == ItemKind.Supply) > 0;
    }
}
