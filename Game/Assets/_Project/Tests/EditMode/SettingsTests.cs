using System.Linq;
using Game.Core;
using Game.Runtime;
using NUnit.Framework;
using TMPro;

namespace Game.Tests
{
    public class SettingsTests : MenuTest
    {
        [Test]
        public void TheWholeLicenceOfTheFontCanBeRead([Values(Stage.MinHeight, 760)] float height, [Values] Language language)
        {
            Phone = language;
            Start(null, height);
            Tap("Settings");
            AssertThatEverythingFits("settings", height);
            Tap("Licences");
            TextMeshPro text = ((TextScreen)Flow.Current).Text;
            Assert.That(text.text, Does.Contain("The Baloo 2 Project Authors").And.Contain("OTHER DEALINGS IN THE FONT SOFTWARE."));
            Assert.That(text.text, Does.Contain("\nPREAMBLE\nThe goals of the Open Font License (OFL) are to stimulate worldwide development of"), "paragraphs instead of short lines");
            Assert.That(text.text.Where(letter => letter > ' ' && !text.font.HasCharacter(letter)).Distinct(), Is.Empty);
            int pages = 1;
            Assert.That(IsThere("Previous"), Is.False);
            AssertThatEverythingFits("page 1", height);
            for (; IsThere("Next"); pages++)
            {
                Tap("Next");
                AssertThatEverythingFits("page " + (pages + 1), height);
            }
            Assert.That(pages, Is.EqualTo(text.textInfo.pageCount).And.GreaterThan(1));
            Assert.That(Words("Number"), Is.EqualTo($"{pages} / {pages}"));
            Tap("Back");
            Tap("Done");
            Assert.That(Flow.Current, Is.SameAs(Flow.Heroes));
        }

        [Test]
        public void TheFirstStartSpeaksTheLanguageOfThePhone([Values] Language language)
        {
            Phone = language;
            Start(null);
            Assert.That(Words("Title"), Is.EqualTo(language == Language.Turkish ? "Sokağa kim çıkıyor?" : "Who goes out?"));
        }

        [Test]
        public void ALanguageIsChosenAtOnceAndKept()
        {
            Tap("Next");
            Tap("Settings");
            Tap("Turkish");
            Assert.That((Words("Title"), Words("Done")), Is.EqualTo(("Ayarlar", "Tamam")));
            Assert.That((Words("English"), Words("Turkish")), Is.EqualTo(("English", "Türkçe")), "everybody finds the own word");
            Assert.That(Look("Picked").position.x, Is.EqualTo(Place("Turkish").x).Within(.1f));
            AssertThatEverythingFits("Turkish settings");
            Tap("Done");
            Assert.That((Words("Title"), Flow.Progress.Hero), Is.EqualTo(("Sokağa kim çıkıyor?", HeroClass.Rogue)));
            Start(Saved);
            Assert.That(Words("Title"), Is.EqualTo("Sokağa kim çıkıyor?"), "although the phone speaks English");
            Tap("Settings");
            Tap("English");
            Tap("Done");
            Tap("Go");
            End(Outcome.Lost);
            Assert.That(Words("Title"), Is.EqualTo("You lost"));
        }

        [Test]
        public void TheScreensOfTheOldLanguageAreGone()
        {
            int before = Count();
            Tap("Settings");
            Tap("Turkish");
            Tap("English");
            Assert.That(Count(), Is.EqualTo(before));
        }

        [Test]
        public void TheSameLanguageAgainChangesNothing()
        {
            Tap("Settings");
            IScreen settings = Flow.Current;
            Tap("English");
            Assert.That(Flow.Current, Is.SameAs(settings));
        }

        [Test]
        public void TheSecondTapOnALanguageHitsNothing()
        {
            Tap("Settings");
            UnityEngine.Vector2 turkish = Place("Turkish");
            Tap(turkish);
            Flow.Tick(.1f);
            Tap(turkish);
            Assert.That(Words("Title"), Is.EqualTo("Ayarlar"));
        }

        [Test]
        public void TheCreditsFitOnOnePage([Values] Language language)
        {
            Phone = language;
            Start(null);
            Tap("Settings");
            Tap("Credits");
            Assert.That((IsThere("Next"), Look("Number").GetComponent<TextMeshPro>().enabled), Is.EqualTo((false, false)));
            AssertThatEverythingFits("credits");
            Assert.That(Words("Paper"), Does.Contain("Muhammed Can Yalçın").And.Contain("Baloo 2"));
        }

        private static readonly string[] s_Screens = { "Heroes", "Table", "Next Enemy", "Shop", "Skills", "Items", "End" };

        private void GoTo(string screen)
        {
            if (screen == "Heroes")
                return;
            Tap("Go");
            if (screen == "Table")
                return;
            if (screen == "End")
            {
                End(Outcome.Lost);
                return;
            }
            End(Outcome.Won);
            Tap(new UnityEngine.Vector2(0, 300));
            Wait();
            if (screen != "Next Enemy")
                Tap(screen);
        }

        [Test]
        public void TheSettingsOpenInTheSameCornerOnEveryScreenAndLeadBack([ValueSource(nameof(s_Screens))] string screen, [Values] bool isBackButton)
        {
            UnityEngine.Vector2 corner = Place("Settings");
            GoTo(screen);
            IScreen before = Flow.Current;
            Assert.That(Place("Settings"), Is.EqualTo(corner));
            Tap("Settings");
            Assert.That(Flow.Current, Is.InstanceOf<SettingsScreen>());
            Tap("Licences");
            Tap("Back");
            if (isBackButton)
                Flow.GoBack();
            else
                Tap("Done");
            Assert.That(Flow.Current, Is.SameAs(before));
        }

        [Test]
        public void ANewLanguageLeadsBackToTheSameScreen([ValueSource(nameof(s_Screens))] string screen)
        {
            GoTo(screen);
            System.Type before = Flow.Current.GetType();
            (Run run, Fight fight) = (Flow.Run, Flow.Table.Fight);
            bool isNew = IsThere("New");
            bool isRecord = IsThere("Record");
            Tap("Settings");
            Tap("Turkish");
            Tap("Done");
            Assert.That(Flow.Current, Is.InstanceOf(before));
            Assert.That((Flow.Run, Flow.Table.Fight), Is.EqualTo((run, fight)));
            Assert.That((IsThere("New"), IsThere("Record")), Is.EqualTo((isNew, isRecord)));
            if (screen != "Table") // it has its own tests
                AssertThatEverythingFits(screen);
        }

        [Test]
        public void ANewLanguageKeepsWhatIsLookedAtInTheShop()
        {
            GoTo("Shop");
            Tap("Good 0");
            Texts.Language = Language.Turkish;
            string words = Texts.Name(((ShopScreen)Flow.Current).Picked.Value.Skill);
            Texts.Language = Language.English;
            Tap("Settings");
            Tap("Turkish");
            Tap("Done");
            Assert.That(Words("Words"), Does.StartWith(words));
        }

        [Test]
        public void AFightCanBeWonAfterANewLanguage()
        {
            GoTo("Table");
            Tap("Settings");
            Tap("Turkish");
            Tap("Done");
            End(Outcome.Won);
            Assert.That(Words("Result"), Does.StartWith("Kazandın!"));
            Tap(new UnityEngine.Vector2(0, 300));
            Wait();
            Assert.That(Words("Title"), Does.StartWith("Dövüş 2"));
        }

        [Test]
        public void ANewLanguageKeepsTheOpenCardOfTheEnemy([Values] bool isStillBeingShown)
        {
            GoTo("Table");
            var ticket = new EnemyCard("Ticket", EnemyEffect.Damage, damage: 4, wait: 2);
            Flow.Table.Begin(Boards.Fight("9S | 9S", "5S", enemy: Boards.Enemy(ticket)));
            Flow.Tick(1);
            Tap(Flow.Table.Layout.Deck.center);
            if (!isStillBeingShown)
                Wait(5);
            Assert.That(Flow.Table.IsBusy, Is.EqualTo(isStillBeingShown));
            Tap("Settings");
            Tap("Turkish");
            Tap("Done");
            OpenCardView open = Flow.Table.Director.Enemy.Open;
            Assert.That((open.IsVisible, open.Title, open.Text), Is.EqualTo((true, Texts.Name(ticket), Texts.Effect(ticket, 0))));
            Assert.That(Texts.Language, Is.EqualTo(Language.Turkish));
            Assert.That(Look("EnemyCard").Find("Clock").GetComponent<UnityEngine.SpriteRenderer>().enabled, "a strong hit is never a surprise");
            Assert.That((UnityEngine.Vector2)open.Front.localPosition, Is.EqualTo(open.Area.center), "it lies still");
        }

        [Test]
        public void ANewLanguageKeepsThatACardDidNothing()
        {
            GoTo("Table");
            Flow.Table.Begin(Boards.Fight("9S", "5S", enemy: Boards.Enemy(new EnemyCard("RoadClosed", EnemyEffect.LockColumn, amount: 2))));
            Flow.Tick(1);
            Tap(Flow.Table.Layout.Deck.center);
            Wait(5);
            Tap("Settings");
            Tap("Turkish");
            Tap("English");
            Tap("Turkish");
            Tap("Done");
            string text = Flow.Table.Director.Enemy.Open.Text;
            Assert.That(text, Does.EndWith(Texts.NothingHappens));
            Assert.That(text.IndexOf(Texts.NothingHappens), Is.EqualTo(text.Length - Texts.NothingHappens.Length), "once");
        }

        [Test]
        public void TheFightWaitsWhileTheSettingsAreOpen()
        {
            GoTo("Table");
            Tap(Flow.Table.Layout.Deck.center);
            Assert.That(Flow.Table.IsBusy, "the enemy has its turn");
            Tap("Settings");
            Wait(5);
            Assert.That(Flow.Table.IsBusy);
            Tap(Place("Done"));
            Assert.That(Flow.Table.IsBusy, "it goes on from the same moment");
            Wait(5);
            Assert.That(Flow.Table.IsBusy, Is.False);
        }

        [Test]
        public void ADoubleTapThatClosesTheSettingsDoesNotUseASkill()
        {
            GoTo("Table");
            Tap("Settings");
            UnityEngine.Vector2 done = Place("Done") + new UnityEngine.Vector2(20, 0); // over a skill of the table
            Tap(done);
            Heard.Clear();
            Flow.Tick(.1f);
            Tap(done);
            Assert.That(Heard, Is.Empty);
        }

        [Test]
        public void TheBackButtonOfThePhoneLeadsOneStepBack()
        {
            Assert.That(Flow.GoBack(), Is.True, "from the first screen out of the game");
            Tap("Settings");
            Tap("Credits");
            Assert.That(Flow.GoBack(), Is.False);
            Assert.That(IsThere("Licences"));
            Flow.GoBack();
            Assert.That(Flow.Current, Is.SameAs(Flow.Heroes));
            Wait();
            Tap("Go");
            Assert.That(Flow.GoBack(), Is.False);
            Assert.That(Flow.Current, Is.SameAs(Flow.Table), "a run is not lost by accident");
            End(Outcome.Won);
            Tap(new UnityEngine.Vector2(0, 300));
            Wait();
            Tap("Shop");
            Flow.GoBack();
            Assert.That(Words("Title"), Is.EqualTo("Fight 2 of 5"));
            Flow.GoBack();
            Assert.That(Words("Title"), Is.EqualTo("Fight 2 of 5"));
            Wait();
            Tap("Fight");
            End(Outcome.Lost);
            Flow.GoBack();
            Assert.That(Flow.Current, Is.SameAs(Flow.Heroes));
        }

        [Test]
        public void OnlyARunCanBeGivenUp([ValueSource(nameof(s_Screens))] string screen)
        {
            GoTo(screen);
            Tap("Settings");
            Assert.That(IsThere("Give Up"), Is.EqualTo(screen != "Heroes" && screen != "End"));
        }

        [Test]
        public void ARunIsGivenUpAfterAQuestion([Values("Table", "Next Enemy", "Shop")] string screen)
        {
            GoTo(screen);
            Tap("Settings");
            UnityEngine.Vector2 first = Place("Give Up");
            Tap("Give Up");
            Assert.That(Words("Question"), Is.EqualTo($"{Texts.GiveUpQuestion} {Texts.GiveUpMeans}"));
            Assert.That(IsThere("Done"), "the settings stay in sight");
            Assert.That(Look("Yes").Find("Box").GetComponent<UnityEngine.SpriteRenderer>().bounds.Contains(first), Is.False, "the finger is still there");
            Tap("Yes");
            Assert.That(Flow.Current, Is.InstanceOf<EndScreen>());
            Assert.That((IsThere("Done"), IsThere("Question")), Is.EqualTo((false, false)));
            Assert.That((Words("Title"), Words("How Far")), Is.EqualTo(("You lost", screen == "Table" ? "Fight 1 of 5" : "Fight 2 of 5")));
            Assert.That(Look("Enemy").GetComponent<UnityEngine.SpriteRenderer>().sprite.name, Does.EndWith("_1"), "it laughs");
            Tap("Another");
            Assert.That(Words("Longest Run"), Does.EndWith(screen == "Table" ? "Fight 1 of 5" : "Fight 2 of 5"));
            Tap("Go");
            Assert.That((Flow.Current, Flow.Run.FightIndex), Is.EqualTo(((IScreen)Flow.Table, 0)));
        }

        [Test]
        public void TheRunGoesOnWhenItIsNotGivenUp([Values("Table", "Shop")] string screen)
        {
            GoTo(screen);
            IScreen before = Flow.Current;
            Tap("Settings");
            Tap("Give Up");
            Tap("Keep Playing");
            Assert.That((Flow.Current, Flow.Run.IsLost, IsThere("Licences")), Is.EqualTo((before, false, false)));
        }

        [Test]
        public void ATapBesideTheQuestionOnlyClosesIt([Values] bool isBackButton)
        {
            GoTo("Table");
            Tap("Settings");
            Tap("Give Up");
            Tap(Place("Question") + new UnityEngine.Vector2(-125, 105)); // the buttons are lower
            Wait();
            Assert.That(IsThere("Question"), "a tap on the panel itself does nothing");
            if (isBackButton)
                Flow.GoBack();
            else
                Tap(Place("Done"));
            Wait();
            Assert.That((IsThere("Question"), Flow.Current is SettingsScreen, Flow.Run.IsLost), Is.EqualTo((false, true, false)));
        }

        [Test]
        public void ADoubleTapOnGiveUpOnlyAsks()
        {
            GoTo("Table");
            Tap("Settings");
            UnityEngine.Vector2 giveUp = Place("Give Up");
            Tap(giveUp);
            Flow.Tick(.1f);
            Tap(giveUp);
            Assert.That((IsThere("Question"), Flow.Run.IsLost), Is.EqualTo((true, false)));
        }

        [Test]
        public void TheQuestionFitsAndLiesOverTheSettings([Values(Stage.MinHeight, 760)] float height, [Values] Language language)
        {
            Phone = language;
            Start(null, height);
            GoTo("Table");
            Tap("Settings");
            AssertThatEverythingFits("settings", height);
            int highest = Orders(Flow.Current).Max();
            Tap("Give Up");
            AssertThatEverythingFits("question", height);
            Assert.That(Orders(Flow.Current).Min(), Is.GreaterThan(highest));
            foreach (string button in new[] { "Keep Playing", "Yes" })
                Assert.That(Look(button).Find("Box").GetComponent<UnityEngine.Renderer>().sortingOrder, Is.GreaterThan(Look("Question").GetComponent<UnityEngine.Renderer>().sortingOrder), button);
        }

        private int[] Orders(IScreen screen) => Look(screen is SettingsScreen ? "Settings Page" : "Give Up Page").GetComponentsInChildren<UnityEngine.Renderer>().Select(part => part.sortingOrder).ToArray();
    }
}
