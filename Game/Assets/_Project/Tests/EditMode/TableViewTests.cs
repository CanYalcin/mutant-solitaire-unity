using System.Collections.Generic;
using System.Linq;
using Game.Balance;
using Game.Core;
using Game.Runtime;
using NUnit.Framework;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.TestTools.Constraints;
using Is = NUnit.Framework.Is;

namespace Game.Tests
{
    public class TableViewTests
    {
        private static readonly TableLayout s_Seven = new TableLayout(730, 7);

        private GameObject m_Root;
        private TableView m_Table;
        private ShownFight m_Shown;

        private static ArtSet Art => AssetDatabase.LoadAssetAtPath<ArtSet>("Assets/_Project/Art/ArtSet.asset");

        internal static Painter PainterFor(GameObject root) => new Painter(Art, Font("ExtraBold"), Font("SemiBold"), root.transform);

        internal static TMP_FontAsset Font(string weight) => AssetDatabase.LoadAssetAtPath<TMP_FontAsset>($"Assets/_Project/Fonts/Baloo2-{weight} SDF.asset");

        [SetUp]
        public void SetUp()
        {
            m_Root = new GameObject("Table");
            m_Shown = null;
            m_Table = new TableView(PainterFor(m_Root));
        }

        [TearDown]
        public void TearDown() => Object.DestroyImmediate(m_Root);

        [Test]
        public void EveryCardHasOneViewAtItsPlace([NUnit.Framework.Range(0, 4)] int enemy, [Values] HeroClass hero)
        {
            var run = new Run(hero, Element.Electricity, (uint)enemy + 7);
            foreach (SkillId id in new[] { SkillId.Peek, SkillId.ShockingDoorHandle })
                run.Wear(id);
            var bot = new Bot(false, new GameRandom(3));
            for (int k = 0; k < 6; k++)
            {
                var fight = new Fight(run, Enemies.All[enemy]);
                var layout = new TableLayout(730, fight.ColumnCount);
                Show(fight, layout, null);
                for (int i = 0; i < 40 && fight.Outcome == Outcome.None; i++)
                {
                    Assert.That(bot.Act(fight));
                    Show(fight, layout, null);
                    m_Table.Tick(.05f); // the next command comes while the cards still move
                }
                m_Table.Tick(CardView.GlideTime);
                Check(layout);
            }
        }

        [Test]
        public void TheCardThatFitsAnythingShowsAQuestionMarkForItsNumber()
        {
            Fight fight = Boards.Fight("4P 9M | 6P", "5S", HeroClass.Rogue);
            Show(fight, s_Seven, null);
            Assert.That(InHand(fight), Is.EqualTo("Card_Sword_4"));
            fight.LetNextFit();
            Show(fight, s_Seven, null);
            Assert.That(InHand(fight), Is.EqualTo("Card_Sword_Any"));
            Assert.That(m_Table.Views.Single(view => view.Card.Id == fight.Spare.Id).Sprite.name, Does.Not.EndWith("Any"), "only the current card");
            Assert.That(fight.SwapSpare());
            Show(fight, s_Seven, null);
            Assert.That(InHand(fight), Does.EndWith("Any"));
            Assert.That(m_Table.Views.Single(view => view.Card.Id == fight.Spare.Id).Sprite.name, Is.EqualTo("Card_Sword_4"));
            Assert.That(fight.Take(0));
            Show(fight, s_Seven, null);
            Assert.That(InHand(fight), Is.EqualTo("Card_Mask_8"));
        }

        private string InHand(Fight fight) => m_Table.Views.Single(view => view.Card.Id == fight.Current.Id).Sprite.name;

        [Test]
        public void TheOldCardStaysUntilTheNewOneCoversIt()
        {
            Fight fight = Boards.Fight("4P | 6P", "5S");
            Show(fight, s_Seven, null);
            Card old = fight.Current;
            Assert.That(fight.Take(0));
            Show(fight, s_Seven, null);
            Assert.That(m_Table.Views.Any(view => view.Card.Id == old.Id));
            m_Table.Tick(CardView.GlideTime + .01f);
            Assert.That(m_Table.Views.Any(view => view.Card.Id == old.Id), Is.False);
        }

        [Test]
        public void ADestroyedCardIsGoneAfterAMoment([Values] bool melts)
        {
            Fight fight = Boards.Fight("9P | 9S | 9M", "5S");
            Show(fight, s_Seven, null);
            m_Table.IsMelting = melts;
            fight.Destroy(1);
            Show(fight, s_Seven, null);
            m_Table.Tick(CardView.GlideTime / 2);
            Assert.That(m_Table.Views.Count, Is.EqualTo(4));
            m_Table.Tick(CardView.GlideTime / 2 + .01f);
            Assert.That(m_Table.Views.Count, Is.EqualTo(3));
            Assert.That(m_Table.ColumnAt(s_Seven.Column(1, 0, 0).center, s_Seven), Is.EqualTo(-1));
        }

        [Test]
        public void NoCardOfAnotherFightStays()
        {
            Fight first = Boards.Fight("4P 4P 4P | 6P | 9S", "5S");
            Show(first, s_Seven, null);
            Assert.That(first.Take(0));
            Show(first, s_Seven, null);
            Fight second = Boards.Fight("9S", "5S");
            Show(second, s_Seven, null);
            Assert.That(m_Table.Views.Select(view => view.Card), Is.EquivalentTo(new[] { m_Shown.Current, m_Shown.Column(0)[0] }));
        }

        [Test]
        public void TheLockAndItsKeyLieOnTheRightCards()
        {
            Fight fight = Boards.Fight("9P | 9S", "5S", enemy: Boards.Enemy(new EnemyCard("Lock", EnemyEffect.LockColumn, amount: 2)));
            Show(fight, s_Seven, null);
            Assert.That(Visible("Lock").Concat(Visible("Key")), Is.Empty);
            Assert.That(fight.Draw());
            Show(fight, s_Seven, null);
            m_Table.Tick(1);
            int locked = fight.LockedFor(0) > 0 ? 0 : 1;
            Assert.That(Visible("Lock").Single().transform.position.x, Is.EqualTo(s_Seven.Card(locked, 0, 0, 0, 0).x).Within(.01f));
            Assert.That(Visible("Key").Single().transform.position.x, Is.EqualTo(s_Seven.Card(1 - locked, 0, 0, 0, 0).x).Within(.01f));
            Assert.That(Visible("Lock").Single().GetComponentInChildren<TextMeshPro>().text, Is.EqualTo("2"));
        }

        [Test]
        public void ASkillFramesTheCardsItCanPick()
        {
            Fight fight = Boards.Fight("9P 9P | 9S | 9M 9M", "5S");
            Show(fight, s_Seven, SkillId.BackDoor);
            Assert.That(Visible("Target").Count(), Is.EqualTo(2));
            Show(fight, s_Seven, null);
            Assert.That(Visible("Target"), Is.Empty);
        }

        [Test]
        public void AllPicturesAreDrawnTogether()
        {
            Show(Boards.Fight("9P | 9S", "5S"), s_Seven, null);
            foreach (SpriteRenderer picture in m_Root.GetComponentsInChildren<SpriteRenderer>())
                Assert.That(picture.sharedMaterial.shader.name, Is.EqualTo("Sprites/Default"), "the materials of the render pipeline need one draw call for every picture");
        }

        [Test]
        public void TakingCardsAllocatesNothing()
        {
            Fight fight = Boards.Fight("6P 5P 6P 4P | 4S 5S 4S 5S", "5S");
            Show(fight, s_Seven, null);
            for (int i = 0; i < 2; i++)
            {
                Take(fight);
                m_Table.Tick(1);
            }
            Assert.That(() => Take(fight), UnityEngine.TestTools.Constraints.Is.Not.AllocatingGCMemory());
        }

        /// <summary>Like the screen: only the events move the shown copy.</summary>
        private void Show(Fight fight, TableLayout layout, SkillId? aimed)
        {
            if (m_Shown?.Fight != fight)
                m_Shown = new ShownFight(fight);
            else
            {
                for (int i = 0; i < fight.Events.Count; i++)
                    m_Shown.Apply(fight.Events[i]);
            }
            m_Table.Show(m_Shown, layout, aimed);
        }

        private void Take(Fight fight)
        {
            if (!fight.Take(0) && !fight.Take(1))
                throw new System.InvalidOperationException("no card fits");
            Show(fight, s_Seven, null);
            m_Table.Tick(.016f);
        }

        private IEnumerable<SpriteRenderer> Visible(string name) => m_Root.GetComponentsInChildren<SpriteRenderer>().Where(picture => picture.name == name && picture.enabled);

        private void Check(TableLayout layout)
        {
            ShownFight fight = m_Shown;
            var places = new Dictionary<Card, Vector2> { [fight.Current] = layout.Current.center };
            if (fight.Spare != null)
                places[fight.Spare] = layout.Spare.center;
            for (int i = 0; i < fight.ColumnCount; i++)
            {
                IReadOnlyList<Card> cards = fight.Column(i);
                int open = cards.Take(cards.Count - 1).Count(card => card.IsOpen);
                for (int k = 0; k < cards.Count; k++)
                {
                    int openBehind = cards.Take(k).Count(card => card.IsOpen);
                    places[cards[k]] = layout.Card(i, k - openBehind, openBehind, cards.Count - 1 - open, open);
                }
            }
            Assert.That(m_Table.Views.Select(view => view.Card), Is.EquivalentTo(places.Keys));
            Assert.That(Visible("Card").Count(), Is.EqualTo(places.Count));
            foreach (CardView view in m_Table.Views)
            {
                Assert.That(Vector2.Distance(view.Position, places[view.Card]), Is.LessThan(.01f));
                bool isAny = view.Card == fight.Current && fight.NextFitsAnything;
                Assert.That(view.Sprite, Is.EqualTo(isAny ? Art.AnyFace(view.Card.Type) : view.Card.IsOpen ? Art.Face(view.Card.Type, view.Card.Rank) : Art.EnemyBack));
            }
        }
    }
}
