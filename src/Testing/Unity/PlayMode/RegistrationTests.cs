using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using System.Threading;
using System.Threading.Tasks;
using NUnit.Framework;
using PickleVerse.FrontEnd;
using PickleVerse.Services;
using PickleVerse.Services.Api;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace PickleVerse.Tests.PlayMode
{
    public sealed class RegistrationTests
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void PreserveRunnerDuringInitialLoginRedirect()
        {
            // Authentication replaces Unity's temporary startup scene with Login.
            var runner = GameObject.Find("Code-based tests runner");
            if (runner)
                Object.DontDestroyOnLoad(runner);
        }

        [UnityTest, NUnit.Framework.Property("CaseId", "TC-F01-03")]
        public IEnumerator RegistrationWithEmptyEmailShowsInlineValidationAndSendsNoRequest()
        {
            double deadline = Time.realtimeSinceStartupAsDouble + 15;
            while (SceneManager.GetActiveScene().name != AccountScreen.LoginScene && Time.realtimeSinceStartupAsDouble < deadline)
                yield return null;
            Assert.That(SceneManager.GetActiveScene().name, Is.EqualTo(AccountScreen.LoginScene));
            yield return null;

            var screen = Object.FindAnyObjectByType<AccountScreen>();
            var panel = Object.FindAnyObjectByType<AccountPanelView>();
            Assert.That(screen, Is.Not.Null);
            Assert.That(panel, Is.Not.Null);
            Assert.That(EventSystem.current, Is.Not.Null);

            // Keep the scene controller and its button wiring. Substitute only its outbound account transport.
            var account = typeof(AccountScreen).GetField("account", BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.That(account, Is.Not.Null);
            var original = account.GetValue(screen);
            var transport = new RecordingTransport();
            account.SetValue(screen, new AccountService(new ApiClient(transport)));
            try
            {
                Click(panel.switchPage);
                Assert.That(panel.submitLabel.text, Is.EqualTo("TẠO TÀI KHOẢN"));
                panel.email.SetTextWithoutNotify(string.Empty);
                panel.password.SetTextWithoutNotify(string.Empty);
                panel.confirmPassword.SetTextWithoutNotify(string.Empty);

                Click(panel.submit);
                yield return null;

                Assert.That(panel.feedback.isActiveAndEnabled, Is.True);
                Assert.That(panel.feedback.text, Is.EqualTo("Vui lòng nhập địa chỉ email hợp lệ."));
                Assert.That(panel.form.interactable, Is.True);
                Assert.That(panel.submitLabel.text, Is.EqualTo("TẠO TÀI KHOẢN"));
                Assert.That(transport.Requests, Is.Empty);
            }
            finally
            {
                if (screen)
                    account.SetValue(screen, original);
            }
        }

        static void Click(Button button)
        {
            Assert.That(button.isActiveAndEnabled && button.IsInteractable(), Is.True);
            var pointer = new PointerEventData(EventSystem.current) { button = PointerEventData.InputButton.Left };
            Assert.That(ExecuteEvents.Execute(button.gameObject, pointer, ExecuteEvents.pointerClickHandler), Is.True);
        }

        sealed class RecordingTransport : IApiTransport
        {
            public readonly List<string> Requests = new();

            public Task<ApiHttpResponse> SendAsync(string method, string path, string json, string bearerToken, CancellationToken cancellation)
            {
                Requests.Add(method + " " + path);
                return Task.FromResult(new ApiHttpResponse(500, "{}"));
            }
        }
    }
}
