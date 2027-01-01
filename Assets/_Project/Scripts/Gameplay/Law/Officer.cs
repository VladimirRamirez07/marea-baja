using MareaBaja.Core;
using UnityEngine;
using UnityEngine.AI;

namespace MareaBaja.Gameplay
{
    public enum OfficerState
    {
        OffDuty,
        Patrol,
        Watching,
        Approaching,
        Chasing,
        Searching,
        Questioning
    }

    /// <summary>A police officer on foot: patrols, gets suspicious, stops the player, chases and searches.</summary>
    [RequireComponent(typeof(NavMeshAgent), typeof(CharacterAnimator))]
    public sealed class Officer : MonoBehaviour, IInteractable
    {
        const float WalkSpeed = 1.6f;
        const float ApproachSpeed = 2.9f;
        const float ChaseSpeed = 5.5f;
        const float TalkDistance = 1.9f;
        const float CatchDistance = 1.5f;
        const float SearchRadius = 7f;
        const float WideSearchRadius = 15f;
        const float LegSeconds = 6f;
        const float GiveUpChaseSeconds = 8f;

        [SerializeField] string displayName = "Oficial";
        [SerializeField] LawSystem law;
        [SerializeField] Vector3[] route;
        [SerializeField, Tooltip("Only works during the curfew.")] bool nightShift;
        [SerializeField] bool isSergeant;
        [SerializeField] GameObject marker;
        [SerializeField] Renderer[] markerParts;

        static readonly Color Warning = new Color(1f, 0.80f, 0.25f);
        static readonly Color Danger = new Color(1f, 0.28f, 0.20f);
        static readonly int BaseColor = Shader.PropertyToID("_BaseColor");

        NavMeshAgent agent;
        CharacterAnimator animator;
        Collider bodyCollider;
        MaterialPropertyBlock markerColor;
        Vector3 lastKnown;
        float lastSeenAt = float.NegativeInfinity;
        float waitUntil;
        float legEndsAt;
        float fleeingFor;
        float pausesUntil;
        int nextPoint;
        bool talking;

        public OfficerState State { get; private set; } = OfficerState.Patrol;
        public string DisplayName => Words.Of(displayName);
        public bool IsSergeant => isSergeant;
        public string Prompt => Words.Say($"Hablar con {DisplayName}");
        public bool IsOnDuty => State != OfficerState.OffDuty;
        public bool IsPursuing => State == OfficerState.Approaching || State == OfficerState.Chasing || State == OfficerState.Searching;
        public Vector3 EyePosition => transform.position + Vector3.up * 1.6f;
        public float SecondsSinceSeen => Time.time - lastSeenAt;

        public void Configure(string officerName, LawSystem system, Vector3[] patrolRoute, bool worksAtNightOnly, bool sergeant, GameObject alert, Renderer[] alertParts)
        {
            displayName = officerName;
            law = system;
            route = patrolRoute;
            nightShift = worksAtNightOnly;
            isSergeant = sergeant;
            marker = alert;
            markerParts = alertParts;
        }

        void Awake()
        {
            agent = GetComponent<NavMeshAgent>();
            animator = GetComponent<CharacterAnimator>();
            agent.avoidancePriority = 20;
            bodyCollider = GetComponent<Collider>();
            markerColor = new MaterialPropertyBlock();
        }

        void Start() => ResetPatrol();

        void Update()
        {
            UpdateShift();
            if (State == OfficerState.OffDuty) return;

            bool sees = law.CanSee(this);
            if (sees)
            {
                lastSeenAt = Time.time;
                lastKnown = law.Motor.transform.position;
            }

            if (law.IsBusy && State != OfficerState.Questioning) Stop();
            else Act(sees);

            animator.Speed = agent.velocity.magnitude;
            UpdateMarker();
        }

        void Act(bool sees)
        {
            switch (State)
            {
                case OfficerState.Patrol: Patrol(sees); break;
                case OfficerState.Watching: Watch(); break;
                case OfficerState.Approaching: Approach(sees); break;
                case OfficerState.Chasing: Chase(sees); break;
                case OfficerState.Searching: Search(sees); break;
                case OfficerState.Questioning:
                    Stop();
                    TurnTo(law.Motor.transform.position);
                    break;
            }
        }

        public bool CanInteract(Interactor interactor) => State == OfficerState.Patrol;

        public void Interact(Interactor interactor)
        {
            talking = true;
            var talk = new SimpleDialogue(DisplayName, interactor.Input, () => EyePosition, () => talking = false);
            interactor.Story.TalkToOfficer(talk, this);
            interactor.Input.OpenModal(talk);
        }

        // Orders

        public void StartChase(float headStart = 0f)
        {
            if (State == OfficerState.OffDuty) return;
            State = OfficerState.Chasing;
            lastKnown = law.Motor.transform.position;
            lastSeenAt = Time.time;
            waitUntil = Time.time + headStart;
            law.Player.Messages.Post(Words.Say($"{DisplayName}: ¡Alto ahí!"));
        }

        public void ResumePatrol()
        {
            if (State == OfficerState.OffDuty) return;
            State = OfficerState.Patrol;
            MoveTo(route[nextPoint], WalkSpeed);
        }

        /// <summary>Nobody found the player in time.</summary>
        public void LoseTrail()
        {
            if (IsPursuing || State == OfficerState.Watching) ResumePatrol();
        }

        public void ResetPatrol()
        {
            SetOnDuty(ShouldWork());
            if (!ShouldWork()) return;
            agent.Warp(route[0]);
            nextPoint = 1 % route.Length;
            lastSeenAt = float.NegativeInfinity;
            ResumePatrol();
        }

        // States

        void Patrol(bool sees)
        {
            if (sees && law.Suspicion >= 50f)
            {
                State = OfficerState.Watching;
                animator.Gaze = null;
                return;
            }
            if (talking)
            {
                Stop();
                TurnTo(law.Motor.transform.position);
                return;
            }
            if (HasArrived() && Time.time >= pausesUntil)
            {
                nextPoint = (nextPoint + 1) % route.Length;
                pausesUntil = Time.time + Random.Range(1.5f, 4.5f);
            }
            if (Time.time < pausesUntil)
            {
                // At every corner the officer stops and looks to both sides.
                Stop();
                animator.Gaze = EyePosition + Quaternion.Euler(0f, Mathf.Sin(Time.time * 1.6f) * 65f, 0f) * transform.forward * 5f;
                return;
            }
            animator.Gaze = null;
            MoveTo(route[nextPoint], WalkSpeed);
        }

        void Watch()
        {
            Stop();
            TurnTo(lastKnown);
            if (law.Suspicion >= LawSystem.MaxSuspicion)
            {
                State = OfficerState.Approaching;
                fleeingFor = 0f;
                law.Player.Messages.Post(Words.Say($"{DisplayName}: Un momento, joven. Registro."));
            }
            else if (law.Suspicion < 20f)
            {
                ResumePatrol();
            }
        }

        void Approach(bool sees)
        {
            MoveTo(lastKnown, ApproachSpeed);
            float distance = FlatDistance(law.Motor.transform.position);
            if (sees && distance < TalkDistance)
            {
                State = OfficerState.Questioning;
                law.BeginSearch(this);
                return;
            }

            fleeingFor = law.Motor.IsSprinting && distance > 3f ? fleeingFor + Time.deltaTime : 0f;
            if (fleeingFor > 0.7f) StartChase();
            else if (SecondsSinceSeen > 2.5f) StartSearch();
        }

        void Chase(bool sees)
        {
            if (Time.time < waitUntil)
            {
                Stop();
                return;
            }

            // For a moment after losing sight, the officer still guesses where the player went.
            if (!sees && SecondsSinceSeen < 1f && law.HiddenIn == null) lastKnown = law.Motor.transform.position;
            MoveTo(lastKnown, ChaseSpeed);

            if (law.WasSeenHiding)
            {
                if (FlatDistance(law.Motor.transform.position) < 2.6f || HasArrived()) law.Arrest();
                return;
            }
            if (sees && FlatDistance(law.Motor.transform.position) < CatchDistance) law.Arrest();
            else if (!sees && SecondsSinceSeen > 1f && (HasArrived() || SecondsSinceSeen > GiveUpChaseSeconds)) StartSearch();
        }

        void StartSearch()
        {
            State = OfficerState.Searching;
            legEndsAt = Time.time + LegSeconds;
            waitUntil = Time.time + 1f;
        }

        void Search(bool sees)
        {
            if (sees)
            {
                StartChase();
                return;
            }
            // A place that cannot be reached, like a locked room, does not stop the search.
            if (Time.time < waitUntil || (!HasArrived() && Time.time < legEndsAt)) return;

            waitUntil = Time.time + 1.2f;
            legEndsAt = Time.time + LegSeconds;
            var random = Random.insideUnitCircle * Mathf.Lerp(WideSearchRadius, SearchRadius, law.EscapeLeft / LawRules.EscapeSeconds);
            if (NavMesh.SamplePosition(lastKnown + new Vector3(random.x, 0f, random.y), out var hit, 2f, NavMesh.AllAreas)) MoveTo(hit.position, ApproachSpeed);
        }

        // Shift

        bool ShouldWork() => !nightShift || law.Town.IsCurfew;

        void UpdateShift()
        {
            bool shouldWork = ShouldWork();
            if (shouldWork == IsOnDuty || (!shouldWork && (IsPursuing || State == OfficerState.Questioning))) return;
            if (shouldWork) ResetPatrol();
            else SetOnDuty(false);
        }

        void SetOnDuty(bool value)
        {
            State = value ? OfficerState.Patrol : OfficerState.OffDuty;
            animator.Body.gameObject.SetActive(value);
            bodyCollider.enabled = value;
            marker.SetActive(false);
            if (!value) Stop();
        }

        // Helpers

        void UpdateMarker()
        {
            bool visible = State == OfficerState.Watching || IsPursuing;
            if (marker.activeSelf != visible) marker.SetActive(visible);
            if (!visible) return;
            marker.transform.rotation = Quaternion.LookRotation(Flat(transform.position - law.Motor.transform.position));
            markerColor.SetColor(BaseColor, State == OfficerState.Chasing ? Danger : Warning);
            foreach (var part in markerParts) part.SetPropertyBlock(markerColor);
        }

        void MoveTo(Vector3 target, float speed)
        {
            agent.isStopped = false;
            agent.speed = speed;
            agent.acceleration = speed * 4f;
            Streets.Go(agent, target, calm: speed <= WalkSpeed);
        }

        void Stop() => agent.isStopped = true;

        bool HasArrived() => !agent.pathPending && agent.remainingDistance <= agent.stoppingDistance + 0.5f;

        float FlatDistance(Vector3 point) => Flat(point - transform.position).magnitude;

        void TurnTo(Vector3 point)
        {
            var direction = Flat(point - transform.position);
            if (direction.sqrMagnitude < 0.01f) return;
            transform.rotation = Quaternion.RotateTowards(transform.rotation, Quaternion.LookRotation(direction), 360f * Time.deltaTime);
        }

        static Vector3 Flat(Vector3 value) => new Vector3(value.x, 0f, value.z);
    }
}
