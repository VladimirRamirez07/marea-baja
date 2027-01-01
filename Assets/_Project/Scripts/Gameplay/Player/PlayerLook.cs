using UnityEngine;

namespace MareaBaja.Gameplay
{
    /// <summary>Turns the body left and right, and the head up and down.</summary>
    public sealed class PlayerLook : MonoBehaviour
    {
        const float MaxPitch = 85f;

        [SerializeField] Transform head;

        float pitch;

        public void Rotate(Vector2 degrees)
        {
            transform.Rotate(0f, degrees.x, 0f, Space.Self);
            SetPitch(pitch - degrees.y);
        }

        /// <summary>Turns towards a point, a few degrees at a time.</summary>
        public void FaceTowards(Vector3 target, float maxDegrees)
        {
            var angles = Quaternion.LookRotation(target - head.position).eulerAngles;
            float yaw = Mathf.MoveTowardsAngle(transform.eulerAngles.y, angles.y, maxDegrees);
            transform.rotation = Quaternion.Euler(0f, yaw, 0f);
            SetPitch(Mathf.MoveTowards(pitch, Mathf.DeltaAngle(0f, angles.x), maxDegrees));
        }

        public void SetPitch(float value)
        {
            pitch = Mathf.Clamp(value, -MaxPitch, MaxPitch);
            head.localRotation = Quaternion.Euler(pitch, 0f, 0f);
        }
    }
}
