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
            Progress progress = Progress.FromJson("", Language.English);
            progress.Hero = HeroClass.Rogue;
            progress.Element = Element.Electricity;
            progress.Reach(new Run(HeroClass.Rogue, Element.Poison, 1) { FightIndex = 2 });
            progress = Progress.FromJson(progress.ToJson(), Language.English);
            Assert.That((progress.Hero, progress.Element), Is.EqualTo((HeroClass.Rogue, Element.Electricity)));
            Assert.That((progress.LongestRun(HeroClass.Warrior), progress.LongestRun(HeroClass.Rogue)), Is.EqualTo((0, 3)));
        }

        [Test]
        public void OnlyALongerRunIsKept()
        {
            Progress progress = Progress.FromJson(null, Language.English);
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
            Progress progress = Progress.FromJson("{\"m_LongestRuns\":[1,2,3]}", Language.English);
            Assert.That(progress.ToJson(), Does.Contain("[1,2,3]"));
        }

        [Test]
        public void AnOldMemoryTakesTheLanguageOfThePhone()
        {
            Assert.That(Progress.FromJson("{\"m_Hero\":1}", Language.Turkish).Language, Is.EqualTo(Language.Turkish));
            Assert.That(Progress.FromJson("{\"m_Hero\":1,\"m_Language\":0}", Language.Turkish).Language, Is.EqualTo(Language.English), "it was chosen");
            Assert.That(Progress.FromJson("{\"m_Language\":7}", Language.Turkish).Language, Is.EqualTo(Language.Turkish));
        }

        [TestCase("nonsense")]
        [TestCase("[]")]
        [TestCase("{\"m_Hero\":7,\"m_Element\":9,\"m_LongestRuns\":[]}")]
        [TestCase("{\"m_Element\":0,\"m_LongestRuns\":[-3]}")]
        public void ADamagedMemoryDoesNotStopTheGame(string json)
        {
            Progress progress = Progress.FromJson(json, Language.English);
            Assert.That((progress.Hero, progress.Element), Is.EqualTo((HeroClass.Rogue, Element.Electricity)), "the easiest pair, as on the first start");
            Assert.That(() => Texts.LongestRun(progress.LongestRun(HeroClass.Warrior)) + progress.LongestRun(HeroClass.Rogue), Does.StartWith("No run yet"));
        }

        [Test]
        public void ItRemembersWhichTipsWereFollowed()
        {
            Progress progress = Progress.FromJson("", Language.English);
            progress.Learn(Tip.Draw);
            progress = Progress.FromJson(progress.ToJson(), Language.English);
            Assert.That((progress.Knows(Tip.Draw), progress.Knows(Tip.OneHigherOrLower), progress.Knows(Tip.UseSkill)), Is.EqualTo((true, false, false)));
        }
    }
}
