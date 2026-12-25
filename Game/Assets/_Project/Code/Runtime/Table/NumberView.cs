using TMPro;

namespace Game.Runtime
{
    /// <summary>A number on the table. Its mesh is only built again when the number changes.</summary>
    internal sealed class NumberView
    {
        private int m_Shown = int.MinValue;

        public NumberView(TextMeshPro text)
        {
            Text = text;
            text.SetText("{0}", 88); // the second digit costs memory once, better now than in a chain
            text.ForceMeshUpdate();
        }

        public TextMeshPro Text { get; }

        public void Show(int number, bool isVisible = true)
        {
            Text.enabled = isVisible;
            if (number == m_Shown || !isVisible)
                return;
            m_Shown = number;
            Text.SetText("{0}", number);
        }
    }
}
