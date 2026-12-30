using System.Collections.Generic;
using System.Linq;
using Game.Core;
using Game.Runtime;
using NUnit.Framework;
using UnityEngine;

namespace Game.Tests
{
    public class LayoutTests
    {
        // 16:9, the test phone with its camera hole and gesture bar, 21:9, a tablet
        private static readonly object[] s_Screens =
        {
            new object[] { 1080, 1920, 0, 0 },
            new object[] { 1080, 2340, 90, 48 },
            new object[] { 1080, 2520, 110, 48 },
            new object[] { 1600, 2560, 0, 48 }
        };

        private static Stage StageOf(int width, int height, int top, int bottom) =>
            new Stage(new Vector2(width, height), new Rect(0, bottom, width, height - top - bottom));

        [TestCaseSource(nameof(s_Screens))]
        public void TheStageFillsTheSafeArea(int width, int height, int top, int bottom)
        {
            Stage stage = StageOf(width, height, top, bottom);
            Assert.That(stage.Height, Is.GreaterThanOrEqualTo(Stage.MinHeight - .01f));
            Vector2 low = stage.FromScreen(new Vector2(width / 2f, bottom));
            Vector2 high = stage.FromScreen(new Vector2(width, height - top));
            Assert.That(low.x, Is.EqualTo(0).Within(.01f));
            Assert.That(low.y, Is.EqualTo(0).Within(.01f));
            Assert.That(high.x, Is.GreaterThanOrEqualTo(Stage.Width / 2 - .01f));
            Assert.That(high.y, Is.EqualTo(stage.Height).Within(.01f));
        }

        [TestCaseSource(nameof(s_Screens))]
        public void TheCameraShowsAPointWhereTheFingerIs(int width, int height, int top, int bottom)
        {
            Stage stage = StageOf(width, height, top, bottom);
            var camera = new GameObject("Camera").AddComponent<Camera>();
            try
            {
                camera.orthographic = true;
                camera.aspect = (float)width / height;
                stage.Apply(camera);
                Vector3 view = camera.WorldToViewportPoint(stage.FromScreen(new Vector2(200, 700)));
                Assert.That(view.x, Is.EqualTo(200f / width).Within(.001f));
                Assert.That(view.y, Is.EqualTo(700f / height).Within(.001f));
            }
            finally
            {
                Object.DestroyImmediate(camera.gameObject);
            }
        }

        [TestCaseSource(nameof(s_Screens))]
        public void NothingOverlapsOnTheFullestBoard(int width, int height, int top, int bottom)
        {
            float stageHeight = StageOf(width, height, top, bottom).Height;
            var layout = new TableLayout(stageHeight, Fight.MaxColumns);
            var areas = new Dictionary<string, Rect>
            {
                ["enemy"] = layout.Enemy,
                ["enemy card"] = layout.EnemyCard,
                ["enemy deck"] = EnemyDeck(layout),
                ["gold"] = layout.Gold,
                ["settings"] = layout.Settings,
                ["element"] = layout.Element,
                ["heart"] = layout.Heart,
                ["spare"] = layout.Spare,
                ["current"] = layout.Current,
                ["deck"] = layout.Deck
            };
            for (int i = 0; i < Fight.MaxColumns; i++)
                areas["column " + i] = layout.Column(i, Fight.MaxColumnLength - 1, 0);
            for (int i = 0; i < 4; i++)
                areas["energy " + i] = layout.Energy(i);
            for (int i = 0; i < Run.SkillSlots; i++)
                areas["skill " + i] = layout.Skill(i);
            var stage = new Rect(-Stage.Width / 2, 0, Stage.Width, stageHeight);
            var overlaps = new List<string>();
            KeyValuePair<string, Rect>[] all = areas.ToArray();
            for (int i = 0; i < all.Length; i++)
            {
                Rect area = all[i].Value;
                Assert.That(stage.Contains(area.min) && stage.Contains(area.max), $"{all[i].Key} {area} leaves the stage {stage}");
                for (int k = i + 1; k < all.Length; k++)
                {
                    // the open card stands in front of the hand of the enemy
                    bool mayTouch = all[i].Key == "enemy" && all[k].Key == "enemy card" && area.xMax - all[k].Value.xMin <= 10;
                    if (area.Overlaps(all[k].Value) && !mayTouch)
                        overlaps.Add($"{all[i].Key} and {all[k].Key}");
                }
            }
            Assert.That(overlaps, Is.Empty);
        }

        [Test]
        public void TheSkillsStandInTheMiddle([NUnit.Framework.Range(1, Run.SkillSlots)] int count)
        {
            var layout = new TableLayout(Stage.MinHeight, 7, count);
            Assert.That(layout.Skill(0).xMin + layout.Skill(count - 1).xMax, Is.Zero.Within(.01f));
            for (int i = 1; i < count; i++)
                Assert.That(layout.Skill(i).xMin - layout.Skill(i - 1).xMax, Is.EqualTo(6.1f).Within(.01f), "as close as in a full row");
        }

        /// <summary>From its last closed card to the card that comes next.</summary>
        private static Rect EnemyDeck(in TableLayout layout)
        {
            Rect next = layout.Known(0);
            float top = layout.Closed(TableLayout.KnownCards, TableLayout.ClosedCards - 1).yMax;
            return Rect.MinMaxRect(next.xMin, next.yMin, next.xMax, top);
        }

        [Test]
        public void TheNextCardOfTheEnemyLiesInFrontLikeInAColumn()
        {
            var layout = new TableLayout(Stage.MinHeight, 7);
            for (int i = 1; i < TableLayout.KnownCards; i++)
                Assert.That(layout.Known(i).yMax - layout.Known(i - 1).yMax, Is.GreaterThan(layout.Known(i).height * .7f), "most of the picture stays free");
            Assert.That(layout.Closed(0, 0), Is.EqualTo(layout.Known(0)), "nothing is known");
            Assert.That(layout.Closed(3, 0).yMax, Is.GreaterThan(layout.Known(2).yMax), "the closed cards lie behind");
            Assert.That(layout.Gold.yMin - EnemyDeck(layout).yMax, Is.GreaterThan(8), "it does not belong to the gold");
        }

        [Test]
        public void FewerColumnsStandInTheMiddle([NUnit.Framework.Range(1, Fight.MaxColumns)] int columns)
        {
            var layout = new TableLayout(730, columns);
            Assert.That(layout.Column(0, 0, 0).center.x, Is.EqualTo(-layout.Column(columns - 1, 0, 0).center.x).Within(.01f));
            Assert.That(layout.Column(0, 0, 0).width, Is.EqualTo(44));
        }

        [Test]
        public void ACoveredOpenCardShowsItsNumberOnTheShortestStage()
        {
            var layout = new TableLayout(Stage.MinHeight, Fight.MaxColumns);
            float covered = layout.Card(0, 7, 0, 7, 1).y;
            float front = layout.Card(0, 7, 1, 7, 1).y;
            Assert.That(covered - front, Is.GreaterThanOrEqualTo(38), "the tail of the Q ends 35 units below the upper edge, then comes the outline of the next card");
            Assert.That(layout.Column(0, 7, 1).Overlaps(layout.Element), Is.False);
            Assert.That(layout.Card(0, 1, 0, 7, 1).y, Is.LessThan(layout.Card(0, 0, 0, 7, 1).y - 5), "closed cards can still be counted");
        }

        [Test]
        public void ATouchFindsTheNearestColumn()
        {
            var layout = new TableLayout(730, 7);
            for (int i = 0; i < 7; i++)
            {
                Rect column = layout.Column(i, 3, 0);
                Assert.That(layout.ColumnAt(column.center), Is.EqualTo(i));
                Assert.That(layout.ColumnAt(new Vector2(column.xMin - 2, column.center.y)), Is.EqualTo(i), "half of the gap belongs to it");
                Assert.That(layout.ColumnAt(new Vector2(column.xMax + 2, column.center.y)), Is.EqualTo(i));
            }
            Assert.That(new TableLayout(730, 5).ColumnAt(new Vector2(-170, 400)), Is.EqualTo(-1));
            Assert.That(new TableLayout(730, 5).ColumnAt(new Vector2(170, 400)), Is.EqualTo(-1));
        }

        [Test]
        public void EveryButtonIsLargeEnoughForAFinger()
        {
            var layout = new TableLayout(Stage.MinHeight, 7);
            foreach (Rect area in new[] { layout.Element, layout.Spare, layout.Deck, layout.Skill(0) })
                Assert.That(Mathf.Min(TableLayout.Touch(area).width, TableLayout.Touch(area).height), Is.GreaterThanOrEqualTo(44));
        }
    }
}
