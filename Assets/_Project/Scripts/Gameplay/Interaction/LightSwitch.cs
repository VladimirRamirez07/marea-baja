using MareaBaja.Core;
using UnityEngine;

namespace MareaBaja.Gameplay
{
    public sealed class LightSwitch : MonoBehaviour, IInteractable
    {
        [SerializeField] Light target;

        public string Prompt => target.enabled ? Words.Of("Apagar la luz") : Words.Of("Encender la luz");

        public bool CanInteract(Interactor interactor) => true;

        public void Interact(Interactor interactor)
        {
            target.enabled = !target.enabled;
            TownAudio.PlayAt(Sound.Switch, transform.position, 0.8f);
        }
    }
}
