using System.Linq;
using System.Reflection;
using NUnit.Framework;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using PickleVerse.LocalMatch;
using PickleVerse.Settings;

namespace PickleVerse.Tests
{
    /// <summary>Size and colour of the "+" at the centre of the mouse aim: stored, shown in the settings and used in the match.</summary>
    public sealed class CrosshairSettingsTests
    {
        [Test]
        public void TheDefaultIsTheHighlightGreenAtFullSize()
        {
            var settings = SettingsData.Defaults();
            Assert.AreEqual(1, settings.crosshairSize);
            Assert.AreEqual(0, Crosshair.PresetOf(settings));
            var green = Crosshair.ColorOf(settings);
            Assert.That(green.g, Is.GreaterThan(green.r * 2).And.GreaterThan(green.b * 2));
            var material = Resources.Load<GameObject>(AimMarkerView.CrossPath).GetComponent<Renderer>().sharedMaterial;
            Assert.AreEqual(material.GetFloat("_Size"), Crosshair.HalfHeight(settings), 1e-6f, "100% is the authored size");
        }

        [Test]
        public void TheChoiceSurvivesSavingAndOldSettingsGetTheDefault()
        {
            var settings = SettingsData.Defaults();
            settings.crosshairSize = 2.25f;
            Crosshair.SetColor(settings, new Vector3(.6f, .5f, .8f));
            var loaded = JsonUtility.FromJson<SettingsData>(JsonUtility.ToJson(settings));
            loaded.Validate();
            Assert.AreEqual(2.25f, loaded.crosshairSize);
            Assert.That(Vector4.Distance(Crosshair.ColorOf(loaded), Crosshair.ColorOf(settings)), Is.LessThan(1e-4f));
            Assert.AreEqual(-1, Crosshair.PresetOf(loaded), "a colour of the player's own");
            var old = JsonUtility.FromJson<SettingsData>("{\"version\":5,\"controlScheme\":1}");
            old.Validate();
            Assert.AreEqual(1, old.crosshairSize);
            Assert.AreEqual(0, Crosshair.PresetOf(old));
        }

        [TestCase(-4, Crosshair.MinSize)]
        [TestCase(90, Crosshair.MaxSize)]
        [TestCase(float.NaN, 1)]
        public void ABrokenSizeReturnsToTheRange(float saved, float expected)
        {
            var settings = SettingsData.Defaults();
            settings.crosshairSize = saved;
            Crosshair.SetColor(settings, new Vector3(float.NaN, 3, -1));
            settings.Validate();
            Assert.AreEqual(expected, settings.crosshairSize);
            Assert.AreEqual(0, Crosshair.PresetOf(settings));
        }

        [Test]
        public void EveryPresetIsKnownAndBlackKeepsItsHue()
        {
            var settings = SettingsData.Defaults();
            for (int i = 0; i < Crosshair.Presets.Length; i++)
            {
                Crosshair.SetColor(settings, Crosshair.Presets[i]);
                Assert.AreEqual(i, Crosshair.PresetOf(settings));
            }
            Crosshair.SetColor(settings, new Vector3(.6f, .5f, 0));
            settings.Validate();
            Assert.AreEqual(.6f, settings.crosshairHue, "the hue slider keeps its place under a black colour");
        }

        [Test]
        public void TheMatchCrossFollowsTheSettings()
        {
            var field = typeof(GameSettings).GetField("current", BindingFlags.Static | BindingFlags.NonPublic);
            var saved = field.GetValue(null);
            var disc = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            try
            {
                var settings = SettingsData.Defaults();
                field.SetValue(null, settings);
                var view = new AimMarkerView(disc.transform);
                var block = new MaterialPropertyBlock();
                void Shown(string when)
                {
                    view.Show(new Vector3(0, 0, 4), .18f, MouseAimControl.IdleColor);
                    disc.transform.Find("AimCross").GetComponent<Renderer>().GetPropertyBlock(block);
                    Assert.AreEqual(Crosshair.HalfHeight(settings), block.GetFloat("_Size"), 1e-6f, when);
                    Assert.That(Vector4.Distance(Crosshair.ColorOf(settings).linear, block.GetVector("_Color")), Is.LessThan(1e-4f), when);
                }
                Shown("at the start");
                settings.crosshairSize = 3;
                Crosshair.SetColor(settings, Crosshair.Presets[4]);
                Shown("after a change in the pause menu");
            }
            finally
            {
                field.SetValue(null, saved);
                Object.DestroyImmediate(disc);
            }
        }

        [Test]
        public void TheSettingsSceneCarriesTheControls()
        {
            const string path = "Assets/Scenes/UI/Settings.unity";
            var scene = EditorSceneManager.OpenScene(path, OpenSceneMode.Additive);
            try
            {
                var screen = scene.GetRootGameObjects().SelectMany(g => g.GetComponentsInChildren<SettingsScreen>(true)).Single();
                var panel = screen.crosshair;
                Assert.IsTrue(panel && screen.bindingsScroll, "wired");
                var area = (RectTransform)panel.transform;
                Assert.AreEqual(screen.keyboardPage.transform, area.parent);
                Assert.That(area.anchorMax.y, Is.LessThanOrEqualTo(((RectTransform)screen.schemeRow.transform).anchorMin.y), "under the choice");
                Assert.IsFalse(panel.gameObject.activeSelf, "shown only with the mouse");
                Assert.AreEqual(Crosshair.Presets.Length, panel.swatches.Length);
                Assert.AreEqual(Crosshair.Presets.Length, panel.swatchColors.Length);

                int changes = 0;
                var draft = SettingsData.Defaults();
                panel.Bind(() => changes++);
                panel.Refresh(draft);
                Assert.AreEqual(0, changes, "showing the settings changes nothing");
                panel.size.value = 2.02f;
                Assert.AreEqual(2, draft.crosshairSize, 1e-5f, "steps of 5%");
                panel.swatches[7].onClick.Invoke();
                Assert.AreEqual(7, Crosshair.PresetOf(draft));
                panel.Refresh(draft);
                panel.hue.value = .6f;
                panel.saturation.value = .5f;
                panel.brightness.value = .8f;
                panel.Refresh(draft);
                Assert.AreEqual(5, changes);
                Assert.AreEqual("200%", panel.sizeValue.text);
                Assert.AreEqual(-1, Crosshair.PresetOf(draft));
                Assert.IsTrue(panel.bars.All(bar => Vector4.Distance(bar.color, Color.HSVToRGB(.6f, .5f, .8f)) < 1e-3f), "the preview shows the colour");
                float canvas = ((RectTransform)panel.GetComponentInParent<Canvas>(true).rootCanvas.transform).rect.height;
                Assert.AreEqual(canvas * .08f, panel.cross.sizeDelta.y, .01f, "the preview has the size of the match");
            }
            finally
            {
                EditorSceneManager.CloseScene(scene, true);
            }
        }
    }
}
