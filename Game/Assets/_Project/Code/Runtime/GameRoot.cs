using UnityEngine;

namespace Game.Runtime
{
    /// <summary>Starts the game. The scene has exactly one.</summary>
    public sealed class GameRoot : MonoBehaviour
    {
        private void Awake() => FrameRate.Apply();
    }
}
