using Game.Core;
using Game.Runtime;
using NUnit.Framework;

namespace Game.Tests
{
    public class ProgressTests
    {
        [Test]
        public void ItRemembersTheChoiceAndTheLongestRuns()
        {
            Progress progress = Progress.FromJson("");
            progress.Hero = HeroClass.Rogue;
            progress.Element = Element.Electricity;
            progress.Reach(new Run(HeroClass.Rogue, Element.Poison, 1) { FightIndex = 2 });
            progress = Progress.FromJson(progress.ToJson());
            Assert.That((progress.Hero, progress.Element), Is.EqualTo((HeroClass.Rogue, Element.Electricity)));
            Assert.That((progress.LongestRun(HeroClass.Warrior), progress.LongestRun(HeroClass.Rogue)), Is.EqualTo((0, 3)));
        }

        [Test]
        public void OnlyALongerRunIsKept()
        {
            Progress progress = Progress.FromJson(null);
            foreach (int fight in new[] { 1, 0 })
            {
                progress.Reach(new Run(HeroClass.Warrior, Element.Poison, 1) { FightIndex = fight });
                Assert.That(progress.LongestRun(HeroClass.Warrior), Is.EqualTo(2));
            }
            var won = new Run(HeroClass.Warrior, Element.Poison, 1) { FightIndex = 4 };
            won.StartFight().DestroyRandom(100);
            progress.Reach(won);
            Assert.That(progress.LongestRun(HeroClass.Warrior), Is.EqualTo(6), "further than losing the last fight");
        }

        [Test]
        public void HeroesOfANewerVersionKeepTheirRuns()
        {
            Progress progress = Progress.FromJson("{\"m_LongestRuns\":[1,2,3]}");
            Assert.That(progress.ToJson(), Does.Contain("[1,2,3]"));
        }

        [TestCase("nonsense")]
        [TestCase("[]")]
        [TestCase("{\"m_Hero\":7,\"m_Element\":9,\"m_LongestRuns\":[]}")]
        [TestCase("{\"m_Element\":0,\"m_LongestRuns\":[-3]}")]
        public void ADamagedMemoryDoesNotStopTheGame(string json)
        {
            Progress progress = Progress.FromJson(json);
            Assert.That((progress.Hero, progress.Element), Is.EqualTo((HeroClass.Warrior, Element.Poison)));
            Assert.That(() => Texts.LongestRun(progress.LongestRun(HeroClass.Warrior)) + progress.LongestRun(HeroClass.Rogue), Does.StartWith("No run yet"));
        }
    }
}
