using System;
using System.Linq;
using Game.Core;
using Game.Runtime;
using NUnit.Framework;
using TMPro;
using UnityEngine;

namespace Game.Tests
{
    public class ThingsScreenTests : MenuTest
    {
        private static readonly SkillId[] s_Bought = { SkillId.Headbutt, SkillId.Peek, SkillId.Vaccine, SkillId.JumpStart };

        private Run Run => Flow.Run;

        [Test]
        public void AThingCanBePutAwayAndTakenAlongAgain()
        {
            Open("Skills", s_Bought);
            Tap("Slot 1");
            Assert.That((Words("About"), Words("Move")), Is.EqualTo(("Smash Destroy a card you pick.", "Put away")));
            Tap("Move");
            Assert.That(Run.SkillBag, Is.EqualTo(new[] { SkillId.Smash, SkillId.Vaccine, SkillId.JumpStart }));
            Assert.That(Words("Move"), Is.EqualTo("Take along"), "it stays picked");
            Tap("Move");
            Assert.That(Run.Skills[1], Is.EqualTo(SkillId.Smash), "in its place again");
        }

        [Test]
        public void ADoubleTapDoesNotUndoItself()
        {
            Open("Skills", s_Bought);
            Tap("Slot 0");
            DoubleTap("Move");
            Assert.That(Words("Move"), Is.EqualTo("Take along"));
            Tap("Move"); // all slots are full again
            Tap("Bag 0");
            DoubleTap("Move");
            Assert.That(Words("Move"), Is.EqualTo("Cancel"));
        }

        [Test]
        public void ADoubleTapPutsAwayAndTakesAlong()
        {
            Open("Skills", SkillId.Headbutt);
            SkillId moved = Run.Skills[1];
            DoubleTap("Slot 1");
            Assert.That(Run.SkillBag, Is.EqualTo(new[] { moved }));
            Assert.That(Words("About"), Does.StartWith(Texts.Name(moved)));
            DoubleTap("Bag 0");
            Assert.That((Run.Skills[1], Run.SkillBag.Count), Is.EqualTo((moved, 0)));
        }

        [Test]
        public void MoreThanTwoQuickTapsCountAsTwo()
        {
            Open("Skills", s_Bought);
            Vector2 slot = Place("Slot 0");
            for (int i = 0; i < 4; i++)
            {
                Tap(slot);
                Flow.Tick(.1f);
            }
            Assert.That(Run.SkillBag.Count, Is.EqualTo(3), "one more than before");
        }

        [Test]
        public void WithFullSlotsADoubleTapOnTheBagOnlyReads()
        {
            Open("Skills", s_Bought);
            SkillId[] before = Run.Skills.ToArray();
            DoubleTap("Bag 1");
            Assert.That(Run.Skills, Is.EqualTo(before));
            Assert.That(Words("Move"), Is.EqualTo("Swap"));
        }

        [Test]
        public void ADoubleTapOnTheSlotToSwapDoesNotPutTheNewOneAway()
        {
            Open("Skills", s_Bought);
            Tap("Bag 1");
            Tap("Move");
            DoubleTap("Slot 2");
            Assert.That(Run.Skills, Does.Contain(SkillId.JumpStart));
            Assert.That((Run.Skills.Count, Run.SkillBag.Count), Is.EqualTo((6, 2)));
        }

        [Test]
        public void EverythingCanBePutAway([Values("Skills", "Items")] string page)
        {
            var run = new Run(HeroClass.Warrior, Element.Poison, 1);
            foreach (SkillDefinition skill in Skills.All.Where(skill => skill.Kind != SkillKind.Class && !run.Skills.Contains(skill.Id)))
                run.Add(skill.Id);
            foreach (ItemId item in Enum.GetValues(typeof(ItemId)))
                run.Add(item);
            Open(page, run);
            for (int i = 0; IsThere("Slot " + i); i++)
            {
                Tap("Slot 0");
                Tap("Move");
            }
            int owned = page == "Skills" ? run.SkillBag.Count : run.ItemBag.Count;
            Assert.That(page == "Skills" ? run.Skills.Count : run.Items.Count, Is.Zero);
            Assert.That(IsThere("Bag " + (owned - 1)), Is.True);
            Bounds last = Look("Bag " + (owned - 1)).GetComponentInChildren<SpriteRenderer>().bounds;
            Assert.That(last.min.y, Is.GreaterThan(Look("Done").GetComponentInChildren<SpriteRenderer>().bounds.max.y));
        }

        [Test]
        public void TheNewSkillHopsWhereItLands()
        {
            Open("Skills", s_Bought);
            Tap("Bag 1");
            Tap("Move");
            Vector3 still = Look("Slot 3").localScale;
            Tap(Place("Slot 0"));
            Flow.Tick(.05f);
            Assert.That(Run.Skills[3], Is.EqualTo(SkillId.JumpStart));
            Assert.That(Screen.Slots[3].IsMarked);
            Assert.That(Look("Slot 3").localScale.x, Is.GreaterThan(still.x));
            Assert.That(Look("Slot 0").localScale.x, Is.EqualTo(still.x), "not where the finger was");
        }

        [Test]
        public void WithFullSlotsATapTellsWhichOneGoesOut()
        {
            Open("Skills", s_Bought);
            Tap("Bag 1");
            Assert.That(Words("Move"), Is.EqualTo("Swap"));
            Tap("Move");
            Assert.That(Words("About"), Is.EqualTo($"Jump-start {Texts.WhichGoesOut}"));
            Assert.That(Screen.Slots.All(slot => slot.IsMarked));
            Tap("Slot 3");
            Assert.That(Run.Skills[3], Is.EqualTo(SkillId.JumpStart), "both are potions");
            Assert.That(Run.SkillBag, Is.EqualTo(new[] { SkillId.Plaster, SkillId.Vaccine }));
            Assert.That(Screen.Slots.Count(slot => slot.IsMarked), Is.EqualTo(1));
            Tap("Slot 4");
            Assert.That(Run.Skills[4], Is.EqualTo(SkillId.BackDoor), "the next tap only reads");
        }

        [Test]
        public void SwappingCanBeCancelled([Values("Move", "Bag 0", "Items")] string way)
        {
            Open("Skills", s_Bought);
            Tap("Bag 1");
            Tap("Move");
            Assert.That(Words("Move"), Is.EqualTo("Cancel"));
            Tap(way);
            if (way == "Items")
                Tap("Skills");
            SkillId[] before = Run.Skills.ToArray();
            Tap("Slot 2");
            Assert.That(Run.Skills, Is.EqualTo(before));
        }

        [Test]
        public void ItemsHaveTheirOwnPage()
        {
            Open("Items");
            Assert.That(IsThere("Bag 0"), Is.False);
            Assert.That(Words("Slot 0"), Is.Empty, "no cost");
            Tap("Slot 0");
            Assert.That(IsThere("Move"), Is.False, "an empty slot");
            Run.Add(ItemId.LastToiletRoll);
            Flow.Current.Refresh();
            Tap("Slot 0");
            Assert.That(Words("About"), Is.EqualTo("Last Toilet Roll Start every fight with 4 armor."));
        }

        [Test]
        public void TheWayOutIsFarFromTheTabs()
        {
            Open("Skills");
            float gap = Look("Done").GetComponentInChildren<SpriteRenderer>().bounds.min.x - Look("Items").GetComponentInChildren<SpriteRenderer>().bounds.max.x;
            Assert.That(gap, Is.GreaterThan(40));
            Tap("Done");
            Assert.That(Words("Title"), Is.EqualTo("Fight 2 of 5"));
        }

        [Test]
        public void EverythingARunCanOwnFits([Values] HeroClass hero, [Values("Skills", "Items")] string page, [Values(Stage.MinHeight, 760)] float height, [Values] Language language)
        {
            Phone = language;
            Start(null, height);
            var run = new Run(hero, Element.Poison, 1) { Gold = 88 };
            foreach (SkillDefinition skill in Skills.All.Where(skill => skill.Kind != SkillKind.Class && !run.Skills.Contains(skill.Id)))
                run.Add(skill.Id);
            foreach (ItemId item in Enum.GetValues(typeof(ItemId)))
                run.Add(item);
            Open(page, run);
            AssertThatEverythingFits("nothing picked", height);
            int owned = page == "Skills" ? run.Skills.Count + run.SkillBag.Count : run.Items.Count + run.ItemBag.Count;
            int seen = 0;
            foreach (string place in new[] { "Slot ", "Bag " })
            {
                for (int i = 0; IsThere(place + i); i++, seen++)
                {
                    Tap(Place(place + i));
                    Flow.Tick(.4f);
                    AssertThatEverythingFits(place + i, height);
                    TextMeshPro words = Look("About").Find("Text").GetComponent<TextMeshPro>();
                    Assert.That(words.transform.TransformPoint(words.textBounds.max).y, Is.LessThan(Look("Move").GetComponentInChildren<SpriteRenderer>().bounds.min.y + 3), "the button covers no words");
                    Bounds thing = Look(place + i).GetComponentInChildren<SpriteRenderer>().bounds;
                    Assert.That(thing.min.y, Is.GreaterThan(Look("Done").GetComponentInChildren<SpriteRenderer>().bounds.max.y));
                    Assert.That(thing.max.x, Is.LessThanOrEqualTo(Stage.Width / 2));
                }
            }
            Assert.That(seen, Is.EqualTo(owned));
        }

        private void DoubleTap(string button)
        {
            Vector2 place = Place(button);
            Tap(place);
            Flow.Tick(.15f);
            Tap(place);
            Wait();
        }

        private ThingsScreen Screen => (ThingsScreen)Flow.Current;

        private void Open(string page, params SkillId[] bought)
        {
            var run = new Run(HeroClass.Warrior, Element.Poison, 1);
            foreach (SkillId id in bought)
                run.Add(id);
            Open(page, run);
        }

        private void Open(string page, Run run)
        {
            Flow.Play(run);
            End(Outcome.Won);
            Tap(new Vector2(0, 300));
            Wait();
            Tap(page);
        }
    }
}
