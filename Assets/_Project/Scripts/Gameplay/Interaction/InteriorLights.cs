using UnityEngine;

namespace MareaBaja.Gameplay
{
    /// <summary>Lights of a room that only work while the player is around.</summary>
    public sealed class InteriorLights : MonoBehaviour
    {
        const float Distance = 26f;

        [SerializeField] GameObject[] lights;

        Transform viewer;

        public void Configure(GameObject[] roomLights) => lights = roomLights;

        void Start() => viewer = FindAnyObjectByType<PlayerMotor>().transform;

        void Update()
        {
            bool near = (viewer.position - transform.position).sqrMagnitude < Distance * Distance;
            foreach (var lamp in lights)
            {
                if (lamp.activeSelf != near) lamp.SetActive(near);
            }
        }
    }
}
