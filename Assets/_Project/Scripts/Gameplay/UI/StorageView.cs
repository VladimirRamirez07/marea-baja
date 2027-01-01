using MareaBaja.Core;
using UnityEngine;
using UnityEngine.UIElements;

namespace MareaBaja.Gameplay
{
    /// <summary>Draws the chest above the pockets. Clicking a stack moves it to the other side.</summary>
    [RequireComponent(typeof(UIDocument))]
    public sealed class StorageView : MonoBehaviour
    {
        [SerializeField] PlayerInputReader input;

        readonly SlotElement[] chest = new SlotElement[StorageBox.BigSize];
        readonly SlotElement[] pockets = new SlotElement[Hotbar.Size];
        VisualElement panel;
        StorageBox box;

        void OnEnable()
        {
            var root = GetComponent<UIDocument>().rootVisualElement;
            panel = root.Q("storage");
            root.Q<Button>("storage-close").clicked += () => { if (box != null) box.Close(); };
            Build(root.Q("storage-chest"), chest, numbered: false, index => box.Retrieve(index));
            Build(root.Q("storage-pockets"), pockets, numbered: true, index => box.Store(index));
        }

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

        void Update()
        {
            box = input.Modal as StorageBox;
            panel.EnableInClassList("hidden", box == null);
            if (box == null) return;
            panel.EnableInClassList("storage--big", box.IsExtended);
            for (int i = 0; i < chest.Length; i++)
            {
                bool exists = i < box.Contents.Length;
                chest[i].EnableInClassList("hidden", !exists);
                if (exists) chest[i].Show(box.Contents[i]);
            }
            for (int i = 0; i < pockets.Length; i++) pockets[i].Show(box.Pockets[i]);
        }
    }
}
