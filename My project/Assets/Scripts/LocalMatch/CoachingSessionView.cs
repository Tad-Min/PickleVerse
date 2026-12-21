// Mục đích tệp: thành phần huấn luyện Session khung nhìn.
// Nhóm chức năng: xử lý trận đấu cục bộ, bot, luyện tập, hướng dẫn và điều khiển. Các chú thích tại từng khai báo bên dưới mô tả thêm điều kiện và cách xử lý cụ thể.
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;
using PickleVerse.Progression;
using PickleVerse.Services;
using PickleVerse.Settings;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace PickleVerse.LocalMatch
{
    /// <summary>
    /// AI coaching of one result session (bot match, online match or drill): one owner, bounded polling,
    /// never an earlier profile analysis. The panel refreshes itself while the analysis is still running.
    /// </summary>
    public sealed class CoachingSessionView : MonoBehaviour
    {
        const float PollSeconds = 90;
        static readonly Color Good = new Color32(28, 120, 80, 255), Bad = new Color32(208, 64, 42, 255);
        string session, sessionType, owner;
        int generation;
        bool polling, timedOut;
        CancellationTokenSource cancellation;
        TMP_Text caption;
        GameObject details;
        UiParts panel;
        UiRows faultRows;
        CoachingSummary summary;
        Func<Task> beforePractice;

        /// <summary>Let an authored button show and open the analysis of one session.</summary>
        public static CoachingSessionView Bind(Button button, string sessionId, string type, Func<Task> beforePractice = null)
        {
            var view = button.GetComponent<CoachingSessionView>();
            if (!view)
            {
                view = button.gameObject.AddComponent<CoachingSessionView>();
                view.caption = button.GetComponentInChildren<TMP_Text>(true);
                button.onClick.AddListener(view.Open);
            }
            view.beforePractice = beforePractice;
            string player = AccountRuntime.Ensure().Account.Profile?.UserId.ToString("N");
            if (view.session != sessionId || view.owner != player)
            {
                view.session = sessionId;
                view.sessionType = type;
                view.owner = player;
                view.summary = null;
                view.Begin();
            }
            return view;
        }

        /// <summary>Activate the coaching session view when Unity enables the component.</summary>
        void OnEnable() { if (!string.IsNullOrEmpty(session) && summary?.status != "ready") Begin(); }
        /// <summary>Deactivate the coaching session view when Unity disables the component and cancel its pending work.</summary>
        void OnDisable() { generation++; polling = false; cancellation?.Cancel(); if (details) details.SetActive(false); }
        /// <summary>Clean up the coaching session view when Unity destroys the component and cancel its pending work.</summary>
        void OnDestroy() { cancellation?.Cancel(); cancellation?.Dispose(); if (details) Destroy(details); }

        void Update()
        {
            // The ball hops while the coach is working.
            if (polling && details && details.activeSelf)
                panel.Find("State Ball").localScale = Vector3.one * (1 + .12f * Mathf.Abs(Mathf.Sin(Time.unscaledTime * 4.2f)));
        }

        /// <summary>Begin the coaching session view and cancel its pending work.</summary>
        void Begin()
        {
            cancellation?.Cancel(); cancellation?.Dispose(); cancellation = new CancellationTokenSource();
            cancellation.CancelAfter(TimeSpan.FromSeconds(PollSeconds + 15));
            timedOut = false;
            _ = Poll(++generation, cancellation.Token);
        }

        /// <summary>Poll the revision.</summary>
        async Task Poll(int revision, CancellationToken token)
        {
            // Offline sessions are analysed only after they are synchronised; never leave a
            // permanent "analysing" caption when no request can be made.
            if (!AccountRuntime.Ensure().Account.IsSignedIn) { summary = null; caption.text = "ĐĂNG NHẬP ĐỂ XEM"; Refresh(); return; }
            if (!Guid.TryParse(session, out var id)) { summary = null; caption.text = "PHÂN TÍCH CỦA HLV"; Refresh(); return; }
            polling = true;
            caption.text = "HLV ĐANG PHÂN TÍCH";
            Refresh();
            float started = Time.unscaledTime;
            try
            {
                // A bot match is uploaded only after the API has saved its result, so the analysis can
                // take tens of seconds: poll for up to 90 s, faster at first.
                for (int attempt = 0; ; attempt++)
                {
                    CoachingSummary result = null;
                    try
                    {
                        result = await AccountRuntime.Ensure().Account.SendAuthorizedAsync<CoachingSummary>("GET",
                            "api/AiCoaching/summary?sessionId=" + id.ToString("N") + "&sessionType=" + sessionType, cancellation: token);
                    }
                    catch (OperationCanceledException) { throw; }
                    catch (Exception) { /* a dropped request must not end the wait: the next attempt asks again */ }
                    // Bỏ phản hồi cũ nếu người chơi đã đổi tài khoản hoặc chuyển sang phiên khác trong lúc chờ.
                    if (!this || revision != generation || owner != AccountRuntime.Ensure().Account.Profile?.UserId.ToString("N")) return;
                    if (result != null)
                    {
                        if (result.status == "ready" && (!Guid.TryParse(result.analysis?.sessionId, out var analyzed) || analyzed != id))
                            throw new InvalidOperationException("Session mismatch.");
                        summary = result;
                        if (result.status == "ready" || result.status == "failed" || result.status == "disabled") break;
                    }
                    if (Time.unscaledTime - started > PollSeconds) { timedOut = true; break; }
                    await Task.Delay(attempt < 20 ? 1500 : 3000, token);
                }
            }
            catch (OperationCanceledException) { if (this && revision == generation) timedOut = true; }
            catch (Exception) { if (this && revision == generation) timedOut = true; }
            finally
            {
                if (this && revision == generation)
                {
                    polling = false;
                    caption.text = summary?.status == "ready" ? "PHÂN TÍCH CỦA HLV" : summary?.status == "disabled" ? "HLV AI ĐANG TẮT"
                        : summary?.status == "missing" ? "CHƯA CÓ DỮ LIỆU" : "CHƯA PHÂN TÍCH XONG";
                    Refresh();
                }
            }
        }

        /// <summary>Refresh the coaching session view state.</summary>
        void Refresh() { if (details && details.activeSelf) Render(); }

        void Open()
        {
            if (!details)
            {
                details = Instantiate(ScreenUiTheme.Current.coachingPanel);
                UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(details, gameObject.scene);
                panel = details.transform.Find("SafeArea").GetComponent<UiParts>();
                faultRows = new UiRows(panel.Part("Fault Row"));
                panel.Click("Close", () => details.SetActive(false));
                panel.Click("Close X", () => details.SetActive(false));
                panel.Click("Retry", () => { Begin(); Render(); });
            }
            details.SetActive(true);
            // Opening the panel of an unfinished analysis starts waiting again instead of showing a stale message.
            if (!polling && summary?.status != "ready" && AccountRuntime.Ensure().Account.IsSignedIn && Guid.TryParse(session, out _)) Begin();
            Render();
        }

        void Render()
        {
            panel.Text("Title", sessionType == "training" ? "PHÂN TÍCH BUỔI TẬP" : "PHÂN TÍCH TRẬN ĐẤU");
            var analysis = summary?.status == "ready" ? summary.analysis : null;
            panel.Show("Analysis", analysis != null);
            panel.Show("Sub", analysis != null);
            panel.Show("State", analysis == null);
            if (analysis != null) RenderAnalysis(analysis);
            else RenderState();
        }

        void RenderState()
        {
            string title, body;
            bool retry = false;
            if (!AccountRuntime.Ensure().Account.IsSignedIn)
            { title = "CẦN ĐĂNG NHẬP"; body = "Phân tích của HLV cần kết nối mạng. Kết quả luyện tập ngoại tuyến được phân tích sau khi bạn đăng nhập và đồng bộ."; }
            else if (polling)
            { title = sessionType == "training" ? "ĐANG PHÂN TÍCH BUỔI TẬP" : "ĐANG PHÂN TÍCH TRẬN ĐẤU"; body = "HLV đang chấm từng cú đánh của bạn: thời điểm tiếp xúc, điểm rơi và lỗi luật. Kết quả sẽ hiện ngay tại đây."; }
            else if (summary?.status == "disabled") { title = "PHÂN TÍCH AI ĐANG TẠM TẮT"; body = "Máy chủ chưa bật phân tích AI. Kết quả trận vẫn được lưu trong Lịch sử."; }
            else if (summary?.status == "failed") { title = "CHƯA PHÂN TÍCH ĐƯỢC TRẬN NÀY"; body = "Dịch vụ AI gặp lỗi khi chấm dữ liệu. Bạn có thể thử lại hoặc xem trong mục Luyện tập của hồ sơ."; retry = true; }
            else if (summary?.status == "missing") { title = "CHƯA CÓ DỮ LIỆU PHÂN TÍCH"; body = "Máy chủ chưa nhận được dữ liệu của trận này."; retry = true; }
            else { title = "PHÂN TÍCH CHƯA XONG"; body = "Dữ liệu trận đang được gửi hoặc xếp hàng chấm. Bạn có thể chờ thêm hoặc xem lại trong mục Luyện tập của hồ sơ."; retry = timedOut; }
            panel.Text("State Title", title);
            panel.Text("State Note", body);
            panel.Show("Retry", retry);
            panel.Find("State Ball").localScale = Vector3.one;
        }

        void RenderAnalysis(CoachingAnalysis analysis)
        {
            var stats = Stats.Of(analysis);
            panel.Text("Stat 1", stats.shots.ToString());
            panel.Text("Stat 2", stats.clean.ToString(), Good);
            panel.Text("Stat 3", stats.shots > 0 ? Mathf.RoundToInt(100f * stats.clean / stats.shots) + "%" : "–", Good);
            panel.Text("Stat 4", stats.faults.ToString(), stats.faults > 0 ? Bad : Good);

            // Left: every fault of this session, worst first, each with its own advice.
            var faults = (analysis.metrics ?? new List<TechniqueMetric>()).GroupBy(m => m.code)
                .Select(g => (code: g.Key, errors: g.Sum(m => m.errors), opportunities: g.Sum(m => m.opportunities),
                    shots: string.Join(", ", g.Where(m => m.errors > 0).OrderByDescending(m => m.errors).Take(3).Select(m => CoachingAnalysisText.Technique(m.technique) + " " + m.errors))))
                .Where(f => f.errors > 0).OrderByDescending(f => f.errors).ToList();
            panel.Text("Faults Title", faults.Count > 0 ? "LỖI CẦN SỬA (" + faults.Count + ")" : "LỖI CẦN SỬA");
            panel.Show("No Faults", faults.Count == 0);
            panel.Show("Fault List", faults.Count > 0);
            faultRows.Clear();
            if (faults.Count == 0)
            {
                string ruleFaults = (analysis.summary ?? "").Split('\n').FirstOrDefault(line => line.Contains("vi phạm luật ngoài"));
                panel.Text("No Faults", stats.shots == 0 ? "Chưa ghi nhận được cú đánh nào. Hãy hoàn thành một lượt có giao và trả bóng để HLV thống kê."
                    : ruleFaults ?? "Không phát hiện lỗi trong các tiêu chí đã đo. Giữ nhịp này nhé!");
            }
            foreach (var fault in faults)
            {
                var row = faultRows.Add("Fault " + fault.code);
                row.Text("Name", CoachingAnalysisText.Name(fault.code));
                row.Text("Shots", fault.shots);
                row.Text("Count", fault.errors + "/" + Math.Max(fault.errors, fault.opportunities) + " lần");
                row.Fill("Share", fault.errors / (float)Math.Max(1, fault.opportunities));
                row.Text("Tip", analysis.findings?.FirstOrDefault(f => f.code == fault.code && !string.IsNullOrWhiteSpace(f.tip))?.tip ?? "");
            }
            panel.Get<ScrollRect>("Fault List").verticalNormalizedPosition = 1;

            // Right: drills recommended for this session.
            var drills = (analysis.recommendations ?? new List<DrillRecommendation>()).Take(3).ToList();
            panel.Show("No Drills", drills.Count == 0);
            for (int i = 0; i < 3; i++)
            {
                panel.Show("Drill " + (i + 1), i < drills.Count);
                if (i >= drills.Count)
                    continue;
                var drill = panel.Part("Drill " + (i + 1));
                string id = drills[i].id;
                drill.Text("Name", drills[i].title);
                // "Đánh hụt khi vô lê: 5/13 lần quan sát trong trận này": what went wrong on the line under the name, the count large
                // beside the button; any other reason stays whole on its line.
                bool counted = MatchStatistics.SplitReason(drills[i].reason, out string what, out int errors, out int total, out string period);
                drill.Text("Reason", what);
                drill.Show("Count", counted);
                drill.Show("Period", counted);
                if (counted)
                {
                    drill.Text("Count", $"{errors}/{total} LẦN");
                    drill.Text("Period", period.Length > 0 ? "lỗi trong " + period : "lỗi đã ghi nhận");
                }
                var practice = drill.Press("Practice");
                practice.interactable = true;
                drill.Click("Practice", async () =>
                {
                    practice.interactable = false;
                    try { if (beforePractice != null) await beforePractice(); if (details) details.SetActive(false); TrainingLaunch.Open(id); }
                    catch (Exception) { if (practice) practice.interactable = true; }
                });
            }
        }

        readonly struct Stats
        {
            public readonly int shots, clean, faults;
            /// <summary>Create the stats from the supplied shots, clean, faults.</summary>
            Stats(int shots, int clean, int faults) { this.shots = shots; this.clean = clean; this.faults = faults; }
            static readonly Regex Recorded = new Regex(@"(\d+) lượt đánh");
            /// <summary>Compute the for the supplied analysis.</summary>
            public static Stats Of(CoachingAnalysis analysis)
            {
                // The AI summary states the number of recorded shots; older analyses fall back to the metrics.
                var match = Recorded.Match(analysis.summary ?? "");
                int shots = match.Success ? int.Parse(match.Groups[1].Value)
                    : (analysis.metrics ?? new List<TechniqueMetric>()).GroupBy(m => m.technique).Sum(g => g.Max(m => m.opportunities));
                var findings = analysis.findings ?? new List<CoachingFinding>();
                int faultyShots = findings.Select(f => f.shotId).Where(s => !string.IsNullOrEmpty(s)).Distinct().Count();
                int faults = Math.Max(findings.Count, (analysis.metrics ?? new List<TechniqueMetric>()).Sum(m => m.errors));
                return new Stats(shots, Math.Max(0, shots - faultyShots), faults);
            }
        }
    }
}
