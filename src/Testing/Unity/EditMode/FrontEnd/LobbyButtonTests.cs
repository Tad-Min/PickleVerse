// Mục đích tệp: kiểm thử nút vợt và nút CHƠI của sảnh.
using System.Linq;
using NUnit.Framework;
using PickleVerse.FrontEnd;
using PickleVerse.Settings;
using TMPro;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace PickleVerse.Tests.FrontEnd
{
    public sealed class LobbyButtonTests
    {
        const string Menu = "Assets/Scenes/UI/Menu.unity";
        static readonly string[] Dock = { "BtnProgression", "BtnCareer", "BtnMissions", "BtnCollection", "BtnStore", "BtnSetting" };

        [Test]
        public void PaddleTurnsPastTheStopAndSettlesOnTheYellowFace()
        {
            Assert.That(PaddleButton.TurnAngle(0), Is.Zero);
            Assert.That(PaddleButton.TurnAngle(PaddleButton.TurnTime), Is.EqualTo(180));
            Assert.That(PaddleButton.TurnAngle(PaddleButton.TurnTime * .77f), Is.EqualTo(190).Within(.1f));
            Assert.That(PaddleButton.TurnAngle(PaddleButton.TurnTime * .4f), Is.InRange(60, 140));
        }

        [Test]
        public void ServeDrawsBackThenSwingsThroughAndReturns()
        {
            Assert.That(ServeButton.SwingAngle(-1), Is.Zero);
            Assert.That(ServeButton.SwingAngle(.05f), Is.EqualTo(26).Within(.1f));
            Assert.That(ServeButton.SwingAngle(.15f), Is.EqualTo(-57).Within(.1f));
            Assert.That(ServeButton.SwingAngle(1), Is.EqualTo(0).Within(.1f));
            Assert.That(ServeButton.ServeTime, Is.LessThan(.5f), "The next screen must not wait for the ball.");
        }

        [Test]
        public void EveryDockButtonHasItsPaddleAndItsNameOnTheTape()
        {
            EditorSceneManager.OpenScene(Menu);
            var shell = Object.FindAnyObjectByType<HomeMenuShell>(FindObjectsInactive.Include);
            Assert.That(shell.dockTape, Is.Not.Null);
            var names = shell.dockTape.GetComponentsInChildren<TMP_Text>(true).Select(text => text.text).ToArray();
            Assert.That(names, Is.EqualTo(new[] { "TIẾN TRÌNH", "LỊCH SỬ", "NHIỆM VỤ", "SƯU TẬP", "CỬA HÀNG", "CÀI ĐẶT" }));
            Assert.That(Enumerable.Range(0, shell.nav.childCount).Select(i => shell.nav.GetChild(i).name), Is.EqualTo(Dock));
            foreach (string name in Dock)
            {
                var button = shell.nav.Find(name).GetComponent<Button>();
                var paddle = button.GetComponentInChildren<PaddleButton>(true);
                Assert.That(paddle, Is.Not.Null, name);
                Assert.That(paddle.face && paddle.icon && paddle.accent && paddle.front && paddle.back && paddle.mark && paddle.ball, Is.True, name);
                Assert.That(paddle.GetComponent<Image>().raycastTarget, Is.True, name);
            }
            Assert.That(shell.serve && shell.serve.spin.Length == 24 && shell.serve.spin.All(sprite => sprite), Is.True);
        }

        [Test]
        public void PointingLightsThePaddleAndALockedButtonStaysDark()
        {
            EditorSceneManager.OpenScene(Menu);
            var button = GameObject.Find("BtnSetting").GetComponent<Button>();
            var paddle = button.GetComponentInChildren<PaddleButton>();
            Play(paddle, .5f);
            Assert.That(paddle.face.sprite, Is.EqualTo(paddle.front));
            paddle.OnPointerEnter(new PointerEventData(null));
            Play(paddle, .5f);
            Assert.That(paddle.Lit, Is.True);
            Assert.That(paddle.face.sprite, Is.EqualTo(paddle.back));
            Assert.That(paddle.mark.localScale.x, Is.EqualTo(1));
            button.interactable = false;
            Play(paddle, .5f);
            Assert.That(paddle.Lit, Is.False);
            Assert.That(paddle.face.sprite, Is.EqualTo(paddle.front));
            Assert.That(paddle.icon.color.a, Is.LessThan(.5f));
            paddle.chosen = true;
            Play(paddle, .5f);
            Assert.That(paddle.face.sprite, Is.EqualTo(paddle.back), "The current choice keeps its colour while it is locked.");
        }

        [Test]
        public void PressPassesTheButtonOnlyWhileThePointerStaysOnIt()
        {
            EditorSceneManager.OpenScene(Menu);
            var paddle = GameObject.Find("BtnSetting").GetComponentInChildren<PaddleButton>();
            Play(paddle, .1f);
            var press = new PointerEventData(null) { button = PointerEventData.InputButton.Left };
            paddle.OnPointerEnter(press);
            paddle.OnPointerDown(press);
            paddle.OnPointerExit(press);
            paddle.OnPointerUp(press);
            Play(paddle, .05f);
            Assert.That(paddle.ball.enabled, Is.False);
            paddle.OnPointerEnter(press);
            paddle.OnPointerDown(press);
            paddle.OnPointerUp(press);
            Play(paddle, .05f);
            Assert.That(paddle.ball.enabled, Is.True);
            Play(paddle, 1);
            Assert.That(paddle.ball.enabled, Is.False);
        }

        static void Play(PaddleButton paddle, float seconds)
        {
            for (float t = 0; t < seconds; t += 1f / 60)
                paddle.Advance(1f / 60);
        }
    }
}
