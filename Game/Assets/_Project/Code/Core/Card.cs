namespace Game.Core
{
    public enum CardType
    {
        Sword,
        Staff,
        Potion,
        Mask
    }

    public sealed class Card
    {
        internal Card(int id, int rank, CardType type)
        {
            Id = id;
            Rank = rank;
            Type = type;
        }

        public int Id { get; }

        /// <summary>0 is the ace, 12 the king.</summary>
        public int Rank { get; internal set; }

        public CardType Type { get; }
        public bool IsOpen { get; internal set; }
    }

    /// <summary>The ranks form a circle: king and ace are neighbours.</summary>
    public static class Ranks
    {
        public const int Count = 13;

        public static bool Fits(int a, int b)
        {
            int distance = (a - b + Count) % Count;
            return distance == 1 || distance == Count - 1;
        }

        public static int Near(int rank, GameRandom random) => (rank + (random.Next(2) == 0 ? 1 : Count - 1)) % Count;
    }
}
