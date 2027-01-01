using UnityEngine;

namespace MareaBaja.Gameplay
{
    /// <summary>Procedural movement of a blocky character: walking, breathing and the floating effect.</summary>
    public sealed class CharacterAnimator : MonoBehaviour
    {
        const float EffectSeconds = 9f;

        [SerializeField] Transform body;
        [SerializeField] Transform leftLeg;
        [SerializeField] Transform rightLeg;
        [SerializeField] Transform leftArm;
        [SerializeField] Transform rightArm;

        float phase;
        float effectEndsAt;
        float walk;

        public float Speed { get; set; }
        public bool IsFloating => Time.time < effectEndsAt;
        public Transform Body => body;

        public void Configure(Transform bodyRoot, Transform legL, Transform legR, Transform armL, Transform armR)
        {
            body = bodyRoot;
            leftLeg = legL;
            rightLeg = legR;
            leftArm = armL;
            rightArm = armR;
        }

        public void StartFloating() => effectEndsAt = Time.time + EffectSeconds;

        void Update()
        {
            float left = Mathf.Max(0f, effectEndsAt - Time.time);
            float lift = Mathf.Clamp01(Mathf.Min(left, EffectSeconds - left));
            walk = Mathf.MoveTowards(walk, Mathf.Clamp01(Speed / 1.4f), 4f * Time.deltaTime);
            phase += Speed * 4.6f * Time.deltaTime;

            float swing = Mathf.Sin(phase) * 32f * walk;
            leftLeg.localRotation = Quaternion.Euler(swing, 0f, 0f);
            rightLeg.localRotation = Quaternion.Euler(-swing, 0f, 0f);
            leftArm.localRotation = Quaternion.Euler(-swing * 0.8f - lift * 30f, 0f, -lift * 55f);
            rightArm.localRotation = Quaternion.Euler(swing * 0.8f - lift * 30f, 0f, lift * 55f);

            float step = Mathf.Abs(Mathf.Cos(phase)) * 0.035f * walk;
            body.localPosition = Vector3.up * (step + lift * (0.55f + Mathf.Sin(Time.time * 2.5f) * 0.12f));
            body.localRotation = Quaternion.Euler(Mathf.Sin(Time.time * 1.7f) * 9f * lift, 0f, Mathf.Cos(Time.time * 1.3f) * 9f * lift);
            body.localScale = new Vector3(1f, 1f + Mathf.Sin(Time.time * 2.2f + transform.position.x) * 0.012f, 1f);
        }
    }
}
