using System;
using System.Collections.Generic;

namespace MareaBaja.Core
{
    [Serializable]
    public struct SavedPlace
    {
        public float x, y, z;
    }

    [Serializable]
    public struct SavedStack
    {
        public int slot;
        public string item;
        public int quality;
        public string additive;
        public int count;
    }

    [Serializable]
    public struct SavedPickup
    {
        public SavedStack stack;
        public SavedPlace at;
    }

    [Serializable]
    public struct SavedBox
    {
        public string key;
        public bool extended;
        public List<SavedStack> stacks;
    }

    /// <summary>A drying rack that is already put together.</summary>
    [Serializable]
    public struct SavedRack
    {
        public string key;
        public double readyAt;
        public List<SavedStack> leaves;
    }

    [Serializable]
    public struct SavedPlant
    {
        public string key;
        public string seed;
        public bool planted;
        public double progress;
        public double growMinutes;
        public double waterUntil;
        public double updatedAt;
        public bool wentDry;
        public bool fertilized;
        public bool boosted;
        public bool sprinkler;
    }

    [Serializable]
    public struct SavedOrder
    {
        public string product;
        public string additive;
        public int count;
        public int reward;
        public double deadline;
    }

    [Serializable]
    public struct SavedNeighbor
    {
        public string name;
        public bool known;
        public int trust;
        public bool knowsTaste;
        public double wantsAt;
        public int lastTalkDay;
        public bool hasOrder;
        public SavedOrder order;
    }

    [Serializable]
    public struct SavedEmployee
    {
        public string name;
        public bool working;
    }

    [Serializable]
    public struct SavedStory
    {
        public int stage;
        public int debt;
        public int dueDay;
        public int influence;
        public int ledgers;
        public bool withPolice;
    }

    /// <summary>A whole game in plain values, ready to become text.</summary>
    [Serializable]
    public sealed class SaveData
    {
        public const int CurrentVersion = 1;

        public int version = CurrentVersion;
        public double minutes;
        public string district;

        public SavedPlace position;
        public float yaw;
        public int cash;
        public int totalEarned;
        public bool bigPot;
        public int selectedSlot;
        public List<SavedStack> pockets = new List<SavedStack>();

        public int bank;
        public int bankExtraLimit;
        public int bankDepositedToday;
        public int unlocked;
        public List<string> fronts = new List<string>();
        public List<SavedEmployee> employees = new List<SavedEmployee>();

        public List<string> properties = new List<string>();
        public List<SavedBox> boxes = new List<SavedBox>();
        public List<SavedPlant> plants = new List<SavedPlant>();
        public List<SavedRack> racks = new List<SavedRack>();
        public List<SavedPickup> pickups = new List<SavedPickup>();

        public List<SavedNeighbor> neighbors = new List<SavedNeighbor>();
        public SavedStory story;
        public List<string> posters = new List<string>();
        public List<string> ledgers = new List<string>();
    }
}
