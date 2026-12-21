// Mục đích tệp: kiểm thử việc giữ đồ họa đã chọn trên PC, ở sảnh cũng như trong trận, và thông báo khi mức đồ họa làm game giật.
// Nhóm chức năng: kiểm thử tự động EditMode.
using System.Reflection;
using System.Text.RegularExpressions;
using NUnit.Framework;
using PickleVerse.Settings;
using UnityEditor;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace PickleVerse.Tests
{
    /// <summary>The court and the lobby are drawn as the settings say from start to end; a PC too slow for that gets a notice.</summary>
    public sealed class MatchSharpnessTests
    {
        const BindingFlags Private = BindingFlags.Instance | BindingFlags.NonPublic, PrivateStatic = BindingFlags.Static | BindingFlags.NonPublic;
        const string PrefabPath = "Assets/Prefabs/UI/Graphics Notice.prefab";
        static readonly FieldInfo Current = typeof(GameSettings).GetField("current", PrivateStatic);
        object saved;
        GameObject root, runtime;

        [SetUp]
        public void SetUp()
        {
            // Only the copy in memory changes; the saved settings of this PC stay as they are.
            saved = GameSettings.Current;
            Use(SettingsData.Defaults());
            root = new GameObject("Sharpness under test");
        }

        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(root);
            if (runtime)
            {
                var settings = runtime.GetComponent<SettingsRuntime>();
                var pipeline = (Object)typeof(SettingsRuntime).GetField("runtimePipeline", Private).GetValue(settings);
                // Puts the pipeline, frame rate and volume of the Editor back. Its Destroy is for Play Mode.
                LogAssert.Expect(LogType.Error, new Regex("Destroy may not be called from edit mode"));
                Call(settings, "OnDestroy");
                Object.DestroyImmediate(pipeline);
                Object.DestroyImmediate(runtime);
            }
            Current.SetValue(null, saved);
        }

        static void Use(SettingsData settings) => Current.SetValue(null, settings);
        static void Call(object target, string method) => target.GetType().GetMethod(method, Private).Invoke(target, null);

        static T Rendered<T>(string property)
        {
            var pipeline = QualitySettings.renderPipeline;
            return (T)pipeline.GetType().GetProperty(property).GetValue(pipeline);
        }
        static float RenderedScale() => Rendered<float>("renderScale");
        void StartGraphics()
        {
            runtime = new GameObject("Settings runtime under test");
            Call(runtime.AddComponent<SettingsRuntime>(), "Awake");
            Assert.AreEqual("PickleVerse User Graphics", QualitySettings.renderPipeline.name);
        }

        [TestCase(.5f)] [TestCase(.7f)] [TestCase(.85f)] [TestCase(1f)] [TestCase(1.25f)]
        public void TheCourtKeepsTheChosenSharpness(float chosen)
        {
            var settings = SettingsData.Defaults();
            settings.renderScale = chosen;
            Use(settings);
            StartGraphics();
            var budget = root.AddComponent<MatchRenderBudget>();
            Call(budget, "OnEnable");
            Assert.AreEqual(chosen, RenderedScale(), 1e-4f, "on entering the court");
            for (int frame = 0; frame < 400; frame++)
                Call(budget, "Update");
            Assert.AreEqual(chosen, RenderedScale(), 1e-4f, "later in the match");
            Call(budget, "OnDisable");
            Assert.AreEqual(chosen, RenderedScale(), 1e-4f, "after the match");
        }

        [TestCase(.5f)] [TestCase(.7f)] [TestCase(.85f)] [TestCase(1f)] [TestCase(1.25f)]
        public void TheLobbyKeepsTheChosenSharpness(float chosen)
        {
            var settings = SettingsData.Defaults();
            settings.renderScale = chosen;
            Use(settings);
            StartGraphics();
            var budget = root.AddComponent<LobbyRenderBudget>();
            Call(budget, "OnEnable");
            Assert.AreEqual(chosen, RenderedScale(), 1e-4f, "on entering the lobby");
            // Minutes of slow frames, which used to lower the scale step by step.
            var samples = (float[])typeof(LobbyRenderBudget).GetField("samples", Private).GetValue(budget);
            for (int i = 0; i < samples.Length; i++)
                samples[i] = 40;
            typeof(LobbyRenderBudget).GetField("count", Private).SetValue(budget, samples.Length);
            for (int check = 0; check < 40; check++)
            {
                typeof(LobbyRenderBudget).GetField("nextCheck", Private).SetValue(budget, 0d);
                Call(budget, "Update");
            }
            Assert.AreEqual(chosen, RenderedScale(), 1e-4f, "after a long stay");
            Call(budget, "OnDisable");
            Assert.AreEqual(chosen, RenderedScale(), 1e-4f, "after leaving");
        }

        [TestCase(0)] [TestCase(1)] [TestCase(2)]
        public void EverySceneIsDrawnAtTheChosenLevel(int level)
        {
            var settings = SettingsData.Defaults();
            settings.SetPreset(level);
            Use(settings);
            StartGraphics();
            var names = new[] { "shadowDistance", "renderScale" };
            var sizes = new[] { "msaaSampleCount", "mainLightShadowmapResolution", "additionalLightsShadowmapResolution" };
            var distances = System.Array.ConvertAll(names, Rendered<float>);
            var counts = System.Array.ConvertAll(sizes, Rendered<int>);
            Assert.AreEqual(settings.msaa, counts[0]);
            foreach (var type in new[] { typeof(LobbyRenderBudget), typeof(MatchRenderBudget) })
            {
                var budget = root.AddComponent(type);
                Call(budget, "OnEnable");
                CollectionAssert.AreEqual(distances, System.Array.ConvertAll(names, Rendered<float>), type.Name);
                CollectionAssert.AreEqual(counts, System.Array.ConvertAll(sizes, Rendered<int>), type.Name);
                Call(budget, "OnDisable");
            }
        }

        [Test]
        public void APhoneStillHasABudget()
        {
            var settings = SettingsData.Defaults();
            settings.renderScale = 1.25f;
            Use(settings);
            StartGraphics();
            MobileRenderPolicy.Preview = true;
            try
            {
                var budget = root.AddComponent<LobbyRenderBudget>();
                Call(budget, "OnEnable");
                Assert.That(RenderedScale(), Is.LessThanOrEqualTo(1).And.EqualTo(MobileRenderPolicy.ScaleCeiling(Screen.width, Screen.height)).Within(1e-4f));
                Assert.That(Rendered<int>("msaaSampleCount"), Is.LessThanOrEqualTo(2));
                Call(budget, "OnDisable");
            }
            finally
            {
                MobileRenderPolicy.Preview = false;
            }
        }

        static bool Lags(float fps, int limit, float seconds)
        {
            var watch = new FrameRateWatch();
            for (int frame = 0; frame < fps * seconds; frame++)
                if (watch.Step(1 / fps, limit))
                    return true;
            return false;
        }

        [TestCase(40f, 60, true)] [TestCase(40f, 120, true)] [TestCase(22f, 30, true)]
        [TestCase(60f, 60, false)] [TestCase(55f, 60, false)] [TestCase(70f, 120, false)] [TestCase(30f, 30, false)]
        public void OnlyLagThatLastsCounts(float fps, int limit, bool expected)
        {
            Assert.AreEqual(expected, Lags(fps, limit, 20));
            Assert.IsFalse(Lags(fps, limit, FrameRateWatch.WindowSeconds * 1.5f), "not before it lasts");
        }

        [Test]
        public void AShortHitchOrALoadIsNotLag()
        {
            var watch = new FrameRateWatch();
            for (int second = 0; second < 40; second++)
            {
                Assert.IsFalse(watch.Step(second % 8 == 0 ? .4f : 1 / 60f, 60), "a hitch every eight seconds");
                Assert.IsFalse(watch.Step(5, 60), "loading");
                for (int frame = 0; frame < 60; frame++)
                    Assert.IsFalse(watch.Step(1 / 60f, 60));
            }
        }

        [Test]
        public void TheAdviceNamesTheNextLighterChoice()
        {
            var settings = SettingsData.Defaults();
            settings.SetPreset(2);
            StringAssert.Contains("Cân bằng", GraphicsNotice.Advice(settings));
            settings.SetPreset(1);
            StringAssert.Contains("Thấp", GraphicsNotice.Advice(settings));
            settings.SetPreset(0);
            settings.renderScale = 1;
            StringAssert.Contains("Độ nét hình ảnh", GraphicsNotice.Advice(settings));
            settings.SetPreset(0);
            StringAssert.Contains("Bóng đổ", GraphicsNotice.Advice(settings));
            settings.shadows = false;
            Assert.IsNull(GraphicsNotice.Advice(settings), "nothing lighter to offer");
        }

        GraphicsNotice Notice()
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath);
            Assert.IsNotNull(prefab, PrefabPath);
            var notice = Object.Instantiate(prefab, root.transform).GetComponent<GraphicsNotice>();
            Call(notice, "Rearm");
            return notice;
        }

        static void Play(GraphicsNotice notice, float fps, float seconds)
        {
            for (int frame = 0; frame < fps * seconds; frame++)
                notice.Step(1 / fps);
        }

        [Test]
        public void ASlowPcIsToldOnceAndAgainAfterAChangeOfSettings()
        {
            var notice = Notice();
            Play(notice, 40, 12);
            Assert.IsFalse(notice.Visible, "the first seconds and a short slowdown are ignored");
            Play(notice, 40, 2);
            Assert.IsTrue(notice.Visible);
            StringAssert.StartsWith("Hiện tại có tình trạng giật lag, hãy vào cài đặt giảm mức đồ họa xuống để có trải nghiệm mượt hơn.", notice.detail.text);
            StringAssert.Contains("40 khung hình", notice.detail.text);
            StringAssert.Contains("Cân bằng", notice.detail.text);
            Play(notice, 40, 1);
            Assert.AreEqual(1, notice.opacity.alpha, 1e-4f);
            Play(notice, 40, notice.visibleSeconds);
            Assert.IsFalse(notice.Visible, "it leaves on its own");
            Play(notice, 40, 60);
            Assert.IsFalse(notice.Visible, "and does not nag");
            Call(notice, "Rearm");
            Play(notice, 40, 14);
            Assert.IsTrue(notice.Visible, "still slow after the settings changed");
        }

        [Test]
        public void ASmoothPcOrTheLightestSettingsShowNothing()
        {
            var notice = Notice();
            Play(notice, 60, 60);
            Assert.IsFalse(notice.Visible);
            var lightest = SettingsData.Defaults();
            lightest.SetPreset(0);
            lightest.shadows = false;
            Use(lightest);
            Play(notice, 30, 60);
            Assert.IsFalse(notice.Visible);
        }

        [Test]
        public void TheNoticeIsAuthoredAboveTheHudAndTakesNoInput()
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath);
            var notice = prefab.GetComponent<GraphicsNotice>();
            Assert.IsTrue(notice.panel && notice.opacity && notice.title && notice.detail);
            Assert.IsFalse(notice.panel.gameObject.activeSelf, "hidden until needed");
            var canvas = prefab.GetComponent<Canvas>();
            Assert.AreEqual(RenderMode.ScreenSpaceOverlay, canvas.renderMode);
            Assert.That(canvas.sortingOrder, Is.GreaterThan(0).And.LessThan(100), "over the HUD, under the settings");
            Assert.IsNull(prefab.GetComponentInChildren<GraphicRaycaster>(true));
            foreach (var graphic in prefab.GetComponentsInChildren<Graphic>(true))
                Assert.IsFalse(graphic.raycastTarget, graphic.name);
            foreach (var scene in new[] { "BotMatch", "MultiplayerCourt", "Training", "Tutorial" })
                CollectionAssert.Contains(AssetDatabase.GetDependencies("Assets/Scenes/" + scene + ".unity", false), PrefabPath, scene);
        }

        [Test]
        public void TheLobbyHasTheNoticeAndSaysHowToReachTheSettingsThere()
        {
            CollectionAssert.Contains(AssetDatabase.GetDependencies("Assets/Scenes/UI/Menu.unity", false), PrefabPath);
            StringAssert.StartsWith("nhấn Esc", AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath).GetComponent<GraphicsNotice>().way);
            var setup = UnityEditor.SceneManagement.EditorSceneManager.OpenPreviewScene("Assets/Scenes/UI/Menu.unity");
            try
            {
                GraphicsNotice notice = null;
                foreach (var item in setup.GetRootGameObjects())
                    if (item.TryGetComponent<GraphicsNotice>(out var found))
                        notice = found;
                Assert.IsNotNull(notice);
                // Esc does nothing in the lobby.
                StringAssert.Contains("CÀI ĐẶT", notice.way);
                Assert.AreEqual(1, notice.panel.anchorMin.y, "away from the buttons at the bottom");
            }
            finally
            {
                UnityEditor.SceneManagement.EditorSceneManager.ClosePreviewScene(setup);
            }
        }
    }
}
