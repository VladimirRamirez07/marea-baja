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

        public void SetPitch(float value)
        {
            pitch = Mathf.Clamp(value, -MaxPitch, MaxPitch);
            head.localRotation = Quaternion.Euler(pitch, 0f, 0f);
        }
    }
}
