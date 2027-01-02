using MareaBaja.Core;
using UnityEngine;

namespace MareaBaja.Gameplay
{
    /// <summary>What the police know about the player: suspicion, hiding, curfew and punishments.</summary>
    [DefaultExecutionOrder(-50)]
    public sealed class LawSystem : MonoBehaviour
    {
        public const float MaxSuspicion = 100f;

        const float ArrestMinutes = 180f;
        const float GraceSeconds = 40f;
        const float WideAwareness = 2.4f;
        const float HalfViewAngle = 62f;
        const float LookoutFactor = 0.7f;
        const float FavorFactor = 0.5f;
        const float SeenSeconds = 0.3f;

        [SerializeField] TownDirectory town;
        [SerializeField] Interactor player;
        [SerializeField] Officer[] officers;
        [SerializeField, Tooltip("Inside the rented room nobody can see the player.")] Bounds home;
        [SerializeField] Vector3 releasePoint;
        [SerializeField] LayerMask sightBlockers = ~0;

        float trustedUntil;
        bool wasCurfew;
        bool explainedHands;

        public TownDirectory Town => town;
        public Interactor Player => player;
        public PlayerMotor Motor => player.Input.Motor;
        public float Suspicion { get; private set; }
        public HidingSpot HiddenIn { get; private set; }
        public bool WasSeenHiding { get; private set; }
        public bool IsBusy { get; private set; }

        /// <summary>Nobody sees the player during a cinematic.</summary>
        public bool LooksAway { get; set; }
        /// <summary>An officer is looking for the player right now.</summary>
        public bool IsWanted { get; private set; }
        /// <summary>Seconds until the police give up. It starts again every time somebody sees the player.</summary>
        public float EscapeLeft { get; private set; } = LawRules.EscapeSeconds;
        public bool IsEscaping => IsWanted && EscapeLeft < LawRules.EscapeSeconds;
        /// <summary>At home or in any other place that belongs to the player.</summary>
        public bool IsHome => home.Contains(Motor.transform.position) || safePlaces.Exists(place => place.Contains(Motor.transform.position));

        readonly System.Collections.Generic.List<Bounds> safePlaces = new System.Collections.Generic.List<Bounds>();

        public Vector3 HomePosition => home.center;

        public void AddSafePlace(Bounds inside) => safePlaces.Add(inside);
        public System.Collections.Generic.IReadOnlyList<Officer> Officers => officers;

        public void Configure(TownDirectory directory, Interactor interactor, Officer[] patrol, Bounds homeBounds, Vector3 release, LayerMask blockers)
        {
            town = directory;
            player = interactor;
            officers = patrol;
            home = homeBounds;
            releasePoint = release;
            sightBlockers = blockers;
        }

        void Start() => wasCurfew = town.IsCurfew;

        void Update()
        {
            if (town.IsCurfew != wasCurfew)
            {
                wasCurfew = town.IsCurfew;
                player.Messages.Post(wasCurfew ? Words.Of("Toque de queda: que no te vean en la calle") : Words.Of("Terminó el toque de queda"));
            }
            if (IsBusy) return;
            UpdateEscape();
            UpdateSuspicion();
        }

        void UpdateEscape()
        {
            IsWanted = false;
            bool isSeen = WasSeenHiding;
            foreach (var officer in officers)
            {
                IsWanted |= officer.IsPursuing;
                isSeen |= officer.IsOnDuty && officer.SecondsSinceSeen < SeenSeconds;
            }
            EscapeLeft = IsWanted && !isSeen ? EscapeLeft - Time.deltaTime : LawRules.EscapeSeconds;
            if (EscapeLeft > 0f) return;

            foreach (var officer in officers) officer.LoseTrail();
            IsWanted = false;
            EscapeLeft = LawRules.EscapeSeconds;
            Suspicion = 0f;
            player.Messages.Post(Words.Of("La policía te perdió la pista"));
        }

        void UpdateSuspicion()
        {
            Officer watcher = null;
            float nearest = float.MaxValue;
            foreach (var officer in officers)
            {
                if (officer.IsPursuing)
                {
                    Suspicion = MaxSuspicion;
                    return;
                }
                float distance = Vector3.Distance(officer.transform.position, Motor.transform.position);
                if (distance < nearest && CanSee(officer))
                {
                    watcher = officer;
                    nearest = distance;
                }
            }

            float rate = -12f;
            if (watcher != null && Time.time >= trustedUntil)
            {
                bool showsProduct = IsIllegal(player.Inventory.Hotbar.Held.Key);
                if (showsProduct && !explainedHands)
                {
                    explainedHands = true;
                    int pocket = player.Inventory.Hotbar.SelectedIndex + 1;
                    player.Messages.Post(GameSettings.IsTouch ? Words.Say($"Te ven el producto. Toca el {pocket} para guardarlo") : Words.Say($"Te ven el producto. Pulsa {pocket} para guardarlo"));
                }
                rate = LawRules.SuspicionRate(town.IsCurfew, showsProduct, Motor.IsSprinting, Motor.IsCrouching, nearest);
                if (rate > 0f && player.Enterprise.HasLookout) rate *= LookoutFactor;
                if (rate > 0f && player.Story.SidedWithPolice && watcher.IsSergeant) rate *= FavorFactor;
            }
            Suspicion = Mathf.Clamp(Suspicion + rate * Time.deltaTime, 0f, MaxSuspicion);
        }

        public bool CanSee(Officer officer)
        {
            if (LooksAway || !officer.IsOnDuty || HiddenIn != null || IsHome) return false;

            var eyes = officer.EyePosition;
            var feet = Motor.transform.position;
            var offset = feet - officer.transform.position;
            float distance = offset.magnitude;
            bool crouching = Motor.IsCrouching;
            bool noticesAnyway = distance < (crouching ? WideAwareness * 0.5f : WideAwareness);
            if (!noticesAnyway)
            {
                float hour = town.Clock.Hour;
                bool dark = hour < 6f || hour > 18.5f;
                if (distance > LawRules.VisibleRange(crouching, dark, player.Input.IsFlashlightOn, town.Rain)) return false;
                offset.y = 0f;
                if (Vector3.Angle(officer.transform.forward, offset) > HalfViewAngle) return false;
            }

            float height = Motor.Height;
            return IsClear(eyes, feet + Vector3.up * (height - 0.15f)) || IsClear(eyes, feet + Vector3.up * (height * 0.5f));
        }

        bool IsClear(Vector3 from, Vector3 to) => !Physics.Linecast(from, to, sightBlockers, QueryTriggerInteraction.Ignore);

        /// <summary>Call it when the player hands something over. Any officer watching starts a chase.</summary>
        public void ReportDeal()
        {
            foreach (var officer in officers)
            {
                if (!officer.IsPursuing && CanSee(officer)) officer.StartChase();
            }
        }

        // Hiding

        public void Hide(HidingSpot spot)
        {
            WasSeenHiding = false;
            foreach (var officer in officers)
            {
                if (officer.IsPursuing && (CanSee(officer) || officer.SecondsSinceSeen < 0.8f)) WasSeenHiding = true;
            }
            HiddenIn = spot;
        }

        public void LeaveHiding()
        {
            HiddenIn = null;
            WasSeenHiding = false;
        }

        // Consequences

        public bool IsIllegal(ItemKey key) => key.Item != null && key.Item.IsProduct;

        public int CountIllegal() => player.Inventory.Hotbar.CountWhere(IsIllegal);

        public int Confiscate() => player.Inventory.Hotbar.RemoveWhere(IsIllegal);

        public int Charge(int amount)
        {
            int paid = Mathf.Min(amount, player.Wallet.Wallet.Cash);
            player.Wallet.Wallet.TrySpend(paid);
            return paid;
        }

        public void BeginSearch(Officer officer)
        {
            IsBusy = true;
            player.Input.OpenModal(new SearchDialogue(this, officer));
        }

        /// <summary>The officer lets the player go and ignores them for a while.</summary>
        public void EndSearch(Officer officer)
        {
            IsBusy = false;
            Suspicion = 0f;
            trustedUntil = Time.time + GraceSeconds;
            officer.ResumePatrol();
        }

        public void RunFromSearch(Officer officer)
        {
            IsBusy = false;
            officer.StartChase(headStart: 1.4f);
        }

        public void Arrest()
        {
            if (IsBusy) return;
            IsBusy = true;
            player.Input.OpenModal(new ArrestDialogue(this));
        }

        public void EndArrest()
        {
            Motor.Teleport(releasePoint, 90f);
            town.SkipTime(ArrestMinutes);
            foreach (var officer in officers) officer.ResetPatrol();
            IsBusy = false;
            Suspicion = 0f;
            trustedUntil = Time.time + GraceSeconds;
        }
    }
}
