using UnityEngine;

namespace MareaBaja.Gameplay
{
    /// <summary>Shows the rain: drops around the player, wet ground and open umbrellas.</summary>
    public sealed class RainView : MonoBehaviour
    {
        const float DropsPerSecond = 900f;
        const float DropsOnPhone = 320f;
        const float Height = 11f;
        const float DrySeconds = 25f;

        [SerializeField] TownDirectory town;
        [SerializeField] Transform viewer;
        [SerializeField] ParticleSystem drops;
        [SerializeField] GameObject[] umbrellas;

        static readonly int Wetness = Shader.PropertyToID("_TownWet");

        float wetness;
        StreetLife[] owners;

        void Awake() => owners = System.Array.ConvertAll(umbrellas, umbrella => umbrella.GetComponentInParent<StreetLife>(true));

        public void Configure(TownDirectory directory, Transform camera, ParticleSystem rain, GameObject[] covers)
        {
            town = directory;
            viewer = camera;
            drops = rain;
            umbrellas = covers;
        }

        void OnDisable() => Shader.SetGlobalFloat(Wetness, 0f);

        void LateUpdate()
        {
            float rain = town.Rain;
            drops.transform.position = viewer.position + Vector3.up * Height;
            var emission = drops.emission;
            emission.rateOverTime = (Application.isMobilePlatform ? DropsOnPhone : DropsPerSecond) * rain;

            bool cover = rain > 0.25f;
            for (int i = 0; i < umbrellas.Length; i++)
            {
                bool open = cover && !owners[i].IsUnderRoof;
                if (umbrellas[i].activeSelf != open) umbrellas[i].SetActive(open);
            }

            wetness = rain > wetness ? rain : Mathf.MoveTowards(wetness, rain, Time.deltaTime / DrySeconds);
            Shader.SetGlobalFloat(Wetness, wetness);
        }
    }
}
