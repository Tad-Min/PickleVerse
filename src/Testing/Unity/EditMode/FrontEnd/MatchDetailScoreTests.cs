using System;
using System.Reflection;
using NUnit.Framework;
using PickleVerse.FrontEnd;
using PickleVerse.Progression;
using PickleVerse.Settings;
using TMPro;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

namespace PickleVerse.Tests.FrontEnd
{
    /// <summary>The match detail sheet of the Profile Panel prefab, filled in without a server.</summary>
    public sealed class MatchDetailScoreTests
    {
        const BindingFlags InstancePrivate = BindingFlags.Instance | BindingFlags.NonPublic;

        [TestCase(1, -1, "Bắt đầu bên trái")]
        [TestCase(1, 1, "Bắt đầu bên phải")]
        [TestCase(2, -1, "Bắt đầu bên trái")]
        public void SheetShowsEveryPlayerAndTheScoreOfTheGame(int playersPerTeam, int teamAStartSide, string side)
        {
            var host = new GameObject("Score test menu");
            host.SetActive(false);
            var canvas = new GameObject("Score test canvas", typeof(RectTransform), typeof(Canvas));
            try
            {
                canvas.GetComponent<Canvas>().renderMode = RenderMode.WorldSpace;
                ((RectTransform)canvas.transform).sizeDelta = new Vector2(1280, 720);
                var menu = host.AddComponent<PlayerProgressionMenu>();
                var prefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/UI/Profile Panel.prefab");
                menu.modal = (RectTransform)Object.Instantiate(prefab, canvas.transform).transform;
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
                games.SetValue(Make(gameType, ("gameNumber", 2), ("teamAScore", 11), ("teamBScore", 7), ("teamAStartSide", teamAStartSide), ("completed", true)), 0);
                var players = Array.CreateInstance(playerType, playersPerTeam * 2);
                for (int i = 0; i < players.Length; i++)
                    players.SetValue(Make(playerType, ("name", $"Người chơi {i + 1}"), ("team", i / playersPerTeam), ("canReport", i == playersPerTeam)), i);
                type.GetField("detailMatch", InstancePrivate).SetValue(menu, new MatchResult { id = "1", kind = MatchKind.Custom });
                type.GetField("detailData", InstancePrivate).SetValue(menu, Make(dataType, ("teamAWins", 2), ("teamBWins", 1), ("mode", playersPerTeam), ("endedAt", DateTime.UtcNow), ("games", games), ("players", players)));
                var detail = menu.modal.Find("SafeArea/Window").GetComponent<UiParts>().Part("Match Detail");
                detail.gameObject.SetActive(true);
                type.GetMethod("RenderMatchDetail", InstancePrivate).Invoke(menu, null);
                Canvas.ForceUpdateCanvases();

                string shape = playersPerTeam == 1 ? " Solo" : " Duo";
                for (int i = 0; i < players.Length; i++)
                {
                    var team = detail.Part((i < playersPerTeam ? "Own" : "Other") + shape);
                    string slot = playersPerTeam == 1 ? "" : " " + (i % playersPerTeam + 1);
                    var label = team.Label("Name" + slot);
                    label.ForceMeshUpdate();
                    Assert.That(label.text, Is.EqualTo($"Người chơi {i + 1}"));
                    Assert.That(label.isTextTruncated, Is.False);
                    Assert.That(team.Find("Report" + slot).gameObject.activeSelf, Is.EqualTo(i == playersPerTeam));
                }
                var row = detail.Find("Game2") ?? detail.Find("Game Row").parent.Find("Game2");
                var parts = row.GetComponent<UiParts>();
                Assert.That(parts.Label("Own Points").text, Is.EqualTo("11"));
                Assert.That(parts.Label("Other Points").text, Is.EqualTo("7"));
                Assert.That(parts.Label("Side").text, Is.EqualTo(side));
                Assert.That(parts.Label("Winner").text, Is.EqualTo("Bạn thắng"));
                Assert.That(detail.Label("Own Series").text, Is.EqualTo("2"));
                Assert.That(detail.Label("Kind").text, Does.EndWith($"{playersPerTeam}v{playersPerTeam}"));
            }
            finally
            {
                Object.DestroyImmediate(canvas);
                Object.DestroyImmediate(host);
            }
        }
    }
}
