using UnityEngine;

namespace MareaBaja.Gameplay
{
    /// <summary>A double of a character that only appears in the cinematics and does what the script says.</summary>
    [RequireComponent(typeof(CharacterAnimator))]
    public sealed class CinemaActor : MonoBehaviour
    {
        const float TurnSpeed = 260f;
        const float EyeHeight = 1.6f;

        CharacterAnimator animator;
        Vector3 target;
        Vector3? watched;
        float speed, yaw;

        public CharacterAnimator Animator => animator != null ? animator : animator = GetComponent<CharacterAnimator>();

        public void Place(Vector3 at, float angle)
        {
            gameObject.SetActive(true);
            transform.SetPositionAndRotation(at, Quaternion.Euler(0f, angle, 0f));
            target = at;
            yaw = angle;
            speed = 0f;
            watched = null;
            Animator.Speed = 0f;
        }

        /// <summary>Walks in a straight line and then looks where the angle says.</summary>
        public void Walk(Vector3 to, float metersPerSecond, float finalAngle)
        {
            target = to;
            speed = metersPerSecond;
            yaw = finalAngle;
        }

        public void Watch(CinemaActor other) => watched = other.transform.position + Vector3.up * EyeHeight;

        public void Leave() => gameObject.SetActive(false);

        void Update()
        {
            var left = target - transform.position;
            bool walks = speed > 0f && left.sqrMagnitude > 0.0004f;
            transform.position = Vector3.MoveTowards(transform.position, target, speed * Time.deltaTime);
            left.y = 0f;
            var facing = walks && left.sqrMagnitude > 0.0004f ? Quaternion.LookRotation(left) : Quaternion.Euler(0f, yaw, 0f);
            transform.rotation = Quaternion.RotateTowards(transform.rotation, facing, TurnSpeed * Time.deltaTime);
            Animator.Speed = walks ? speed : 0f;
            Animator.Gaze = watched ?? transform.position + transform.forward * 6f + Vector3.up * EyeHeight;
        }
    }
}
