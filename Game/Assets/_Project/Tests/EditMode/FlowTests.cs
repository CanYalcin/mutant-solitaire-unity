using Game.Core;
using Game.Runtime;
using NUnit.Framework;
using UnityEngine;

namespace Game.Tests
{
    public class FlowTests : MenuTest
    {
        [Test]
        public void ADoubleTapOnGoOutDoesNothingOnTheTable()
        {
            var go = new Vector2(25, 50); // there is a skill at this place of the table
            Tap(go);
            Assert.That(Flow.Current, Is.SameAs(Flow.Table));
            Flow.Tick(.1f);
            Flow.Current.Press(go);
            Wait(FightScreen.HoldTime + .1f);
            Assert.That(Flow.Table.Hint.Bubble.IsVisible, Is.False);
            Flow.Current.Release(go);
            Flow.Current.Press(go);
            Wait(FightScreen.HoldTime + .1f);
            Assert.That(Flow.Table.Hint.Bubble.IsVisible, "a later one counts");
        }

        [Test]
        public void ALostRunIsKeptAsTheLongest()
        {
            Tap("Go");
            End(Outcome.Lost);
            Wait(FightScreen.EndTime + FightScreen.ResultTime);
            Tap(new UnityEngine.Vector2(0, 300));
            Wait();
            Start(Saved);
            Assert.That(Words("Longest Run"), Is.EqualTo("Longest run: Fight 1 of 5"));
        }
    }
}
