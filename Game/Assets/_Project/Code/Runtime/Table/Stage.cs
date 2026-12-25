using UnityEngine;

namespace Game.Runtime
{
    /// <summary>
    /// The part of the screen that is always visible, in units: at least 350 wide with x = 0 in the middle and as high as
    /// the screen allows with y = 0 at the bottom. One world unit is one unit of the stage.
    /// </summary>
    public readonly struct Stage
    {
        public const float Width = 350;

        /// <summary>Shorter screens, for example 16:9, get a margin on both sides instead.</summary>
        public const float MinHeight = 672;

        private readonly Vector2 m_Screen;
        private readonly Vector2 m_Origin; // on the screen
        private readonly float m_UnitsPerPixel;

        public Stage(Vector2 screen, Rect safeArea)
        {
            m_Screen = screen;
            m_Origin = new Vector2(safeArea.center.x, safeArea.yMin);
            m_UnitsPerPixel = Mathf.Max(Width / safeArea.width, MinHeight / safeArea.height);
            Height = safeArea.height * m_UnitsPerPixel;
        }

        public float Height { get; }

        /// <summary>The whole screen, also behind the camera hole.</summary>
        public Rect Screen => new Rect(FromScreen(Vector2.zero), m_Screen * m_UnitsPerPixel);

        public Vector2 FromScreen(Vector2 point) => (point - m_Origin) * m_UnitsPerPixel;

        public void Apply(Camera camera)
        {
            camera.orthographicSize = m_Screen.y * m_UnitsPerPixel / 2;
            Vector2 center = Screen.center;
            camera.transform.position = new Vector3(center.x, center.y, -10);
        }
    }
}
