using UnityEngine;
using UnityEngine.Rendering;

namespace MareaBaja.Gameplay
{
    /// <summary>Keeps reflections in step with the color of the sky. Nearby things are reflected by the puddles themselves.</summary>
    [RequireComponent(typeof(ReflectionProbe))]
    public sealed class SkyReflection : MonoBehaviour
    {
        const float SecondsBetweenUpdates = 3f;
        const float SecondsOnPhone = 9f;

        ReflectionProbe probe;
        float nextUpdate;

        void Awake() => probe = GetComponent<ReflectionProbe>();

        void LateUpdate()
        {
            if (Time.unscaledTime < nextUpdate) return;
            nextUpdate = Time.unscaledTime + (Application.isMobilePlatform ? SecondsOnPhone : SecondsBetweenUpdates);
            probe.RenderProbe();
        }

        public static void Configure(ReflectionProbe target)
        {
            target.mode = ReflectionProbeMode.Realtime;
            target.refreshMode = ReflectionProbeRefreshMode.ViaScripting;
            target.timeSlicingMode = ReflectionProbeTimeSlicingMode.IndividualFaces;
            target.resolution = 64;
            target.cullingMask = 0;
            target.clearFlags = ReflectionProbeClearFlags.Skybox;
            target.size = new Vector3(400f, 200f, 400f);
            target.hdr = true;
        }
    }
}
