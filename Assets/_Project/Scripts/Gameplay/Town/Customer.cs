using MareaBaja.Core;
using UnityEngine;
using UnityEngine.AI;

namespace MareaBaja.Gameplay
{
    /// <summary>A neighbor in the street: follows a daily routine, remembers the player and buys product.</summary>
    [RequireComponent(typeof(NavMeshAgent), typeof(CharacterAnimator), typeof(StreetLife))]
    public sealed class Customer : MonoBehaviour, IInteractable
    {
        const double RestockMinutes = 90d;
        const float PersonalSpace = 1.7f;
        const float WalkSpeed = 1.5f;
        const float RainSpeed = 2f;
        const float FleeSpeed = 4.8f;
        const float StuckSeconds = 2.5f;
        const float FastSpeed = 5f;
        const float RelaxedSpeed = 1f;

        [SerializeField] NeighborProfile profile;
        [SerializeField] ItemDefinition product;
        [SerializeField] TownDirectory town;
        [SerializeField, Tooltip("Makes everybody a little different.")] int spotIndex;

        NavMeshAgent agent;
        CharacterAnimator animator;
        Collider bodyCollider;
        Place destination;
        bool isVisiting;
        float turn;
        float stuckFor;
        double wantsAt;
        int lastTalkDay;

        public NeighborProfile Profile => profile;
        public ItemDefinition Product => product;
        public TownDirectory Town => town;
        public Relationship Relationship { get; } = new Relationship();
        public Order Order { get; private set; }
        public bool KnowsTaste { get; private set; }
        public bool IsTalking { get; set; }
        public StreetLife Life { get; private set; }

        /// <summary>Standing in the place of the routine, or close to it.</summary>
        public bool IsAtPlace => destination != null && !destination.IsIndoors && !IsWalking && !IsFarVisit;

        /// <summary>Where this person stands in the current place.</summary>
        public Vector3 Spot { get; private set; }

        public bool IsIndoors { get; private set; }
        public bool IsUnderEffect => animator.IsStoned;

        public static bool IsForSale(ItemKey key) => key.Item != null && key.Item.Kind == ItemKind.Packed;
        public bool WantsToBuy => town.Clock.TotalMinutes >= wantsAt;
        public Vector3 FacePosition => animator.Body.position + Vector3.up * 1.6f;
        public string Whereabouts => IsIndoors ? Words.Of("En casa") : destination == null ? string.Empty : IsWalking ? Words.Say($"Va hacia {destination.Label}") : Words.Say($"En {destination.Label}");
        public string Prompt => Relationship.IsKnown ? Words.Say($"Hablar con {profile.displayName}") : Words.Of("Hablar con el desconocido");

        bool IsWalking => agent.isOnNavMesh && (agent.pathPending || agent.remainingDistance > agent.stoppingDistance + 0.3f);

        public void Configure(NeighborProfile neighborProfile, ItemDefinition wanted, TownDirectory directory, int spot)
        {
            profile = neighborProfile;
            product = wanted;
            town = directory;
            spotIndex = spot;
        }

        void Awake()
        {
            agent = GetComponent<NavMeshAgent>();
            animator = GetComponent<CharacterAnimator>();
            bodyCollider = GetComponent<Collider>();
            Life = GetComponent<StreetLife>();
            agent.avoidancePriority = 35 + spotIndex * 3;
            if (profile.knownFromStart) Relationship.Meet();
        }

        void Start() => CatchUpWithRoutine();

        public bool CanInteract(Interactor interactor) => !IsIndoors;

        /// <summary>The town where this neighbor sleeps.</summary>
        public TownArea HomeTown => TownMap.At(town.FindPlace(profile.PlaceAt(0f)).transform.position);

        public void Speak(string line) => animator.Speak(line);

        public void Interact(Interactor interactor)
        {
            animator.Wave();
            interactor.Input.OpenModal(new Conversation(this, interactor));
        }

        public SavedNeighbor Capture() => new SavedNeighbor
        {
            name = profile.displayName, known = Relationship.IsKnown, trust = Relationship.Trust, knowsTaste = KnowsTaste, wantsAt = wantsAt, lastTalkDay = lastTalkDay
        };

        public void Restore(SavedNeighbor saved, Order order)
        {
            Relationship.Restore(saved.known, saved.trust);
            KnowsTaste = saved.knowsTaste;
            wantsAt = saved.wantsAt;
            lastTalkDay = saved.lastTalkDay;
            Order = order;
        }

        // Business

        public int OfferFor(ItemKey key) => Pricing.Offer(profile.basePrice, key, profile.likedAdditive,
            Relationship.PriceFactor * (town.IsCurfew ? LawRules.NightPriceBonus : 1f) * (town.IsRaining ? WeatherRules.PriceBonus : 1f));

        /// <summary>Sells one bag and returns what the neighbor pays.</summary>
        public int Buy(ItemKey sold)
        {
            int price = OfferFor(sold);
            Relationship.Change(Relationship.TrustFromSale(sold, profile.likedAdditive));
            wantsAt = town.Clock.TotalMinutes + RestockMinutes;
            KnowsTaste = true;
            animator.StartEffect(sold.Item.Effect);
            return price;
        }

        /// <summary>Somebody who works for the player sold them a bag.</summary>
        public void EnjoyFrom(ItemDefinition bought)
        {
            if (!IsIndoors && !IsTalking) animator.StartEffect(bought.Effect);
        }

        /// <summary>A stranger tries a free bag. They only become a contact if it is decent.</summary>
        public bool TrySample(ItemKey sample)
        {
            animator.StartEffect(sample.Item.Effect);
            if (sample.Quality == Quality.Low) return false;
            Relationship.Meet();
            return true;
        }

        public void PlaceOrder(Order order) => Order = order;

        public int CompleteOrder()
        {
            int reward = Order.Reward;
            var effect = Order.Product.Effect;
            Order = null;
            KnowsTaste = true;
            Relationship.Change(Core.Order.TrustOnTime);
            animator.StartEffect(effect);
            return reward;
        }

        public void MissOrder()
        {
            Order = null;
            Relationship.Change(Core.Order.TrustMissed);
        }

        /// <summary>Talking once a day builds a little trust.</summary>
        public bool RegisterChat()
        {
            if (lastTalkDay == town.Clock.Day) return false;
            lastTalkDay = town.Clock.Day;
            Relationship.Change(2);
            return true;
        }

        /// <summary>A neighbor who trusts the player introduces a friend. Returns who, or null.</summary>
        public Customer IntroduceFriend()
        {
            if (profile.introduces == null || Relationship.Trust < Relationship.TrustToIntroduce) return null;
            var friend = town.Find(profile.introduces);
            if (friend == null || friend.Relationship.IsKnown) return null;
            friend.Relationship.Meet();
            return friend;
        }

        /// <summary>Steps outside to answer the door. The routine sends them back in after the talk.</summary>
        public void AnswerDoor() => SetIndoors(false);

        // Routine

        public void CatchUpWithRoutine()
        {
            var place = PlaceNow;
            if (place == null) return;
            SetIndoors(false);
            Life.StartOver();
            Head(place);
            agent.Warp(Spot);
            Streets.Go(agent, Spot, calm: !Life.IsRunning);
            transform.rotation = Quaternion.Euler(0f, turn, 0f) * destination.transform.rotation;
            if (destination.IsIndoors) SetIndoors(true);
        }

        void Update()
        {
            Life.Think();
            FollowRoutine();
            bool runs = Life.IsRunning;
            bool playerIsClose = !IsIndoors && !runs && Flat(town.Player.position - transform.position).magnitude < PersonalSpace;
            bool stays = IsTalking || playerIsClose || Life.IsStanding;
            agent.isStopped = stays;
            agent.speed = runs ? FleeSpeed : animator.IsUnderEffect && animator.Effect == ProductEffect.Fast ? FastSpeed : animator.IsStoned ? RelaxedSpeed : town.IsRaining ? RainSpeed : WalkSpeed;
            animator.Speed = agent.velocity.magnitude;

            GetUnstuck(stays);

            var facing = Life.Facing;
            animator.Gaze = facing.HasValue ? facing.Value + Vector3.up * 1.6f : (Vector3?)null;
            if (facing.HasValue && !IsTalking) TurnTo(Flat(facing.Value - transform.position));
            else if (IsTalking || playerIsClose) TurnTo(Flat(town.Player.position - transform.position));
            else if (!IsWalking && destination != null) TurnTo(Quaternion.Euler(0f, turn, 0f) * destination.transform.forward);
        }

        /// <summary>Goes somewhere for a while, until the next stop of the routine.</summary>
        public void Visit(Vector3 point)
        {
            isVisiting = true;
            Streets.Go(agent, point, calm: !Life.IsRunning);
        }

        public void ReturnToRoutine()
        {
            isVisiting = false;
            if (destination != null) Streets.Go(agent, Spot, calm: !Life.IsRunning);
        }

        public void TurnABit(float degrees) => turn += degrees;

        bool IsFarVisit => isVisiting && Flat(transform.position - Spot).sqrMagnitude > 36f;

        /// <summary>Two people who block each other try another way.</summary>
        void GetUnstuck(bool stays)
        {
            stuckFor = !stays && !IsIndoors && IsWalking && agent.velocity.sqrMagnitude < 0.02f ? stuckFor + Time.deltaTime : 0f;
            if (stuckFor < StuckSeconds) return;
            stuckFor = 0f;
            agent.avoidancePriority = Random.Range(20, 80);
            var target = agent.destination;
            agent.ResetPath();
            Streets.Go(agent, target, calm: !Life.IsRunning);
        }

        void FollowRoutine()
        {
            var next = PlaceNow;
            if (next != null && next != destination && !IsTalking)
            {
                Head(next);
                Life.LeaveShelter();
                SetIndoors(false);
                Streets.Go(agent, Spot, calm: !Life.IsRunning);
            }
            if (destination != null && destination.IsIndoors && !IsIndoors && !IsWalking && !IsTalking && !isVisiting) SetIndoors(true);
        }

        /// <summary>Leaves the old place and gets a spot of its own in the next one.</summary>
        void Head(Place next)
        {
            if (destination != null && destination != next) destination.Leave(this);
            destination = next;
            isVisiting = false;
            Spot = next.Take(this);
            turn = Random.Range(-100f, 100f);
        }

        /// <summary>Goes to another spot of the same place.</summary>
        public void ChangeSpot()
        {
            Head(destination);
            Streets.Go(agent, Spot, calm: true);
        }

        Place PlaceNow => town.FindPlace(profile.PlaceAt(town.Clock.Hour + Earliness));

        /// <summary>Not everybody looks at the same clock.</summary>
        float Earliness => spotIndex * 7 % 10 * 0.06f;

        void SetIndoors(bool value)
        {
            IsIndoors = value;
            bodyCollider.enabled = !value;
            animator.Body.gameObject.SetActive(!value);
        }

        void TurnTo(Vector3 direction)
        {
            if (direction.sqrMagnitude < 0.001f) return;
            transform.rotation = Quaternion.RotateTowards(transform.rotation, Quaternion.LookRotation(direction), 300f * Time.deltaTime);
        }

        static Vector3 Flat(Vector3 value) => new Vector3(value.x, 0f, value.z);
    }
}
