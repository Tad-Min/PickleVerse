// Mục đích tệp: kiểm thử thẻ người chơi của màn xác nhận trận: trận nào trong phiên cũng phải hiện đủ, kể cả khi đội hình tới muộn.
// Nhóm chức năng: kiểm thử tự động EditMode.
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using PickleVerse.Multiplayer;
using PickleVerse.Settings;
using UnityEngine;
using L = PickleVerse.Multiplayer.ReadyCheckTimeline;
using PlayMode = PickleVerse.Multiplayer.PlayMode;

namespace PickleVerse.Tests
{
    /// <summary>
    /// One overlay lives as long as the app, so it seats the players of match after match. Its cards fly in from outside the
    /// screen and leave the same way; wherever they were left, they must land on the places drawn in the prefab.
    /// </summary>
    public sealed class ReadyCheckSeatTests
    {
        const BindingFlags Private = BindingFlags.Instance | BindingFlags.NonPublic;
        const float Landed = L.Intro + 2;
        GameObject host;
        MatchReadyOverlay overlay;
        Dictionary<string, Vector2> drawn;

        [SetUp]
        public void Open()
        {
            host = new GameObject("Ready check seats");
            overlay = host.AddComponent<MatchReadyOverlay>();
            Assert.That(Call("Build"), Is.True);
            drawn = new Dictionary<string, Vector2>();
            foreach (var card in ScreenUiTheme.Current.readyCheck.GetComponentsInChildren<RectTransform>(true).Where(r => r.name.StartsWith("Seat ")))
                drawn[card.parent.name + "/" + card.name] = card.anchoredPosition;
            Assert.That(drawn.Count, Is.EqualTo(6), "two cards for singles, four for doubles");
        }

        [TearDown]
        public void Close() => Object.DestroyImmediate(host);

        object Call(string method, params object[] arguments) => typeof(MatchReadyOverlay).GetMethod(method, Private).Invoke(overlay, arguments);

        static ReadyCheckSnapshot Match(bool doubles, params string[] ids)
        {
            var match = new ReadyCheckSnapshot { mode = doubles ? PlayMode.Doubles : PlayMode.Singles, localId = "me" };
            foreach (string id in ids)
                match.seats.Add(new ReadyCheckSeat { id = id, name = id, team = id.StartsWith("op") ? 1 : 0 });
            return match;
        }

        void Seat(ReadyCheckSnapshot match) => Call("Seat", match);
        /// <summary>Put every card where it is at t seconds; leaving goes from 0 (still) to 1 (gone).</summary>
        void At(float t, float leaving = 0)
        {
            foreach (var card in (IEnumerable)typeof(MatchReadyOverlay).GetField("cards", Private).GetValue(overlay))
                Call("Place", card, t, leaving);
        }

        void AssertLanded(int count, string when)
        {
            var shown = host.GetComponentsInChildren<RectTransform>(true).Where(r => r.name.StartsWith("Seat ") && r.gameObject.activeSelf && r.parent.gameObject.activeSelf).ToArray();
            Assert.That(shown.Length, Is.EqualTo(count), when);
            foreach (var card in shown)
                Assert.That(Vector2.Distance(card.anchoredPosition, drawn[card.parent.name + "/" + card.name]), Is.LessThan(.01f), $"{when}: {card.parent.name}/{card.name} at {card.anchoredPosition}");
        }

        [TestCase(false)]
        [TestCase(true)]
        public void EveryMatchOfASessionShowsItsPlayers(bool doubles)
        {
            for (int match = 1; match <= 3; match++)
            {
                Seat(doubles ? Match(true, "me", "mate", "op" + match, "op2") : Match(false, "me", "op" + match));
                At(0);
                At(Landed);
                AssertLanded(doubles ? 4 : 2, "match " + match);
                At(Landed + 1, 1);      // everyone accepted: the cards fly out and stay outside
            }
        }

        [Test]
        public void AnOpponentArrivingLateLeavesTheOtherCardInPlace()
        {
            Seat(Match(false, "me"));
            At(0);                      // the first card waits outside the screen
            Seat(Match(false, "me", "op"));
            At(Landed);
            AssertLanded(2, "after the line-up was completed");
        }

        [Test]
        public void AMatchCancelledDuringTheIntroDoesNotMoveTheNextOne()
        {
            Seat(Match(false, "me", "op"));
            At(L.Mine + .05f);          // cards half way in
            Seat(Match(false, "me", "op9"));
            At(Landed);
            AssertLanded(2, "the match after a cancelled one");
        }
    }
}
