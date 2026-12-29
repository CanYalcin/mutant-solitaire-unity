using UnityEngine;

namespace Game.Runtime
{
    /// <summary>What fills the stage: the table or a menu. Exactly one is shown.</summary>
    internal interface IScreen
    {
        bool IsShown { get; set; }

        void Resize(float stageHeight);

        /// <summary>Something has changed that did not come from a tap on this screen.</summary>
        void Refresh();

        void Tick(float seconds);

        void Press(Vector2 point);

        void Move(Vector2 point);

        void Release(Vector2 point);
    }
}
