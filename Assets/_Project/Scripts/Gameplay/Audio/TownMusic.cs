using System.Linq;
using UnityEngine;

namespace MareaBaja.Gameplay
{
    /// <summary>Music that comes and goes: a song for the day, another for the night and a fast one when the police chase the player.</summary>
    public sealed class TownMusic : MonoBehaviour
    {
        const float CalmVolume = 0.3f;
        const float ChaseVolume = 0.42f;
        const float FadeSeconds = 3f;
        const float ChaseFadeSeconds = 0.5f;
        const float FirstSong = 4f;

        [SerializeField] TownDirectory town;
        [SerializeField] LawSystem law;

        AudioSource calm, chase;
        float songAt;
        bool songIsForNight;

        public bool IsChase { get; private set; }

        public void Configure(TownDirectory directory, LawSystem system)
        {
            town = directory;
            law = system;
        }

        void Start()
        {
            calm = TownAudio.Loop(Sound.MusicDay, transform, 0f);
            chase = TownAudio.Loop(Sound.MusicChase, transform, 0f);
            enabled = calm != null;
            if (!enabled) return;
            calm.loop = false;
            calm.Stop();
            chase.Stop();
            songAt = Time.time + FirstSong;
        }

        void Update()
        {
            if (AudioListener.pause) return;
            IsChase = law.Officers.Any(officer => officer.State == OfficerState.Chasing || officer.State == OfficerState.Searching);
            if (IsChase && !chase.isPlaying)
            {
                chase.time = 0f;
                chase.Play();
            }
            chase.volume = Mathf.MoveTowards(chase.volume, IsChase ? ChaseVolume : 0f, Time.deltaTime * ChaseVolume / (IsChase ? ChaseFadeSeconds : FadeSeconds));
            if (!IsChase && chase.isPlaying && chase.volume <= 0f) chase.Stop();

            bool isNight = town.Clock.Hour > 18.3f || town.Clock.Hour < 5.5f;
            if (!calm.isPlaying && Time.time >= songAt && !IsChase) StartSong(isNight);
            bool fits = !IsChase && songIsForNight == isNight;
            float target = fits ? CalmVolume * (1f - Mathf.Clamp01(Radio.NearnessTo(law.Motor.transform.position) * 2.2f)) : 0f;
            calm.volume = Mathf.MoveTowards(calm.volume, target, Time.deltaTime * CalmVolume / FadeSeconds);
            if (calm.isPlaying && !fits && calm.volume <= 0f)
            {
                calm.Stop();
                songAt = Time.time + Random.Range(10f, 25f);
            }
        }

        /// <summary>After each song there is a pause, so the town can be heard.</summary>
        void StartSong(bool isNight)
        {
            songIsForNight = isNight;
            calm.clip = TownAudio.Clip(isNight ? Sound.MusicNight : Sound.MusicDay);
            calm.time = 0f;
            calm.Play();
            songAt = Time.time + calm.clip.length + Random.Range(25f, 60f);
        }
    }
}
