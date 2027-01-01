using MareaBaja.Core;
using UnityEngine;

namespace MareaBaja.Gameplay
{
    /// <summary>Runs the town time. A full day lasts about twenty real minutes.</summary>
    [DefaultExecutionOrder(-200)]
    public sealed class TownClock : MonoBehaviour
    {
        [SerializeField, Range(0f, 23f)] float startHour = 8f;
        [SerializeField, Tooltip("Town minutes per real second.")] float minutesPerSecond = 1.2f;

        GameClock clock;

        public GameClock Clock => clock ??= new GameClock(startHour);

        void Update() => Clock.Advance(Time.deltaTime * minutesPerSecond);
    }
}
