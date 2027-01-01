using MareaBaja.Core;
using UnityEngine;

namespace MareaBaja.Gameplay
{
    /// <summary>A metal shutter that rolls up. The pivot is its top edge.</summary>
    public sealed class RollDoor : MonoBehaviour, IInteractable
    {
        const float Seconds = 1.4f;
        const float RolledUp = 0.06f;

        float height = 1f;
        bool isOpen;

        public bool IsOpen => isOpen;
        public string Prompt => isOpen ? Words.Of("Bajar la cortina") : Words.Of("Subir la cortina");

        public bool CanInteract(Interactor interactor) => true;

        public void Interact(Interactor interactor)
        {
            isOpen = !isOpen;
            TownAudio.PlayAt(Sound.Shutter, transform.position, 0.9f, 30f, isOpen ? 1.05f : 0.95f);
        }

        void Update()
        {
            float target = isOpen ? RolledUp : 1f;
            if (Mathf.Approximately(height, target)) return;
            height = Mathf.MoveTowards(height, target, Time.deltaTime / Seconds);
            transform.localScale = new Vector3(1f, height, 1f);
        }
    }
}
