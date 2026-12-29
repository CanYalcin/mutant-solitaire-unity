using System.Linq;
using Game.Runtime;
using Game.Runtime.UI;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Game.Tests
{
    public class GameSceneTests
    {
        [Test]
        public void TheSceneHasOneGameRootACameraAndASafeArea()
        {
            Scene scene = EditorSceneManager.OpenPreviewScene("Assets/_Project/Scenes/Game.unity");
            try
            {
                Assert.That(Count<GameRoot>(scene), Is.EqualTo(1), "game root");
                Assert.That(Count<Camera>(scene), Is.EqualTo(1), "camera");
                Assert.That(Count<AudioListener>(scene), Is.EqualTo(1), "ear");
                Assert.That(Count<SafeAreaFitter>(scene), Is.EqualTo(1), "safe area");
            }
            finally
            {
                EditorSceneManager.ClosePreviewScene(scene);
            }
        }

        [Test]
        public void TheGameRootHasEverythingItNeeds()
        {
            Scene scene = EditorSceneManager.OpenPreviewScene("Assets/_Project/Scenes/Game.unity");
            try
            {
                using var game = new SerializedObject(scene.GetRootGameObjects().Select(root => root.GetComponentInChildren<GameRoot>(true)).First(found => found != null));
                foreach (string name in new[] { "m_Camera", "m_Art", "m_BoldFont", "m_NormalFont", "m_Sounds", "m_Voice" })
                    Assert.That(game.FindProperty(name).objectReferenceValue != null, name);
            }
            finally
            {
                EditorSceneManager.ClosePreviewScene(scene);
            }
        }

        private static int Count<T>(Scene scene) => scene.GetRootGameObjects().Sum(root => root.GetComponentsInChildren<T>(true).Length);
    }
}
