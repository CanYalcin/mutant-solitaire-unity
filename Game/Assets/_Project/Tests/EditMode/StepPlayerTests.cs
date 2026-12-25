using System.Collections.Generic;
using System.Linq;
using Game.Core;
using Game.Runtime;
using NUnit.Framework;

namespace Game.Tests
{
    public class StepPlayerTests
    {
        private readonly List<string> m_Log = new List<string>();
        private StepPlayer m_Player;

        [SetUp]
        public void SetUp()
        {
            m_Log.Clear();
            m_Player = new StepPlayer((e, lead) => m_Log.Add($"start {e.Kind}"), e => m_Log.Add($"land {e.Kind}"), () => m_Log.Add("end"));
        }

        [Test]
        public void AHitHurtsWhenItArrives()
        {
            m_Player.Play(new[] { new FightEvent(FightEventKind.Hurt), new FightEvent(FightEventKind.NothingHappened) });
            m_Player.Tick(.1f);
            Assert.That(m_Log, Is.EqualTo(new[] { "start Hurt" }));
            m_Player.Tick(.11f);
            Assert.That(m_Log, Is.EqualTo(new[] { "start Hurt", "land Hurt" }));
            m_Player.Tick(1);
            Assert.That(m_Log.Skip(2), Is.EqualTo(new[] { "start NothingHappened", "land NothingHappened", "end" }));
            Assert.That(m_Player.IsBusy, Is.False);
        }

        [Test]
        public void StepsWithoutATimeOfTheirOwnComeAtOnce()
        {
            m_Player.Play(new[] { new FightEvent(FightEventKind.ChainEnded), new FightEvent(FightEventKind.EnergyGained) });
            Assert.That(m_Log[^1], Is.EqualTo("end"));
        }

        /// <summary>The longest thing every enemy can do, with a shield in the way.</summary>
        [Test]
        public void ATurnIsShorterThanASecondForAPlayerWhoKnowsTheCard()
        {
            foreach (EnemyDefinition enemy in Enemies.All)
            {
                for (uint seed = 0; seed < 20; seed++)
                {
                    Fight fight = Boards.Fight(new Run(HeroClass.Rogue, Element.Poison, seed), "9H 9H | 9H 9H | 9H 9H | 9H | 9H | 9H | 9H", "5S", enemy);
                    for (int turn = 0; turn < 20 && fight.Outcome == Outcome.None; turn++)
                    {
                        fight.GainArmor(1);
                        fight.Heal(9);
                        fight.Draw();
                        string card = string.Join(", ", fight.Events.Select(e => $"{e.Kind} {e.EnemyCard?.Id}"));
                        Seconds(fight.Events); // the first time
                        Assert.That(Seconds(fight.Events), Is.LessThanOrEqualTo(1.01f), card);
                        Assert.That(Seconds(fight.Events, isHurried: true), Is.LessThanOrEqualTo(.2f), card);
                    }
                }
            }
        }

        [Test]
        public void SkillsAndElementsAreShort()
        {
            var random = new GameRandom(4);
            for (uint seed = 0; seed < 200; seed++)
            {
                Fight fight = Boards.Fight(new Run(HeroClass.Rogue, seed % 2 == 0 ? Element.Poison : Element.Electricity, seed), "9H 9H 9H 9H 9H | 9H 9H 9H | 9H 9H | 9H 9H | 9H 9H | 9H 9H", "5S");
                for (int i = 0; i < 4; i++)
                    fight.GainEnergy((CardType)i, 9);
                if (fight.Cast((SkillId)random.Next(Skills.All.Count), random.Next(6)))
                    Assert.That(Seconds(fight.Events), Is.LessThanOrEqualTo(1.3f), ((SkillId)fight.Events[0].Id).ToString());
            }
        }

        [Test]
        public void ACardThatIsNewToThePlayerCanBeReadLonger()
        {
            var card = new EnemyCard("PullOver", EnemyEffect.Damage, damage: 1);
            var played = new[] { new FightEvent(FightEventKind.EnemyPlayed, enemyCard: card) };
            float first = Seconds(played);
            Assert.That(first, Is.EqualTo(2 * Seconds(played)).Within(.03f));
            m_Player.Forget();
            Assert.That(Seconds(played), Is.EqualTo(first).Within(.03f));
        }

        private float Seconds(IReadOnlyList<FightEvent> events, bool isHurried = false)
        {
            m_Player.Play(events);
            if (isHurried)
                m_Player.Hurry();
            float seconds = 0;
            while (m_Player.IsBusy)
            {
                m_Player.Tick(.01f * m_Player.Speed);
                seconds += .01f;
            }
            return seconds;
        }
    }
}
