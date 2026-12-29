using Game.Core;
using Game.Runtime;
using NUnit.Framework;
using UnityEngine;

namespace Game.Tests
{
    public class HeroScreenTests : MenuTest
    {
        private static readonly Vector2 s_Hero = new Vector2(0, 520);

        private HeroClass Hero => Flow.Progress.Hero;

        [Test]
        public void TheChosenHeroAndElementGoOutAndAreRemembered()
        {
            Tap("Next");
            Tap("Electricity");
            Tap("Go");
            Assert.That(Flow.Current, Is.SameAs(Flow.Table));
            Assert.That((Flow.Run.Hero, Flow.Run.Element), Is.EqualTo((HeroClass.Rogue, Element.Electricity)));
            Start(Saved);
            Assert.That((Hero, Flow.Progress.Element), Is.EqualTo((HeroClass.Rogue, Element.Electricity)));
            Assert.That(Words("About"), Does.StartWith("Rogue"));
        }

        [Test]
        public void TheFirstStartOffersTheEasiestPair()
        {
            Start(null);
            Assert.That(Words("About"), Does.StartWith("Rogue"));
            Tap("Go");
            Assert.That((Flow.Run.Hero, Flow.Run.Element), Is.EqualTo((HeroClass.Rogue, Element.Electricity)));
        }

        [Test]
        public void ThereIsNoArrowBesideTheFirstAndTheLastHero()
        {
            Assert.That((IsThere("Previous"), IsThere("Next")), Is.EqualTo((false, true)));
            Tap("Next");
            Assert.That((IsThere("Previous"), IsThere("Next")), Is.EqualTo((true, false)));
        }

        [Test]
        public void ASwipeTurnsOneHeroHoweverFarItGoes()
        {
            Swipe(-300);
            Assert.That(Hero, Is.EqualTo(HeroClass.Rogue));
            Wait();
            Swipe(300);
            Assert.That(Hero, Is.EqualTo(HeroClass.Warrior));
            Wait();
            Assert.That(Flow.Heroes.Hero.localPosition.x, Is.Zero);
        }

        [Test]
        public void TheHeroFollowsTheFingerAndPullsBackAtTheEnd()
        {
            Flow.Current.Press(s_Hero);
            Flow.Current.Move(s_Hero + new Vector2(-30, 0));
            Assert.That(Flow.Heroes.Hero.localPosition.x, Is.EqualTo(-30));
            Flow.Current.Move(s_Hero + new Vector2(100, 0));
            Assert.That(Flow.Heroes.Hero.localPosition.x, Is.EqualTo(30).Within(.01f), "nobody is there");
            Flow.Current.Release(s_Hero + new Vector2(100, 0));
            Wait();
            Assert.That((Hero, Flow.Heroes.Hero.localPosition.x), Is.EqualTo((HeroClass.Warrior, 0f)));
        }

        [Test]
        public void ASwipeThatTheSystemTakesAwayChangesNothing()
        {
            Flow.Current.Press(s_Hero);
            Flow.Current.Move(s_Hero + new Vector2(-100, 0));
            Flow.Current.Move(Vector2.negativeInfinity);
            Wait();
            Assert.That((Hero, Flow.Heroes.Hero.localPosition.x), Is.EqualTo((HeroClass.Warrior, 0f)));
        }

        [Test]
        public void ATapOnAnArrowMayMoveALittle()
        {
            Vector2 arrow = Place("Next");
            Flow.Current.Press(arrow);
            Flow.Current.Move(arrow + new Vector2(-10, 0));
            Flow.Current.Release(arrow + new Vector2(-10, 0));
            Assert.That(Hero, Is.EqualTo(HeroClass.Rogue));
        }

        [Test]
        public void WithoutAnimationsTheHeroIsThereAtOnce()
        {
            MotionSetting.IsReduced = true;
            Tap(Place("Next"));
            Assert.That(Flow.Heroes.Hero.localPosition.x, Is.Zero);
        }

        [Test]
        public void LeavingAButtonTakesTheTapBack()
        {
            Vector2 go = Place("Go");
            Flow.Current.Press(go);
            Assert.That(Look("Go").localScale.x, Is.LessThan(1), "it can be felt");
            Flow.Current.Move(go + new Vector2(0, 80));
            Assert.That(Look("Go").localScale.x, Is.EqualTo(1));
            Flow.Current.Release(go);
            Assert.That(Flow.Current, Is.SameAs(Flow.Heroes));
        }

        [Test]
        public void TheLoopWaitsForTheEyeAndThenFillsTheRingAndHits()
        {
            Start(null);
            ElementDemo demo = Flow.Heroes.Demo;
            Assert.That(demo.FullParts, Is.Zero, "the hero is looked at first");
            int most = 0;
            for (int i = 0; i < 300 && !demo.IsHit; i++)
            {
                Wait(.02f);
                most = Mathf.Max(most, demo.FullParts);
            }
            Assert.That((most, demo.IsHit, demo.FullParts), Is.EqualTo((Fight.CardsPerCharge, true, 0)));
            Wait(3);
            Assert.That(demo.IsHit, Is.False, "it begins again");
        }

        [Test]
        public void EverythingFits([Values(Stage.MinHeight, 760)] float height, [Values(0, 3, 6)] int longest, [Values] Language language)
        {
            Phone = language;
            Start($"{{\"m_Hero\":0,\"m_Element\":1,\"m_LongestRuns\":[{longest},{longest}]}}", height);
            foreach (string next in new[] { "Electricity", "Next", "Poison" })
            {
                AssertThatEverythingFits(next, height);
                Tap(next);
            }
            AssertThatEverythingFits("Rogue", height);
        }

        private void Swipe(float way)
        {
            Flow.Current.Press(s_Hero);
            for (int i = 1; i <= 10; i++)
                Flow.Current.Move(s_Hero + new Vector2(way * i / 10, 0));
            Flow.Current.Release(s_Hero + new Vector2(way, 0));
        }
    }
}
