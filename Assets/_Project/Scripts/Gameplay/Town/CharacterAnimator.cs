using MareaBaja.Core;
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
        Renderer[] renderers;
        MaterialPropertyBlock tint;
        bool tinted;

        static readonly int BaseColor = Shader.PropertyToID("_BaseColor");

        public float Speed { get; set; }
        public bool IsUnderEffect => Time.time < effectEndsAt;
        public ProductEffect Effect { get; private set; }
        public Transform Body => body;

        public void Configure(Transform bodyRoot, Transform legL, Transform legR, Transform armL, Transform armR)
        {
            body = bodyRoot;
            leftLeg = legL;
            rightLeg = legR;
            leftArm = armL;
            rightArm = armR;
        }

        public void StartEffect(ProductEffect effect)
        {
            ClearColors();
            Effect = effect;
            effectEndsAt = Time.time + EffectSeconds;
        }

        void CycleColors()
        {
            tint ??= new MaterialPropertyBlock();
            renderers ??= body.GetComponentsInChildren<Renderer>(true);
            for (int i = 0; i < renderers.Length; i++)
            {
                tint.SetColor(BaseColor, Color.HSVToRGB(Mathf.Repeat(Time.time * 0.6f + i * 0.04f, 1f), 0.65f, 0.95f));
                renderers[i].SetPropertyBlock(tint);
            }
            tinted = true;
        }

        void ClearColors()
        {
            if (!tinted) return;
            foreach (var part in renderers) part.SetPropertyBlock(null);
            tinted = false;
        }

        void Update()
        {
            float left = Mathf.Max(0f, effectEndsAt - Time.time);
            float strength = Mathf.Clamp01(Mathf.Min(left, EffectSeconds - left));
            float lift = Effect == ProductEffect.Float ? strength : 0f;
            if (Effect == ProductEffect.Colors && left > 0f) CycleColors();
            else ClearColors();
            float shake = Effect == ProductEffect.Fast ? strength : 0f;
            walk = Mathf.MoveTowards(walk, Mathf.Clamp01(Speed / 1.4f), 4f * Time.deltaTime);
            phase += Speed * 4.6f * Time.deltaTime;

            float swing = Mathf.Sin(phase) * 32f * walk;
            leftLeg.localRotation = Quaternion.Euler(swing, 0f, 0f);
            rightLeg.localRotation = Quaternion.Euler(-swing, 0f, 0f);
            leftArm.localRotation = Quaternion.Euler(-swing * 0.8f - lift * 30f, 0f, -lift * 55f);
            rightArm.localRotation = Quaternion.Euler(swing * 0.8f - lift * 30f, 0f, lift * 55f);

            float step = Mathf.Abs(Mathf.Cos(phase)) * 0.035f * walk;
            body.localPosition = Vector3.up * (step + lift * (0.55f + Mathf.Sin(Time.time * 2.5f) * 0.12f));
            body.localRotation = Quaternion.Euler(Mathf.Sin(Time.time * 1.7f) * 9f * lift, Mathf.Sin(Time.time * 55f) * 7f * shake, Mathf.Cos(Time.time * 1.3f) * 9f * lift);
            body.localScale = new Vector3(1f, 1f + Mathf.Sin(Time.time * 2.2f + transform.position.x) * 0.012f, 1f);
        }
    }
}
