using MareaBaja.Core;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UIElements;

namespace MareaBaja.Gameplay
{
    /// <summary>Draws the chest above the pockets. Clicking a stack asks how many units go to the other side.</summary>
    [RequireComponent(typeof(UIDocument))]
    public sealed class StorageView : MonoBehaviour
    {
        [SerializeField] PlayerInputReader input;

        readonly SlotElement[] chest = new SlotElement[StorageBox.BigSize];
        readonly SlotElement[] pockets = new SlotElement[Hotbar.Size];
        MoneyPanel money;
        AmountField units;
        VisualElement panel, picker;
        Label question;
        Button move;
        StorageBox box;
        bool asking, saving;
        int slot;
        ItemKey chosen;

        void OnEnable()
        {
            var root = GetComponent<UIDocument>().rootVisualElement;
            panel = root.Q("storage");
            money = new MoneyPanel("En el baúl", "Guardar", "Sacar");
            units = new AmountField(1);
            root.Q("storage-money").Add(money);
            root.Q<Button>("storage-close").clicked += () => { if (box != null) box.Close(); };
            Build(root.Q("storage-chest"), chest, numbered: false, index => Ask(index, false));
            Build(root.Q("storage-pockets"), pockets, numbered: true, index => Ask(index, true));

            picker = root.Q("storage-picker");
            question = root.Q<Label>("picker-question");
            root.Q("picker-amount").Add(units);
            move = root.Q<Button>("picker-move");
            move.clicked += Move;
            root.Q<Button>("picker-one").clicked += () => units.Set(1);
            root.Q<Button>("picker-half").clicked += () => units.Set((Available + 1) / 2);
            root.Q<Button>("picker-all").clicked += () => units.Set(Available);
            root.Q<Button>("picker-cancel").clicked += Dismiss;
            units.Confirmed += Move;
        }

        void OnDisable() => Open(null);

        static void Build(VisualElement container, SlotElement[] slots, bool numbered, System.Action<int> onClick)
        {
            container.Clear();
            for (int i = 0; i < slots.Length; i++)
            {
                int index = i;
                slots[i] = new SlotElement(numbered ? i + 1 : 0, () => onClick(index));
                container.Add(slots[i]);
            }
        }

        void Open(StorageBox next)
        {
            if (box != null)
            {
                box.PocketChosen -= AskPocket;
                box.IsTyping = false;
            }
            box = next;
            Dismiss();
            panel.EnableInClassList("hidden", box == null);
            if (box == null) return;
            box.PocketChosen += AskPocket;
            money.Open(box);
        }

        void AskPocket(int index) => Ask(index, true);

        ItemContainer Source => saving ? box.Pockets : box.Contents;
        int Available => box != null && asking && Source[slot].Key.Equals(chosen) ? Source[slot].Count : 0;

        void Ask(int index, bool fromPockets)
        {
            if (box == null || index >= (fromPockets ? box.Pockets : box.Contents).Length) return;
            saving = fromPockets;
            slot = index;
            var stack = Source[slot];
            if (stack.IsEmpty) return;
            chosen = stack.Key;
            asking = true;
            if (stack.Count == 1 || (Keyboard.current != null && Keyboard.current.shiftKey.isPressed))
            {
                MoveUnits(stack.Count);
                return;
            }
            question.text = $"{(saving ? Words.Of("¿Cuántas guardas?") : Words.Of("¿Cuántas te llevas?"))}  {chosen.DisplayName}";
            picker.EnableInClassList("hidden", false);
            units.SetMax(stack.Count);
            units.Set(stack.Count);
            units.StartTyping();
        }

        void Move() => MoveUnits(units.Value);

        void MoveUnits(int count)
        {
            if (Available > 0 && count > 0)
            {
                if (saving) box.Store(slot, count);
                else box.Retrieve(slot, count);
            }
            Dismiss();
        }

        void Dismiss()
        {
            asking = false;
            picker.EnableInClassList("hidden", true);
        }

        void Update()
        {
            var current = input.Modal as StorageBox;
            if (current != box) Open(current);
            if (box == null) return;

            panel.EnableInClassList("storage--big", box.IsExtended);
            for (int i = 0; i < chest.Length; i++)
            {
                bool exists = i < box.Contents.Length;
                chest[i].EnableInClassList("hidden", !exists);
                if (exists) chest[i].Show(box.Contents[i]);
            }
            for (int i = 0; i < pockets.Length; i++) pockets[i].Show(box.Pockets[i]);
            money.Refresh();

            if (asking)
            {
                // The people who work for the player also take things from the chest.
                if (Available == 0) Dismiss();
                units.SetMax(Available);
                move.text = Words.Say($"{(saving ? Words.Of("Guardar") : Words.Of("Llevar"))} {units.Value} de {Available}");
                move.SetEnabled(units.Value > 0);
            }
            // The number keys write, they do not choose pockets.
            box.IsTyping = asking || money.IsTyping;
        }
    }
}
