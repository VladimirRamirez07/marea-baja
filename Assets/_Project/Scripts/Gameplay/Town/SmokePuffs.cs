using UnityEngine;

namespace MareaBaja.Gameplay
{
    /// <summary>Small clouds of smoke for everybody in town. One particle system is enough.</summary>
    [RequireComponent(typeof(ParticleSystem))]
    public sealed class SmokePuffs : MonoBehaviour
    {
        const int Count = 16;

        static SmokePuffs current;

        ParticleSystem smoke;

        void Awake()
        {
            current = this;
            smoke = GetComponent<ParticleSystem>();
        }

        void OnDestroy()
        {
            if (current == this) current = null;
        }

        public static void Blow(Vector3 mouth, Vector3 forward, int count = Count)
        {
            if (current == null) return;
            for (int i = 0; i < count; i++)
            {
                current.smoke.Emit(new ParticleSystem.EmitParams
                {
                    position = mouth + forward * 0.06f,
                    velocity = forward * Random.Range(0.25f, 0.75f) + Random.insideUnitSphere * 0.12f + Vector3.up * 0.12f,
                    startLifetime = Random.Range(1.6f, 3.2f),
                    startSize = Random.Range(0.06f, 0.14f)
                }, 1);
            }
        }
    }
}
