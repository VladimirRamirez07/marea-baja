using MareaBaja.Core;
using UnityEngine;

namespace MareaBaja.Gameplay
{
    /// <summary>Plays the animations of a person and the strange effects of the products.</summary>
    public sealed class CharacterAnimator : MonoBehaviour
    {
        const float EffectSeconds = 9f;
        const float StonedSeconds = 45f;
        const float SmokeDelay = 1.1f;
        const float FastPlayback = 1.9f;

        static readonly int SpeedValue = Animator.StringToHash("Speed");
        static readonly int WaveTrigger = Animator.StringToHash("Wave");
        static readonly int TakeTrigger = Animator.StringToHash("Take");
        static readonly int OffsetValue = Animator.StringToHash("Offset");
        static readonly int BaseColor = Shader.PropertyToID("_BaseColor");

        [SerializeField] Transform body;
        [SerializeField] Animator animator;
        [SerializeField, Tooltip("Moves while the person talks.")] Transform mouth;
        [SerializeField, Tooltip("Red eyes, shown after smoking.")] GameObject redEyes;

        float effectEndsAt;
        float stonedUntil;
        float smokeAt = float.PositiveInfinity;
        float speaksUntil;
        Vector3 mouthSize;
        Renderer[] renderers;
        MaterialPropertyBlock tint;
        bool tinted;
        float walked;
        Light halo;

        public float Speed { get; set; }
        public bool IsUnderEffect => Time.time < effectEndsAt;

        /// <summary>Red eyes and a slow step. It lasts longer than the strange effects.</summary>
        public bool IsStoned => Time.time < stonedUntil;
        public ProductEffect Effect { get; private set; }
        public Transform Body => body;

        public void Configure(Transform bodyRoot, Animator modelAnimator, Transform modelMouth = null, GameObject eyes = null)
        {
            body = bodyRoot;
            animator = modelAnimator;
            mouth = modelMouth;
            redEyes = eyes;
        }

        void Awake()
        {
            if (mouth != null) mouthSize = mouth.localScale;
        }

        void Start() => ApplyOffset();

        /// <summary>Moves the mouth for as long as it takes to say the line.</summary>
        public void Speak(string line) => speaksUntil = Time.time + Mathf.Clamp(line.Length * 0.055f, 0.6f, 5f);

        void MoveMouth()
        {
            if (mouth == null) return;
            float open = Time.time < speaksUntil ? Mathf.Abs(Mathf.Sin(Time.time * 13f)) * (0.6f + 0.4f * Mathf.Sin(Time.time * 5.3f)) : 0f;
            mouth.localScale = Vector3.Scale(mouthSize, new Vector3(1f - 0.25f * open, 1f + 2.6f * open, 1f));
        }

        /// <summary>People who stand together should not breathe at the same time.</summary>
        void ApplyOffset()
        {
            if (animator.isActiveAndEnabled) animator.SetFloat(OffsetValue, Mathf.Repeat(transform.position.x * 0.37f + name.Length * 0.21f, 1f));
        }

        public void Wave() => Trigger(WaveTrigger);

        public void Take() => Trigger(TakeTrigger);

        void Trigger(int trigger)
        {
            if (animator.isActiveAndEnabled) animator.SetTrigger(trigger);
        }

        public void StartEffect(ProductEffect effect)
        {
            ClearColors();
            Effect = effect;
            effectEndsAt = effect == ProductEffect.Relax ? 0f : Time.time + EffectSeconds;
            stonedUntil = Time.time + StonedSeconds;
            smokeAt = Time.time + SmokeDelay;
            if (effect != ProductEffect.Relax) TownAudio.PlayAt(Sound.Effect, transform.position, 0.5f, 20f);
            Take();
        }

        /// <summary>The whole person shines like a moon herb.</summary>
        void Shine(float strength)
        {
            if (halo == null)
            {
                halo = new GameObject("Halo").AddComponent<Light>();
                halo.transform.SetParent(body, false);
                halo.transform.localPosition = new Vector3(0f, 1.1f, 0.5f);
                halo.color = new Color(0.35f, 1f, 0.72f);
                halo.range = 4.5f;
            }
            halo.enabled = strength > 0.01f;
            if (!halo.enabled) return;
            float pulse = 0.8f + 0.2f * Mathf.Sin(Time.time * 4f);
            halo.intensity = 7f * strength * pulse;
            Tint(_ => Color.Lerp(new Color(0.35f, 0.75f, 0.55f), new Color(0.62f, 1f, 0.82f), pulse));
        }

        void Tint(System.Func<int, Color> colorOf)
        {
            tint ??= new MaterialPropertyBlock();
            renderers ??= body.GetComponentsInChildren<SkinnedMeshRenderer>(true);
            for (int i = 0; i < renderers.Length; i++)
            {
                tint.SetColor(BaseColor, colorOf(i));
                renderers[i].SetPropertyBlock(tint);
            }
            tinted = true;
        }

        void Smoke()
        {
            if (redEyes != null && redEyes.activeSelf != IsStoned) redEyes.SetActive(IsStoned);
            if (Time.time < smokeAt) return;
            smokeAt = float.PositiveInfinity;
            if (!body.gameObject.activeInHierarchy) return;
            SmokePuffs.Blow(mouth != null ? mouth.position : transform.position + Vector3.up * 1.55f, transform.forward);
            TownAudio.PlayAt(Sound.Exhale, transform.position, 0.7f, 10f);
        }

        void Step()
        {
            walked += Speed * Time.deltaTime;
            if (walked < 0.7f + Speed * 0.16f) return;
            walked = 0f;
            TownAudio.PlayAt(Sound.StepStone, transform.position, 0.3f, 13f, 0.88f);
        }

        void CycleColors()
        {
            Tint(i => Color.HSVToRGB(Mathf.Repeat(Time.time * 0.6f + i * 0.17f, 1f), 0.65f, 0.95f));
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
            float shake = Effect == ProductEffect.Fast ? strength : 0f;
            if (Effect == ProductEffect.Colors && left > 0f) CycleColors();
            else if (Effect == ProductEffect.Glow && left > 0f) Shine(strength);
            else ClearColors();
            if (halo != null && (Effect != ProductEffect.Glow || left <= 0f)) halo.enabled = false;

            if (animator.isActiveAndEnabled)
            {
                animator.SetFloat(SpeedValue, Speed, 0.12f, Time.deltaTime);
                animator.speed = Mathf.Lerp(1f, FastPlayback, shake) * (IsStoned && shake <= 0f ? 0.85f : 1f);
            }
            MoveMouth();
            Step();
            Smoke();
            body.localRotation = Quaternion.Euler(0f, Mathf.Sin(Time.time * 55f) * 3f * shake, 0f);
        }
    }
}
