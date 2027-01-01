using System;
using UnityEngine;

namespace MareaBaja.Gameplay
{
    /// <summary>Short notices for the player. The HUD listens and shows them.</summary>
    public sealed class PlayerMessages : MonoBehaviour
    {
        public event Action<string> Posted;

        public string Last { get; private set; } = string.Empty;

        public void Post(string message)
        {
            Last = message;
            Posted?.Invoke(message);
        }
    }
}
