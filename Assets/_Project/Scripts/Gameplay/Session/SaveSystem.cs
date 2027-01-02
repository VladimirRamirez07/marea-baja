using System;
using System.Collections.Generic;
using System.Linq;
using MareaBaja.Core;
using UnityEngine;
using UnityEngine.AI;
using Object = UnityEngine.Object;

namespace MareaBaja.Gameplay
{
    /// <summary>Saves the game by itself and puts everything back in its place. It runs before the rest of the town starts.</summary>
    [DefaultExecutionOrder(-300)]
    public sealed class SaveSystem : MonoBehaviour
    {
        const float SecondsBetweenSaves = 45f;
        const float SecondsAfterMoney = 6f;
        const double LongSkip = 60d;

        [SerializeField] Interactor player;
        [SerializeField] TownDirectory town;
        [SerializeField, Tooltip("Every item of the game, to find them by name.")] ItemDefinition[] items;

        float saveAt;
        double lastMinutes;
        bool closing;

        /// <summary>Moment of the last save, in unscaled time.</summary>
        public float SavedAt { get; private set; } = float.NegativeInfinity;

        public void Configure(Interactor interactor, TownDirectory directory, ItemDefinition[] catalog)
        {
            player = interactor;
            town = directory;
            items = catalog;
        }

        void Start()
        {
            if (GameSession.Mode == SessionMode.Continue)
            {
                var data = SaveFile.Read();
                if (data != null) Restore(data);
            }
            enabled = GameSession.IsSaved;
            saveAt = Time.time + SecondsAfterMoney;
            lastMinutes = town.Clock.TotalMinutes;
            if (enabled) player.Wallet.Wallet.Changed += OnMoney;
        }

        void OnDestroy()
        {
            if (player != null) player.Wallet.Wallet.Changed -= OnMoney;
        }

        void OnMoney() => saveAt = Mathf.Min(saveAt, Time.time + SecondsAfterMoney);

        void Update()
        {
            double now = town.Clock.TotalMinutes;
            if (now - lastMinutes > LongSkip) saveAt = Time.time;
            lastMinutes = now;
            if (Time.time >= saveAt && IsQuiet) Save();
        }

        /// <summary>Not in the middle of a talk or a chase.</summary>
        bool IsQuiet => player.Input.Modal == null && !player.Law.IsBusy && !player.Law.Officers.Any(officer => officer.IsPursuing);

        /// <summary>A phone can close the game while it is not on the screen.</summary>
        void OnApplicationPause(bool isPaused)
        {
            if (isPaused && Application.isMobilePlatform && enabled && !closing && IsQuiet) Save();
        }

        void OnApplicationQuit()
        {
            if (!closing && enabled) Save();
            closing = true;
        }

        public bool Save()
        {
            saveAt = Time.time + SecondsBetweenSaves;
            if (!SaveFile.Write(Capture())) return false;
            SavedAt = Time.unscaledTime;
            return true;
        }

        // From the town to plain values

        public SaveData Capture()
        {
            var hotbar = player.Inventory.Hotbar;
            var wallet = player.Wallet;
            var body = player.Law.HiddenIn != null ? player.Law.HiddenIn.EntryPosition : player.transform.position;
            var data = new SaveData
            {
                minutes = town.Clock.TotalMinutes,
                district = TownMap.DistrictAt(body),
                position = Place(body),
                yaw = player.transform.eulerAngles.y,
                cash = wallet.Wallet.Cash,
                totalEarned = wallet.Wallet.TotalEarned,
                bigPot = wallet.HasBigPot,
                selectedSlot = hotbar.SelectedIndex,
                pockets = Stacks(hotbar),
                properties = All<Property>().Where(p => p.IsOwned).Select(p => p.PlaceName).ToList(),
                boxes = All<StorageBox>().Select(box => new SavedBox { key = KeyOf(box), extended = box.IsExtended, cash = box.Saved, stacks = Stacks(box.Contents) }).Where(box => box.extended || box.cash > 0 || box.stacks.Count > 0).ToList(),
                plants = All<Planter>().Where(pot => pot.Plant.IsPlanted || pot.Plant.HasSprinkler).Select(pot => pot.Capture(KeyOf(pot))).ToList(),
                racks = All<DryingRack>().Where(rack => rack.IsInstalled).Select(rack => rack.Capture(KeyOf(rack))).ToList(),
                pickups = All<ItemPickup>().Select(pickup => new SavedPickup { stack = Stack(0, new ItemStack(pickup.Contents, pickup.Count)), at = Place(pickup.transform.position) }).ToList(),
                neighbors = town.Neighbors.Select(Neighbor).ToList(),
                posters = All<GangPoster>().Select(KeyOf).ToList(),
                ledgers = All<Ledger>().Select(KeyOf).ToList(),
                story = player.Story.Capture()
            };
            player.Enterprise.Capture(data);
            return data;
        }

        static SavedNeighbor Neighbor(Customer neighbor)
        {
            var saved = neighbor.Capture();
            var order = neighbor.Order;
            saved.hasOrder = order != null;
            if (order != null) saved.order = new SavedOrder { product = order.Product.name, additive = NameOf(order.Additive), count = order.Count, reward = order.Reward, deadline = order.Deadline };
            return saved;
        }

        static List<SavedStack> Stacks(ItemContainer container)
        {
            var stacks = new List<SavedStack>();
            for (int i = 0; i < container.Length; i++)
            {
                if (!container[i].IsEmpty) stacks.Add(Stack(i, container[i]));
            }
            return stacks;
        }

        static SavedStack Stack(int slot, ItemStack stack) => new SavedStack
        {
            slot = slot, item = stack.Item.name, quality = (int)stack.Key.Quality, additive = NameOf(stack.Key.Additive), count = stack.Count
        };

        static string NameOf(ItemDefinition item) => item != null ? item.name : string.Empty;

        // From plain values to the town

        public void Restore(SaveData data)
        {
            town.Clock.Set(data.minutes);
            player.Input.Motor.Teleport(FreeSpot(Vector(data.position)) + Vector3.up * 0.05f, data.yaw);
            player.Wallet.Restore(data.cash, data.totalEarned, data.bigPot);
            Fill(player.Inventory.Hotbar, data.pockets);
            player.Inventory.Hotbar.Select(data.selectedSlot);
            player.Enterprise.Restore(data, All<Front>());
            player.Story.Restore(data.story);

            foreach (var property in All<Property>().Where(p => data.properties.Contains(p.PlaceName))) property.GiveTo(player);
            foreach (var box in All<StorageBox>())
            {
                int index = data.boxes.FindIndex(saved => saved.key == KeyOf(box));
                if (index >= 0 && data.boxes[index].extended) box.Extend();
                box.RestoreMoney(index >= 0 ? data.boxes[index].cash : 0);
                Fill(box.Contents, index >= 0 ? data.boxes[index].stacks : new List<SavedStack>());
            }
            foreach (var pot in All<Planter>())
            {
                int index = data.plants.FindIndex(saved => saved.key == KeyOf(pot));
                if (index >= 0) pot.Restore(data.plants[index]);
            }
            foreach (var rack in All<DryingRack>())
            {
                int index = data.racks.FindIndex(saved => saved.key == KeyOf(rack));
                if (index >= 0) rack.Restore(data.racks[index]);
            }
            foreach (var poster in All<GangPoster>().Where(p => !data.posters.Contains(KeyOf(p)))) Destroy(poster.gameObject);
            foreach (var ledger in All<Ledger>().Where(l => !data.ledgers.Contains(KeyOf(l)))) Destroy(ledger.gameObject);
            RestorePickups(data.pickups);

            foreach (var saved in data.neighbors)
            {
                var neighbor = town.Neighbors.FirstOrDefault(n => n.Profile.displayName == saved.name);
                if (neighbor == null) continue;
                var product = saved.hasOrder ? Find(saved.order.product) : null;
                neighbor.Restore(saved, product == null ? null : new Order(product, Find(saved.order.additive), saved.order.count, saved.order.reward, saved.order.deadline));
            }
        }

        /// <summary>The town can change between versions, and the old place may have something on it now.</summary>
        Vector3 FreeSpot(Vector3 at)
        {
            bool isBlocked = Physics.CheckCapsule(at + Vector3.up * 0.45f, at + Vector3.up * 1.45f, 0.24f, ~((1 << player.gameObject.layer) | Physics.IgnoreRaycastLayer), QueryTriggerInteraction.Ignore);
            return isBlocked && NavMesh.SamplePosition(at, out var free, 6f, NavMesh.AllAreas) ? free.position : at;
        }

        void RestorePickups(List<SavedPickup> saved)
        {
            foreach (var pickup in All<ItemPickup>()) Destroy(pickup.gameObject);
            foreach (var lying in saved)
            {
                var key = Key(lying.stack);
                if (key.IsEmpty || key.Item.WorldPrefab == null) continue;
                var copy = Instantiate(key.Item.WorldPrefab, Vector(lying.at) + Vector3.up * 0.02f, Quaternion.identity);
                copy.GetComponent<ItemPickup>().SetContents(key, lying.stack.count);
            }
        }

        void Fill(ItemContainer container, List<SavedStack> saved)
        {
            var stacks = new ItemStack[container.Length];
            foreach (var stack in saved)
            {
                if (stack.slot >= 0 && stack.slot < stacks.Length) stacks[stack.slot] = new ItemStack(Key(stack), stack.count);
            }
            container.Restore(stacks);
        }

        ItemKey Key(SavedStack stack) => new ItemKey(Find(stack.item), (Quality)stack.quality, Find(stack.additive));

        ItemDefinition Find(string item) => string.IsNullOrEmpty(item) ? null : Array.Find(items, known => known.name == item);

        // Helpers

        static T[] All<T>() where T : Object => FindObjectsByType<T>(FindObjectsInactive.Include, FindObjectsSortMode.None);

        /// <summary>Things of the town do not move, so their place tells them apart.</summary>
        static string KeyOf(Component thing)
        {
            var at = thing.transform.position * 10f;
            return $"{Mathf.RoundToInt(at.x)} {Mathf.RoundToInt(at.y)} {Mathf.RoundToInt(at.z)}";
        }

        static SavedPlace Place(Vector3 at) => new SavedPlace { x = at.x, y = at.y, z = at.z };

        static Vector3 Vector(SavedPlace at) => new Vector3(at.x, at.y, at.z);
    }
}
