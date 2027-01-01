using System;
using UnityEngine;
using UnityEngine.AI;

namespace MareaBaja.Gameplay
{
    /// <summary>An employee who walks to the customer, hands over the bag and comes back to the corner.</summary>
    [RequireComponent(typeof(NavMeshAgent), typeof(CharacterAnimator))]
    public sealed class StreetDealer : MonoBehaviour
    {
        const float Speed = 2.5f;
        const float TalkDistance = 1.5f;
        const float NoticeDistance = 4f;
        const float HandSeconds = 2.4f;
        const float Patience = 75f;

        static readonly string[] Lines = { "Aquí está lo tuyo.", "Fresquito, recién empacado.", "Cortesía de la casa. Bueno, no.", "Teo manda saludos." };

        NavMeshAgent agent;
        CharacterAnimator animator;
        Vector3 corner;
        Quaternion watch;
        Customer buyer;
        Action<bool> finished;
        float giveUpAt, pathAt, handedAt;

        public bool IsBusy => buyer != null;

        void Awake()
        {
            agent = GetComponent<NavMeshAgent>();
            animator = GetComponent<CharacterAnimator>();
            corner = transform.position;
            watch = transform.rotation;
            agent.speed = Speed;
            Streets.Use(agent, calm: true);
        }

        /// <summary>Tells at the end if the sale was made.</summary>
        public void Deliver(Customer customer, Action<bool> onFinished)
        {
            buyer = customer;
            finished = onFinished;
            giveUpAt = Time.time + Patience;
            handedAt = 0f;
            pathAt = 0f;
        }

        void Update()
        {
            animator.Speed = agent.velocity.magnitude;
            if (buyer != null) Visit();
            else if (!agent.pathPending && agent.remainingDistance < 0.3f) transform.rotation = Quaternion.RotateTowards(transform.rotation, watch, 200f * Time.deltaTime);
        }

        void Visit()
        {
            if (handedAt > 0f)
            {
                Face(buyer.transform.position);
                if (Time.time >= handedAt) Finish(true);
                return;
            }
            if (buyer.IsIndoors || buyer.IsTalking || Time.time > giveUpAt)
            {
                Finish(false);
                return;
            }
            float distance = Vector3.Distance(transform.position, buyer.transform.position);
            if (distance < NoticeDistance) buyer.Life.Attend(transform, 1f);
            if (distance < TalkDistance)
            {
                agent.ResetPath();
                buyer.Life.Attend(transform, HandSeconds + 0.5f);
                animator.Take();
                animator.Say(Lines[UnityEngine.Random.Range(0, Lines.Length)]);
                handedAt = Time.time + HandSeconds;
                return;
            }
            if (Time.time < pathAt) return;
            pathAt = Time.time + 0.5f;
            agent.SetDestination(buyer.transform.position);
        }

        void Finish(bool sold)
        {
            buyer = null;
            agent.SetDestination(corner);
            var report = finished;
            finished = null;
            report?.Invoke(sold);
        }

        void Face(Vector3 target)
        {
            var direction = target - transform.position;
            direction.y = 0f;
            if (direction.sqrMagnitude > 0.01f) transform.rotation = Quaternion.RotateTowards(transform.rotation, Quaternion.LookRotation(direction), 300f * Time.deltaTime);
        }
    }
}
