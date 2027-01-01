using MareaBaja.Core;
using UnityEngine;

namespace MareaBaja.Gameplay
{
    /// <summary>Hinged door. The object pivot is the hinge, and it always opens away from the player.</summary>
    public sealed class Door : MonoBehaviour, IInteractable
    {
        [SerializeField] float openAngle = 95f;
        [SerializeField] float degreesPerSecond = 260f;

        Quaternion closedRotation;
        float currentAngle;
        float targetAngle;

        public bool IsOpen => targetAngle != 0f;
        public string Prompt => IsOpen ? Words.Of("Cerrar puerta") : Words.Of("Abrir puerta");

        void Awake() => closedRotation = transform.localRotation;

        public bool CanInteract(Interactor interactor) => true;

        public void Interact(Interactor interactor)
        {
            TownAudio.PlayAt(IsOpen ? Sound.DoorClose : Sound.DoorOpen, transform.position, 0.8f);
            if (IsOpen)
            {
                targetAngle = 0f;
                return;
            }

            var closedRight = (transform.parent != null ? transform.parent.rotation : Quaternion.identity) * closedRotation * Vector3.right;
            bool playerOnRight = Vector3.Dot(closedRight, interactor.transform.position - transform.position) > 0f;
            targetAngle = playerOnRight ? -openAngle : openAngle;
        }

        void Update()
        {
            if (Mathf.Approximately(currentAngle, targetAngle)) return;
            currentAngle = Mathf.MoveTowards(currentAngle, targetAngle, degreesPerSecond * Time.deltaTime);
            transform.localRotation = closedRotation * Quaternion.Euler(0f, currentAngle, 0f);
        }
    }
}
