using UnityEngine;

namespace MareaBaja.Gameplay
{
    /// <summary>Soap bubbles for everybody in town, out of a single particle system.</summary>
    [RequireComponent(typeof(ParticleSystem))]
    public sealed class BubblePuffs : MonoBehaviour
    {
        static BubblePuffs current;

        ParticleSystem bubbles;

        void Awake()
        {
            current = this;
            bubbles = GetComponent<ParticleSystem>();
        }

        void OnDestroy()
        {
            if (current == this) current = null;
        }

        public static void Blow(Vector3 mouth, Vector3 forward, int count)
        {
            if (current == null) return;
            for (int i = 0; i < count; i++)
            {
                current.bubbles.Emit(new ParticleSystem.EmitParams
                {
                    position = mouth + forward * 0.08f + Random.insideUnitSphere * 0.03f,
                    velocity = forward * Random.Range(0.15f, 0.5f) + Random.insideUnitSphere * 0.2f + Vector3.up * Random.Range(0.15f, 0.4f),
                    startLifetime = Random.Range(1.4f, 3f),
                    startSize = Random.Range(0.04f, 0.13f)
                }, 1);
            }
        }
    }
}
