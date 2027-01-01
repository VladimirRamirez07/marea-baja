using MareaBaja.Core;
using UnityEngine;
using UnityEngine.AI;

namespace MareaBaja.Gameplay
{
    /// <summary>A neighbor in the street: follows a daily routine, remembers the player and buys product.</summary>
    [RequireComponent(typeof(NavMeshAgent), typeof(CharacterAnimator))]
    public sealed class Customer : MonoBehaviour, IInteractable
    {
        const double RestockMinutes = 90d;
        const float PersonalSpace = 1.7f;
        const float SpotSpacing = 0.9f;
        const int SpotsPerRow = 5;
        const float WalkSpeed = 1.5f;
        const float FastSpeed = 5f;
        const float RelaxedSpeed = 1f;

        [SerializeField] NeighborProfile profile;
        [SerializeField] ItemDefinition product;
        [SerializeField] TownDirectory town;
        [SerializeField, Tooltip("Keeps people who meet in the same place apart.")] int spotIndex;

        NavMeshAgent agent;
        CharacterAnimator animator;
        Collider bodyCollider;
        Place destination;
        double wantsAt;
        int lastTalkDay;

        public NeighborProfile Profile => profile;
        public ItemDefinition Product => product;
        public TownDirectory Town => town;
        public Relationship Relationship { get; } = new Relationship();
        public Order Order { get; private set; }
        public bool KnowsTaste { get; private set; }
        public bool IsTalking { get; set; }
        public bool IsIndoors { get; private set; }
        public bool IsUnderEffect => animator.IsStoned;

        public static bool IsForSale(ItemKey key) => key.Item != null && key.Item.Kind == ItemKind.Packed;
        public bool WantsToBuy => town.Clock.TotalMinutes >= wantsAt;
        public Vector3 FacePosition => animator.Body.position + Vector3.up * 1.6f;
        public string Whereabouts => IsIndoors ? "En casa" : destination == null ? string.Empty : IsWalking ? $"Va hacia {destination.Label}" : $"En {destination.Label}";
        public string Prompt => Relationship.IsKnown ? $"Hablar con {profile.displayName}" : "Hablar con el desconocido";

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
            destination = town.FindPlace(profile.PlaceAt(town.Clock.Hour));
            if (destination == null) return;
            SetIndoors(false);
            agent.Warp(SpotIn(destination));
            agent.SetDestination(SpotIn(destination));
            transform.rotation = destination.transform.rotation;
            if (destination.IsIndoors) SetIndoors(true);
        }

        void Update()
        {
            FollowRoutine();
            bool playerIsClose = !IsIndoors && Flat(town.Player.position - transform.position).magnitude < PersonalSpace;
            agent.isStopped = IsTalking || playerIsClose;
            agent.speed = animator.IsUnderEffect && animator.Effect == ProductEffect.Fast ? FastSpeed : animator.IsStoned ? RelaxedSpeed : WalkSpeed;
            animator.Speed = agent.velocity.magnitude;

            if (IsTalking || playerIsClose) TurnTo(Flat(town.Player.position - transform.position));
            else if (!IsWalking && destination != null) TurnTo(destination.transform.forward);
        }

        void FollowRoutine()
        {
            var next = town.FindPlace(profile.PlaceAt(town.Clock.Hour));
            if (next != null && next != destination && !IsTalking)
            {
                destination = next;
                SetIndoors(false);
                agent.SetDestination(SpotIn(next));
            }
            if (destination != null && destination.IsIndoors && !IsIndoors && !IsWalking && !IsTalking) SetIndoors(true);
        }

        Vector3 SpotIn(Place place)
        {
            var target = place.IsIndoors ? place.transform.position : place.transform.position + place.transform.right * ((spotIndex % SpotsPerRow - 2) * SpotSpacing) + place.transform.forward * (spotIndex / SpotsPerRow);
            return NavMesh.SamplePosition(target, out var hit, 2f, NavMesh.AllAreas) ? hit.position : place.transform.position;
        }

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
