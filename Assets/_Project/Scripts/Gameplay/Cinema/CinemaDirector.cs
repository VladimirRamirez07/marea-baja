using System;
using System.Linq;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using Random = UnityEngine.Random;

namespace MareaBaja.Gameplay
{
    /// <summary>Plays the cinematics of the story. The town waits meanwhile: no clock, no police and no menus. Esc skips them.</summary>
    [DefaultExecutionOrder(200)]
    public sealed class CinemaDirector : MonoBehaviour, IPlayerModal
    {
        const float FadeSeconds = 0.9f;
        const float MusicVolume = 0.5f;

        /// <summary>Part of the music that stays under a recorded voice.</summary>
        const float MusicUnderVoice = 0.55f;

        const float TooClose = 1.5f;
        const float SyllableSeconds = 0.13f;
        const float VoiceShare = 0.75f;
        const float CloseFill = 1.7f;
        const float WideFill = 3.4f;
        const float Sunrise = 5.8f;
        const float Sunset = 18f;

        [SerializeField] Interactor player;
        [SerializeField] TownDirectory town;
        [SerializeField] TownClock clock;
        [SerializeField] Camera view;
        [SerializeField, Tooltip("Blurs the background of the faces.")] Volume lens;
        [SerializeField, Tooltip("Soft light for the faces at night.")] Light fill;
        [SerializeField] CinemaActor[] cast;
        [SerializeField] Transform bus;

        sealed class Extra
        {
            public Transform Body;
            public Renderer[] Parts;
            public bool IsHidden;
        }

        CinemaScripts scripts;
        CinemaShot[] shots;
        Extra[] crowd;
        Renderer[] hands;
        Light[] lights;
        CameraBob bob;
        DepthOfField blur;
        AudioSource music;
        CinemaLine line;
        CinemaScene? waiting;
        Action afterWaiting, after;
        float normalView, shotTime, spokenUntil, syllableAt;
        int index;

        public bool IsPlaying { get; private set; }
        public CinemaScene Scene { get; private set; }
        public int ShotIndex => index;
        public CinemaShot Shot => IsPlaying ? shots[index] : null;
        public CinemaLine Line => IsPlaying ? line : null;

        /// <summary>From 0, clear, to 1, black.</summary>
        public float Darkness { get; private set; }

        /// <summary>From 0 to 1 while the shot advances.</summary>
        public float Progress => IsPlaying ? Mathf.Clamp01(shotTime / shots[index].Seconds) : 0f;

        public bool UsesCursor => false;

        public void Configure(Interactor interactor, TownDirectory directory, TownClock townClock, Camera camera, Volume closeUps, Light softLight, CinemaActor[] actors, Transform busBody)
        {
            player = interactor;
            town = directory;
            clock = townClock;
            view = camera;
            lens = closeUps;
            fill = softLight;
            cast = actors;
            bus = busBody;
        }

        CinemaScripts Scripts => scripts ??= new CinemaScripts(name => Array.Find(cast, actor => actor.name == name), bus);

        public CinemaShot[] Write(CinemaScene scene) => Scripts.Write(scene);

        /// <summary>Plays it as soon as the player is free. In a practice game the story goes on without it.</summary>
        public void Queue(CinemaScene scene, Action then = null)
        {
            if (!GameSession.IsSaved)
            {
                then?.Invoke();
                return;
            }
            waiting = scene;
            afterWaiting = then;
        }

        public void Play(CinemaScene scene, Action then = null)
        {
            if (IsPlaying) player.Input.CloseModal();
            player.Input.OpenModal(this);
            waiting = null;
            Scene = scene;
            after = then;
            shots = Write(scene);
            PrepareTown(scene);
            IsPlaying = true;
            Darkness = 1f;
            index = -1;
            NextShot();
        }

        public void Tick(ModalInput input)
        {
        }

        /// <summary>It ended or the player skipped it.</summary>
        public void OnClosed()
        {
            if (!IsPlaying) return;
            IsPlaying = false;
            Darkness = 1f;
            line = null;
            TownAudio.StopSpeaking();
            RestoreTown();
            var next = after;
            after = null;
            next?.Invoke();
        }

        void OnDestroy() => CharacterAnimator.IgnoresPlayer = false;

        // The town waits

        void PrepareTown(CinemaScene scene)
        {
            clock.enabled = false;
            player.Law.LooksAway = true;
            town.StageSky(CinemaScripts.HourOf(scene), 0f);
            CharacterAnimator.IgnoresPlayer = true;

            bob = view.GetComponent<CameraBob>();
            bob.enabled = false;
            normalView = view.fieldOfView;
            hands = view.GetComponentsInChildren<Renderer>(true).Where(part => !part.forceRenderingOff).ToArray();
            foreach (var part in hands) part.forceRenderingOff = true;
            lights = view.GetComponentsInChildren<Light>(true).Where(light => light.cullingMask != 0).ToArray();
            foreach (var light in lights) light.cullingMask = 0;
            crowd = FindObjectsByType<CharacterAnimator>(FindObjectsInactive.Include, FindObjectsSortMode.None)
                .Where(person => person.GetComponent<CinemaActor>() == null)
                .Select(person => new Extra { Body = person.transform, Parts = person.GetComponentsInChildren<Renderer>(true) }).ToArray();

            lens.profile.TryGet(out blur);
            if (music != null) Destroy(music.gameObject);
            music = TownAudio.Loop(CinemaScripts.MusicOf(scene), transform, 0f);
            if (music != null) music.time = 0f;
        }

        void RestoreTown()
        {
            Scripts.Clean();
            clock.enabled = true;
            player.Law.LooksAway = false;
            town.StageSky(null, null);
            CharacterAnimator.IgnoresPlayer = false;
            bob.enabled = true;
            view.transform.localPosition = Vector3.zero;
            view.transform.localRotation = Quaternion.identity;
            view.fieldOfView = normalView;
            foreach (var part in hands) if (part != null) part.forceRenderingOff = false;
            foreach (var light in lights) light.cullingMask = ~0;
            foreach (var extra in crowd) Hide(extra, false);
            lens.weight = 0f;
            fill.enabled = false;
        }

        static void Hide(Extra extra, bool hidden)
        {
            if (extra.IsHidden == hidden) return;
            extra.IsHidden = hidden;
            foreach (var part in extra.Parts) if (part != null) part.forceRenderingOff = hidden;
        }

        // Playing

        void NextShot()
        {
            index++;
            shotTime = 0f;
            line = null;
            shots[index].Begin?.Invoke();
        }

        void Update()
        {
            PlayMusic();
            if (!IsPlaying)
            {
                Darkness = Mathf.MoveTowards(Darkness, 0f, Time.deltaTime / FadeSeconds);
                if (waiting.HasValue && CanStart) Play(waiting.Value, afterWaiting);
                return;
            }

            shotTime += Time.deltaTime;
            if (shotTime >= shots[index].Seconds)
            {
                if (index == shots.Length - 1)
                {
                    player.Input.CloseModal();
                    return;
                }
                NextShot();
            }
            var shot = shots[index];
            shot.During?.Invoke(shotTime);
            Talk(shot.LineAt(shotTime));
            Darkness = Mathf.Max(shot.FadesIn ? 1f - shotTime / FadeSeconds : 0f, shot.FadesOut ? 1f - (shot.Seconds - shotTime) / FadeSeconds : 0f, 0f);
        }

        /// <summary>Not in the middle of a talk, a menu or a chase.</summary>
        bool CanStart => player.Input.Modal == null && !player.Input.IsPaused && !player.Law.IsBusy && !player.Law.IsWanted;

        void Talk(CinemaLine now)
        {
            if (now != line)
            {
                line = now;
                TownAudio.StopSpeaking();
                if (line != null)
                {
                    if (line.Recording != null) TownAudio.Speak(line.Recording, line.Actor != null ? 1f : 0.9f);
                    spokenUntil = line.Recording != null ? 0f : Time.time + line.Seconds * VoiceShare;
                    if (line.Actor != null) line.Actor.Animator.SpeakFor(line.Recording != null ? line.Recording.length : CharacterAnimator.SecondsFor(line.Text));
                }
            }
            if (line == null || Time.time >= spokenUntil || Time.time < syllableAt) return;
            syllableAt = Time.time + SyllableSeconds * Random.Range(0.85f, 1.5f);
            TownAudio.Play(Sound.Voice, line.Actor != null ? 0.34f : 0.22f, Voices.PitchOf(line.Voice) * Random.Range(0.92f, 1.1f));
        }

        void PlayMusic()
        {
            if (music == null) return;
            float wanted = IsPlaying ? MusicVolume * GameSettings.MusicVolume : 0f;
            if (TownAudio.Speaking != null) wanted *= MusicUnderVoice;
            music.volume = Mathf.MoveTowards(music.volume, wanted, Time.deltaTime * (IsPlaying ? 0.4f : 0.5f));
            if (!IsPlaying && music.volume <= 0f) Destroy(music.gameObject);
        }

        void LateUpdate()
        {
            if (!IsPlaying) return;
            var shot = shots[index];
            float progress = Progress;
            float eased = Mathf.Lerp(progress, Mathf.SmoothStep(0f, 1f, progress), 0.5f);
            var position = Vector3.Lerp(shot.From, shot.To, eased);
            var look = Vector3.Lerp(shot.LookFrom, shot.LookTo, eased);
            // A hand-held camera is never completely still.
            var sway = new Vector3(Mathf.PerlinNoise(Time.time * 0.35f, 3f) - 0.5f, Mathf.PerlinNoise(7f, Time.time * 0.3f) - 0.5f, 0f) * 0.9f;
            view.transform.SetPositionAndRotation(position, Quaternion.LookRotation(look - position) * Quaternion.Euler(sway));
            view.fieldOfView = shot.FieldOfView;

            lens.weight = shot.IsClose && GameSettings.Graphics != GraphicsLevel.Low ? 1f : 0f;
            if (blur != null) blur.focusDistance.value = Vector3.Distance(position, look);

            fill.enabled = town.SkyHour > Sunset || town.SkyHour < Sunrise;
            var towards = Vector3.ClampMagnitude(position - look, shot.IsClose ? CloseFill : WideFill);
            fill.transform.position = look + towards + view.transform.right * 0.7f + Vector3.up * 0.5f;

            foreach (var extra in crowd)
            {
                if (extra.Body == null) continue;
                var at = extra.Body.position;
                bool inTheWay = (at - position).sqrMagnitude < TooClose * TooClose * 2f || (shot.StageRadius > 0f && (at - shot.Stage).sqrMagnitude < shot.StageRadius * shot.StageRadius);
                Hide(extra, inTheWay);
            }
        }
    }
}
