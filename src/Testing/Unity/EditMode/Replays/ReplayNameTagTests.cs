// Mục đích tệp: kiểm thử tên người chơi trên màn xem lại trận: bảng tên trên đầu từng nhân vật, màu đội, chữ BẠN và tên trên bảng tỉ số.
// Nhóm chức năng: kiểm thử tự động EditMode.
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using PickleVerse.Replays;
using PickleVerse.Settings;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

namespace PickleVerse.Tests
{
    /// <summary>Who is who in a replay, for the players and for administrators checking a report.</summary>
    public sealed class ReplayNameTagTests
    {
        const string Panel = "Assets/Prefabs/UI/Replay Panel.prefab";
        static readonly Vector2 Screen = new Vector2(1280, 720), Size = new Vector2(120, 24);
        readonly List<Object> made = new List<Object>();

        [TearDown]
        public void Clean()
        {
            foreach (var o in made)
                if (o)
                    Object.DestroyImmediate(o);
            made.Clear();
        }

        RectTransform Tag()
        {
            var go = new GameObject("Tag", typeof(RectTransform));
            made.Add(go);
            var tag = (RectTransform)go.transform;
            tag.sizeDelta = Size;
            return tag;
        }

        [TestCase("Minh Anh", 0, "Minh Anh")]
        [TestCase("  Tuấn\nKiệt ", 1, "Tuấn Kiệt")]
        [TestCase("", 2, "Người chơi 3")]
        [TestCase(null, 0, "Người chơi 1")]
        public void NamesFitOneLine(string recorded, int seat, string shown) =>
            Assert.That(ReplayView.DisplayName(new ReplayActorInfo { name = recorded }, seat), Is.EqualTo(shown));

        [Test]
        public void LongNamesEndInAnEllipsis()
        {
            string shown = ReplayView.DisplayName(new ReplayActorInfo { name = new string('A', 40) }, 0);
            Assert.That(shown.Length, Is.EqualTo(ReplayView.MaxName));
            StringAssert.EndsWith("…", shown);
        }

        [Test]
        public void ViewerIsFoundWhateverTheSpellingOfTheId()
        {
            var id = System.Guid.NewGuid();
            var seat = new ReplayActorInfo { id = id.ToString() };
            Assert.That(ReplayView.IsViewer(seat, id.ToString("N")), Is.True);
            Assert.That(ReplayView.IsViewer(seat, id.ToString("N").ToUpperInvariant()), Is.True);
            Assert.That(ReplayView.IsViewer(seat, System.Guid.NewGuid().ToString("N")), Is.False);
            Assert.That(ReplayView.IsViewer(seat, ""), Is.False, "an administrator watching evidence has no seat");
            Assert.That(ReplayView.IsViewer(new ReplayActorInfo { id = "BOT" }, id.ToString("N")), Is.False);
        }

        [Test]
        public void TeamsKeepTheirColours()
        {
            Assert.That(ReplayView.TeamColor(0), Is.EqualTo(ReplayView.TeamColors[0]));
            Assert.That(ReplayView.TeamColor(1), Is.EqualTo(ScreenUiTheme.Coral));
            Assert.That(ReplayView.TeamColor(5), Is.EqualTo(ReplayView.TeamColors[0]));
        }

        [Test]
        public void NamesSitJustOverTheHead()
        {
            var root = new GameObject("Actor").transform; made.Add(root.gameObject);
            var hips = new GameObject("mixamorig:Hips").transform; hips.SetParent(root, false); hips.localPosition = Vector3.up;
            var top = new GameObject("mixamorig:HeadTop_End").transform; top.SetParent(hips, false); top.localPosition = new Vector3(.1f, .45f, 0);
            Assert.That(ReplayView.FindHead(root), Is.SameAs(top));
            Assert.That(ReplayView.TagPoint(root, top), Is.EqualTo(new Vector3(.1f, 1.45f + ReplayView.HeadClearance, 0)));
            var plain = new GameObject("Plain").transform; made.Add(plain.gameObject); plain.position = new Vector3(2, 0, 3);
            Assert.That(ReplayView.FindHead(plain), Is.Null);
            Assert.That(ReplayView.TagPoint(plain, null), Is.EqualTo(new Vector3(2, ReplayView.TagHeight, 3)), "a character without a head bone still has a name");
        }

        [Test]
        public void ReplayCharactersHaveAHead()
        {
            foreach (var visual in new[] { "Male", "Female" })
                Assert.IsNotNull(ReplayView.FindHead(Resources.Load<GameObject>("ReplayActors/" + visual).transform), visual);
        }

        [Test]
        public void TeammatesSideBySideStack()
        {
            var tags = new[] { Tag(), Tag() };
            var at = new[] { new Vector2(0, 0), new Vector2(30, 6) };
            ReplayView.Separate(tags, at, Screen);
            Assert.That(at[0], Is.EqualTo(Vector2.zero), "the lower name stays on its character");
            Assert.That(at[1].y - at[0].y, Is.GreaterThanOrEqualTo(Size.y), "the higher name moves clear of it");
        }

        [Test]
        public void NamesApartStayPut()
        {
            var tags = new[] { Tag(), Tag(), Tag(), Tag() };
            var at = new[] { new Vector2(-400, -100), new Vector2(-150, -100), new Vector2(150, 120), new Vector2(400, 120) };
            var before = at.ToArray();
            ReplayView.Separate(tags, at, Screen);
            Assert.That(at, Is.EqualTo(before));
        }

        [Test]
        public void NamesStayOnTheScreen()
        {
            var tags = new[] { Tag(), Tag() };
            tags[1].gameObject.SetActive(false);
            var at = new[] { new Vector2(2000, 900), new Vector2(2000, 900) };
            ReplayView.Separate(tags, at, Screen);
            Assert.That(at[0].x, Is.EqualTo(Screen.x / 2 - Size.x / 2).Within(.01f));
            Assert.That(at[0].y, Is.EqualTo(Screen.y / 2 - Size.y).Within(.01f));
            Assert.That(at[1], Is.EqualTo(new Vector2(2000, 900)), "a hidden name is left alone");
        }

        [Test]
        public void PanelHasANameForEverySeat()
        {
            var panel = AssetDatabase.LoadAssetAtPath<GameObject>(Panel);
            var layer = panel.transform.Find("SafeArea").GetChild(0);
            Assert.That(layer.name, Is.EqualTo("Name Tags"), "names sit under every other piece of the screen");
            for (int i = 1; i <= 4; i++)
            {
                var tag = layer.Find("Tag " + i);
                Assert.IsNotNull(tag, "Tag " + i);
                Assert.IsNotNull(tag.GetComponent<UiParts>(), "each tag looks up its own pieces");
                Assert.That(tag.gameObject.activeSelf, Is.False, "shown only once a recording is open");
                foreach (var piece in new[] { "Team", "You", "Name", "Stem" })
                    Assert.IsNotNull(tag.Find(piece), piece);
                Assert.That(tag.Find("Name").GetComponent<TMP_Text>().richText, Is.False, "a player's name is text, never markup");
                var you = tag.Find("You").GetComponentInChildren<TMP_Text>(true);
                Assert.That(you.text, Is.EqualTo("BẠN"));
                Assert.That(you.overflowMode, Is.EqualTo(TextOverflowModes.Overflow), "the chip is lower than a line of text; an ellipsis would hide the word");
                Assert.That(tag.Find("Stem").GetComponent<LayoutElement>().ignoreLayout, Is.True);
                Assert.That(tag.GetComponentsInChildren<Graphic>(true).Where(g => g.raycastTarget).Select(g => g.name), Is.Empty, "names never catch a click");
            }
            var all = panel.GetComponentsInChildren<Transform>(true);
            foreach (var mark in new[] { "Team 1 Mark", "Team 2 Mark" })
                Assert.That(all.Count(t => t.name == mark && t.parent.name == "Score"), Is.EqualTo(1), mark);
        }
    }
}
