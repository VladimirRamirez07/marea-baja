using MareaBaja.Core;
using UnityEngine;
using UnityEngine.AI;

namespace MareaBaja.Gameplay
{
    /// <summary>Walks the pier at night. Whoever gets seen is thrown out.</summary>
    [RequireComponent(typeof(NavMeshAgent), typeof(CharacterAnimator))]
    public sealed class GangGuard : MonoBehaviour
    {
        const float Range = 9f;
        const float HalfAngle = 48f;
        const float NoticeSeconds = 0.55f;

        [SerializeField] StoryDirector story;
        [SerializeField] PlayerMotor player;
        [SerializeField] Vector3[] route;
        [SerializeField] LayerMask blockers = ~0;

        NavMeshAgent agent;
        CharacterAnimator animator;
        Collider bodyCollider;
        int nextPoint;
        float waitUntil;
        float noticing;
        bool present = true;

        public void Configure(StoryDirector director, PlayerMotor motor, Vector3[] points, LayerMask mask)
        {
            story = director;
            player = motor;
            route = points;
            blockers = mask;
        }

        void Awake()
        {
            agent = GetComponent<NavMeshAgent>();
            animator = GetComponent<CharacterAnimator>();
            bodyCollider = GetComponent<Collider>();
        }

        void Update()
        {
            if (present != story.GuardsAreOut) SetPresent(story.GuardsAreOut);
            if (!present) return;

            noticing = CanSeePlayer() ? noticing + Time.deltaTime : Mathf.Max(0f, noticing - Time.deltaTime);
            if (noticing >= NoticeSeconds)
            {
                noticing = 0f;
                story.CaughtOnPier();
            }
            Walk();
            animator.Speed = agent.velocity.magnitude;
        }

        public bool CanSeePlayer()
        {
            if (player.transform.position.z < 50f) return false;
            var offset = player.transform.position - transform.position;
            offset.y = 0f;
            float range = player.IsCrouching ? Range * 0.6f : Range;
            bool veryClose = offset.magnitude < (player.IsCrouching ? 0.9f : 2.2f);
            if (!veryClose && (offset.magnitude > range || Vector3.Angle(transform.forward, offset) > HalfAngle)) return false;
            return !Physics.Linecast(transform.position + Vector3.up * 1.6f, player.transform.position + Vector3.up * (player.Height - 0.15f), blockers, QueryTriggerInteraction.Ignore);
        }

        void Walk()
        {
            if (Time.time < waitUntil || agent.pathPending || agent.remainingDistance > 0.4f) return;
            nextPoint = (nextPoint + 1) % route.Length;
            waitUntil = Time.time + 1.5f;
            agent.SetDestination(route[nextPoint]);
        }

        void SetPresent(bool value)
        {
            present = value;
            animator.Body.gameObject.SetActive(value);
            bodyCollider.enabled = value;
            if (!value) return;
            nextPoint = 0;
            agent.Warp(route[0]);
            agent.SetDestination(route[1]);
        }
    }
}
