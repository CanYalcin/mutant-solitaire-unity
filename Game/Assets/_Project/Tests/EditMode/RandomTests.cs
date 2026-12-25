using System.Linq;
using Game.Core;
using NUnit.Framework;

namespace Game.Tests
{
    public class RandomTests
    {
        [Test]
        public void EveryNumberComesAboutEquallyOften([Values(0u, 1u, 12345u)] uint seed)
        {
            var random = new GameRandom(seed);
            var counts = new int[13];
            for (int i = 0; i < 13000; i++)
                counts[random.Next(13)]++;
            Assert.That(counts, Is.All.InRange(850, 1150));
        }

        [Test]
        public void NeighbouringSeedsStartDifferently()
        {
            int[] first = Enumerable.Range(0, 1300).Select(seed => new GameRandom((uint)seed).Next(13)).ToArray();
            for (int number = 0; number < 13; number++)
                Assert.That(first.Count(n => n == number), Is.InRange(60, 140), number.ToString());
        }

        [Test]
        public void ShufflingKeepsEveryEntry()
        {
            int[] list = Enumerable.Range(0, 52).ToArray();
            new GameRandom(3).Shuffle(list);
            Assert.That(list, Is.EquivalentTo(Enumerable.Range(0, 52)).And.Not.Ordered);
        }

        [Test]
        public void NearIsOneAwayInBothDirections()
        {
            var random = new GameRandom(5);
            int[] near = Enumerable.Range(0, 100).Select(_ => Ranks.Near(0, random)).Distinct().ToArray();
            Assert.That(near, Is.EquivalentTo(new[] { 1, 12 }));
        }
    }
}
