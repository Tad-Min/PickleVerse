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
                Assert.IsNotNull(screen.schemeRow, "schemeRow");
                Assert.AreEqual(2, screen.schemeChoices.Length);
                Assert.IsTrue(screen.schemeChoices.All(b => b), "Both choices are wired.");
                string Label(int i) => screen.schemeChoices[i].GetComponentInChildren<TMP_Text>(true).text;
                Assert.AreEqual(GameControls.SchemeName(ControlScheme.Keyboard), Label((int)ControlScheme.Keyboard));
                Assert.AreEqual(GameControls.SchemeName(ControlScheme.Mouse), Label((int)ControlScheme.Mouse));
                Assert.AreEqual(screen.keyboardPage.transform, screen.schemeRow.transform.parent, "The choice sits on the keyboard page.");
                Assert.IsTrue(screen.schemeChoices.All(b => b.transform.IsChildOf(screen.schemeRow.transform)));
                var row = (RectTransform)screen.schemeRow.transform;
                var bindings = (RectTransform)screen.keyboardPage.transform.Find("BindingsScroll");
                Assert.IsNotNull(bindings);
                Assert.LessOrEqual(bindings.anchorMax.y, row.anchorMin.y, "The bindings list stays below the choice.");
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
