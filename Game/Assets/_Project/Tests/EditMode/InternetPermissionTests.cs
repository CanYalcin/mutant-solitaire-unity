using System.Linq;
using System.Xml.Linq;
using Game.Editor;
using NUnit.Framework;

namespace Game.Tests
{
    public class InternetPermissionTests
    {
        private const string k_Manifest = "<manifest xmlns:android=\"http://schemas.android.com/apk/res/android\"><uses-permission android:name=\"android.permission.VIBRATE\" /><application /></manifest>";

        private static readonly XNamespace s_Android = "http://schemas.android.com/apk/res/android";
        private static readonly XNamespace s_Tools = "http://schemas.android.com/tools";

        private static XDocument Manifest() => XDocument.Parse(k_Manifest);

        private static string[] Permissions(XDocument manifest) =>
            manifest.Root.Elements("uses-permission").Select(entry => $"{(string)entry.Attribute(s_Android + "name")} {(string)entry.Attribute(s_Tools + "node")}".Trim()).ToArray();

        [Test]
        public void PlayersGetAGameWithoutInternet()
        {
            XDocument manifest = Manifest();
            InternetPermission.Set(manifest, false);
            Assert.That(Permissions(manifest), Is.EquivalentTo(new[] { "android.permission.VIBRATE", "android.permission.INTERNET remove" }));
        }

        [Test]
        public void TheProfilerOfADevelopmentBuildKeepsInternet()
        {
            XDocument manifest = Manifest();
            InternetPermission.Set(manifest, true);
            Assert.That(Permissions(manifest), Is.EqualTo(new[] { "android.permission.VIBRATE" }));
        }

        [Test]
        public void AFileLeftFromTheLastBuildIsCorrected()
        {
            XDocument manifest = Manifest();
            InternetPermission.Set(manifest, false);
            InternetPermission.Set(manifest, false);
            Assert.That(Permissions(manifest), Has.Length.EqualTo(2));
            InternetPermission.Set(manifest, true);
            Assert.That(Permissions(manifest), Is.EqualTo(new[] { "android.permission.VIBRATE" }));
        }
    }
}
