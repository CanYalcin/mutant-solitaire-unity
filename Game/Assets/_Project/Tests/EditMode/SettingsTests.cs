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
    }
}
