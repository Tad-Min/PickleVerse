using System.Linq;
using NUnit.Framework;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using PickleVerse.LocalMatch;
using PickleVerse.Settings;

namespace PickleVerse.Tests
{
    /// <summary>Mouse controls in the authored scenes: the settings choice and the reticle disc of training and the tutorial.</summary>
    public sealed class MouseAimSceneTests
    {
        const string ShotAimPrefab = "Assets/Prefabs/Multiplayer/BotMatch/ShotAim.prefab";

        /// <summary>Verify that the controls page offers Bàn phím and Chuột in ControlScheme order above the key bindings.</summary>
        [Test]
        public void SettingsControlsPageOffersTheControlScheme()
        {
            WithScene("Assets/Scenes/UI/Settings.unity", scene =>
            {
                var screen = Single<SettingsScreen>(scene);
                var panel = screen.safeArea.GetComponent<UiParts>();
                string Label(int i) => panel.Press("Scheme " + (i + 1)).GetComponentInChildren<TMP_Text>(true).text;
                Assert.That(Label((int)ControlScheme.Keyboard), Is.EqualTo(GameControls.SchemeName(ControlScheme.Keyboard)).IgnoreCase);
                Assert.That(Label((int)ControlScheme.Mouse), Is.EqualTo(GameControls.SchemeName(ControlScheme.Mouse)).IgnoreCase);
                var page = panel.Find("Page 4");
                var bindings = (RectTransform)panel.Find("Key List");
                for (int i = 0; i < 2; i++)
                {
                    var choice = (RectTransform)panel.Press("Scheme " + (i + 1)).transform;
                    Assert.AreEqual(page, choice.parent, "The choice sits on the controls page.");
                    Assert.Greater(choice.anchoredPosition.y - choice.rect.height / 2, bindings.anchoredPosition.y + bindings.rect.height / 2, "The bindings list stays below the choice.");
                }
            });
        }

        /// <summary>Verify that training and the tutorial carry a hidden ShotAim disc for the mouse reticle.</summary>
        [TestCase("Assets/Scenes/Training.unity")]
        [TestCase("Assets/Scenes/Tutorial.unity")]
        public void PracticeScenesCarryTheReticleDisc(string path)
        {
            WithScene(path, scene =>
            {
                Transform marker = path.Contains("Training") ? Single<TrainingDirector>(scene).aimMarker : Single<TutorialDirector>(scene).aimMarker;
                Assert.IsNotNull(marker, "aimMarker");
                Assert.IsFalse(marker.gameObject.activeSelf, "The disc stays hidden until mouse controls show it.");
                Assert.IsTrue(marker.TryGetComponent<MeshRenderer>(out _));
                var source = PrefabUtility.GetCorrespondingObjectFromSource(marker.gameObject);
                Assert.AreEqual(ShotAimPrefab, AssetDatabase.GetAssetPath(source));
            });
        }

        /// <summary>Open a scene additively for the check and close it again.</summary>
        static void WithScene(string path, System.Action<Scene> check)
        {
            var existing = SceneManager.GetSceneByPath(path);
            bool opened = !existing.isLoaded;
            var scene = opened ? EditorSceneManager.OpenScene(path, OpenSceneMode.Additive) : existing;
            try { check(scene); }
            finally
            {
                if (opened)
                    EditorSceneManager.CloseScene(scene, true);
            }
        }

        /// <summary>The single component of a type in the scene, inactive objects included.</summary>
        static T Single<T>(Scene scene) where T : Component =>
            scene.GetRootGameObjects().SelectMany(g => g.GetComponentsInChildren<T>(true)).Single();
    }
}
