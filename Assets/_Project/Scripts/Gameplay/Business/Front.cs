using MareaBaja.Core;
using UnityEngine;

namespace MareaBaja.Gameplay
{
    /// <summary>A legal business that explains where the money comes from. Paid with money from the bank.</summary>
    public sealed class Front : MonoBehaviour, IInteractable
    {
        [SerializeField] string businessName = "Negocio";
        [SerializeField] int price = 300;
        [SerializeField] int extraLimit = 150;
        [SerializeField] int dailyIncome = 20;
        [SerializeField] Unlock requires;
        [SerializeField, Tooltip("Shown once it belongs to the player.")] GameObject openDecoration;

        string prompt = string.Empty;

        public string BusinessName => businessName;
        public int Price => price;
        public int ExtraLimit => extraLimit;
        public int DailyIncome => dailyIncome;
        public bool IsOwned { get; private set; }
        public string Prompt => prompt;

        public void Configure(string label, int cost, int limit, int income, Unlock unlock, GameObject decoration)
        {
            businessName = label;
            price = cost;
            extraLimit = limit;
            dailyIncome = income;
            requires = unlock;
            openDecoration = decoration;
        }

        public void MarkOwned()
        {
            IsOwned = true;
            if (openDecoration != null) openDecoration.SetActive(true);
        }

        public bool CanInteract(Interactor interactor)
        {
            var enterprise = interactor.Enterprise;
            if (IsOwned)
            {
                prompt = $"{businessName}: +${dailyIncome} al día y ${extraLimit} más de límite en el banco";
                return false;
            }
            if (!enterprise.IsUnlocked(requires))
            {
                prompt = $"{businessName} es territorio de Los Cangrejos";
                return false;
            }
            bool affordable = enterprise.Bank.Balance >= price;
            prompt = affordable ? $"Comprar {businessName} por ${price}" : $"{businessName}: ${price} en el banco (tienes ${enterprise.Bank.Balance})";
            return affordable;
        }

        public void Interact(Interactor interactor)
        {
            if (interactor.Enterprise.Buy(this)) interactor.Messages.Post($"{businessName} ahora es tuya");
        }
    }
}
