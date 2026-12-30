using System.Linq;
using Game.Core;
using Game.Runtime;
using NUnit.Framework;
using UnityEngine;

namespace Game.Tests
{
    /// <summary>What is heard and felt, and when.</summary>
    public class FeedbackTests : MenuTest
    {
        [Test]
        public void TheNoteRisesWithTheChainAndTheFullRingIsHeard()
        {
            Begin("9P 5S 4S | 7P 6P 6P", "5P");
            Take(0); // 4
            Take(0); // 5
            Take(1); // 6
            Assert.That(Heard, Is.EqualTo(new[] { "Take_0", "Take_1", "Take_2" }));
            Heard.Clear();
            Take(0);
            Assert.That(Heard, Is.EqualTo(new[] { "No" }), "9 does not fit");
        }

        [Test]
        public void TheFullRingIsHeardWithItsCard()
        {
            Begin("9S 8S 7S 6S 5S", "4P");
            for (int i = 0; i < 4; i++)
                Take(0);
            Assert.That(Heard.Skip(3), Is.EquivalentTo(new[] { "Take_3", "Ring" }));
        }

        [Test]
        public void AnEmptyRingSaysNo()
        {
            Begin("9P | 9P", "5S");
            Tap(Flow.Table.Layout.Element.center);
            Assert.That(Heard, Is.EqualTo(new[] { "No" }));
        }

        [Test]
        public void AHitIsHeardWhenItArrives()
        {
            Begin("9P | 9P", "5S", new EnemyCard("PullOver", EnemyEffect.Damage, damage: 1));
            Tap(Flow.Table.Layout.Deck.center);
            Assert.That(Heard, Is.EqualTo(new[] { "Draw" }));
            while (Flow.Table.Director.Shown.Health == 10)
            {
                Assert.That(Heard, Has.No.Member("Hit"));
                Flow.Tick(.02f);
            }
            Assert.That(Heard, Is.EqualTo(new[] { "Draw", "Enemy", "Hit" }));
        }

        [Test]
        public void TheShieldAndTheLockHaveTheirOwnSounds()
        {
            Begin("9P | 9P", "5S", new EnemyCard("PullOver", EnemyEffect.Damage, damage: 1), new EnemyCard("RoadClosed", EnemyEffect.LockColumn, amount: 2));
            Flow.Table.Fight.GainArmor(5);
            Flow.Table.Refresh();
            Tap(Flow.Table.Layout.Deck.center);
            Wait(3);
            Tap(Flow.Table.Layout.Deck.center);
            Wait(3);
            Assert.That(Heard.Where(name => name != "Draw" && name != "Enemy"), Is.EquivalentTo(new[] { "Shield", "Lock" }));
        }

        [TestCase(SkillId.ExpiredMilk, "Poison")]
        [TestCase(SkillId.ShockingDoorHandle, "Electricity")]
        [TestCase(SkillId.Smash, "Button")]
        public void ASkillSoundsLikeItsElement(SkillId id, string sound)
        {
            Begin("9P 9P 9P 9P | 9P", "5S");
            Flow.Table.Fight.GainEnergy(Skills.Get(id).Type, 20);
            Flow.Table.Refresh();
            Tap(Flow.Table.Layout.Skill(Flow.Table.Fight.Run.Skills.ToList().IndexOf(id)).center);
            Assert.That(Heard, Is.EqualTo(new[] { "Button" }), "it waits for its target");
            Heard.Clear();
            Tap(Flow.Table.Layout.Column(0, 0, 1).center);
            Wait(3);
            Assert.That(Heard[0], Is.EqualTo(sound));
        }

        [Test]
        public void TheLastCardOnlySoundsLikeTheWin()
        {
            Begin("8S 7S 6S 5S", "4P");
            for (int i = 0; i < 3; i++)
                Take(0);
            Heard.Clear();
            Take(0);
            Assert.That(Flow.Table.Fight.Charges, Is.EqualTo(1), "it also fills the ring");
            Assert.That(Heard, Is.EqualTo(new[] { "Win" }));
        }

        [TestCase(Outcome.Won, "Win")]
        [TestCase(Outcome.Lost, "Lose")]
        public void TheEndOfAFightIsHeardOnce(Outcome outcome, string sound)
        {
            Begin("5P", "4S", new EnemyCard("PullOver", EnemyEffect.Damage, damage: 4));
            for (int i = 0; i < 9 && Flow.Table.Fight.Outcome == Outcome.None; i++)
            {
                if (outcome == Outcome.Won)
                    Take(0);
                else
                    Tap(Flow.Table.Layout.Deck.center);
                Wait(2);
            }
            Assert.That(Heard.Count(name => name == sound), Is.EqualTo(1));
            Assert.That(Heard[^1], Is.EqualTo(sound));
        }

        [Test]
        public void ButtonsAreHeardAndSoIsASwipe()
        {
            Tap("Next");
            Assert.That(Heard, Is.EqualTo(new[] { "Button" }));
            Heard.Clear();
            Flow.Current.Press(new Vector2(0, 520));
            Flow.Current.Move(new Vector2(100, 520));
            Flow.Current.Release(new Vector2(100, 520));
            Assert.That(Heard, Is.EqualTo(new[] { "Button" }));
            Heard.Clear();
            Tap(new Vector2(0, 660));
            Assert.That(Heard, Is.Empty, "nothing was hit");
        }

        [TestCase(80, "Gold")]
        [TestCase(0, "No")]
        public void TheShopSoundsLikeGoldOnlyWhenSomethingIsSold(int gold, string sound)
        {
            Tap("Go");
            End(Outcome.Won);
            Tap(new Vector2(0, 300));
            Wait();
            Flow.Run.Gold = gold;
            Tap("Shop");
            Tap(Place("Good 0"));
            Wait();
            Heard.Clear();
            Tap("Buy");
            Assert.That(Heard, Is.EqualTo(new[] { sound }));
        }

        [Test]
        public void TheSoundCanBeSwitchedOffAndStaysOff()
        {
            Tap("Settings");
            Heard.Clear();
            Tap("Sound");
            Tap("Done");
            Tap("Next");
            Assert.That(Heard, Is.Empty);
            Flow.LoseFocus();
            Start(Saved);
            Tap("Settings");
            Assert.That(Heard, Is.Empty);
            Tap("Sound");
            Assert.That(Heard, Is.EqualTo(new[] { "Button" }), "the first thing that is heard again");
        }

        [Test]
        public void AHitIsAKnockAndTheFullRingATick()
        {
            Begin("9S 8S 7S 6S 5S | KS", "4P", new EnemyCard("PullOver", EnemyEffect.Damage, damage: 1));
            for (int i = 0; i < 3; i++)
                Take(0);
            Assert.That(Felt, Is.Empty, "cards are only heard");
            Take(0);
            Assert.That(Felt, Is.EqualTo(new[] { Buzz.Tick }));
            Felt.Clear();
            Tap(Flow.Table.Layout.Deck.center);
            Assert.That(Felt, Is.Empty, "the fist is still on its way");
            Wait(2);
            Assert.That(Felt, Is.EqualTo(new[] { Buzz.Knock }));
        }

        [Test]
        public void TheEndOfARunIsFeltButNotTheEndOfAFight([Values(Outcome.Won, Outcome.Lost)] Outcome outcome)
        {
            Flow.Play(new Run(HeroClass.Warrior, Element.Poison, 1) { FightIndex = outcome == Outcome.Won ? Enemies.All.Count - 2 : 0 });
            Felt.Clear();
            End(outcome);
            if (outcome == Outcome.Won)
            {
                Tap(new Vector2(0, 300));
                Wait();
                Assert.That(Felt, Is.Empty);
                Tap("Fight");
                End(outcome);
            }
            Assert.That(Felt, Is.EqualTo(new[] { Buzz.Knock }));
        }

        [Test]
        public void TheVibrationHasItsOwnSwitch()
        {
            Tap("Settings");
            Tap("Vibration");
            Assert.That(Felt, Is.Empty);
            Flow.LoseFocus();
            Start(Saved);
            Tap("Go");
            End(Outcome.Lost);
            Assert.That(Felt, Is.Empty);
            Assert.That(Heard, Is.Not.Empty);
            Tap("Another");
            Tap("Settings");
            Tap("Vibration");
            Assert.That(Felt, Is.EqualTo(new[] { Buzz.Knock }), "what it is like");
        }

        private void Begin(string columns, string current, params EnemyCard[] deck)
        {
            Flow.Play(new Run(HeroClass.Warrior, Element.Poison, 1));
            Flow.Table.Begin(Boards.Fight(columns, current, enemy: deck.Length == 0 ? null : Boards.Enemy(deck)));
            Wait();
            Heard.Clear();
            Felt.Clear();
        }

        private void Take(int column)
        {
            Tap(Flow.Table.Layout.Column(column, 0, 1).center);
            Wait(.5f);
        }
    }
}
