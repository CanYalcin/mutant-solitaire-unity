using System.IO;
using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Profile;
using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace Game.Tests
{
    public class ProjectSettingsTests
    {
        [Test]
        public void AndroidIsPortrait64BitIl2Cpp()
        {
            Assert.That(PlayerSettings.defaultInterfaceOrientation, Is.EqualTo(UIOrientation.Portrait));
            Assert.That(PlayerSettings.GetScriptingBackend(NamedBuildTarget.Android), Is.EqualTo(ScriptingImplementation.IL2CPP));
            Assert.That(PlayerSettings.Android.targetArchitectures, Is.EqualTo(AndroidArchitecture.ARM64));
        }

        [Test]
        public void TheAppHasItsOwnIconInEverySize()
        {
            PlatformIconKind adaptive = PlayerSettings.GetSupportedIconKinds(NamedBuildTarget.Android).Single(kind => kind.ToString().Trim() == "Adaptive");
            PlatformIcon[] icons = PlayerSettings.GetPlatformIcons(NamedBuildTarget.Android, adaptive);
            Assert.That(icons, Is.Not.Empty);
            foreach (PlatformIcon icon in icons)
                Assert.That(icon.GetTextures().Select(texture => texture == null ? "none" : texture.name), Is.EqualTo(new[] { "Background", "Foreground", "Monochrome" }), icon.ToString());
        }

        [Test]
        public void TheIconIsNeitherScaledNorCompressed([Values("Background", "Foreground", "Monochrome")] string layer)
        {
            var texture = AssetDatabase.LoadAssetAtPath<Texture2D>($"Assets/_Project/Art/Icon/{layer}.png");
            Assert.That((texture.width, texture.height), Is.EqualTo((432, 432)));
            Assert.That(texture.format, Is.EqualTo(TextureFormat.RGBA32).Or.EqualTo(TextureFormat.RGB24));
        }

        [Test]
        public void TheGameSendsUnityNoHardwareStatistics()
        {
            // The setting is not public, hence the reflection.
            var setting = typeof(PlayerSettings).GetProperty("submitAnalytics", System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Public);
            Assert.That(setting, Is.Not.Null);
            Assert.That(setting.GetValue(null), Is.False);
        }

        [Test]
        public void TheAndroidVersionsOnlyChangeOnPurpose()
        {
            // "Highest installed" moves by itself when a new SDK is installed, and each level changes how Android treats the app.
            Assert.That((int)PlayerSettings.Android.targetSdkVersion, Is.EqualTo(36));
            Assert.That((int)PlayerSettings.Android.minSdkVersion, Is.EqualTo(26));
        }

        [Test]
        public void HdrIsOffInEveryPipelineAsset()
        {
            string[] guids = AssetDatabase.FindAssets("t:UniversalRenderPipelineAsset", new[] { "Assets" });
            Assert.That(guids, Is.Not.Empty);
            foreach (string guid in guids)
            {
                var asset = AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>(AssetDatabase.GUIDToAssetPath(guid));
                Assert.That(asset.supportsHDR, Is.False, asset.name);
            }
        }

        [Test]
        public void FramePacingIsOff()
        {
            // Measured on the same test phone in an earlier project: 60.0 fps without it, 58.6 fps with 2% late frames with it.
            Assert.That(PlayerSettings.Android.optimizedFramePacing, Is.False);
        }

        [TestCase("Dev", true)]
        [TestCase("Tester", false)]
        [TestCase("Release", false)]
        public void OnlyTheDevProfileHasDeveloperTools(string name, bool expected)
        {
            string path = $"Assets/Settings/Build Profiles/Android – {name}.asset";
            var profile = AssetDatabase.LoadAssetAtPath<BuildProfile>(path);
            Assert.That(profile, Is.Not.Null, path);
            // The define counts only while the profile's own switch for it is on, so check both.
            using var data = new SerializedObject(profile);
            bool isActive = data.FindProperty("m_HasScriptingDefines").boolValue;
            Assert.That(isActive && System.Array.IndexOf(profile.scriptingDefines, "GAME_DEVTOOLS") >= 0, Is.EqualTo(expected));
            SerializedProperty platform = data.FindProperty("m_PlatformBuildProfile");
            Assert.That(platform.FindPropertyRelative("m_Development").boolValue, Is.EqualTo(expected), "development build");
        }

        [Test]
        public void DeveloperToolsOnlyCompileWithTheirDefine()
        {
            string text = File.ReadAllText("Assets/_Project/Code/DevTools/Game.DevTools.asmdef");
            Assert.That(text, Does.Match("\"defineConstraints\": \\[\\s*\"GAME_DEVTOOLS\"\\s*\\]"));
        }

        [TestCase("Dev")]
        [TestCase("Tester")]
        [TestCase("Release")]
        public void EveryProfileBuildsAnApkThatCanBeInstalled(string name)
        {
            var profile = AssetDatabase.LoadAssetAtPath<BuildProfile>($"Assets/Settings/Build Profiles/Android – {name}.asset");
            using var data = new SerializedObject(profile);
            Assert.That(data.FindProperty("m_PlatformBuildProfile").FindPropertyRelative("m_BuildAppBundle").boolValue, Is.False);
        }

        [Test]
        public void DevToolsDefineIsNotProjectWide()
        {
            Assert.That(PlayerSettings.GetScriptingDefineSymbols(NamedBuildTarget.Android), Does.Not.Contain("GAME_DEVTOOLS"));
        }

        [Test]
        public void TheRulesKnowNothingAboutUnity([Values("Core", "Balance")] string name)
        {
            string text = File.ReadAllText($"Assets/_Project/Code/{name}/Game.{name}.asmdef");
            Assert.That(text, Does.Contain("\"noEngineReferences\": true"));
        }

        [Test]
        public void TheGameSceneIsTheOnlyOneInTheBuild()
        {
            Assert.That(EditorBuildSettings.scenes, Has.Length.EqualTo(1));
            Assert.That(EditorBuildSettings.scenes[0].path, Is.EqualTo("Assets/_Project/Scenes/Game.unity"));
        }
    }
}
