using System.IO;
using System.Linq;
using System.Xml.Linq;
using Unity.Scripting.LifecycleManagement;
using UnityEditor;
using UnityEditor.Android;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;

namespace Game.Editor
{
    /// <summary>
    /// The game never goes online, but Unity asks for the internet permission because two of its packages name the
    /// connection to the profiler. Only a development build needs that.
    /// </summary>
    [NoAutoStaticsCleanup] // every build sets it again
    public sealed class InternetPermission : IPreprocessBuildWithReport, IPostGenerateGradleAndroidProject
    {
        // static: nothing says that both calls come to the same object
        private static bool s_IsDevelopment;

        public int callbackOrder => 0;

        public void OnPreprocessBuild(BuildReport report) => s_IsDevelopment = (report.summary.options & BuildOptions.Development) != 0;

        public void OnPostGenerateGradleAndroidProject(string path)
        {
            // the manifest of the app itself overrules those of all libraries
            string file = Path.Combine(path, "..", "launcher", "src", "main", "AndroidManifest.xml");
            XDocument manifest = XDocument.Load(file);
            Set(manifest, s_IsDevelopment);
            manifest.Save(file);
        }

        public static void Set(XDocument manifest, bool isAllowed)
        {
            XNamespace android = "http://schemas.android.com/apk/res/android", tools = "http://schemas.android.com/tools";
            const string name = "android.permission.INTERNET";
            // Unity may use the file of the last build again
            manifest.Root.Elements("uses-permission").Where(entry => (string)entry.Attribute(android + "name") == name && (string)entry.Attribute(tools + "node") == "remove").Remove();
            if (!isAllowed)
                manifest.Root.AddFirst(new XElement("uses-permission", new XAttribute(XNamespace.Xmlns + "tools", tools), new XAttribute(android + "name", name), new XAttribute(tools + "node", "remove")));
        }
    }
}
