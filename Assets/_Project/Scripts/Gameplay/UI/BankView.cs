using UnityEngine;
using UnityEngine.UIElements;

namespace MareaBaja.Gameplay
{
    /// <summary>The screen of the cash machine.</summary>
    [RequireComponent(typeof(UIDocument))]
    public sealed class BankView : MonoBehaviour
    {
        [SerializeField] PlayerInputReader input;

        MoneyPanel money;
        VisualElement panel;
        CashMachine machine;

        void OnEnable()
        {
            var root = GetComponent<UIDocument>().rootVisualElement;
            panel = root.Q("bank");
            money = new MoneyPanel("En el banco", "Depositar", "Retirar");
            root.Q("bank-money").Add(money);
            root.Q<Button>("bank-close").clicked += () => { if (machine != null) machine.Close(); };
        }

        void Update()
        {
            var current = input.Modal as CashMachine;
            if (current != machine)
            {
                machine = current;
                panel.EnableInClassList("hidden", machine == null);
                if (machine != null) money.Open(machine);
            }
            if (machine != null) money.Refresh();
        }
    }
}
