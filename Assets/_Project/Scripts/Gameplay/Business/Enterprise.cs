using System;
using System.Collections.Generic;
using System.Linq;
using MareaBaja.Core;
using UnityEngine;

namespace MareaBaja.Gameplay
{
    public enum Job
    {
        Dealer,
        Producer,
        Lookout
    }

    [Serializable]
    public sealed class Employee
    {
        public string name;
        public Job job;
        public int hiringCost;
        public int dailyWage;
        public string description;
        [Tooltip("The person in the scene, visible once hired.")] public GameObject body;

        public bool IsHired { get; set; }

        /// <summary>Nobody works for free: an unpaid employee rests until the next payday.</summary>
        public bool IsWorking { get; set; }
    }

    /// <summary>The player's business: products, bank, fronts and people. It runs on the town clock, also while sleeping.</summary>
    public sealed class Enterprise : MonoBehaviour
    {
        public const float PayHour = 7f;

        const double StepMinutes = 10d;
        const double ProducerMinutes = 60d;
        const double DealerMinutes = 45d;
        const int ProducerBatch = 2;
        const int DealerBasePrice = 10;
        const float LookoutRange = 20f;
        const float LookoutSilence = 45f;

        [SerializeField] TownDirectory town;
        [SerializeField] Interactor owner;
        [SerializeField] StorageBox storage;
        [SerializeField] ProductLine[] products;
        [SerializeField] ItemDefinition bag;
        [SerializeField] Employee[] employees;

        double processedUntil = -1d;
        double producerProgress;
        double dealerProgress;
        int soldToday;
        int earnedToday;
        float lookoutQuietUntil;

        public BankAccount Bank { get; } = new BankAccount();
        public Unlock Unlocked { get; private set; }
        public List<Front> Fronts { get; } = new List<Front>();
        public IReadOnlyList<Employee> Employees => employees;
        public IReadOnlyList<ProductLine> Products => products;
        public bool HasLookout => employees.Any(e => e.job == Job.Lookout && e.IsWorking);

        public void Configure(TownDirectory directory, Interactor interactor, StorageBox box, ProductLine[] lines, ItemDefinition bagItem, Employee[] people)
        {
            town = directory;
            owner = interactor;
            storage = box;
            products = lines;
            bag = bagItem;
            employees = people;
        }

        public bool IsUnlocked(Unlock unlock) => (Unlocked & unlock) == unlock;

        public void Open(Unlock unlock) => Unlocked |= unlock;

        public ItemDefinition[] ProductsOnSale() => products.Where(p => IsUnlocked(p.unlock)).Select(p => p.packed).ToArray();

        public bool Hire(Employee employee)
        {
            if (employee.IsHired || !owner.Wallet.Wallet.TrySpend(employee.hiringCost)) return false;
            employee.IsHired = true;
            employee.IsWorking = true;
            if (employee.body != null) employee.body.SetActive(true);
            return true;
        }

        public bool Buy(Front front)
        {
            if (front.IsOwned || !Bank.TryPay(front.Price)) return false;
            front.MarkOwned();
            Fronts.Add(front);
            Bank.RaiseLimit(front.ExtraLimit);
            return true;
        }

        void Update()
        {
            double now = town.Clock.TotalMinutes;
            if (processedUntil < 0d) processedUntil = now;
            while (processedUntil + StepMinutes <= now) Step();
            WatchStreet();
        }

        /// <summary>Ten minutes of work.</summary>
        void Step()
        {
            double before = processedUntil % GameClock.MinutesPerDay;
            processedUntil += StepMinutes;
            double after = processedUntil % GameClock.MinutesPerDay;
            if (before < PayHour * 60d && after >= PayHour * 60d) CloseDay();

            float hour = (float)(after / 60d);
            if (IsAtWork(Job.Producer))
            {
                producerProgress += StepMinutes;
                if (producerProgress >= ProducerMinutes && Produce()) producerProgress = 0d;
            }
            if (IsAtWork(Job.Dealer) && hour >= 8f && hour < LawRules.CurfewStart)
            {
                dealerProgress += StepMinutes;
                if (dealerProgress >= DealerMinutes && SellFromStorage()) dealerProgress = 0d;
            }
        }

        bool IsAtWork(Job job) => employees.Any(e => e.job == job && e.IsWorking);

        bool Produce()
        {
            if (storage.Contents.CountOf(bag) < ProducerBatch) return false;
            foreach (var line in products)
            {
                if (storage.Contents.CountOf(line.ingredient) == 0 || !storage.Contents.HasRoomFor(line.packed)) continue;
                storage.Contents.TakeOne(line.ingredient);
                for (int i = 0; i < ProducerBatch; i++) storage.Contents.TakeOne(bag);
                storage.Contents.Add(new ItemKey(line.packed), ProducerBatch);
                return true;
            }
            return false;
        }

        bool SellFromStorage()
        {
            var sold = storage.Contents.TakeOneWhere(key => key.Item.Kind == ItemKind.Packed);
            if (sold.IsEmpty) return false;
            int price = Pricing.Offer(DealerBasePrice, sold, null);
            owner.Wallet.Wallet.Earn(price);
            soldToday++;
            earnedToday += price;
            return true;
        }

        /// <summary>Income, wages and the daily summary.</summary>
        void CloseDay()
        {
            Bank.StartDay();
            int income = Fronts.Sum(front => front.DailyIncome);
            Bank.ReceiveIncome(income);

            int wages = 0;
            var unpaid = new List<string>();
            foreach (var employee in employees.Where(e => e.IsHired))
            {
                employee.IsWorking = owner.Wallet.Wallet.TrySpend(employee.dailyWage) || Bank.TryPay(employee.dailyWage);
                if (employee.IsWorking) wages += employee.dailyWage;
                else unpaid.Add(employee.name);
            }

            var parts = new List<string>();
            if (soldToday > 0) parts.Add($"Tu gente vendió {soldToday} por ${earnedToday}");
            if (income > 0) parts.Add($"negocios +${income}");
            if (wages > 0) parts.Add($"sueldos -${wages}");
            if (unpaid.Count > 0) parts.Add($"sin pago no trabaja: {string.Join(", ", unpaid)}");
            if (parts.Count > 0) owner.Messages.Post(string.Join("   ", parts));
            soldToday = 0;
            earnedToday = 0;
        }

        void WatchStreet()
        {
            if (!HasLookout || Time.time < lookoutQuietUntil || owner.Law.IsHome || owner.Law.IsBusy) return;
            foreach (var officer in owner.Law.Officers)
            {
                if (officer.State != OfficerState.Patrol || Vector3.Distance(officer.transform.position, owner.transform.position) > LookoutRange) continue;
                lookoutQuietUntil = Time.time + LookoutSilence;
                owner.Messages.Post($"{employees.First(e => e.job == Job.Lookout).name}: ojo, {officer.DisplayName} anda cerca");
                return;
            }
        }
    }
}
