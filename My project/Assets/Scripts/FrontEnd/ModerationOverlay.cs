using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using PickleVerse.Multiplayer;
using PickleVerse.Services;
using PickleVerse.Services.Api;
using PickleVerse.Settings;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace PickleVerse.FrontEnd
{
    public sealed class ModerationOverlay : MonoBehaviour
    {
#if UNITY_SERVER
        void Awake() => gameObject.SetActive(false);
#else
        const int CategoryCount = 6;

        static ModerationOverlay instance;
        readonly bool[] picked = new bool[CategoryCount];
        List<SanctionDecision> decisions = new List<SanctionDecision>();
        List<PlayerAppeal> appeals = new List<PlayerAppeal>();
        List<ReportTarget> targets = new List<ReportTarget>();
        List<ReportCategoryOption> categories = new List<ReportCategoryOption>();

        GameObject scrim;
        UiParts window;
        UiRows decisionRows;
        TMP_InputField reportText, appealText;
        Button entry;
        Guid? reportTarget;
        string matchId, notice = "", reportHint, categoryHint = "";
        int index, requestVersion, sessionVersion = -1;
        bool opened, reporting, busy, submitted, autoOpened;
        string sceneName;

        AccountService Account => AccountRuntime.Ensure().Account;
        public static bool IsOpen => instance && instance.opened;
        TMP_InputField Statement => reporting ? reportText : appealText;

        void Awake()
        {
            sceneName = gameObject.scene.name;
            scrim = transform.Find("Scrim").gameObject;
            window = scrim.transform.Find("Window").GetComponent<UiParts>();
            decisionRows = new UiRows(window.Part("Decision Row"));
            reportHint = window.Label("Report Note").text;
            reportText = window.Get<TMP_InputField>("Report Text");
            appealText = window.Get<TMP_InputField>("Appeal Text");
            reportText.onValueChanged.AddListener(_ => UpdateControls());
            appealText.onValueChanged.AddListener(_ => UpdateControls());
            for (int slot = 0; slot < CategoryCount; slot++)
            {
                int choice = slot;
                window.Click("Category " + (slot + 1), () =>
                {
                    picked[choice] = !picked[choice];
                    ShowCategories(choice);
                    UpdateControls();
                });
            }
            window.Click("Previous Player", () => ShowTarget(index - 1));
            window.Click("Next Player", () => ShowTarget(index + 1));
            window.Click("Send Report", () => _ = Send());
            window.Click("Send Appeal", () => _ = Send());
            window.Click("Refresh", () => _ = Reload());
            foreach (string name in new[] { "Close Report", "Cancel Report", "Close Decisions", "Sign Out" })
                window.Click(name, Close);
            entry = transform.Find("Entry")?.GetComponent<Button>();
            if (entry)
            {
                entry.onClick.AddListener(OpenEntry);
                entry.gameObject.SetActive(false);
            }
            scrim.SetActive(false);
        }

        void OnEnable()
        {
            if (gameObject.scene == SceneManager.GetActiveScene()) instance = this;
            SceneManager.activeSceneChanged += OnActiveSceneChanged;
        }

        void OnDisable()
        {
            SceneManager.activeSceneChanged -= OnActiveSceneChanged;
            if (instance == this) instance = null;
            ResetSession();
        }

        void OnActiveSceneChanged(Scene previousScene, Scene currentScene)
        {
            if (gameObject.scene == currentScene) instance = this;
            else if (gameObject.scene == previousScene)
            {
                ResetSession();
                if (instance == this) instance = null;
            }
        }

        void Update()
        {
            if (instance != this) return;
            if (sessionVersion != Account.SessionVersion)
            {
                ResetSession();
                sessionVersion = Account.SessionVersion;
            }

            bool restrictedLogin = sceneName == "Login" && Account.IsRestricted;
            var match = NetworkMatch.Instance;
            bool result = sceneName == "MultiplayerCourt" && match && match.Finished && match.Roster != null && !MultiplayerCourtUI.HudShown;
            bool canOpenFromEntry = restrictedLogin || result;
            bool available = Account.IsSignedIn && (sceneName == "Menu" || canOpenFromEntry) && !SceneLoading.IsBlocking;
            if (entry) entry.gameObject.SetActive(available && canOpenFromEntry && !opened);
            if (!available)
            {
                CloseView();
                return;
            }

            if (restrictedLogin && !autoOpened)
            {
                autoOpened = true;
                OpenDecisions();
            }
            if (!opened) return;
            FrontEndModalInput.TryAcquire(this);
            if (!busy && !Account.IsRestricted && !Statement.isFocused && Keyboard.current?.escapeKey.wasPressedThisFrame == true)
                CloseView();
        }

        void ResetSession()
        {
            CloseView();
            decisions.Clear();
            appeals.Clear();
            targets.Clear();
            categories.Clear();
            autoOpened = false;
        }

        void OpenEntry()
        {
            if (sceneName == "MultiplayerCourt")
            {
                var match = NetworkMatch.Instance;
                if (match && match.Finished && match.Roster != null) OpenReport(match.Roster.matchId, null);
            }
            else if (sceneName == "Login" && Account.IsRestricted) OpenDecisions();
        }

        public static void ShowReport(string id, Guid player)
        {
            if (instance) instance.OpenReport(id, player);
        }

        void OpenReport(string id, Guid? player)
        {
            if (busy || !Guid.TryParse(id, out var match)) return;
            matchId = match.ToString("D");
            reportTarget = player;
            targets.Clear();
            categories.Clear();
            Open(true);
        }

        void OpenDecisions()
        {
            if (busy) return;
            decisions.Clear();
            appeals.Clear();
            Open(false);
        }

        void Open(bool report)
        {
            opened = true;
            reporting = report;
            index = 0;
            submitted = false;
            notice = "";
            window.Show("Report Page", report);
            window.Show("Decision Page", !report);
            scrim.SetActive(true);
            ClearForm();
            _ = Reload();
        }

        void ClearForm()
        {
            reportText.SetTextWithoutNotify("");
            appealText.SetTextWithoutNotify("");
            Array.Clear(picked, 0, picked.Length);
        }

        async Task Reload()
        {
            if (!opened || busy) return;
            busy = true;
            int request = ++requestVersion;
            int session = Account.SessionVersion;
            Guid selected = !reporting && decisions.Count > 0 ? decisions[index].SanctionId : Guid.Empty;
            var selectedIds = SelectedCategoryIds();
            notice = "Đang tải…";
            Render();
            try
            {
                if (reporting)
                {
                    var targetTask = Account.SendAuthorizedAsync<List<ReportTarget>>("GET", "api/Matches/" + matchId + "/report-targets");
                    var categoryTask = Account.SendAuthorizedAsync<List<ReportCategoryOption>>("GET", "api/Matches/report-categories");
                    await Task.WhenAll(targetTask, categoryTask);
                    if (!Current(request, session)) return;
                    targets = targetTask.Result.Where(target => !reportTarget.HasValue || target.PlayerId == reportTarget.Value).ToList();
                    categories = categoryTask.Result;
                    index = Mathf.Clamp(index, 0, Math.Max(0, targets.Count - 1));
                    for (int i = 0; i < CategoryCount; i++)
                        picked[i] = i < categories.Count && selectedIds.Contains(categories[i].Id);
                }
                else
                {
                    var decisionTask = Account.SendAuthorizedAsync<List<SanctionDecision>>("GET", "api/Moderation/decisions");
                    var appealTask = Account.SendAuthorizedAsync<List<PlayerAppeal>>("GET", "api/Moderation/appeals");
                    await Task.WhenAll(decisionTask, appealTask);
                    if (!Current(request, session)) return;
                    decisions = decisionTask.Result;
                    appeals = appealTask.Result;
                    index = Math.Max(0, decisions.FindIndex(decision => decision.SanctionId == selected));
                }
                notice = "";
            }
            catch (Exception error)
            {
                if (Current(request, session)) notice = error.Message;
            }
            finally
            {
                if (Current(request, session))
                {
                    busy = false;
                    Render();
                }
            }
        }

        bool Current(int request, int session) =>
            this && opened && request == requestVersion && Account.SessionVersion == session;

        void ShowTarget(int position)
        {
            if (busy || position < 0 || position >= targets.Count) return;
            index = position;
            submitted = false;
            notice = "";
            ClearForm();
            Render();
        }

        void SelectDecision(int position)
        {
            if (busy || position == index || position < 0 || position >= decisions.Count) return;
            index = position;
            notice = "";
            ClearForm();
            Render();
        }

        void Render()
        {
            if (reporting) RenderReport();
            else RenderDecisions();
            UpdateControls();
        }

        void RenderReport()
        {
            bool known = targets.Count > 0;
            window.Text("Target Name", known ? targets[index].PlayerName : busy ? "Đang tải người chơi…" : "Không có người chơi phù hợp");
            window.Text("Target Info", known ? targets.Count > 1 ? $"Người chơi {index + 1} trên {targets.Count} trong trận này" : "Người chơi trong trận này" : "");
            ScreenUiTheme.Avatar(window.Find("Avatar"), known ? targets[index].PlayerName : "?");
            window.Show("Previous Player", targets.Count > 1);
            window.Show("Next Player", targets.Count > 1);
            ShowCategories(-1);
        }
        void ShowCategories(int last)
        {
            for (int i = 0; i < CategoryCount; i++)
            {
                string key = "Category " + (i + 1);
                window.Show(key, i < categories.Count && targets.Count > 0);
                if (i >= categories.Count) continue;
                window.Press(key).GetComponentInChildren<TMP_Text>(true).text = categories[i].Name;
                ScreenUiTheme.Selection(window.Press(key), picked[i]);
            }
            // The line under the form explains the category that was just chosen.
            categoryHint = last >= 0 && last < categories.Count && picked[last] ? categories[last].Description : "";
        }

        void RenderDecisions()
        {
            decisionRows.Clear();
            for (int i = 0; i < decisions.Count; i++)
            {
                int position = i;
                var decision = decisions[i];
                bool on = i == index;
                var row = decisionRows.Add("Decision " + (i + 1));
                row.GetComponent<Image>().color = on ? ScreenUiTheme.Gold : ScreenUiTheme.Carbon;
                row.Text("Type", Restriction(decision), on ? ScreenUiTheme.Ink : ScreenUiTheme.Text);
                row.Text("Date", Time(decision.CreatedAt), on ? ScreenUiTheme.Ink : ScreenUiTheme.Muted);
                row.Text("Row Status", Status(decision), on ? ScreenUiTheme.Ink : ScreenUiTheme.Muted);
                var press = row.GetComponent<Button>();
                press.onClick.RemoveAllListeners();
                press.onClick.AddListener(() => SelectDecision(position));
                press.interactable = !busy;
            }
            bool known = decisions.Count > 0;
            window.Show("Reason List", known);
            window.Show("Decision Empty", !known);
            window.Text("Decision Empty", busy ? "Đang tải quyết định…" : notice.Length > 0 ? "Chưa tải được quyết định." : "Chưa có quyết định xử lý.");
            window.Show("Countdown Tape", known && decisions[index].Active && decisions[index].ExpiresAt.HasValue);
            if (!known) return;
            var selected = decisions[index];
            var appeal = CurrentAppeal();
            window.Text("Reason", selected.Reason);
            window.Text("Issued", "Ban hành " + Time(selected.CreatedAt));
            window.Text("Expiry", "Thời hạn " + (selected.ExpiresAt.HasValue ? Time(selected.ExpiresAt.Value) : "không giới hạn"));
            if (selected.ExpiresAt.HasValue)
            {
                var left = selected.ExpiresAt.Value.ToUniversalTime() - DateTime.UtcNow;
                window.Text("Countdown", $"Còn {Math.Max(0, (int)left.TotalDays)} ngày {Math.Max(0, left.Hours)} giờ {Math.Max(0, left.Minutes)} phút");
            }
            window.Text("Appeal", appeal == null ? "Bạn có thể gửi một khiếu nại cho quyết định này."
                : $"Khiếu nại: {AppealStatus(appeal.Status)}\n{appeal.Statement}\nKết luận: {appeal.DecisionReason ?? "đang chờ xem xét"}");
            window.Get<ScrollRect>("Reason List").verticalNormalizedPosition = 1;
        }

        PlayerAppeal CurrentAppeal() => decisions.Count == 0 ? null
            : appeals.FirstOrDefault(appeal => appeal.SanctionId == decisions[index].SanctionId);
        int[] SelectedCategoryIds() => categories.Take(CategoryCount)
            .Where((category, i) => picked[i]).Select(category => category.Id).ToArray();
        bool CanWrite => reporting ? targets.Count > 0 && categories.Count > 0 && !submitted
            : decisions.Count > 0 && CurrentAppeal() == null;
        bool CanSend => CanWrite && !busy && Statement.text.Trim().Length >= (reporting ? 3 : 10) && (!reporting || picked.Any(choice => choice));

        void UpdateControls()
        {
            if (reporting)
            {
                window.Press("Send Report").interactable = CanSend;
                window.Press("Cancel Report").GetComponentInChildren<TMP_Text>(true).text = submitted ? "ĐÓNG" : "HỦY";
                for (int i = 0; i < CategoryCount; i++)
                    window.Press("Category " + (i + 1)).interactable = !busy && !submitted;
                window.Press("Previous Player").interactable = !busy && index > 0;
                window.Press("Next Player").interactable = !busy && index + 1 < targets.Count;
                window.Text("Report Count", $"{reportText.text.Length} / {reportText.characterLimit}");
                window.Text("Report Note", notice.Length > 0 ? notice : string.IsNullOrEmpty(categoryHint) ? reportHint : categoryHint);
            }
            else
            {
                window.Show("Appeal Form", CanWrite);
                window.Press("Send Appeal").interactable = CanSend;
                window.Press("Refresh").interactable = !busy;
                window.Show("Sign Out", Account.IsRestricted);
                window.Show("Close Decisions", !Account.IsRestricted);
                window.Text("Appeal Count", $"{appealText.text.Length} / {appealText.characterLimit}");
                window.Text("Decision Note", notice);
            }
            Statement.interactable = !busy && CanWrite;
        }

        async Task Send()
        {
            if (!opened || !CanSend) return;
            string text = Statement.text.Trim();
            int request = ++requestVersion;
            int session = Account.SessionVersion;
            busy = true;
            notice = "Đang gửi…";
            UpdateControls();
            try
            {
                if (reporting)
                {
                    await Account.SendAuthorizedAsync<ApiMessage>("POST", "api/Matches/report",
                        new { MatchId = matchId, ReportedPlayerId = targets[index].PlayerId, Reason = text, CategoryIds = SelectedCategoryIds() });
                    if (!Current(request, session)) return;
                    submitted = true;
                    notice = "Đã gửi tố cáo. Ban quản trị sẽ xem xét.";
                }
                else
                {
                    var appeal = await Account.SendAuthorizedAsync<PlayerAppeal>("POST", "api/Moderation/appeals",
                        new { SanctionId = decisions[index].SanctionId, Statement = text });
                    if (!Current(request, session)) return;
                    appeals.Add(appeal);
                    notice = "Đã gửi khiếu nại.";
                }
                ClearForm();
            }
            catch (Exception error)
            {
                if (Current(request, session)) notice = error.Message;
            }
            finally
            {
                if (Current(request, session))
                {
                    busy = false;
                    Render();
                }
            }
        }

        async void Close()
        {
            if (busy) return;
            bool restricted = Account.IsRestricted;
            CloseView();
            if (!restricted) return;
            try { await Account.LogoutAsync(); }
            catch (Exception error) { Debug.LogWarning("[Moderation] " + error.GetType().Name); }
        }

        void CloseView()
        {
            if (!opened) return;
            opened = busy = false;
            requestVersion++;
            scrim.SetActive(false);
            FrontEndModalInput.Release(this);
        }

        static string Time(DateTime value) => value.ToUniversalTime().AddHours(7).ToString("dd/MM/yyyy HH:mm");
        static string Status(SanctionDecision decision) => decision.RevokedAt.HasValue ? "Đã thu hồi" : decision.Active ? "Đang hiệu lực" : "Đã hết hạn";
        static string Restriction(SanctionDecision decision) =>
            decision.Restriction == UserAccountStatus.Suspended ? "Tạm ngưng" : "Khóa tài khoản";
        static string AppealStatus(AppealReviewStatus status) => status switch
        {
            AppealReviewStatus.Accepted => "Được chấp nhận",
            AppealReviewStatus.Declined => "Bị từ chối",
            AppealReviewStatus.Checking => "Đang xem xét",
            _ => "Đang chờ"
        };
#endif
    }
}
