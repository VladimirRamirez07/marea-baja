using MareaBaja.Core;
using UnityEngine;

namespace MareaBaja.Gameplay
{
    /// <summary>Table where loose product goes into bags, one per press.</summary>
    public sealed class PackingStation : MonoBehaviour, IInteractable
    {
        const float SecondsPerBag = 0.3f;

        [SerializeField] ItemDefinition bag;
        [SerializeField] Transform press;
        [SerializeField, Min(1)] int bagsPerPress = 1;

        float readyAt;
        float restHeight;
        string prompt = string.Empty;

        public string Prompt => prompt;

        public void Configure(ItemDefinition bagItem, Transform pressHead, int perPress = 1)
        {
            bag = bagItem;
            press = pressHead;
            bagsPerPress = perPress;
        }

        void Awake() => restHeight = press.localPosition.y;

        public bool CanInteract(Interactor interactor)
        {
            var hotbar = interactor.Inventory.Hotbar;
            var next = hotbar.PeekWhere(IsLoose);
            if (next.IsEmpty)
            {
                prompt = Words.Of("Necesitas producto para empacar");
                return false;
            }
            if (hotbar.CountOf(bag) == 0)
            {
                prompt = Words.Of("Necesitas bolsas vacías");
                return false;
            }

            prompt = Words.Say($"Empacar {next.Item.DisplayName} ({hotbar.CountOf(next.Item)})");
            return true;
        }

        public void Interact(Interactor interactor)
        {
            if (Time.time < readyAt) return;
            readyAt = Time.time + SecondsPerBag;
            TownAudio.PlayAt(Sound.Press, press.position, 0.9f);

            var hotbar = interactor.Inventory.Hotbar;
            for (int i = 0; i < bagsPerPress && hotbar.CountOf(bag) > 0; i++)
            {
                var contents = hotbar.TakeOneWhere(IsLoose);
                if (contents.IsEmpty) break;
                hotbar.TakeOne(bag);
                interactor.Inventory.Give(contents.As(contents.Item.PackedForm), 1);
            }
        }

        static bool IsLoose(ItemKey key) => key.Item.Kind == ItemKind.Loose;

        void Update()
        {
            float left = Mathf.Clamp01((readyAt - Time.time) / SecondsPerBag);
            var position = press.localPosition;
            position.y = restHeight - Mathf.Sin(left * Mathf.PI) * 0.16f;
            press.localPosition = position;
        }
    }
}
