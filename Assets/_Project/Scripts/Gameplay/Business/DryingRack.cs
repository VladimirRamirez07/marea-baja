using System;
using System.Collections.Generic;
using System.Linq;
using MareaBaja.Core;
using UnityEngine;

namespace MareaBaja.Gameplay
{
    /// <summary>Leaves that hang for some hours get better. First the player has to put the rack together.</summary>
    public sealed class DryingRack : MonoBehaviour, IInteractable
    {
        public const int Capacity = 12;
        public const double DryMinutes = 360d;

        [SerializeField] TownDirectory town;
        [SerializeField, Tooltip("What can hang here.")] ItemDefinition[] leaves = Array.Empty<ItemDefinition>();
        [SerializeField, Tooltip("Shown while there is no rack.")] GameObject place;
        [SerializeField] GameObject frame;
        [SerializeField, Tooltip("One per leaf.")] Renderer[] bundles = Array.Empty<Renderer>();

        static readonly int BaseColor = Shader.PropertyToID("_BaseColor");

        readonly List<ItemKey> hanging = new List<ItemKey>();
        MaterialPropertyBlock tint;
        string prompt = string.Empty;
        double readyAt;

        public bool IsInstalled { get; private set; }
        public int Count => hanging.Count;
        public string Prompt => prompt;

        bool IsReady => hanging.Count > 0 && town.Clock.TotalMinutes >= readyAt;

        public void Configure(ItemDefinition[] kinds, GameObject emptyPlace, GameObject rack, Renderer[] hangingLeaves)
        {
            leaves = kinds;
            place = emptyPlace;
            frame = rack;
            bundles = hangingLeaves;
        }

        void Start() => Show();

        bool CanHang(ItemKey key) => key.Quality != Quality.Excellent && Array.IndexOf(leaves, key.Item) >= 0;

        static bool IsKit(ItemKey key) => key.Item.Tool == ToolUse.Rack;

        public bool CanInteract(Interactor interactor)
        {
            var hotbar = interactor.Inventory.Hotbar;
            if (!IsInstalled)
            {
                bool hasKit = hotbar.CountWhere(IsKit) > 0;
                prompt = hasKit ? Words.Of("Armar el secador") : Words.Of("Aquí cabe un secador (lo vende Vilma, en la ferretería)");
                return hasKit;
            }
            if (IsReady)
            {
                prompt = Words.Say($"Recoger {hanging.Count} hojas secas");
                return true;
            }
            if (hanging.Count > 0)
            {
                int left = Mathf.CeilToInt((float)(readyAt - town.Clock.TotalMinutes));
                prompt = Words.Say($"Secando {hanging.Count} hojas: faltan {left / 60} h {left % 60} min");
                return false;
            }
            int ready = Mathf.Min(Capacity, hotbar.CountWhere(CanHang));
            prompt = ready > 0 ? Words.Say($"Colgar {ready} hojas (mejoran de calidad)") : Words.Of("Secador: trae hojas que no sean excelentes");
            return ready > 0;
        }

        public void Interact(Interactor interactor)
        {
            var hotbar = interactor.Inventory.Hotbar;
            if (!IsInstalled)
            {
                hotbar.TakeOneWhere(IsKit);
                IsInstalled = true;
                TownAudio.PlayAt(Sound.Press, transform.position);
                interactor.Messages.Post(Words.Of("Secador listo. Las hojas colgadas suben de calidad"));
            }
            else if (IsReady)
            {
                foreach (var batch in hanging.GroupBy(key => key)) interactor.Inventory.Give(new ItemKey(batch.Key.Item, batch.Key.Quality + 1), batch.Count());
                interactor.Messages.Post(Words.Say($"+{hanging.Count} hojas secas"));
                hanging.Clear();
                TownAudio.PlayAt(Sound.Harvest, transform.position);
            }
            else
            {
                while (hanging.Count < Capacity && hotbar.CountWhere(CanHang) > 0) hanging.Add(hotbar.TakeOneWhere(CanHang));
                readyAt = town.Clock.TotalMinutes + DryMinutes;
                TownAudio.PlayAt(Sound.Harvest, transform.position, 0.7f);
            }
            Show();
        }

        void Show()
        {
            place.SetActive(!IsInstalled);
            frame.SetActive(IsInstalled);
            tint ??= new MaterialPropertyBlock();
            for (int i = 0; i < bundles.Length; i++)
            {
                bundles[i].enabled = i < hanging.Count;
                if (i >= hanging.Count) continue;
                tint.SetColor(BaseColor, hanging[i].Item.Color);
                bundles[i].SetPropertyBlock(tint);
            }
        }

        public SavedRack Capture(string key) => new SavedRack
        {
            key = key, readyAt = readyAt, leaves = hanging.Select(leaf => new SavedStack { item = leaf.Item.name, quality = (int)leaf.Quality, count = 1 }).ToList()
        };

        public void Restore(SavedRack saved)
        {
            IsInstalled = true;
            readyAt = saved.readyAt;
            hanging.Clear();
            foreach (var leaf in saved.leaves)
            {
                var item = Array.Find(leaves, kind => kind.name == leaf.item);
                if (item != null) hanging.Add(new ItemKey(item, (Quality)leaf.quality));
            }
            Show();
        }
    }
}
