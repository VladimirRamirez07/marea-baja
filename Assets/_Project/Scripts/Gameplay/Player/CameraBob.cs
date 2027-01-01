using UnityEngine;

namespace MareaBaja.Gameplay
{
    /// <summary>Small step movement of the camera, proportional to the walking speed.</summary>
    public sealed class CameraBob : MonoBehaviour
    {
        [SerializeField] PlayerMotor motor;
        [SerializeField] float amplitude = 0.03f;
        [SerializeField] float stepsPerMeter = 0.55f;
        [SerializeField] float smoothing = 10f;

        float phase;
        float weight;

        void LateUpdate()
        {
            float speed = motor.IsGrounded ? motor.PlanarSpeed : 0f;
            phase += speed * stepsPerMeter * Mathf.PI * 2f * Time.deltaTime;
            weight = Mathf.Lerp(weight, Mathf.Clamp01(speed / 4f), 1f - Mathf.Exp(-smoothing * Time.deltaTime));
            transform.localPosition = new Vector3(Mathf.Cos(phase * 0.5f) * 0.5f, Mathf.Sin(phase), 0f) * (amplitude * weight);
        }
    }
}
