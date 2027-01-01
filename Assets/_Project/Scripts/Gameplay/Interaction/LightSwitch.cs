using UnityEngine;

namespace MareaBaja.Gameplay
{
    public sealed class LightSwitch : MonoBehaviour, IInteractable
    {
        [SerializeField] Light target;

        public string Prompt => target.enabled ? "Apagar la luz" : "Encender la luz";

        public bool CanInteract(Interactor interactor) => true;

        public void Interact(Interactor interactor)
        {
            target.enabled = !target.enabled;
            TownAudio.PlayAt(Sound.Switch, transform.position, 0.8f);
        }
    }
}
