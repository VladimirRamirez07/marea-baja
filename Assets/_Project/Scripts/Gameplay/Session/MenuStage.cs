using UnityEngine;

namespace MareaBaja.Gameplay
{
    /// <summary>While the main menu is open the camera travels slowly through the town, at dusk, and there is music.</summary>
    [DefaultExecutionOrder(-290)]
    public sealed class MenuStage : MonoBehaviour
    {
        [System.Serializable]
        public struct Shot
        {
            public Vector3 from;
            public Vector3 to;
            public Vector3 angles;
        }

        const float SecondsPerShot = 15f;
        const float FadeSeconds = 1.2f;
        const float MusicVolume = 0.55f;

        [SerializeField] TownDirectory town;
        [SerializeField] PlayerInputReader input;
        [SerializeField] TownClock clock;
        [SerializeField] PlayerSounds playerSounds;
        [SerializeField] Camera view;
        [SerializeField] Shot[] shots;
        [SerializeField] float hour = 17.9f;

        AudioSource music;
        bool nightSong = true;
        float startedAt;

        /// <summary>From 0, clear, to 1, black.</summary>
        public float Darkness { get; private set; }

        public void Configure(TownDirectory directory, PlayerInputReader reader, TownClock townClock, PlayerSounds sounds, Camera camera, Shot[] path)
        {
            town = directory;
            input = reader;
            clock = townClock;
            playerSounds = sounds;
            view = camera;
            shots = path;
        }

        void Start()
        {
            GameSettings.Apply();
            if (GameSession.Mode != SessionMode.Menu)
            {
                enabled = false;
                return;
            }
            town.Clock.Advance(town.Clock.MinutesUntil(hour));
            clock.enabled = false;
            input.enabled = false;
            playerSounds.enabled = false;
            view.GetComponent<CameraBob>().enabled = false;
            startedAt = Time.time;
        }

        void LateUpdate()
        {
            float time = Time.time - startedAt;
            int index = (int)(time / SecondsPerShot);
            float progress = time / SecondsPerShot - index;
            var shot = shots[index % shots.Length];
            view.transform.SetPositionAndRotation(Vector3.Lerp(shot.from, shot.to, progress), Quaternion.Euler(shot.angles));
            float edge = Mathf.Min(progress, 1f - progress) * SecondsPerShot / FadeSeconds;
            Darkness = 1f - Mathf.SmoothStep(0f, 1f, edge);
            PlayMusic();
        }

        void PlayMusic()
        {
            if (music == null)
            {
                music = TownAudio.Loop(Sound.MusicNight, transform, 0f);
                if (music == null) return;
                music.loop = false;
                music.time = 0f;
            }
            music.volume = Mathf.MoveTowards(music.volume, MusicVolume * GameSettings.MusicVolume, Time.deltaTime * 0.3f);
            if (music.isPlaying) return;
            nightSong = !nightSong;
            music.clip = TownAudio.Clip(nightSong ? Sound.MusicNight : Sound.MusicDay);
            music.Play();
        }
    }
}
