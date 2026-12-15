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
        const int PageSize = 5;
        const int CategoryCount = 6;

        static ModerationOverlay instance;
        readonly Button[] decisionRows = new Button[PageSize];
        readonly UnityEngine.UI.Toggle[] categoryToggles = new UnityEngine.UI.Toggle[CategoryCount];
        List<SanctionDecision> decisions = new List<SanctionDecision>();
        List<PlayerAppeal> appeals = new List<PlayerAppeal>();
        List<ReportTarget> targets = new List<ReportTarget>();
        List<ReportCategoryOption> categories = new List<ReportCategoryOption>();

        GameObject scrim, decisionPane, reportPane, decisionList, form;
        RectTransform window, navigation, formRect, closeRect;
        Vector2 windowSize, listPosition, closePosition;
        float formWidth, decisionHeight, fullHeight, rowStep;
        TMP_Text title, pageLabel, targetLabel, typeLabel, statusLabel, issuedLabel, expiryLabel, reasonLabel, appealLabel;
        TMP_Text statementLabel, counter, feedback, empty;
        TMP_InputField statement;
        UnityEngine.UI.ScrollRect decisionScroll;
        Button entry, previous, next, refresh, close, submit;
        Guid? reportTarget;
        string matchId;
        int index, page, requestVersion, sessionVersion = -1;
        bool opened, reporting, busy, submitted, autoOpened;
        string sceneName;

        AccountService Account => AccountRuntime.Ensure().Account;
        public static bool IsOpen => instance && instance.opened;

        void Awake()
        {
            sceneName = gameObject.scene.name;
            scrim = transform.Find("Scrim").gameObject;
            window = (RectTransform)scrim.transform.Find("Window");
            windowSize = window.sizeDelta;
            empty = Find<TMP_Text>(window, "Empty");
            decisionPane = window.Find("Decision")?.gameObject;
            reportPane = window.Find("Report").gameObject;
            form = window.Find("Form").gameObject;
            navigation = (RectTransform)window.Find("Navigation");
            listPosition = navigation.anchoredPosition;
            formRect = (RectTransform)form.transform;
            formWidth = formRect.sizeDelta.x;
            title = Find<TMP_Text>(window, "Title");
            pageLabel = Find<TMP_Text>(window, "Navigation/PageLabel");
            if (decisionPane)
            {
                decisionHeight = ((RectTransform)decisionPane.transform).sizeDelta.y;
                fullHeight = listPosition.y - formRect.anchoredPosition.y + formRect.sizeDelta.y;
                decisionList = window.Find("Navigation/Rows").gameObject;
                for (int slot = 0; slot < PageSize; slot++)
                {
                    int row = slot;
                    decisionRows[slot] = Find<Button>(decisionList.transform, "Row" + (slot + 1));
                    decisionRows[slot].onClick.AddListener(() => SelectDecision(page * PageSize + row));
                }
                rowStep = ((RectTransform)decisionRows[0].transform).anchoredPosition.y
                    - ((RectTransform)decisionRows[1].transform).anchoredPosition.y;
                typeLabel = Find<TMP_Text>(window, "Decision/Type");
                statusLabel = Find<TMP_Text>(window, "Decision/Status");
                issuedLabel = Find<TMP_Text>(window, "Decision/Issued");
                expiryLabel = Find<TMP_Text>(window, "Decision/Expiry");
                decisionScroll = Find<UnityEngine.UI.ScrollRect>(window, "Decision/Details");
                reasonLabel = Find<TMP_Text>(decisionScroll.content, "Reason");
                appealLabel = Find<TMP_Text>(decisionScroll.content, "Appeal");
            }

            targetLabel = Find<TMP_Text>(window, "Report/Target");
            for (int slot = 0; slot < CategoryCount; slot++)
            {
                categoryToggles[slot] = Find<UnityEngine.UI.Toggle>(window, "Report/Categories/Category" + (slot + 1));
                categoryToggles[slot].onValueChanged.AddListener(_ => UpdateControls());
            }

            statementLabel = Find<TMP_Text>(window, "Form/Label");
            statement = Find<TMP_InputField>(window, "Form/Statement");
            counter = Find<TMP_Text>(window, "Form/Counter");
            feedback = Find<TMP_Text>(window, "Footer/Feedback");
            entry = transform.Find("Entry")?.GetComponent<Button>();
            previous = Find<Button>(window, "Navigation/Previous");
            next = Find<Button>(window, "Navigation/Next");
            refresh = Find<Button>(window, "Footer/Refresh");
            close = Find<Button>(window, "Footer/Close");
            closeRect = (RectTransform)close.transform;
            closePosition = closeRect.anchoredPosition;
            submit = Find<Button>(window, "Footer/Submit");

            if (entry)
            {
                entry.onClick.AddListener(OpenEntry);
                entry.gameObject.SetActive(false);
            }
            previous.onClick.AddListener(() => Navigate(-1));
            next.onClick.AddListener(() => Navigate(1));
            refresh.onClick.AddListener(() => _ = Reload());
            close.onClick.AddListener(Close);
            submit.onClick.AddListener(() => _ = Send());
            statement.onValueChanged.AddListener(_ => UpdateControls());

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

        static T Find<T>(Transform root, string path) where T : Component => root.Find(path).GetComponent<T>();
        static TMP_Text Label(Selectable control) => control.GetComponentInChildren<TMP_Text>(true);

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
            bool result = sceneName == "MultiplayerCourt" && match && match.Finished && match.Roster != null;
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
            FitWindow();
            FrontEndModalInput.TryAcquire(this);
            if (!busy && !Account.IsRestricted && !statement.isFocused && Keyboard.current?.escapeKey.wasPressedThisFrame == true)
                CloseView();
        }

        void FitWindow()
        {
            var space = ((RectTransform)scrim.transform).rect.size;
            var size = window.rect.size;
            float scale = Mathf.Min(1f, .96f * Mathf.Min(space.x / size.x, space.y / size.y));
            if (scale > 0 && !Mathf.Approximately(window.localScale.x, scale))
                window.localScale = Vector3.one * scale;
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
            if (busy || !decisionPane) return;
            decisions.Clear();
            appeals.Clear();
            Open(false);
        }

        void Open(bool report)
        {
            opened = true;
            reporting = report;
            index = page = 0;
            submitted = false;
            scrim.SetActive(true);
            ClearForm();
            title.text = report ? "Tố cáo người chơi" : "Quyết định và khiếu nại";
            statementLabel.text = report ? "Mô tả hành vi vi phạm (3–254 ký tự)" : "Nội dung khiếu nại (10–4000 ký tự)";
            statement.characterLimit = report ? 254 : 4000;
            ((TMP_Text)statement.placeholder).text = report
                ? "Mô tả hành vi bạn gặp trong trận đấu…"
                : "Giải thích vì sao bạn muốn xem xét lại quyết định này…";
            Label(submit).text = report ? "Gửi tố cáo" : "Gửi khiếu nại";
            Label(close).text = Account.IsRestricted ? "Đăng xuất" : "Đóng";
            _ = Reload();
        }

        void ClearForm()
        {
            statement.SetTextWithoutNotify("");
            foreach (var toggle in categoryToggles) toggle.SetIsOnWithoutNotify(false);
        }

        async Task Reload()
        {
            if (!opened || busy) return;
            busy = true;
            int request = ++requestVersion;
            int session = Account.SessionVersion;
            Guid selected = !reporting && decisions.Count > 0 ? decisions[index].SanctionId : Guid.Empty;
            var selectedIds = SelectedCategoryIds();
            feedback.text = reporting || decisions.Count > 0 ? "Đang tải…" : "";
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
                    for (int i = 0; i < categoryToggles.Length; i++)
                        categoryToggles[i].SetIsOnWithoutNotify(i < categories.Count && selectedIds.Contains(categories[i].Id));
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
                    page = index / PageSize;
                }
                feedback.text = "";
            }
            catch (Exception error)
            {
                if (Current(request, session)) feedback.text = error.Message;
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

        void Navigate(int delta)
        {
            if (busy) return;
            if (reporting)
            {
                index = Mathf.Clamp(index + delta, 0, targets.Count - 1);
                submitted = false;
                ClearForm();
                feedback.text = "";
                Render();
            }
            else SelectDecision(Mathf.Clamp((page + delta) * PageSize, 0, decisions.Count - 1));
        }

        void SelectDecision(int position)
        {
            if (busy || position == index || position < 0 || position >= decisions.Count) return;
            index = position;
            page = index / PageSize;
            ClearForm();
            feedback.text = "";
            Render();
        }

        void LayoutNavigation()
        {
            // A single decision needs no list. Reports use the header for the player switcher.
            bool compact = !reporting && decisions.Count <= 1;
            bool noDecision = !reporting && decisions.Count == 0;
            window.sizeDelta = compact
                ? new Vector2(formWidth - 2 * formRect.anchoredPosition.x, noDecision ? 266 : windowSize.y)
                : windowSize;
            empty.gameObject.SetActive(noDecision);
            if (noDecision)
                empty.text = busy ? "Đang tải quyết định…" : string.IsNullOrEmpty(feedback.text)
                    ? "Chưa có quyết định xử lý." : "Không thể tải quyết định.";

            formRect.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal,
                reporting ? ((RectTransform)reportPane.transform).rect.width : formWidth);
            bool paging = reporting ? targets.Count > 1 : decisions.Count > PageSize;
            previous.gameObject.SetActive(paging);
            next.gameObject.SetActive(paging);
            pageLabel.gameObject.SetActive(paging);
            navigation.gameObject.SetActive(reporting ? paging : !compact);
            if (!navigation.gameObject.activeSelf) return;
            navigation.anchoredPosition = reporting
                ? new Vector2(windowSize.x + formRect.anchoredPosition.x, -16) : listPosition;
            int rows = Mathf.Min(PageSize, decisions.Count - page * PageSize);
            float height = reporting ? 60 : fullHeight - (PageSize - rows) * rowStep - (paging ? 0 : 55);
            navigation.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, height);
        }

        void Render()
        {
            bool usingDecisionRows = decisionPane && !reporting && decisions.Count > 0;
            LayoutNavigation();
            if (decisionPane)
            {
                decisionList.SetActive(usingDecisionRows);
                decisionPane.SetActive(usingDecisionRows);
            }
            reportPane.SetActive(reporting);
            if (reporting)
            {
                pageLabel.text = targets.Count > 0 ? $"{index + 1} / {targets.Count}" : "";
                targetLabel.text = targets.Count > 0 ? "Người bị tố cáo • " + targets[index].PlayerName
                    : busy ? "Đang tải người chơi…" : "Không có người chơi phù hợp để tố cáo.";
                for (int i = 0; i < categoryToggles.Length; i++)
                {
                    var toggle = categoryToggles[i];
                    bool available = i < categories.Count && targets.Count > 0;
                    toggle.gameObject.SetActive(available);
                    if (available) Label(toggle).text = categories[i].Name + "\n" + categories[i].Description;
                }
            }
            else if (usingDecisionRows) RenderDecision();

            UpdateControls();
            if (usingDecisionRows)
            {
                Canvas.ForceUpdateCanvases();
                decisionScroll.verticalNormalizedPosition = 1;
            }
        }

        void RenderDecision()
        {
            int pageCount = (decisions.Count + PageSize - 1) / PageSize;
            pageLabel.text = $"{page + 1} / {pageCount}";
            for (int slot = 0; slot < decisionRows.Length; slot++)
            {
                var row = decisionRows[slot];
                int position = page * PageSize + slot;
                row.gameObject.SetActive(position < decisions.Count);
                if (position >= decisions.Count) continue;
                var decision = decisions[position];
                var label = Label(row);
                label.text = Restriction(decision) + "\n<size=82%><color=#BBCCCC>" + Time(decision.CreatedAt) + "</color></size>";
                label.color = position == index ? ScreenUiTheme.Gold : ScreenUiTheme.Text;
                row.image.color = position == index ? Color.white : new Color(1f, 1f, 1f, .04f);
            }
            var selected = decisions[index];
            var appeal = CurrentAppeal();
            typeLabel.text = Restriction(selected);
            statusLabel.text = selected.RevokedAt.HasValue ? "Đã thu hồi" : selected.Active ? "Đang hiệu lực" : "Đã hết hạn";
            statusLabel.color = selected.Active ? ScreenUiTheme.Gold
                : selected.RevokedAt.HasValue ? ScreenUiTheme.Mint : ScreenUiTheme.Muted;
            issuedLabel.text = "Ban hành  " + Time(selected.CreatedAt);
            expiryLabel.text = "Thời hạn  " + (selected.ExpiresAt.HasValue ? Time(selected.ExpiresAt.Value) : "Không thời hạn");
            reasonLabel.text = Heading("LÝ DO XỬ LÝ") + PlainText(selected.Reason);
            appealLabel.text = appeal == null
                ? "<size=92%><color=#BBCCCC>Bạn có thể gửi một khiếu nại cho quyết định này.</color></size>"
                : Heading("KHIẾU NẠI  •  " + AppealStatus(appeal.Status)) + PlainText(appeal.Statement)
                    + "\n\n" + Heading("KẾT LUẬN") + PlainText(appeal.DecisionReason ?? "Đang chờ xem xét");
            ((RectTransform)decisionPane.transform).SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical,
                appeal == null ? decisionHeight : fullHeight);
        }

        static string Heading(string title) => $"<size=85%><color=#F3D391>{title}</color></size>\n";
        // Break TMP tags in player and moderator text while preserving visible angle brackets.
        static string PlainText(string value) => value?.Replace("<", "<\u200B");

        PlayerAppeal CurrentAppeal() => decisions.Count == 0 ? null
            : appeals.FirstOrDefault(appeal => appeal.SanctionId == decisions[index].SanctionId);
        int[] SelectedCategoryIds() => categories.Take(categoryToggles.Length)
            .Where((category, i) => categoryToggles[i].isOn).Select(category => category.Id).ToArray();

        void UpdateControls()
        {
            bool showForm = reporting ? targets.Count > 0 && categories.Count > 0 && !submitted
                : decisions.Count > 0 && CurrentAppeal() == null;

            form.SetActive(showForm);
            submit.gameObject.SetActive(showForm);
            closeRect.anchoredPosition = showForm ? closePosition : Vector2.zero;
            submit.interactable = !busy && statement.text.Trim().Length >= (reporting ? 3 : 10)
                && (!reporting || categoryToggles.Any(toggle => toggle.gameObject.activeSelf && toggle.isOn));
            statement.interactable = !busy;
            refresh.interactable = !busy;
            close.interactable = !busy;
            previous.interactable = !busy && (reporting ? index > 0 : page > 0);
            next.interactable = !busy && (reporting ? index + 1 < targets.Count : (page + 1) * PageSize < decisions.Count);
            if (decisionPane)
                foreach (var row in decisionRows) row.interactable = !busy;
            foreach (var toggle in categoryToggles) toggle.interactable = !busy && !submitted;
            counter.text = statement.text.Length + "/" + statement.characterLimit;
        }

        async Task Send()
        {
            if (!opened || busy || !submit.interactable) return;
            string text = statement.text.Trim();
            int request = ++requestVersion;
            int session = Account.SessionVersion;
            busy = true;
            feedback.text = "Đang gửi…";
            UpdateControls();
            try
            {
                if (reporting)
                {
                    await Account.SendAuthorizedAsync<ApiMessage>("POST", "api/Matches/report",
                        new { MatchId = matchId, ReportedPlayerId = targets[index].PlayerId, Reason = text, CategoryIds = SelectedCategoryIds() });
                    if (!Current(request, session)) return;
                    submitted = true;
                    feedback.text = "Đã gửi tố cáo. Ban quản trị sẽ xem xét.";
                }
                else
                {
                    var appeal = await Account.SendAuthorizedAsync<PlayerAppeal>("POST", "api/Moderation/appeals",
                        new { SanctionId = decisions[index].SanctionId, Statement = text });
                    if (!Current(request, session)) return;
                    appeals.Add(appeal);
                    feedback.text = "Đã gửi khiếu nại.";
                }
                ClearForm();
            }
            catch (Exception error)
            {
                if (Current(request, session)) feedback.text = error.Message;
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
