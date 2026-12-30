using Game.Core;
using UnityEngine;

namespace Game.Runtime
{
    /// <summary>Where everything is on a stage of this height. The enemy and its cards hang from the top, the rest stands on the bottom.</summary>
    public readonly struct TableLayout
    {
        public const int KnownCards = 3;
        public const int ClosedCards = 2; // that can be seen of the deck of the enemy
        public const float EnemyCardWidth = 124;
        public const float CardWidth = 44;
        public const float CardHeight = CardWidth * 74 / 52;
        internal static readonly Vector2 CoinOnGold = new Vector2(-10.5f, 0);
        public const float SymbolOnEnergy = -22; // from the middle of its box
        internal static readonly Vector2 ShieldOnHeart = new Vector2(27, -18);
        private const float k_Pitch = 48.4f;
        private const float k_BoardTop = 188;
        private const float k_BoardBottom = 333; // from the bottom, just above the element button
        private const float k_ClosedStep = 11;
        private const float k_KnownStep = 35;
        private const float k_BackStep = 5;
        private const float k_OpenStep = 38; // enough to tell a covered Q from an O
        private const float k_MinTouch = 48;
        private const float k_SkillWidth = 50.6f;
        private const float k_SkillPitch = 56.7f;

        private readonly float m_Height;
        private readonly int m_Columns;
        private readonly int m_Skills;

        public TableLayout(float height, int columns, int skills = Run.SkillSlots)
        {
            m_Height = height;
            m_Columns = columns;
            m_Skills = skills;
        }

        public Rect Enemy => FromTop(4, 8, 140, 160);

        /// <summary>The most room the open card of the enemy can have.</summary>
        public Rect EnemyCard => FromTop(134, 8, EnemyCardWidth, 176);

        /// <summary>The next cards of the enemy. The first one comes first and lies in front.</summary>
        public Rect Known(int index) => FromTop(292, 130 - index * k_KnownStep, 40, 40 * 52 / 44f);

        /// <summary>The closed cards of the enemy, behind the known ones.</summary>
        public Rect Closed(int known, int index)
        {
            Rect place = Known(Mathf.Max(0, known - 1));
            place.y += k_BackStep * (known > 0 ? index + 1 : index);
            return place;
        }

        // the upper right corner is the same on every screen
        public Rect Gold => FromTop(263, 11, 45, 28);
        public Rect Settings => FromTop(312, 8, 34, 34);

        public Rect Element => FromBottom(143, 268, 64, 64);
        public Rect Heart => FromBottom(6, 168, 68, 68);
        public Rect Spare => FromBottom(91, 168, 38, 38 * 74 / 52f);
        public Rect Current => FromBottom(135, 146, 80, 80 * 74 / 52f);
        public Rect Deck => FromBottom(252, 149, 68, 68 * 74 / 52f);

        public Rect Energy(int type) => FromBottom(8 + type * 85.25f, 90, 78.25f, 32);

        public Vector2 Shield => Heart.center + ShieldOnHeart;

        /// <summary>Where the enemy hits from and where it puts what it takes.</summary>
        public Vector2 EnemyHand => Enemy.center + new Vector2(24, -28);

        public Vector2 Coin => Gold.center + CoinOnGold;

        public Vector2 EnergySymbol(CardType type) => Energy((int)type).center + new Vector2(SymbolOnEnergy, 0);

        /// <summary>The row stands in the middle, however many there are.</summary>
        public Rect Skill(int slot) => FromBottom(Stage.Width / 2 + (slot - m_Skills / 2f) * k_SkillPitch + (k_SkillPitch - k_SkillWidth) / 2, 10, k_SkillWidth, 68);

        /// <summary>The middle of a card that has so many closed and open cards behind it, in a column with so many covered cards.</summary>
        public Vector2 Card(int column, int closedBehind, int openBehind, int closed, int open)
        {
            float room = m_Height - k_BoardTop - CardHeight - k_BoardBottom;
            float closedStep = closed == 0 ? 0 : Mathf.Min(k_ClosedStep, (room - open * k_OpenStep) / closed);
            return new Vector2(X(column), m_Height - k_BoardTop - CardHeight / 2 - closedBehind * closedStep - openBehind * k_OpenStep);
        }

        /// <summary>The whole column from its last to its front card.</summary>
        public Rect Column(int column, int closed, int open)
        {
            float top = m_Height - k_BoardTop;
            float bottom = Card(column, closed, open, closed, open).y - CardHeight / 2;
            return new Rect(X(column) - CardWidth / 2, bottom, CardWidth, top - bottom);
        }

        /// <summary>The column over or under this point, or -1. The gap between two columns belongs half to each.</summary>
        public int ColumnAt(Vector2 point)
        {
            int column = Mathf.RoundToInt(point.x / k_Pitch + (m_Columns - 1) / 2f);
            return column >= 0 && column < m_Columns ? column : -1;
        }

        /// <summary>Small buttons can be hit a little beside them.</summary>
        public static Rect Touch(Rect area)
        {
            var size = new Vector2(Mathf.Max(area.width, k_MinTouch), Mathf.Max(area.height, k_MinTouch));
            return new Rect(area.center - size / 2, size);
        }

        private float X(int column) => (column - (m_Columns - 1) / 2f) * k_Pitch;

        private Rect FromTop(float x, float y, float width, float height) => new Rect(x - Stage.Width / 2, m_Height - y - height, width, height);

        private static Rect FromBottom(float x, float y, float width, float height) => new Rect(x - Stage.Width / 2, y, width, height);
    }
}
