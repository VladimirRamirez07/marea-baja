using UnityEngine;

namespace MareaBaja.Gameplay
{
    /// <summary>A boat that the waves rock.</summary>
    public sealed class Floating : MonoBehaviour
    {
        [SerializeField] float lift = 0.07f;
        [SerializeField] float roll = 3.2f;
        [SerializeField] float seconds = 3.6f;

        Vector3 rest;
        Quaternion heading;
        float phase;

        void Awake()
        {
            rest = transform.localPosition;
            heading = transform.localRotation;
            phase = rest.x * 1.7f + rest.z * 0.9f;
        }

        void Update()
        {
            float turn = Time.time * Mathf.PI * 2f / seconds + phase;
            transform.localPosition = rest + Vector3.up * (Mathf.Sin(turn) * lift);
            transform.localRotation = heading * Quaternion.Euler(Mathf.Sin(turn * 0.71f) * roll * 0.5f, 0f, Mathf.Sin(turn * 0.87f + 1f) * roll);
        }
    }
}
