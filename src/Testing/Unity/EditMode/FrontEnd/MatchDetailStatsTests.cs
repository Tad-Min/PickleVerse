// Mục đích tệp: kiểm thử tab THÔNG SỐ của chi tiết trận (thẻ số liệu, thanh chuẩn/lỗi) và số lỗi in to cạnh bài tập đề xuất của HLV.
// Nhóm chức năng: kiểm thử tự động EditMode.
using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using PickleVerse.FrontEnd;
using PickleVerse.Progression;
using PickleVerse.Settings;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace PickleVerse.Tests.FrontEnd
{
    /// <summary>The THÔNG SỐ tab drawn from the Profile Panel prefab without a server, and the coaching panel's drills.</summary>
    public sealed class MatchDetailStatsTests
    {
        const BindingFlags InstancePrivate = BindingFlags.Instance | BindingFlags.NonPublic;
        static TechniqueMetric M(string technique, string code, int opportunities, int errors) =>
            new TechniqueMetric { technique = technique, code = code, opportunities = opportunities, errors = errors };

        [Test]
        public void StatisticsShowCardsAndABarForEveryKindOfShot()
        {
            var host = new GameObject("Stats test menu");
            host.SetActive(false);
            var canvas = new GameObject("Stats test canvas", typeof(RectTransform), typeof(Canvas));
            try
            {
                canvas.GetComponent<Canvas>().renderMode = RenderMode.WorldSpace;
                ((RectTransform)canvas.transform).sizeDelta = new Vector2(1280, 720);
                var menu = host.AddComponent<PlayerProgressionMenu>();
                menu.modal = (RectTransform)Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/UI/Profile Panel.prefab"), canvas.transform).transform;
                menu.modal.gameObject.SetActive(true);
                Type type = typeof(PlayerProgressionMenu);
                type.GetMethod("BindPanel", InstancePrivate).Invoke(menu, null);
                Type dataType = type.GetNestedType("DetailData", BindingFlags.NonPublic), gameType = type.GetNestedType("GameData", BindingFlags.NonPublic), playerType = type.GetNestedType("PlayerData", BindingFlags.NonPublic);
                object Make(Type kind, params (string name, object value)[] fields)
                {
                    var made = Activator.CreateInstance(kind, true);
                    foreach (var (name, value) in fields)
                        kind.GetField(name).SetValue(made, value);
                    return made;
                }
                var games = Array.CreateInstance(gameType, 1);
                games.SetValue(Make(gameType, ("gameNumber", 1), ("teamAScore", 11), ("teamBScore", 7), ("completed", true)), 0);
                var figures = new GameTechniqueMetrics { gameNumber = 1, metrics = new List<TechniqueMetric> { M("Drive", "Miss", 36, 3), M("Drive", "Net", 36, 1), M("Drive", "Out", 36, 0), M("Drop", "Miss", 1, 0), M("Serve", "Out", 12, 0) } };
                var players = Array.CreateInstance(playerType, 2);
                players.SetValue(Make(playerType, ("name", "Minh Anh"), ("team", 0), ("analysisState", "ready"), ("games", new[] { figures })), 0);
                players.SetValue(Make(playerType, ("name", "Tuấn Kiệt"), ("team", 1), ("analysisState", "pending"), ("games", new GameTechniqueMetrics[0])), 1);
                type.GetField("detailMatch", InstancePrivate).SetValue(menu, new MatchResult { id = "1", kind = MatchKind.RankedSingles });
                type.GetField("detailData", InstancePrivate).SetValue(menu, Make(dataType, ("teamAWins", 2), ("teamBWins", 1), ("mode", 1), ("endedAt", DateTime.UtcNow), ("games", games), ("players", players)));
                var detail = menu.modal.Find("SafeArea/Window").GetComponent<UiParts>().Part("Match Detail");
                detail.gameObject.SetActive(true);
                type.GetField("showStatistics", InstancePrivate).SetValue(menu, true);
                type.GetMethod("RenderMatchDetail", InstancePrivate).Invoke(menu, null);
                Canvas.ForceUpdateCanvases();

                var list = detail.Find("Stats Player").parent;
                UiParts[] Shown(string prefix) => list.Cast<Transform>().Where(t => t.gameObject.activeSelf && t.name.StartsWith(prefix)).Select(t => t.GetComponent<UiParts>()).ToArray();
                Assert.That(list.Cast<Transform>().Single(t => t.gameObject.activeSelf && t.name.StartsWith("GameTags")).GetComponent<UiParts>().Label("Game").text, Is.EqualTo("Ván 1   ·   11 : 7"));
                var people = Shown("PlayerStats");
                Assert.That(people.Select(p => p.Label("Player").text), Is.EqualTo(new[] { "Minh Anh", "Tuấn Kiệt" }));
                var me = people[0];
                Assert.That(new[] { "Shots", "Clean", "Rate", "Errors" }.Select(k => me.Label(k).text), Is.EqualTo(new[] { "49", "45", "92%", "4" }));
                Assert.That(me.Find("Note").gameObject.activeSelf, Is.False);
                Assert.That(people[1].Find("Note").gameObject.activeSelf, Is.True, "a player still being analysed shows a line, not empty cards");
                Assert.That(people[1].Label("Note").text, Is.EqualTo("HLV đang phân tích ván này…"));
                Assert.That(people[1].Find("Shots Card").gameObject.activeSelf, Is.False);

                var shots = Shown("ShotStats");
                Assert.That(shots.Select(s => s.Label("Shot").text), Is.EqualTo(new[] { "Đánh bạt", "Giao bóng", "Bỏ nhỏ" }));
                var drive = shots[0];
                Assert.That(drive.Label("Count").text, Is.EqualTo("36 cú"));
                Assert.That(drive.Label("Faults").text, Is.EqualTo("Đánh hụt 3 · Bóng chạm lưới 1"));
                Assert.That(drive.Label("Rate").text, Is.EqualTo("89%"));
                Assert.That(drive.Label("Errors").text, Is.EqualTo("4 LỖI"));
                var good = (RectTransform)drive.Find("Good"); var bad = (RectTransform)drive.Find("Bad");
                Assert.That(good.anchorMax.x, Is.EqualTo(32f / 36).Within(1e-4f));
                Assert.That(bad.anchorMin.x, Is.EqualTo(32f / 36).Within(1e-4f));
                Assert.That(bad.gameObject.activeSelf, Is.True);
                Assert.That(shots[1].Find("Bad").gameObject.activeSelf, Is.False, "a kind with no fault is all gold");
                foreach (var row in people.Concat(shots))
                    foreach (var label in row.GetComponentsInChildren<TMP_Text>())
                    {
                        label.ForceMeshUpdate();
                        Assert.That(label.isTextTruncated, Is.False, row.name + "/" + label.name);
                    }
            }
            finally
            {
                Object.DestroyImmediate(canvas);
                Object.DestroyImmediate(host);
            }
        }

        [Test]
        public void StatisticsRowsAreAuthoredInThePrefab()
        {
            var panel = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/UI/Profile Panel.prefab").transform;
            var all = panel.GetComponentsInChildren<Transform>(true);
            Assert.That(all.Any(t => t.name == "Stats Row"), Is.False, "the long text list is gone");
            var player = all.Single(t => t.name == "Stats Player");
            foreach (var piece in new[] { "Avatar", "Player", "Role", "Note", "Shots", "Clean", "Rate", "Errors", "Shots Label", "Errors Label" })
                Assert.IsNotNull(player.GetComponent<UiParts>().Find(piece), piece);
            var shot = all.Single(t => t.name == "Stats Shot");
            foreach (var piece in new[] { "Shot", "Count", "Share Groove", "Good", "Bad", "Faults", "Rate", "Errors" })
                Assert.IsNotNull(shot.GetComponent<UiParts>().Find(piece), piece);
            var heading = all.Single(t => t.name == "Stats Game");
            Assert.That(heading.Find("Good Key Label").GetComponent<TMP_Text>().text, Is.EqualTo("Cú chuẩn"));
            Assert.That(player.parent, Is.SameAs(heading.parent));
            Assert.That(shot.parent, Is.SameAs(heading.parent));
        }

        [Test]
        public void DrillShowsHowOftenInLargeType()
        {
            var panel = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/UI/Coaching Panel.prefab").transform;
            var all = panel.GetComponentsInChildren<Transform>(true);
            for (int i = 1; i <= 3; i++)
            {
                var drill = all.Single(t => t.name == "Drill " + i).GetComponent<UiParts>();
                var reason = drill.Label("Reason"); var name = drill.Label("Name");
                Assert.That(reason.fontSize, Is.GreaterThanOrEqualTo(14), "the line under the drill is as large as its name");
                Assert.That(reason.fontSize, Is.EqualTo(name.fontSize));
                Assert.That(drill.Label("Count").fontSize, Is.GreaterThan(name.fontSize));
                Assert.IsNotNull(drill.Find("Period"));
                var button = (RectTransform)drill.Find("Practice"); var count = drill.Label("Count").rectTransform;
                Assert.That(count.anchoredPosition.x - count.rect.width / 2, Is.GreaterThan(button.anchoredPosition.x + button.rect.width / 2), "the count sits beside the button, not on it");
            }
        }
    }
}
