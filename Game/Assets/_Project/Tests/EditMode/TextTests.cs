using System;
using System.Collections.Generic;
using System.Linq;
using Game.Core;
using Game.Runtime;
using NUnit.Framework;
using TMPro;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Game.Tests
{
    public class TextTests
    {
        private static IEnumerable<EnemyCard> Cards => Enemies.All.SelectMany(enemy => enemy.Deck);
        private static IEnumerable<SkillId> Ids => (SkillId[])Enum.GetValues(typeof(SkillId));

        private GameObject m_Root;

        [SetUp]
        public void SetUp() => m_Root = new GameObject("Table");

        [TearDown]
        public void TearDown() => Object.DestroyImmediate(m_Root);

        [Test]
        public void EverySkillHasItsOwnName() => Assert.That(Ids.Select(Texts.Name), Is.Unique);

        [Test]
        public void EveryEnemyCardHasItsOwnName() => Assert.That(Cards.Select(Texts.Name), Is.Unique);

        [Test]
        public void TheTextsOfSkillsHaveTheNumbersOfTheRules()
        {
            foreach (SkillDefinition skill in Skills.All)
            {
                foreach (int amount in new[] { skill.Amount, skill.MatchedAmount }.Where(amount => amount > 0))
                {
                    if (skill.Id != SkillId.FakeCharger) // there it only means yes
                        Assert.That(Texts.Effect(skill.Id, amount), Does.Contain(amount.ToString()));
                }
                if (skill.MatchedAmount > 0)
                    Assert.That(Texts.Effect(skill.Id, skill.MatchedAmount), Is.Not.EqualTo(Texts.Effect(skill.Id, skill.Amount)));
            }
        }

        [Test]
        public void TheTextsPromiseNoMoreThanTheRules()
        {
            Assert.That(Texts.Effect(SkillId.AnyCard, 0), Does.Contain("draw"), "a draw ends it");
            Assert.That(Texts.Effect(SkillId.Headbutt, 0), Does.Contain("not locked"));
            Assert.That(Texts.Effect(SkillId.Vaccine, 3), Does.Contain("no damage on it"), "cards that take gold or hurt are not stopped");
            Assert.That(Texts.Effect(SkillId.ShockingDoorHandle, 1), Does.Not.Contain("cards"));
        }

        [Test]
        public void TheTextsOfEnemyCardsHaveTheNumbersOfTheRules()
        {
            foreach (EnemyCard card in Cards)
            {
                string text = Texts.Effect(card, 0);
                if (card.Amount > 0)
                    Assert.That(text, Does.Contain(card.Amount.ToString()), card.Id);
                if (card.Damage > 0)
                {
                    Assert.That(text, Does.Contain($"{card.Damage} damage"), card.Id);
                    Assert.That(Texts.Effect(card, 2), Does.Contain($"{card.Damage + 2} damage"), card.Id);
                }
            }
        }

        [Test]
        public void EveryTextFitsItsBubble()
        {
            Painter painter = TableViewTests.PainterFor(m_Root);
            var layout = new TableLayout(Stage.MinHeight, 7);
            var bubble = new BubbleView(painter, "Bubble", layout.Bubble.width, isHint: false);
            foreach (EnemyCard card in Cards)
            {
                bubble.Show(new Vector2(layout.Bubble.xMin, layout.Bubble.yMax), 0, Texts.Name(card), $"{Texts.Effect(card, 2)}. {Texts.NothingHappens}");
                Assert.That(bubble.Area.yMin, Is.GreaterThanOrEqualTo(layout.Bubble.yMin), card.Id);
                AssertThatNothingIsCut(card.Id);
                bubble.Show(new Vector2(layout.Bubble.xMin, layout.Bubble.yMax), 0, Texts.Name(card), Texts.Effect(card, 2), EnemyView.ClockRoom);
                Assert.That(bubble.Area.yMin, Is.GreaterThanOrEqualTo(layout.Bubble.yMin), card.Id);
            }
            var hint = new BubbleView(painter, "Hint", HintView.Width, isHint: true);
            foreach (SkillId id in Ids)
            {
                hint.Show(Vector2.zero, 0, Texts.Name(id), Texts.Effect(id, Skills.Get(id).MatchedAmount));
                Assert.That(hint.Area.height, Is.LessThan(110), id.ToString());
                AssertThatNothingIsCut(id.ToString());
            }
        }

        [Test]
        public void TheHourglassCoversNoText()
        {
            var layout = new TableLayout(Stage.MinHeight, 7);
            var enemy = new EnemyView(TableViewTests.PainterFor(m_Root));
            foreach (EnemyCard card in Cards)
            {
                Fight fight = Boards.Fight("9H | 9H", "5S", enemy: Boards.Enemy(new EnemyCard(card.Id, card.Effect, card.Amount, card.Damage, wait: 1)));
                Assert.That(fight.Draw());
                var shown = new ShownFight(fight);
                enemy.Show(shown, layout);
                foreach (FightEvent happened in fight.Events)
                    enemy.Hear(happened, layout);
                enemy.Show(shown, layout);
                enemy.Tick(1);
                Transform clock = m_Root.transform.Find("Enemy/Clock");
                TextMeshPro text = m_Root.transform.Find("Bubble/Text").GetComponent<TextMeshPro>();
                text.ForceMeshUpdate();
                float bottom = text.transform.TransformPoint(text.textBounds.min).y;
                Assert.That(clock.GetComponent<SpriteRenderer>().bounds.max.y, Is.LessThan(bottom + 2), card.Id);
            }
        }

        [Test]
        public void TheLongestNamesFitTheListOfKnownCards()
        {
            var layout = new TableLayout(Stage.MinHeight, 7);
            var enemy = new EnemyView(TableViewTests.PainterFor(m_Root));
            foreach (EnemyCard card in Cards)
            {
                Fight fight = Boards.Fight("9H | 9H", "5S", enemy: Boards.Enemy(card));
                fight.ShowFuture(3);
                enemy.Show(new ShownFight(fight), layout);
                enemy.Known.ForceMeshUpdate();
                Bounds bounds = enemy.Known.bounds;
                Vector2 place = enemy.Known.transform.localPosition;
                Assert.That(enemy.Known.fontSize, Is.GreaterThan(10.4f), card.Id);
                Assert.That(enemy.Known.text, Does.StartWith("1. " + Texts.Name(card)));
                Assert.That(bounds.size.x, Is.LessThanOrEqualTo(layout.Known.width - 11), card.Id);
                Assert.That(place.y + bounds.max.y, Is.LessThan(layout.Known.yMax - 2), card.Id);
                Assert.That(place.y + bounds.min.y, Is.GreaterThan(layout.Known.yMin + 2), card.Id);
            }
        }

        private void AssertThatNothingIsCut(string id)
        {
            foreach (TextMeshPro text in m_Root.GetComponentsInChildren<TextMeshPro>())
            {
                if (!text.enabled)
                    continue;
                text.ForceMeshUpdate();
                Assert.That(text.textBounds.size.x, Is.LessThanOrEqualTo(text.rectTransform.rect.width + .5f), id);
                Assert.That(text.textBounds.size.y, Is.LessThanOrEqualTo(text.rectTransform.rect.height + 2), id);
            }
        }
    }
}
