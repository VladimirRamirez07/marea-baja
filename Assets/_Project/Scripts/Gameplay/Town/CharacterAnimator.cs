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
        [SerializeField] Color skinColor;

        float effectEndsAt;
        float stonedUntil;
        float smokeAt = float.PositiveInfinity;
        float speaksUntil;
        Vector3 mouthSize;
        Renderer[] renderers;
        System.Collections.Generic.List<(Renderer part, int slot)> skinParts;
        MaterialPropertyBlock tint;
        bool tinted;
        float walked;
        Light halo;
        float effectStepAt;
        Vector3 headSize;
        float inflated;

        const float GazeDistance = 4.5f;
        const float WidestGaze = 62f;
        const float GazeSpeed = 170f;

        Transform head;
        Quaternion turnedHead;
        float gaze;
        float chattersUntil;
        float syllableAt;

        /// <summary>Tells what somebody says in the street.</summary>
        public static event System.Action<CharacterAnimator, string> Said;

        /// <summary>During a cinematic people do not look at the camera.</summary>
        public static bool IgnoresPlayer { get; set; }

        /// <summary>A point to look at. Without one, people look at the player when they are close.</summary>
        public Vector3? Gaze { get; set; }

        public float Speed { get; set; }
        public bool IsUnderEffect => Time.time < effectEndsAt;

        /// <summary>Red eyes and a slow step. It lasts longer than the strange effects.</summary>
        public bool IsStoned => Time.time < stonedUntil;
        public ProductEffect Effect { get; private set; }
        public Transform Body => body;

        public void Configure(Transform bodyRoot, Animator modelAnimator, Transform modelMouth = null, GameObject eyes = null, Color skin = default)
        {
            body = bodyRoot;
            animator = modelAnimator;
            mouth = modelMouth;
            redEyes = eyes;
            skinColor = skin;
        }

        void Awake()
        {
            if (mouth != null) mouthSize = mouth.localScale;
            head = System.Array.Find(body.GetComponentsInChildren<Transform>(true), bone => bone.name == "Head");
            if (head != null) headSize = head.localScale;
        }

        void Start() => ApplyOffset();

        /// <summary>Moves the mouth for as long as it takes to say the line.</summary>
        public void Speak(string line) => SpeakFor(SecondsFor(line));

        public void SpeakFor(float seconds) => speaksUntil = Time.time + seconds;

        public static float SecondsFor(string line) => Mathf.Clamp(line.Length * 0.065f, 1.2f, 5f);

        /// <summary>Says something in the street, with voice and a line of text over the head.</summary>
        public void Say(string line)
        {
            line = Words.Of(line);
            Speak(line);
            chattersUntil = Time.time + Mathf.Min(SecondsFor(line) * 0.7f, 2f);
            Said?.Invoke(this, line);
        }

        void Chatter()
        {
            if (Time.time >= chattersUntil || Time.time < syllableAt) return;
            syllableAt = Time.time + Random.Range(0.08f, 0.13f);
            TownAudio.PlayAt(Sound.Voice, transform.position + Vector3.up * 1.6f, 0.5f, 12f, VoicePitch * Random.Range(0.92f, 1.1f));
        }

        void LateUpdate()
        {
            TurnHead();
            InflateHead();
        }

        /// <summary>The head fills up like a balloon and loses the air little by little.</summary>
        void InflateHead()
        {
            if (head == null) return;
            float wanted = Effect == ProductEffect.Inflate && IsUnderEffect ? 1f : 0f;
            if (wanted <= 0f && inflated <= 0f) return;
            inflated = Mathf.MoveTowards(inflated, wanted, Time.deltaTime * (wanted > 0f ? 0.8f : 1.3f));
            float wobble = 1f + 0.05f * Mathf.Sin(Time.time * 9f) * inflated;
            head.localScale = headSize * Mathf.Lerp(1f, 1.95f, Mathf.SmoothStep(0f, 1f, inflated)) * wobble;
            if (inflated <= 0f) head.localScale = headSize;
        }

        float VoicePitch => Voices.PitchOf(name) * (Effect == ProductEffect.Bubbles && IsUnderEffect ? 1.75f : 1f);

        Vector3 MouthPosition => mouth != null ? mouth.position : transform.position + Vector3.up * 1.55f;

        /// <summary>Somebody full of foam talks like a mouse and lets bubbles out.</summary>
        void Foam()
        {
            if (Time.time < effectStepAt) return;
            effectStepAt = Time.time + Random.Range(0.12f, 0.3f);
            BubblePuffs.Blow(MouthPosition, transform.forward, 2);
            if (Random.value < 0.22f) chattersUntil = Time.time + 0.45f;
        }

        /// <summary>Smoke out of both ears and a red face.</summary>
        void Burn(float strength)
        {
            float pulse = 0.5f + 0.5f * Mathf.Sin(Time.time * 7f);
            Blush(Color.Lerp(skinColor, new Color(1f, 0.16f, 0.08f), strength * Mathf.Lerp(0.55f, 0.85f, pulse)));
            if (Time.time < effectStepAt || head == null) return;
            effectStepAt = Time.time + 0.22f;
            for (int s = -1; s <= 1; s += 2) SmokePuffs.Blow(head.position + Vector3.up * 0.12f + transform.right * s * 0.13f, (transform.right * s + Vector3.up * 0.5f).normalized, 3);
        }

        /// <summary>The head follows what matters, after the animation has moved the body.</summary>
        void TurnHead()
        {
            var eyes = TownAudio.Ears;
            if (head == null || eyes == null || !body.gameObject.activeInHierarchy) return;
            var target = Gaze ?? eyes.position;
            var direction = target - head.position;
            bool interested = Gaze.HasValue || (!IgnoresPlayer && direction.sqrMagnitude < GazeDistance * GazeDistance);
            float angle = Vector3.SignedAngle(transform.forward, Vector3.ProjectOnPlane(direction, Vector3.up), Vector3.up);
            float wanted = interested && Mathf.Abs(angle) < WidestGaze + 35f ? Mathf.Clamp(angle, -WidestGaze, WidestGaze) : 0f;
            gaze = Mathf.MoveTowards(gaze, wanted, GazeSpeed * Time.deltaTime);
            // When nobody sees the person the animation rests, and the head must not turn twice.
            if (head.localRotation == turnedHead || Mathf.Abs(gaze) < 0.1f) return;
            head.rotation = Quaternion.AngleAxis(gaze, Vector3.up) * head.rotation;
            turnedHead = head.localRotation;
        }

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

        /// <summary>Only the skin changes its color, not the clothes.</summary>
        void Blush(Color color)
        {
            tint ??= new MaterialPropertyBlock();
            renderers ??= body.GetComponentsInChildren<SkinnedMeshRenderer>(true);
            tint.SetColor(BaseColor, color);
            if (skinParts == null)
            {
                skinParts = new System.Collections.Generic.List<(Renderer, int)>();
                foreach (var part in renderers)
                {
                    var paints = part.sharedMaterials;
                    for (int i = 0; i < paints.Length; i++)
                    {
                        if (paints[i] != null && IsSkin(paints[i].GetColor(BaseColor))) skinParts.Add((part, i));
                    }
                }
            }
            foreach (var (part, slot) in skinParts) part.SetPropertyBlock(tint, slot);
            tinted = true;
        }

        /// <summary>Some parts of the models use the same skin a little darker.</summary>
        bool IsSkin(Color color)
        {
            bool Near(float shade) => Mathf.Abs(color.r - skinColor.r * shade) + Mathf.Abs(color.g - skinColor.g * shade) + Mathf.Abs(color.b - skinColor.b * shade) < 0.04f;
            return Near(1f) || Near(0.88f);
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
            SmokePuffs.Blow(MouthPosition, transform.forward);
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
            if (skinParts != null) foreach (var (part, slot) in skinParts) part.SetPropertyBlock(null, slot);
            tinted = false;
        }

        void Update()
        {
            float left = Mathf.Max(0f, effectEndsAt - Time.time);
            float strength = Mathf.Clamp01(Mathf.Min(left, EffectSeconds - left));
            float shake = Effect == ProductEffect.Fast ? strength : 0f;
            if (Effect == ProductEffect.Colors && left > 0f) CycleColors();
            else if (Effect == ProductEffect.Glow && left > 0f) Shine(strength);
            else if (Effect == ProductEffect.Ember && left > 0f) Burn(strength);
            else ClearColors();
            if (Effect == ProductEffect.Bubbles && left > 0f && body.gameObject.activeInHierarchy) Foam();
            if (halo != null && (Effect != ProductEffect.Glow || left <= 0f)) halo.enabled = false;

            if (animator.isActiveAndEnabled)
            {
                animator.SetFloat(SpeedValue, Speed, 0.12f, Time.deltaTime);
                animator.speed = Mathf.Lerp(1f, FastPlayback, shake) * (IsStoned && shake <= 0f ? 0.85f : 1f);
            }
            MoveMouth();
            Chatter();
            Step();
            Smoke();
            body.localRotation = Quaternion.Euler(0f, Mathf.Sin(Time.time * 55f) * 3f * shake, 0f);
        }
    }
}
