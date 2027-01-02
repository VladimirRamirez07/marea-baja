using MareaBaja.Core;
using UnityEngine;
using UnityEngine.UIElements;

namespace MareaBaja.Gameplay
{
    /// <summary>Draws the crosshair, the interaction prompt, the hotbar and the messages.</summary>
    [RequireComponent(typeof(UIDocument))]
    public sealed class HudView : MonoBehaviour
    {
        [SerializeField] PlayerInputReader input;
        [SerializeField] PlayerInventory inventory;
        [SerializeField] Interactor interactor;
        [SerializeField] PlayerWallet wallet;
        [SerializeField] PlayerMessages messages;
        [SerializeField] Objective objective;
        [SerializeField] TownDirectory town;

        const float MessageSeconds = 4f;

        readonly SlotElement[] slots = new SlotElement[Hotbar.Size];
        VisualElement crosshair, prompt, bottom;
        Label promptText, itemName, cash, message, objectiveText, clockText;
        float messageEndsAt;

        void OnEnable()
        {
            var root = GetComponent<UIDocument>().rootVisualElement;
            crosshair = root.Q("crosshair");
            prompt = root.Q("prompt");
            promptText = root.Q<Label>("prompt-text");
            itemName = root.Q<Label>("item-name");
            cash = root.Q<Label>("cash");
            message = root.Q<Label>("message");
            objectiveText = root.Q<Label>("objective");
            bottom = root.Q(className: "bottom");
            clockText = root.Q<Label>("clock");
            BuildSlots(root.Q("hotbar"));
            inventory.Hotbar.Changed += RefreshHotbar;
            wallet.Wallet.Changed += RefreshCash;
            messages.Posted += ShowMessage;
            RefreshHotbar();
            RefreshCash();
            TouchView.AddTo(GetComponent<UIDocument>(), input, inventory, interactor);
        }

        void OnDisable()
        {
            inventory.Hotbar.Changed -= RefreshHotbar;
            wallet.Wallet.Changed -= RefreshCash;
            messages.Posted -= ShowMessage;
        }

        void Update()
        {
            bool busy = input.IsPaused || input.Modal != null;
            var current = busy ? null : interactor.Current;
            bool usable = current != null && current.CanInteract(interactor);
            prompt.EnableInClassList("hidden", current == null);
            prompt.EnableInClassList("prompt--blocked", current != null && !usable);
            crosshair.EnableInClassList("crosshair--active", usable);
            if (current != null) promptText.text = current.Prompt;
            crosshair.EnableInClassList("hidden", input.Modal != null);
            bottom.EnableInClassList("hidden", input.Modal is IDialogue || input.Modal is StorageBox || input.Modal is HidingSpot);
            message.EnableInClassList("hidden", Time.time >= messageEndsAt);
            objectiveText.EnableInClassList("hidden", busy);
            objectiveText.text = objective.Current;
            clockText.text = Words.Say($"{(town.IsCurfew ? Words.Of("Toque de queda   ") : string.Empty)}{Words.Of(TownMap.DistrictAt(interactor.transform.position))}   Día {town.Clock.Day}   {town.Clock.TimeText}");
            clockText.EnableInClassList("clock--curfew", town.IsCurfew);
        }

        void RefreshCash() => cash.text = $"${wallet.Wallet.Cash}";

        void ShowMessage(string text)
        {
            message.text = text;
            messageEndsAt = Time.time + MessageSeconds;
        }

        void BuildSlots(VisualElement container)
        {
            container.Clear();
            for (int i = 0; i < slots.Length; i++)
            {
                slots[i] = new SlotElement(i + 1);
                container.Add(slots[i]);
            }
        }

        void RefreshHotbar()
        {
            var hotbar = inventory.Hotbar;
            for (int i = 0; i < slots.Length; i++) slots[i].Show(hotbar[i], i == hotbar.SelectedIndex && !hotbar.IsPutAway);
            itemName.text = hotbar.IsPutAway ? Words.Of("Manos vacías") : hotbar.Held.Key.DisplayName;
        }
    }
}
