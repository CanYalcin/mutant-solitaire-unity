using TMPro;
using UnityEngine;

namespace Game.Runtime
{
    /// <summary>Numbers that rise from where something happened and fade: the chain, damage, stolen gold.</summary>
    internal sealed class RisingNumbers
    {
        private const float k_Time = .75f;
        private const float k_Way = 26;

        private readonly TextMeshPro[] m_Texts = new TextMeshPro[6];
        private readonly Vector2[] m_Places = new Vector2[6];
        private readonly float[] m_Left = new float[6];
        private int m_Next;

        public RisingNumbers(Painter painter)
        {
            Transform root = painter.Group("Rising Numbers");
            for (int i = 0; i < m_Texts.Length; i++)
            {
                m_Texts[i] = painter.Text("Number", 27, Order.Rising, root);
                m_Texts[i].fontSharedMaterial = painter.Art.OutlinedFont;
                m_Texts[i].SetText("-{0}", 88); // the first text costs memory, better now than in a chain
                m_Texts[i].ForceMeshUpdate();
                m_Texts[i].enabled = false;
            }
        }

        /// <summary>Takes the place of an older number there.</summary>
        /// <param name="format">For example x{0}.</param>
        public void Show(string format, int number, Vector2 place, Color color)
        {
            for (int i = 0; i < m_Texts.Length; i++)
            {
                if (m_Left[i] > 0 && Vector2.Distance(m_Places[i], place) < k_Way)
                    End(i);
            }
            TextMeshPro text = m_Texts[m_Next];
            text.SetText(format, number);
            text.color = color;
            text.enabled = true;
            m_Places[m_Next] = place;
            m_Left[m_Next] = k_Time;
            Draw(m_Next);
            m_Next = (m_Next + 1) % m_Texts.Length;
        }

        public void Clear()
        {
            for (int i = 0; i < m_Texts.Length; i++)
                End(i);
        }

        public void Tick(float seconds)
        {
            for (int i = 0; i < m_Texts.Length; i++)
            {
                if (m_Left[i] <= 0)
                    continue;
                m_Left[i] -= seconds;
                Draw(i);
            }
        }

        private void End(int index)
        {
            m_Left[index] = 0;
            m_Texts[index].enabled = false;
        }

        private void Draw(int index)
        {
            float part = 1 - Mathf.Clamp01(m_Left[index] / k_Time);
            TextMeshPro text = m_Texts[index];
            text.enabled = m_Left[index] > 0;
            text.transform.localPosition = m_Places[index] + new Vector2(0, k_Way * part * (2 - part));
            text.transform.localScale = Vector3.one * (part < .15f ? Mathf.Lerp(.6f, 1.15f, part / .15f) : Mathf.Lerp(1.15f, 1, (part - .15f) / .1f));
            text.alpha = Mathf.Clamp01((1 - part) * 3);
        }
    }
}
