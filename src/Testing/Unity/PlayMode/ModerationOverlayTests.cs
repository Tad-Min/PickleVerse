using System;
using System.Collections;
using System.Linq;
using System.Reflection;
using System.Threading;
using System.Threading.Tasks;
using NUnit.Framework;
using PickleVerse.FrontEnd;
using PickleVerse.Services;
using PickleVerse.Services.Api;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace PickleVerse.Tests.PlayMode
{
    public sealed class ModerationOverlayTests
    {
        [UnityTest]
        public IEnumerator MenuLoadsOnlyPlayerReportOverlay()
        {
            double startupDeadline = Time.realtimeSinceStartupAsDouble + 15;
            while (SceneManager.GetActiveScene().name != AccountScreen.LoginScene && Time.realtimeSinceStartupAsDouble < startupDeadline)
                yield return null;
            Assert.That(SceneManager.GetActiveScene().name, Is.EqualTo(AccountScreen.LoginScene));

            yield return SceneManager.LoadSceneAsync("Menu", LoadSceneMode.Additive);
            var menu = SceneManager.GetSceneByName("Menu");
            AsyncOperation unload;
            try
            {
                var roots = menu.GetRootGameObjects();
                Assert.That(roots.Any(root => root.name == "Moderation"), Is.False);
                var overlay = roots.Single(root => root.name == "PlayerReportOverlay");
                Assert.That(overlay.GetComponent<ModerationOverlay>(), Is.Not.Null);
                Assert.That(overlay.transform.Find("Scrim/Window/Report"), Is.Not.Null);
                Assert.That(overlay.transform.Find("Entry"), Is.Null);
                Assert.That(overlay.transform.Find("Scrim/Window/Decision"), Is.Null);
                Assert.That(overlay.transform.Find("Scrim/Window/Navigation/Rows"), Is.Null);
            }
            finally
            {
                unload = SceneManager.UnloadSceneAsync(menu);
            }
            yield return unload;
        }

        [UnityTest]
        public IEnumerator RestrictedLoginOpensNewestDecisionAndKeepsSelectionOnRefresh()
        {
            double startupDeadline = Time.realtimeSinceStartupAsDouble + 15;
            while (SceneManager.GetActiveScene().name != AccountScreen.LoginScene && Time.realtimeSinceStartupAsDouble < startupDeadline)
                yield return null;
            Assert.That(SceneManager.GetActiveScene().name, Is.EqualTo(AccountScreen.LoginScene));
            yield return null;
            var overlay = Object.FindAnyObjectByType<ModerationOverlay>();
            Assert.That(overlay, Is.Not.Null, "Login is missing its scene-authored moderation prefab.");
            var runtime = AccountRuntime.Ensure();
            var property = typeof(AccountRuntime).GetProperty(nameof(AccountRuntime.Account));
            var original = runtime.Account;
            var account = new AccountService(new ApiClient(new RestrictedTransport()));
            property.SetValue(runtime, account);
            try
            {
                var login = account.LoginAsync("moderation@example.invalid", "Fixture1!");
                yield return new WaitUntil(() => login.IsCompleted);
                Assert.That(login.IsCompletedSuccessfully, Is.True, login.Exception?.ToString());
                var type = overlay.transform.Find("Scrim/Window/Decision/Type").GetComponent<TMP_Text>();
                var deadline = Time.realtimeSinceStartupAsDouble + 5;
                while ((!ModerationOverlay.IsOpen || type.text != "Khóa tài khoản") && Time.realtimeSinceStartupAsDouble < deadline)
                    yield return null;
                Assert.That(ModerationOverlay.IsOpen, Is.True);

                var window = overlay.transform.Find("Scrim/Window");
                var decision = window.Find("Decision");
                var reason = decision.Find("Details/Viewport/Content/Reason").GetComponent<TMP_Text>();
                Assert.That(reason.text, Does.Contain("Quyết định mới nhất"));
                Assert.That(decision.Find("Status").GetComponent<TMP_Text>().text, Is.EqualTo("Đang hiệu lực"));
                var scroll = decision.Find("Details").GetComponent<ScrollRect>();
                Canvas.ForceUpdateCanvases();
                Assert.That(scroll.content.rect.height, Is.GreaterThan(scroll.viewport.rect.height));

                Click(window.Find("Navigation/Rows/Row2").GetComponent<Button>());
                Assert.That(type.text, Is.EqualTo("Tạm ngưng"));
                Assert.That(decision.Find("Status").GetComponent<TMP_Text>().text, Is.EqualTo("Đã thu hồi"));
                Assert.That(decision.Find("Details/Viewport/Content/Appeal").GetComponent<TMP_Text>().text,
                    Does.Contain("Được chấp nhận").And.Contain("Đã kiểm tra lại bằng chứng"));

                Click(window.Find("Footer/Refresh").GetComponent<Button>());
                yield return null;
                Assert.That(reason.text, Does.Contain("Quyết định cũ"));
                Click(window.Find("Navigation/Next").GetComponent<Button>());
                Assert.That(window.Find("Navigation/PageLabel").GetComponent<TMP_Text>().text, Is.EqualTo("2 / 2"));
                Assert.That(reason.text, Does.Contain("Quyết định đã hết hạn"));

                var close = window.Find("Footer/Close").GetComponent<Button>();
                Assert.That(close.GetComponentInChildren<TMP_Text>().text, Is.EqualTo("Đăng xuất"));
                Click(close);
                yield return null;
                Assert.That(ModerationOverlay.IsOpen, Is.False);
                Assert.That(account.IsSignedIn, Is.False);
            }
            finally
            {
                property.SetValue(runtime, original);
            }
        }

        static void Click(Button button)
        {
            Assert.That(button.isActiveAndEnabled && button.IsInteractable(), Is.True);
            var pointer = new PointerEventData(EventSystem.current) { button = PointerEventData.InputButton.Left };
            Assert.That(ExecuteEvents.Execute(button.gameObject, pointer, ExecuteEvents.pointerClickHandler), Is.True);
        }

        sealed class RestrictedTransport : IApiTransport
        {
            const string User = "aa000000-0000-4000-8000-000000000001";
            static string Decision(int day, string restriction, string reason, string expires = "null", string revoked = "null") =>
                "{\"sanctionId\":\"bb000000-0000-4000-8000-00000000000" + day
                + "\",\"restriction\":\"" + restriction + "\",\"reason\":\"" + reason
                + "\",\"createdAt\":\"2026-12-0" + day + "T06:00:00Z\",\"expiresAt\":" + expires + ",\"revokedAt\":" + revoked + "}";

            public Task<ApiHttpResponse> SendAsync(string method, string path, string json, string bearerToken, CancellationToken cancellation)
            {
                string data = path switch
                {
                    "api/Auth/login" => "{\"success\":true,\"accessToken\":\"fixture-access\",\"refreshToken\":\"fixture-refresh\",\"accessScope\":\"appeals\","
                        + "\"profile\":{\"userId\":\"" + User + "\",\"playerName\":\"Moderation fixture\",\"level\":1}}",
                    "api/Auth/session" or "api/Auth/logout" => "{\"message\":\"ok\"}",
                    "api/Moderation/decisions" => "[" + string.Join(",", new[]
                    {
                        Decision(6, "BANNED", "Quyết định mới nhất. " + string.Concat(Enumerable.Repeat("Nội dung dài dùng để kiểm tra cuộn. ", 48))),
                        Decision(5, "SUSPENDED", "Quyết định cũ.", revoked: "\"2026-12-06T06:00:00Z\""),
                        Decision(4, "BANNED", "Quyết định 4."), Decision(3, "BANNED", "Quyết định 3."),
                        Decision(2, "BANNED", "Quyết định 2."), Decision(1, "SUSPENDED", "Quyết định đã hết hạn.", expires: "\"2020-12-02T06:00:00Z\"")
                    }) + "]",
                    "api/Moderation/appeals" => "[{\"sanctionId\":\"bb000000-0000-4000-8000-000000000005\",\"status\":\"ACCEPTED\","
                        + "\"statement\":\"Đề nghị xem lại\",\"decisionReason\":\"Đã kiểm tra lại bằng chứng\"}]",
                    _ => throw new InvalidOperationException("Unexpected request: " + method + " " + path)
                };
                return Task.FromResult(new ApiHttpResponse(200, "{\"success\":true,\"data\":" + data + "}"));
            }
        }
    }
}
