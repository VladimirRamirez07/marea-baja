using MareaBaja.Core;
using UnityEngine;

namespace MareaBaja.Gameplay
{
    /// <summary>A radio that the player can turn on and off. They start off, so nobody has to listen to music while playing.</summary>
    public sealed class Radio : MonoBehaviour, IInteractable
    {
        const float Range = 17f;
        const float Volume = 0.6f;

        [SerializeField] Sound song = Sound.RadioCumbia;
        [SerializeField] bool isOn;

        AudioSource source;

        public bool IsOn => isOn;
        public string Prompt => isOn ? Words.Of("Apagar la radio") : Words.Of("Encender la radio");

        public void Configure(Sound tune, bool startsOn)
        {
            song = tune;
            isOn = startsOn;
        }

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
    }
}
