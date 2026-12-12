// Mục đích tệp: kiểm thử các đường kích thước vùng cấm vô lê trong bài hướng dẫn thứ 2 (số đo đúng kích thước thật, chữ nằm trên sân, vẽ dần).
// Nhóm chức năng: kiểm thử tự động EditMode.
using System.Linq;
using NUnit.Framework;
using TMPro;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using PickleVerse.LocalMatch;

namespace PickleVerse.Tests
{
    /// <summary>Lesson 2 shows the kitchen as a technical drawing: dimension lines whose numbers are the real distances, lying on the court.</summary>
    public sealed class TutorialKitchenDimensionsTests
    {
        const string TutorialScene = "Assets/Scenes/Tutorial.unity";
        const float Kitchen = 2.1336f, CourtWidth = 6.096f;

        /// <summary>Each dimension's arrowheads span the distance its number says; the numbers are the kitchen's 2,13 m each side, 4,27 m both, 6,10 m wide.</summary>
        [Test]
        public void TheNumbersAreTheRealDistances()
        {
            WithScene(scene =>
            {
                var group = Single<TutorialDirector>(scene).depthLabel;
                Assert.IsNotNull(group, "depthLabel");
                Assert.IsNotNull(group.GetComponent<TutorialDimensionReveal>(), "the measurements draw in");
                var values = group.GetComponentsInChildren<TMP_Text>(true).Where(t => t.name == "Value").Select(t => t.text).OrderBy(v => v).ToArray();
                Assert.That(values, Is.EqualTo(new[] { "2,13 m", "2,13 m", "4,27 m", "6,10 m" }));
                foreach (var label in group.GetComponentsInChildren<TMP_Text>(true).Where(t => t.name == "Value"))
                {
                    var dimension = label.transform.parent;
                    var a = dimension.Find("Arrow A").GetComponent<LineRenderer>().GetPosition(0);
                    var b = dimension.Find("Arrow B").GetComponent<LineRenderer>().GetPosition(0);
                    float metres = float.Parse(label.text.Replace(" m", "").Replace(',', '.'), System.Globalization.CultureInfo.InvariantCulture);
                    Assert.That(Vector3.Distance(a, b), Is.EqualTo(metres).Within(.006f), dimension.name + " measures what it says");
                    Assert.That(Vector3.Distance(label.transform.position, (a + b) / 2), Is.LessThan(.01f), dimension.name + ": the number sits in the middle of its line");
                }
                float Span(string name)
                {
                    var d = group.transform.Find(name);
                    return Vector3.Distance(d.Find("Arrow A").GetComponent<LineRenderer>().GetPosition(0), d.Find("Arrow B").GetComponent<LineRenderer>().GetPosition(0));
                }
                Assert.That(Span("Near Kitchen Depth"), Is.EqualTo(Kitchen).Within(.001f));
                Assert.That(Span("Far Kitchen Depth"), Is.EqualTo(Kitchen).Within(.001f));
                Assert.That(Span("Both Kitchens"), Is.EqualTo(2 * Kitchen).Within(.001f));
                Assert.That(Span("Kitchen Width"), Is.EqualTo(CourtWidth).Within(.001f));
                var captions = group.GetComponentsInChildren<TMP_Text>(true).Where(t => t.name.EndsWith("Caption")).ToArray();
                Assert.That(captions, Has.Length.EqualTo(2));
                Assert.IsTrue(captions.All(c => c.text.StartsWith("VÙNG CẤM VÔ LÊ") && c.text.Contains("gồm cả vạch")), "both zones named, the line included");
            });
        }

        /// <summary>The measurements lie on the court like a drawing on paper instead of turning to the camera.</summary>
        [Test]
        public void TheMeasurementsLieOnTheCourt()
        {
            WithScene(scene =>
            {
                var group = Single<TutorialDirector>(scene).depthLabel;
                Assert.IsEmpty(group.GetComponentsInChildren<TutorialBillboard>(true), "no billboards");
                foreach (var text in group.GetComponentsInChildren<TMP_Text>(true))
                {
                    Assert.That(Vector3.Dot(text.transform.forward, Vector3.down), Is.GreaterThan(.999f), text.name + " faces up");
                    Assert.That(text.transform.position.y, Is.InRange(.02f, .06f), text.name + " just above the court");
                }
                foreach (var line in group.GetComponentsInChildren<LineRenderer>(true))
                {
                    Assert.IsTrue(line.useWorldSpace);
                    for (int i = 0; i < line.positionCount; i++)
                        Assert.That(line.GetPosition(i).y, Is.InRange(.02f, .06f), line.name);
                }
            });
        }

        /// <summary>The draw-in starts from nothing, ends on the authored lines and colours, and allocates nothing while it runs.</summary>
        [Test]
        public void TheDrawInEndsOnTheAuthoredDrawing()
        {
            var root = new GameObject("Measurements");
            root.SetActive(false);
            var line = new GameObject("Shaft").AddComponent<LineRenderer>();
            line.transform.SetParent(root.transform, false);
            line.useWorldSpace = true;
            var authored = new[] { new Vector3(-3, 0, -2), new Vector3(-3, 0, -1.4f), new Vector3(-3, 0, -.6f) };
            line.positionCount = authored.Length;
            line.SetPositions(authored);
            line.startColor = line.endColor = new Color(1, 1, 1, .9f);
            var text = new GameObject("Value").AddComponent<TextMeshPro>();
            text.transform.SetParent(root.transform, false);
            text.color = new Color(.4f, .9f, .8f, .8f);
            var reveal = root.AddComponent<TutorialDimensionReveal>();
            try
            {
                root.SetActive(true);
                reveal.Step(0);
                for (int i = 0; i < authored.Length; i++)
                    Assert.That(Vector3.Distance(line.GetPosition(i), authored[authored.Length - 1]), Is.LessThan(1e-4f), "grows out of its last point");
                Assert.That(line.startColor.a, Is.EqualTo(0).Within(1e-4f));
                Assert.That(text.color.a, Is.EqualTo(0).Within(1e-4f));
                long before = System.GC.GetAllocatedBytesForCurrentThread();
                for (int frame = 0; frame < 60; frame++)
                    reveal.Step(frame / 60f);
                Assert.That(System.GC.GetAllocatedBytesForCurrentThread() - before, Is.LessThan(512), "nothing allocated per frame");
                reveal.Step(reveal.Length);
                for (int i = 0; i < authored.Length; i++)
                    Assert.That(Vector3.Distance(line.GetPosition(i), authored[i]), Is.LessThan(1e-4f), "ends on the authored line");
                Assert.That(line.startColor.a, Is.EqualTo(.9f).Within(1 / 255f), "the authored colour (lines keep 8-bit colours)");
                Assert.That(text.color.a, Is.EqualTo(.8f).Within(1 / 255f));
                Assert.That(text.color.g, Is.EqualTo(.9f).Within(1 / 255f));
                Assert.That(reveal.Length, Is.LessThan(1.5f), "drawn in well within the lesson's first seconds");
            }
            finally
            {
                Object.DestroyImmediate(root);
            }
        }

        static void WithScene(System.Action<Scene> check)
        {
            var existing = SceneManager.GetSceneByPath(TutorialScene);
            bool opened = !existing.isLoaded;
            var scene = opened ? EditorSceneManager.OpenScene(TutorialScene, OpenSceneMode.Additive) : existing;
            try { check(scene); }
            finally
            {
                if (opened)
                    EditorSceneManager.CloseScene(scene, true);
            }
        }

        static T Single<T>(Scene scene) where T : Component =>
            scene.GetRootGameObjects().SelectMany(g => g.GetComponentsInChildren<T>(true)).Single();
    }
}
