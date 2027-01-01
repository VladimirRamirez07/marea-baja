using UnityEngine;

namespace MareaBaja.Gameplay
{
    /// <summary>A place to disappear. It only works if no officer saw the player get in.</summary>
    public sealed class HidingSpot : MonoBehaviour, IInteractable, IPlayerModal
    {
        [SerializeField] string label = "Esconderse";
        [SerializeField, Tooltip("Where the body goes while hidden.")] Transform inside;

        Interactor occupant;
        Vector3 entryPosition;

        /// <summary>Where the player was before getting in.</summary>
        public Vector3 EntryPosition => entryPosition;

        public bool UsesCursor => false;
        public string Prompt => Core.Words.Of(label);

        public void Configure(string prompt, Transform seat)
        {
            label = prompt;
            inside = seat;
        }

        public bool CanInteract(Interactor interactor) => true;

        public void Interact(Interactor interactor)
        {
            occupant = interactor;
            entryPosition = interactor.transform.position;
            interactor.Law.Hide(this);
            interactor.Input.Motor.Freeze(inside.position);
            interactor.Input.OpenModal(this);
        }

        public void Tick(ModalInput input)
        {
            occupant.Input.Look.Rotate(input.Look);
            if (input.Confirm) occupant.Input.CloseModal();
        }

        public void OnClosed()
        {
            occupant.Input.Motor.Teleport(entryPosition, occupant.transform.eulerAngles.y);
            occupant.Law.LeaveHiding();
        }
    }
}
