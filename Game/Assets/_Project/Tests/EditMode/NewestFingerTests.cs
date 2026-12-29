using System.Linq;
using Game.Core;
using Game.Runtime;
using NUnit.Framework;
using UnityEngine;
using TouchPhase = UnityEngine.InputSystem.TouchPhase;

namespace Game.Tests
{
    public class NewestFingerTests : MenuTest
    {
        private static readonly Vector2 s_Grass = new Vector2(-60, 140);

        private NewestFinger m_Fingers;

        private Vector2 Deck => Flow.Table.Layout.Deck.center;
        private Vector2 Shuffle => Flow.Table.Layout.Skill(Flow.Run.Skills.ToList().IndexOf(SkillId.ShuffleAndHope)).center;

        [SetUp]
        public void GoOut()
        {
            Tap("Go");
            Flow.Table.Fight.GainEnergy(CardType.Staff, 9);
            Flow.Table.Refresh();
            Wait();
            Heard.Clear();
            m_Fingers = new NewestFinger(Flow);
        }

        [Test]
        public void ARestingThumbDoesNotBlockTheOtherHand()
        {
            m_Fingers.Follow(1, TouchPhase.Began, s_Grass);
            m_Fingers.Follow(1, TouchPhase.Stationary, s_Grass);
            Assert.That(Heard, Is.Empty);
            m_Fingers.Follow(1, TouchPhase.Stationary, s_Grass);
            m_Fingers.Follow(2, TouchPhase.Began, Deck);
            Assert.That(Heard, Has.Member("Draw"));
            m_Fingers.Follow(2, TouchPhase.Ended, Deck);
            Wait(5);
            Heard.Clear();
            m_Fingers.Follow(3, TouchPhase.Began, Deck);
            Assert.That(Heard, Has.Member("Draw"), "and the next tap too");
        }

        [Test]
        public void TheTapOfTheFirstThumbCountsWhenTheSecondComesBeforeItLeaves()
        {
            int energy = Flow.Table.Fight.Energy(CardType.Staff);
            m_Fingers.Follow(1, TouchPhase.Began, Shuffle);
            Assert.That(Flow.Table.Fight.Energy(CardType.Staff), Is.EqualTo(energy), "a skill is used when the finger goes up");
            m_Fingers.Follow(2, TouchPhase.Began, s_Grass);
            Assert.That(Flow.Table.Fight.Energy(CardType.Staff), Is.LessThan(energy));
            energy = Flow.Table.Fight.Energy(CardType.Staff);
            Wait(5);
            m_Fingers.Follow(1, TouchPhase.Ended, Shuffle);
            Assert.That(Flow.Table.Fight.Energy(CardType.Staff), Is.EqualTo(energy), "only once");
        }

        [Test]
        public void AFingerThatLeavesASkillOrIsTakenAwayByThePhoneUsesNothing([Values] bool isTakenAway)
        {
            int energy = Flow.Table.Fight.Energy(CardType.Staff);
            m_Fingers.Follow(1, TouchPhase.Began, Shuffle);
            m_Fingers.Follow(1, isTakenAway ? TouchPhase.Canceled : TouchPhase.Moved, isTakenAway ? Shuffle : s_Grass);
            Wait(FightScreen.HoldTime + .1f);
            Assert.That(Flow.Table.Hint.Bubble.IsVisible, Is.False, "nobody holds it any more");
            m_Fingers.Follow(1, TouchPhase.Ended, Shuffle);
            Assert.That(Flow.Table.Fight.Energy(CardType.Staff), Is.EqualTo(energy));
        }

        [Test]
        public void ASkillIsUsedWhenItsFingerGoesUp()
        {
            int energy = Flow.Table.Fight.Energy(CardType.Staff);
            m_Fingers.Follow(1, TouchPhase.Began, Shuffle);
            m_Fingers.Follow(1, TouchPhase.Ended, Shuffle);
            Assert.That(Flow.Table.Fight.Energy(CardType.Staff), Is.LessThan(energy));
        }
    }
}
