using System.Collections.Generic;
using UnityEngine;

namespace MareaBaja.Gameplay
{
    /// <summary>A radio that the player can turn on and off. The music of the game lets it be heard.</summary>
    public sealed class Radio : MonoBehaviour, IInteractable
    {
        const float Range = 17f;
        const float Volume = 0.6f;

        [SerializeField] Sound song = Sound.RadioCumbia;
        [SerializeField] bool isOn = true;

        static readonly List<Radio> All = new List<Radio>();

        AudioSource source;

        public bool IsOn => isOn;
        public string Prompt => isOn ? "Apagar la radio" : "Encender la radio";

        public void Configure(Sound tune, bool startsOn)
        {
            song = tune;
            isOn = startsOn;
        }

        void OnEnable() => All.Add(this);
        void OnDisable() => All.Remove(this);

        void Start()
        {
            source = TownAudio.Loop(song, transform, Volume, Range);
            if (source != null) source.mute = !isOn;
        }

        public bool CanInteract(Interactor interactor) => true;

        public void Interact(Interactor interactor)
        {
            isOn = !isOn;
            if (source != null) source.mute = !isOn;
            TownAudio.PlayAt(Sound.Switch, transform.position);
        }

        /// <summary>From 0, far from every radio, to 1, next to one that is on.</summary>
        public static float NearnessTo(Vector3 position)
        {
            float nearest = Range;
            foreach (var radio in All)
            {
                if (radio.isOn) nearest = Mathf.Min(nearest, Vector3.Distance(radio.transform.position, position));
            }
            return 1f - nearest / Range;
        }
    }
}
