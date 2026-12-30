using System.Collections.Generic;
using System.Linq;
using Game.Core;
using Game.Runtime;
using NUnit.Framework;
using TMPro;
using UnityEngine;

namespace Game.Tests
{
    /// <summary>The whole game without its scene, played by taps.</summary>
    public abstract class MenuTest
    {
        /// <summary>The first hero in the row with the first element, before any run.</summary>
        internal const string Warrior = "{\"m_Hero\":0,\"m_Element\":1}";

        private GameObject m_Root;

        internal Flow Flow { get; private set; }
        internal string Saved { get; private set; }

        /// <summary>The names of the sounds that were played.</summary>
        internal List<string> Heard { get; } = new List<string>();

        internal List<Buzz> Felt { get; } = new List<Buzz>();

        /// <summary>The language of the phone.</summary>
        internal Language Phone { get; set; }

        [SetUp]
        public void SetUp()
        {
            Random.InitState(1); // the game deals by chance, and a rare deal has no card for the test
            Saved = null;
            Phone = Language.English;
            Start(Warrior);
        }

        [TearDown]
        public void TearDown()
        {
            MotionSetting.IsReduced = false;
            Texts.Language = Language.English;
            Object.DestroyImmediate(m_Root);
        }

        /// <summary>Starts the game again.</summary>
        internal void Start(string saved, float height = Stage.MinHeight)
        {
            Object.DestroyImmediate(m_Root);
            Heard.Clear();
            Felt.Clear();
            m_Root = new GameObject("Game");
            Flow = new Flow(TableViewTests.PainterFor(m_Root), Phone, saved, json => Saved = json, SoundTests.Sounds, clip => Heard.Add(clip.name), Felt.Add);
            Flow.Resize(height);
            Wait();
        }

        internal void Wait(float seconds = 1)
        {
            for (float left = seconds; left > 0; left -= .02f)
                Flow.Tick(.02f);
        }

        internal void Tap(Vector2 point)
        {
            Flow.Current.Press(point);
            Flow.Current.Release(point);
        }

        /// <summary>Taps on the button with this name on the shown screen and waits until the next tap counts.</summary>
        internal void Tap(string button)
        {
            Tap(Place(button));
            Wait();
        }

        internal Vector2 Place(string button) => Look(button).position;

        internal int Count() => m_Root.GetComponentsInChildren<Transform>(true).Length;

        internal bool IsThere(string name) => Find(name) != null;

        internal Transform Look(string name)
        {
            Transform found = Find(name);
            Assert.That(found, Is.Not.Null, name);
            return found;
        }

        internal string Words(string box) => string.Join(" ", Look(box).GetComponentsInChildren<TextMeshPro>().Where(text => text.enabled).Select(text => text.text));

        /// <summary>Wins or loses the fight that is shown and waits for what follows.</summary>
        internal void End(Outcome outcome)
        {
            Fight fight = Flow.Table.Fight;
            while (fight.Outcome == Outcome.None)
            {
                if (outcome == Outcome.Won)
                    fight.DestroyRandom(1);
                else
                    fight.Draw();
            }
            Assert.That(fight.Outcome, Is.EqualTo(outcome));
            Flow.Table.Refresh();
            Wait(2);
        }

        /// <summary>Every word that is shown lies on the stage and in its own box.</summary>
        internal void AssertThatEverythingFits(string what, float height = Stage.MinHeight)
        {
            foreach (TextMeshPro text in m_Root.GetComponentsInChildren<TextMeshPro>())
            {
                if (!text.enabled || text.text == "")
                    continue;
                text.ForceMeshUpdate();
                var bounds = new Bounds();
                bounds.SetMinMax(text.transform.TransformPoint(text.textBounds.min), text.transform.TransformPoint(text.textBounds.max));
                string message = $"{what}: \"{text.text}\" {bounds}";
                Assert.That(bounds.min.x, Is.GreaterThanOrEqualTo(-Stage.Width / 2), message);
                Assert.That(bounds.max.x, Is.LessThanOrEqualTo(Stage.Width / 2), message);
                Assert.That(bounds.min.y, Is.GreaterThanOrEqualTo(0), message);
                Assert.That(bounds.max.y, Is.LessThanOrEqualTo(height), message);
                Transform parent = text.transform.parent;
                Transform boxOfButton = parent.Find("Box");
                if (!(boxOfButton != null ? boxOfButton : parent).TryGetComponent(out SpriteRenderer box))
                    continue;
                float outline = boxOfButton != null ? 4 : 0;
                Assert.That(bounds.min.x, Is.GreaterThanOrEqualTo(box.bounds.min.x + outline), message + " in " + box.bounds);
                Assert.That(bounds.max.x, Is.LessThanOrEqualTo(box.bounds.max.x - outline), message + " in " + box.bounds);
                Assert.That(bounds.min.y, Is.GreaterThanOrEqualTo(box.bounds.min.y), message + " in " + box.bounds);
                Assert.That(bounds.max.y, Is.LessThanOrEqualTo(box.bounds.max.y), message + " in " + box.bounds);
            }
            AssertThatTheCornersAreFree(what);
            AssertThatTheTitleLeavesTheUpperRightCorner(what);
        }

        private void AssertThatTheTitleLeavesTheUpperRightCorner(string what)
        {
            foreach (string name in new[] { "Gold", "Settings" })
            {
                if (IsThere("Title") && IsThere(name))
                    Assert.That(Look("Title").GetComponent<TextMeshPro>().textBounds.max.x + Place("Title").x, Is.LessThan(Look(name).GetComponentInChildren<SpriteRenderer>().bounds.min.x), $"{what}: {name}");
            }
        }

        /// <summary>The ball of the thumb touches the lower corners when the phone lies in the hand.</summary>
        private void AssertThatTheCornersAreFree(string what)
        {
            foreach (SpriteRenderer box in m_Root.GetComponentsInChildren<SpriteRenderer>().Where(box => box.name == "Box" && box.bounds.max.y < 150))
            {
                string message = $"{what}: {box.transform.parent.name} {box.bounds}";
                Assert.That(box.bounds.min.y, Is.GreaterThanOrEqualTo(30), message);
                Assert.That(box.bounds.min.x, Is.GreaterThanOrEqualTo(20 - Stage.Width / 2), message);
                Assert.That(box.bounds.max.x, Is.LessThanOrEqualTo(Stage.Width / 2 - 20), message);
            }
        }

        private Transform Find(string name) => m_Root.GetComponentsInChildren<Transform>().FirstOrDefault(child => child.name == name);
    }
}
