using UnityEngine;
using TouchPhase = UnityEngine.InputSystem.TouchPhase;

namespace Game.Runtime
{
    /// <summary>
    /// Every screen knows one finger. This gives it the one that came last, so a thumb that only rests on the phone does
    /// not block the others, and two thumbs can play fast.
    /// </summary>
    internal sealed class NewestFinger
    {
        private readonly Flow m_Flow;
        private int m_Id; // of the touch, 0 is nobody
        private Vector2 m_Point;

        public NewestFinger(Flow flow) => m_Flow = flow;

        public void Follow(int id, TouchPhase phase, Vector2 point)
        {
            if (phase == TouchPhase.Began)
            {
                if (m_Id != 0)
                    m_Flow.Current.Release(m_Point); // it has not left yet, but its tap was meant
                m_Id = id;
                m_Point = point;
                m_Flow.Current.Press(point);
                return;
            }
            if (id != m_Id)
                return;
            m_Point = point;
            switch (phase)
            {
                case TouchPhase.Ended:
                    m_Id = 0;
                    m_Flow.Current.Release(point);
                    break;
                case TouchPhase.Canceled: // the phone took it for a gesture of its own
                    m_Id = 0;
                    m_Flow.Current.Move(Vector2.negativeInfinity);
                    break;
                default:
                    m_Flow.Current.Move(point);
                    break;
            }
        }
    }
}
