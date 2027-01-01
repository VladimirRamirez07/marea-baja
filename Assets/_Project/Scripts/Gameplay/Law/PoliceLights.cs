using System.Linq;
using UnityEngine;

namespace MareaBaja.Gameplay
{
    /// <summary>Red and blue lights of a parked patrol car. They flash at night and during a chase.</summary>
    public sealed class PoliceLights : MonoBehaviour
    {
        const float FlashesPerSecond = 2.2f;
        const float VisibleDistance = 90f;

        [SerializeField] TownDirectory town;
        [SerializeField] LawSystem law;
        [SerializeField] GameObject red;
        [SerializeField] GameObject blue;

        AudioSource siren;

        public bool IsOn { get; private set; }

        public void Configure(TownDirectory directory, LawSystem system, GameObject redLamp, GameObject blueLamp)
        {
            town = directory;
            law = system;
            red = redLamp;
            blue = blueLamp;
        }

        void Update()
        {
            bool isNear = (town.Player.position - transform.position).sqrMagnitude < VisibleDistance * VisibleDistance;
            float hour = town.Clock.Hour;
            IsOn = isNear && (hour > 18.5f || hour < 5.5f || law.Officers.Any(officer => officer.IsPursuing));
            Sing(isNear && law.Officers.Any(officer => officer.State == OfficerState.Chasing));
            // Every color blinks twice before the other one starts.
            float beat = Mathf.Repeat(Time.time * FlashesPerSecond, 2f);
            bool blink = Mathf.Repeat(beat * 2f, 1f) < 0.65f;
            Show(red, IsOn && blink && beat < 1f);
            Show(blue, IsOn && blink && beat >= 1f);
        }

        void Sing(bool value)
        {
            if (value && siren == null) siren = TownAudio.Loop(Sound.Siren, transform, 0.4f, VisibleDistance);
            if (siren != null) siren.mute = !value;
        }

        static void Show(GameObject lamp, bool value)
        {
            if (lamp.activeSelf != value) lamp.SetActive(value);
        }
    }
}
