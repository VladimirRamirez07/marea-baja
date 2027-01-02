using UnityEngine;

namespace MareaBaja.Gameplay
{
    /// <summary>Birds that peck at the ground, fly away when the player gets close and come back later.</summary>
    public sealed class Flock : MonoBehaviour
    {
        const float ScareDistance = 4.2f;
        const float CalmDistance = 11f;
        const float SleepDistance = 70f;
        const float FlightSeconds = 2.6f;
        const float ShortestFlight = 9f;
        const float CircleHeight = 8.5f;
        const float CircleRadius = 11f;
        const float CircleSpeed = 34f;
        const float Folded = 66f;
        static readonly Vector3 FoldedSize = new Vector3(0.36f, 1f, 1.15f);

        sealed class Bird
        {
            public Transform Body, LeftWing, RightWing;
            public Vector3 Ground, Target;
            public float Phase, NextMove, Delay;
        }

        [SerializeField] Transform player;
        [SerializeField, Tooltip("Gulls shout when they leave.")] bool shouts;

        Bird[] birds;
        bool flying;
        float since, air;

        public bool IsFlying => flying;

        public void Configure(Transform scarer, bool areGulls)
        {
            player = scarer;
            shouts = areGulls;
        }

        void Awake()
        {
            birds = new Bird[transform.childCount];
            for (int i = 0; i < birds.Length; i++)
            {
                var body = transform.GetChild(i);
                birds[i] = new Bird
                {
                    Body = body, LeftWing = body.Find("LeftWing"), RightWing = body.Find("RightWing"), Ground = body.position, Target = body.position,
                    Phase = i * 1.37f, NextMove = Random.Range(0.5f, 5f), Delay = i * 0.06f
                };
            }
            since = ShortestFlight;
        }

        void Update()
        {
            float distance = Vector3.Distance(player.position, transform.position);
            if (distance > SleepDistance) return;
            since += Time.deltaTime;
            if (!flying && IsScared()) TakeOff();
            else if (flying && since > ShortestFlight && distance > CalmDistance)
            {
                flying = false;
                since = 0f;
            }
            air = Mathf.MoveTowards(air, flying ? 1f : 0f, Time.deltaTime / FlightSeconds);
            foreach (var bird in birds)
            {
                if (air > 0f) Fly(bird);
                else Peck(bird);
            }
        }

        bool IsScared()
        {
            foreach (var bird in birds)
            {
                if ((bird.Body.position - player.position).sqrMagnitude < ScareDistance * ScareDistance) return true;
            }
            return false;
        }

        void TakeOff()
        {
            flying = true;
            since = 0f;
            if (shouts) TownAudio.PlayAt(Sound.Gull, transform.position + Vector3.up * 2f, 0.8f, 40f);
        }

        void Fly(Bird bird)
        {
            float share = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(air * (1f + bird.Delay * 2f) - bird.Delay));
            float angle = (Time.time * CircleSpeed + bird.Phase * 40f) * Mathf.Deg2Rad;
            float radius = CircleRadius + Mathf.Sin(bird.Phase * 3f) * 3f;
            var circle = transform.position + new Vector3(Mathf.Cos(angle) * radius, CircleHeight + Mathf.Sin(Time.time * 0.8f + bird.Phase) * 1.4f, Mathf.Sin(angle) * radius);
            var next = Vector3.Lerp(bird.Ground, circle, share);
            var step = next - bird.Body.position;
            if (step.sqrMagnitude > 0.000001f) bird.Body.rotation = Quaternion.Slerp(bird.Body.rotation, Quaternion.LookRotation(step.normalized + Vector3.up * 0.0001f), Time.deltaTime * 6f);
            bird.Body.position = next;
            float flap = Mathf.Sin(Time.time * (flying && air < 1f ? 26f : 11f) + bird.Phase) * 48f;
            SetWings(bird, share < 0.01f ? Folded : -flap, share < 0.01f);
            bird.Target = bird.Ground;
        }

        void Peck(Bird bird)
        {
            SetWings(bird, Folded, true);
            bird.NextMove -= Time.deltaTime;
            if (bird.NextMove <= 0f)
            {
                bird.NextMove = Random.Range(1.5f, 6f);
                var side = Random.insideUnitCircle * 0.7f;
                bird.Target = bird.Ground + new Vector3(side.x, 0f, side.y);
            }
            var step = bird.Target - bird.Body.position;
            bool walks = step.sqrMagnitude > 0.0004f;
            bird.Body.position = Vector3.MoveTowards(bird.Body.position, bird.Target, Time.deltaTime * 0.55f);
            float yaw = walks ? Quaternion.LookRotation(step).eulerAngles.y : bird.Body.eulerAngles.y;
            float nod = walks ? Mathf.Abs(Mathf.Sin(Time.time * 16f)) * 8f : Mathf.Max(0f, Mathf.Sin(Time.time * 2.2f + bird.Phase * 5f)) * 42f;
            bird.Body.rotation = Quaternion.RotateTowards(bird.Body.rotation, Quaternion.Euler(nod, yaw, 0f), Time.deltaTime * 300f);
        }

        static void SetWings(Bird bird, float angle, bool isFolded)
        {
            bird.LeftWing.localScale = bird.RightWing.localScale = isFolded ? FoldedSize : Vector3.one;
            bird.LeftWing.localRotation = Quaternion.Euler(0f, 0f, angle);
            bird.RightWing.localRotation = Quaternion.Euler(0f, 0f, -angle);
        }
    }
}
