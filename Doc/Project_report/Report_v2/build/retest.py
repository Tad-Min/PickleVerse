"""Retest of 01/12/2026 (Report 5 v2.1): runs EV-23 to EV-33, results of earlier cases, new test cases.

Every figure comes from a file in Doc/Project_report/Report_v2/evidence or from a CI job named below. The software
is main @ 2d3c2b9 (the commits of 29–30/11/2026 after the v2.0 baseline 3a4457a); the new automated checks and the
Unity EditMode CI job are on the branch test/api-lifecycle-editmode-ci of pull request Tad-Min/PickleVerse#9, which
is based on main @ 2d3c2b9 and was not merged when these reports were issued.
"""
import os
import re

import pkv
from v2lib import V2_DIR

DATE = "01/12/2026"
BASE = "2d3c2b9"
PR = "Tad-Min/PickleVerse#9"
PR_URL = "https://github.com/Tad-Min/PickleVerse/pull/9"
HUY = "Nguyễn Gia Huy"
CI = "GitHub Actions (CI)"
EXE = "PickleVerse-main-%s" % BASE
REPO = os.path.abspath(os.path.join(V2_DIR, "..", "..", ".."))
EVD = "Doc/Project_report/Report_v2/evidence/"
CI_JOB = "job 142616003235 (run 46639860407, commit de6d2b0)"

# --------------------------------------------------------------------------------------------- runs
# (ID, date, version, environment, scope, total, passed, failed, not run, evidence, executor) – columns of the sheet Test Runs
RUNS = [
    ("EV-23", DATE, "main @ " + BASE, "Team PC, Unity 6000.6.4f1 CLI (batch mode, -nographics)", "Unity EditMode suite (12 assemblies)",
     756, 756, 0, 0, EVD + "editmode_20261201_2d3c2b9.xml", HUY),
    ("EV-24", DATE, "main @ " + BASE, "Team PC, Python 3.12, Node.js", "AI service pytest suite; admin web type check, session and shop-item scripts",
     25, 25, 0, 0, EVD + "pytest_20261201_2d3c2b9.xml; " + EVD + "web_20261201_2d3c2b9.txt", HUY),
    ("EV-25", "26–30/11/2026", "main @ 3a4457a to 2d3c2b9", "GitHub Actions runs 108–114", "IntegrationChecks groups, FastAPI tests, admin web type check, "
     "build, publish and deploy of the seven pushes to main (all jobs succeeded)", "", "", 0, "", EVD + "ci_runs_108_114_20261201.json", CI),
    ("EV-26", DATE, "staging, main @ " + BASE, "Team PC, k6 v2.4.0, home broadband", "Load test: 150 virtual users for 2 minutes, anonymous read mix "
     "(leaderboard, public profile, /health/ready); p95 27 ms, errors 0.00%", 24416, 24416, 0, 0, EVD + "k6/k6_small_150vu.txt", HUY),
    ("EV-27", DATE, "staging, main @ " + BASE, "Team PC, k6 v2.4.0, home broadband, 06:21–06:33 UTC", "Load test NFR-03: 2,000 virtual users for 10 minutes, same "
     "anonymous read mix; 1,205 requests/s; p95 1.8 s (threshold 500 ms crossed), errors 0.00%", 834786, 834786, 0, 0, EVD + "k6/k6_full_2000vu.txt", HUY),
    ("EV-28", DATE, "AI service of main @ " + BASE, "Team PC, AI service started locally (MiniLM drill ranker on, tier model off)",
     "Timing of 50 analysis requests (TC-N05): all HTTP 200, p95 21.9 ms", 50, 50, 0, 0, EVD + "ai_timing/ai_timing_50.json", HUY),
    ("EV-29", DATE, "staging and source of main @ " + BASE, "Team PC, staging API (anonymous)", "Privacy review: fields of the public player endpoints "
     "and every API response type that carries an e-mail address", "", "", 0, "", EVD + "privacy/", HUY),
    ("EV-30", DATE, "PR #9 @ de6d2b0 (based on main @ %s)" % BASE, "GitHub Actions, PostgreSQL 16 and Redis 7.4 in containers",
     "19 IntegrationChecks groups, among them the new groups lifecycles (25 checks) and feature-http (36 checks over HTTP)", 871, 871, 0, 0,
     EVD + "ci_backend_de6d2b0.txt", CI),
    ("EV-31", DATE, "PR #9 @ bfc2e2c (based on main @ %s)" % BASE, "GitHub Actions, game-ci/unity-builder 5.0.1, Unity 6000.6.4f1 Linux image",
     "Unity EditMode suite in CI (new job); repeated on bc6bc5c with every test listed in the log", 753, 753, 0, 0,
     EVD + "ci_unity_editmode_bfc2e2c.json; " + EVD + "ci_unity_editmode_bc6bc5c.txt", CI),
    ("EV-32", DATE, "Windows build %s; staging" % EXE, "Team PC, Windows 11, two game windows driven by the PowerShell/Win32 script; accounts signed in by their owner; "
     "admin web in the owner's browser", "End-to-end run on staging: registration, tutorial, online and offline drills, password reset, single device, ranked 2v2, "
     "surrender in 2v2 and 1v1, report and replay from the admin web; network diagnostics of NFR-02", "", "", 0, "", EVD + "e2e/; " + EVD + "nfr02/", HUY),
    ("EV-34", DATE, "PR #9 @ 216a376 (based on main @ %s)" % BASE, "GitHub Actions, PostgreSQL 16 and Redis 7.4 in containers",
     "22 IntegrationChecks groups: those of EV-30 and the groups password-recovery (20), membership (37) and replay-launch (36), which were not in "
     "the pipeline before (D-49); the EditMode job passed again", 964, 964, 0, 0, EVD + "ci_backend_216a376.txt", CI),
    ("EV-33", "01/12/2026 →", "staging", "Team PC, Windows scheduled task every 5 minutes until 15/12/2026", "Availability probe of /health/ready (NFR-05, TC-N07); "
     "running when the reports were issued", "", "", 0, "", EVD + "uptime/probe.csv", HUY),
    ("EV-35", "02/12/2026", "Windows build PickleVerse-main-95add70 (release candidate); staging", "Team laptop (Core i5-11400H, RTX 3050 Laptop 4 GB, "
     "16 GB, Windows 11), one game window, home broadband; account signed in by its owner; searches and offers handled by the PowerShell/Win32 script",
     "NFR-02 retest: 10 ranked 1v1 matches against ranked bots on the dedicated server with -pkvNetworkDiagnostics; RTT p95 180 ms over 310 "
     "samples, every sample relayed; 140.8 FPS on average", 10, 0, 10, 0, EVD + "nfr02/nfr02_summary_20261202.txt", HUY),
]

# --------------------------------------------------------------------------------------------- earlier cases
E2E = "EV-32 (%s, %s on staging)" % (DATE, EXE)
LIFE = "IntegrationChecks --check-lifecycles (CI, %s)" % PR
UPDATES = {
    "TC-F01-01": dict(status="Passed", tester=HUY, note=E2E + ": a new account was registered with the owner's test mailbox; the verification page appeared, the "
                      "six-digit code arrived by e-mail and was accepted, and the first sign-in opened the experience question (e2e/01, e2e/02). The arrival "
                      "time of the e-mail was not timed; the owner entered the code."),
    "TC-F20-03": dict(status="Passed", tester=HUY, date="02/12/2026",
                      note="Run by the account owner on staging (reported 02/12/2026): the PayOS checkout of the order \"Gói thành viên PickleVerse vĩnh viễn\" "
                           "(49,000 VND) showed \"Thanh toán thành công\" and the return page of PickleVerse opened (payos/payos_paid_20261202.png, "
                           "payos/payos_return_20261202.png). MSG83, the Elite Token credit and the unlocked online play were reported by the tester; "
                           "no screenshot of the game after the payment is stored."),
    "TC-F20-05": dict(status="Passed", tester=CI, auto="IntegrationChecks --check-membership (CI, %s)" % PR,
                      note="EV-34 (job 142691702884, commit 216a376): the group membership, added to the pipeline on PR #9, passed its 37 checks – "
                           "among them the published PayOS signature vector, a forged webhook, a partial payment, a mismatched amount, a late "
                           "payment recovered after the deadline, two parallel checkouts and the membership gate of the adaptive bot."),
    "TC-F01-04": dict(status="Passed", tester=HUY,
                      note=E2E + ": the owner requested a reset code for the new account, received it in the test mailbox and set a new password "
                           "(\"Đã đặt lại mật khẩu\", e2e/07, e-mail hidden); the old password was then refused with MSG12 \"Email hoặc mật khẩu không "
                           "chính xác.\" and the new password signed in (e2e/21, e2e/22). No other session of the account was open, so the sign-out of "
                           "other sessions was checked at service level: \"old access-token version revoked\" and \"all old refresh tokens revoked\" "
                           "(IntegrationChecks --check-password-recovery, added to CI on PR #9, EV-34). MSG15 at step 2 was seen by the owner but not captured."),
    "TC-F14-02": dict(status="Passed", tester=HUY,
                      note=E2E + ": two drills were finished offline (the passed serve drill again and Đánh bạt về cuối sân for the first time); after "
                           "signing in the game showed \"Đã đồng bộ tiến trình và phần thưởng\", Tokenpad rose once from 150 to 300 and stayed 300 "
                           "(e2e/05, e2e/06); Học viện then showed 2/15 passed, both drills 3/3 stars and \"Ôn lại không thưởng\" (e2e/22). The receipts "
                           "of the API were not opened; exactly-once application is checked in CI (TC-S04-03, EV-30)."),
    "TC-W01": dict(status="Passed", tester=HUY,
                   note=E2E + ": variant of the workflow – a new account was registered and verified (TC-F01-01), Người mới was chosen and the "
                        "17-step tutorial finished (not offered again after a new sign-in, TC-F02-02); the serve drill was passed online first "
                        "(3/3 stars, 8/8, +150 Tokenpad, +5 XP; e2e/04), then a new drill was passed offline and synchronised once after reconnecting "
                        "(+150 Tokenpad once, 3/3 stars; TC-F14-02). Tutorial completion, offline stars and the first-pass reward were on the server "
                        "exactly once."),
    "TC-F17-05": dict(status="Passed", tester=HUY,
                      expected="The game opens the Replay Viewer of this match without changing the signed-in account; a second use of the same link "
                               "in the same game session keeps the open replay (the client ignores a code it has already opened), and a used code is "
                               "refused by the Web API with MSG85.",
                      note=E2E + ": Huy reported Giahuy from the match history of the ranked 1v1 (\"!\" beside the opponent); the admin opened the "
                           "report and selected Xem replay; the game opened the Replay Viewer of the match (00:35, 0 : 1, \"Huy đã đầu hàng\") while "
                           "the other window stayed signed in as Giahuy (e2e/20). Using the same link again showed the replay again and no MSG85: "
                           "WebReplayLauncher ignores a code equal to the one it opened, so the ticket was not sent a second time. Expected result "
                           "corrected in v2.1 to this designed behaviour; the refusal of a used code with MSG85 is checked in CI (\"consumed launch "
                           "code cannot be used again\", --check-replay-launch, EV-34). The admin then declined the report with a reason (stated by the "
                           "owner; not captured)."),
    "TC-F20-02": dict(status="Passed", tester=HUY,
                      note=E2E + ": the new account without membership saw the lock on the mode card Tạo phòng and on the bot level Tự động; choosing "
                           "a locked mode card and Tự động each opened GÓI THÀNH VIÊN with MSG79 \"Hãy mua gói thành viên để mở khóa tính năng này.\" "
                           "(49.000 đ); Dễ, Vừa and Khó, Học viện and Cửa hàng stayed usable and a bot match at Dễ was played (e2e/22, e2e/23)."),
    "TC-F02-02": dict(status="Passed", tester=HUY,
                      expected="The tutorial is not forced again after a new sign-in (the user interface of main @ 2d3c2b9 has no separate "
                               "completed mark for the tutorial).",
                      note=E2E + ": after the 17 steps of the tutorial the owner signed out and in again; the Menu opened directly and the "
                           "tutorial was not offered again (e2e/03). Expected result corrected in v2.1: the new user interface of 2d3c2b9 shows "
                           "no completed mark for the tutorial."),
    "TC-F01-10": dict(status="Passed", tester=HUY, note=E2E + ": the same account was signed in in a second game window (a second client and device session "
                      "on the same PC instead of a second PC); within about 5 s the first window returned to Login with \"Phiên đăng nhập đã hết hiệu lực hoặc "
                      "tài khoản đã đăng nhập trên thiết bị khác. Vui lòng đăng nhập lại.\" and the second window kept working (e2e/08, e2e/09)."),
    "TC-F09-06": dict(status="Passed", tester=HUY, note=E2E + ": ranked 1v1 between the accounts Huy and Giahuy (match fc773612). Đầu hàng opened the box "
                      "\"Trận kết thúc ngay và bạn bị xử thua. Bạn không nhận thưởng và có thể bị trừ Elo.\"; TIẾP TỤC ĐẤU closed it and the match went on; the "
                      "second Đầu hàng ended the match: \"Huy đã đầu hàng\", summary \"Bạn đã đầu hàng · trận được xử thua\", Elo 100 → 100 (floor), XP unchanged; "
                      "the opponent saw CHIẾN THẮNG, +16 Elo (e2e/15, e2e/17). Observation: the 10-second serve clock kept running while the box was open, so the "
                      "player lost the serve right after TIẾP TỤC ĐẤU (no defect raised)."),
    "TC-F09-09": dict(status="Passed", tester=HUY, note=E2E + ": party of Huy and Giahuy in ranked 2v2 against two ranked bots (match f2123fce). A asked: A saw "
                      "\"ĐẦU HÀNG?\", B saw \"ĐỒNG ĐỘI MUỐN ĐẦU HÀNG\" (20 s); B refused and A was told \"Giahuy không đồng ý đầu hàng. Trận đấu tiếp tục.\"; a new "
                      "request inside 15 s was refused (\"Thử lại sau 7 giây\"); the next request was confirmed by both and the match ended \"Giahuy và Huy đã đầu "
                      "hàng\"; summary \"Đội bạn đã đầu hàng · trận được xử thua\", B 120 → 109 Elo, no XP (e2e/13, e2e/14, e2e/16). The opponents were bots, so "
                      "\"nothing to the opponents\" could not be observed."),
    "TC-F09-10": dict(status="Passed", tester=CI, auto="IntegrationChecks --check-ranked-doubles (CI, %s)" % PR,
                      note="EV-30 (%s): \"a surrendered doubles match is a rated loss without reward for both partners\", \"the history names a surrender\" and "
                           "\"a server text other than the surrender reason is not stored\" passed." % CI_JOB),
    "TC-F04-05": dict(status="Passed", tester=CI, auto="IntegrationChecks --check-content (CI, %s)" % PR,
                      note="EV-30 (%s): \"an item added in the CMS without game configuration is not sent to the clients\" passed." % CI_JOB),
    "TC-F11-03": dict(status="Passed", tester=CI, auto="IntegrationChecks --check-feature-http, check API-F11a (CI, %s)" % PR,
                      expected="HTTP 404; no replay data returned (the API does not tell an outside player whether the match exists).",
                      note="Expected result corrected in v2.1: the Web API answers 404, not 403, to a player outside the match, by design (the replay endpoint "
                           "does not reveal other players' matches). EV-30 (%s): API-F11a passed over HTTP with the token of a player outside a finished "
                           "match." % CI_JOB),
    "TC-F15-02": dict(status="Passed", tester=CI, auto="IntegrationChecks --check-feature-http (API-F15a) and --check-moderation (CI, %s)" % PR,
                      note="EV-30 (%s): step 1 is API-F15a – GET /api/Admin/users with a Player token returns HTTP 403 over the real request pipeline; step 2 "
                           "passed in the group moderation (\"scope middleware blocks all unmarked endpoints even with an admin role claim\")." % CI_JOB),
    "TC-S02-01": dict(status="Passed", tester=CI, auto=LIFE, note="EV-30 (%s): \"SM-02 Pending → Verified with the correct code (TC-S02-01)\"." % CI_JOB),
    "TC-S02-02": dict(status="Passed", tester=CI, auto=LIFE, note="EV-30 (%s): \"SM-02 Pending → Expired: the code is refused after 10 minutes (TC-S02-02)\" "
                      "(the check moves the code 11 minutes into the past)." % CI_JOB),
    "TC-S02-03": dict(status="Passed", tester=CI, auto=LIFE, note="EV-30 (%s): \"SM-02 Pending → Locked: the correct code is refused after 5 wrong codes "
                      "(TC-S02-03)\"." % CI_JOB),
    "TC-S09-02": dict(status="Passed", tester=CI, auto="IntegrationChecks --check-dedicated (CI, %s)" % PR,
                      note="EV-30 (%s): \"SM-09 finishing → released after the result; the released lease cannot be renewed (TC-S09-02)\"." % CI_JOB),
    "TC-S09-03": dict(status="Passed", tester=CI, auto=LIFE, note="EV-30 (%s): a worker reserved, starting and ready with a 1-second lease stops sending "
                      "heartbeats; after 2.5 s the lease is gone and a late heartbeat cannot revive it (TC-S09-03)." % CI_JOB),
    "TC-S11-03": dict(status="Passed", tester=CI, auto=LIFE, note="EV-30 (%s): \"TR-17 CHECKING → DECLINED: the report is declined with a reason (TC-S11-03)\"; "
                      "a declined report is final (409)." % CI_JOB),
    "TC-S12-02": dict(status="Passed", tester=CI, auto=LIFE, note="EV-30 (%s): \"SM-12 PENDING → DECLINED: the appeal is declined and the sanction stays "
                      "(TC-S12-02)\"." % CI_JOB),
    "TC-S14-03": dict(status="Passed", tester=CI, auto="IntegrationChecks --check-online-social (CI, %s)" % PR,
                      note="EV-30 (%s): the group online-social, added to the pipeline in PR #9, passed \"blocking removes relationships and hides the blocked "
                           "profile from lists\" and \"unblocking does not recreate friendships\"." % CI_JOB),
    "TC-N02": dict(status="Failed", tester=HUY, date="02/12/2026",
                   note="EV-35 (02/12/2026, release candidate 95add70): 10 ranked 1v1 matches against ranked bots on the dedicated server, one "
                   "game window on the team laptop over home broadband: RTT p95 180 ms over 310 samples (per match 160–194 ms, median 146 ms); every "
                   "sample was relayed through Photon (region asia). The tester's impression of smooth play does not change the measured time "
                   "(nfr02/nfr02_summary_20261202.txt). Earlier, EV-32 (%s): 3 ranked matches (not the 10 of the method) from two clients on one PC over home broadband: "
                   "p95 RTT 194 ms over all 120 samples. Over a Photon relay (two 2v2 matches) p95 181–194 ms; with a direct connection (one 1v1 match) "
                   "p95 48–56 ms (nfr02/nfr02_summary_20261201.txt)." % DATE),
    "TC-N03": dict(note="Not run on the reference devices. EV-35 (02/12/2026): with one game window on the team laptop (Core i5-11400H, "
                   "RTX 3050 Laptop) 140.8 FPS on average over 10 online matches, 95th-percentile frame time 7.0 ms in the median 5-second window "
                   "(worst window 35 ms); the 1%% low was not computed and no Android phone was tested. EV-32 (%s): 41–59 FPS on average with two clients sharing one laptop GPU (RTX 3050 4 GB), "
                   "which is not the reference condition; no Profiler capture was made." % DATE),
    "TC-N04": dict(status="Failed", tester=HUY, note="EV-27 (%s, 06:21–06:33 UTC): 2,000 virtual users for 10 minutes against staging: 834,786 requests, "
                   "1,205 requests/s, errors 0.00%%, p95 1.8 s (threshold 500 ms). The mix used only anonymous endpoints (leaderboard, public profile, "
                   "/health/ready) because no load-test account may sign in; the signed-in endpoints of the method were not loaded. EV-26: 150 virtual "
                   "users for 2 minutes passed (p95 27 ms). Staging answered normally right after the test." % DATE),
    "TC-N05": dict(note="Not run on the staging worker log. EV-28 (%s): 50 analysis requests to the AI service started on the team PC (MiniLM drill ranker on, "
                   "tier model off): all HTTP 200, p95 21.9 ms (threshold 1 s); this is a different condition from Report 3 and is not counted as a pass." % DATE),
    "TC-N07": dict(note="Running: EV-33 probes /health/ready every 5 minutes from 01/12 to 15/12/2026 (uptime/probe.csv). The result is known only after "
                   "15/12/2026."),
    "TC-N10": dict(note="Windows 11: EV-32 (%s) installed and ran %s (sign-in, drills, online matches). Windows 10 and Android were not tried in this run; "
                   "the Android APKs of 12/11 and 14/11/2026 use protocol 18 (Report 1, LI-11)." % (DATE, EXE)),
    "TC-N12": dict(status="Passed", tester=HUY, note="EV-29/EV-30 (%s): the layering rule is checked in the group api-contract (84 checks passed in EV-30); "
                   "the automated suites pass (EV-23: 756 EditMode tests, EV-30: 871 checks, EV-31: 753 EditMode tests in CI); the API response review "
                   "found an e-mail address only in AdminUserDto, which only the Admin role can read, and none in the anonymous player endpoints "
                   "(privacy/email_response_review_20261201.txt, privacy/public_api_fields_20261201.txt)." % DATE),
}

# --------------------------------------------------------------------------------------------- new cases
# API exception and permission tests of F01–F18 (check names API-F01a … API-F18b of FeatureHttpChecks.cs)
HTTP_SRC = os.path.join(REPO, "src", "Testing", "Backend", "FeatureHttpChecks.cs")
_CODE = {"BadRequest": "400 Bad Request", "Unauthorized": "401 Unauthorized", "Forbidden": "403 Forbidden", "NotFound": "404 Not Found"}
_WHO = {"playerToken": "with the token of a signed-in player", "adminToken": "with the token of an administrator",
        "outsiderToken": "with the token of a player outside the match"}


# Functional requirement of each new case (the feature's FR list would overstate the coverage of Report 5 §7)
CASE_FR = {
    "API-F01a": "FR-01", "API-F01b": "FR-01", "API-F02a": "FR-06", "API-F02b": "FR-06", "API-F03a": "FR-08", "API-F03b": "FR-08",
    "API-F04a": "FR-22", "API-F04b": "FR-31", "API-F05a": "FR-13", "API-F05b": "FR-13", "API-F06a": "FR-19", "API-F06b": "FR-19",
    "API-F07a": "FR-14", "API-F07b": "FR-14", "API-F08a": "FR-15", "API-F08b": "FR-15", "API-F09a": "FR-16", "API-F09b": "FR-16",
    "API-F10a": "FR-18", "API-F10b": "FR-18", "API-F11a": "FR-24", "API-F11b": "FR-24", "API-F12a": "FR-25", "API-F12b": "FR-25",
    "API-F13a": "FR-21", "API-F13b": "FR-21", "API-F14a": "FR-09", "API-F14b": "FR-09", "API-F15a": "FR-29", "API-F15b": "FR-29",
    "API-F16a": "FR-31", "API-F16b": "FR-31", "API-F17a": "FR-27", "API-F17b": "FR-30", "API-F18a": "FR-32", "API-F18b": "FR-32",
    "TC-F03-R1": "FR-08", "TC-F03-R2": "FR-08", "TC-F03-R3": "FR-08", "TC-F04-R1": "FR-20", "TC-F04-R2": "FR-31",
    "TC-F08-R1": "FR-15", "TC-F08-R2": "FR-15", "TC-F10-R1": "FR-18", "TC-F10-R2": "FR-18", "TC-F10-R3": "FR-18",
    "TC-F11-R1": "FR-24", "TC-F11-R2": "FR-24", "TC-F18-R1": "FR-32", "TC-F18-R2": "FR-32", "TC-F18-R3": "FR-32", "TC-F18-R4": "FR-32",
    "TC-F10-E1": "FR-14, FR-18", "TC-F15-E1": "FR-29, FR-02", "TC-F10-E2": "FR-17, FR-18", "TC-F03-E1": "FR-08, FR-09",
}


def api_checks():
    """(check, feature, description, method, path, caller, HTTP result) parsed from the test source."""
    src = open(HTTP_SRC, encoding="utf-8").read()
    out = []
    for m in re.finditer(r'await Expect\(HttpStatusCode\.(\w+), "(API-F(\d\d)[ab]) ([^"]+)",\s*(post|get), ([^\n]+?)\);', src):
        code, name, f, desc, method, rest = m.groups()
        url = re.match(r'(\$?"[^"]*"(?:\s*\+\s*\w+(?:\.ToString\("N"\))?)?)', rest).group(1)
        path = re.sub(r'^\$?"|"$', "", url.split("+")[0].strip())
        path = re.sub(r"\{(\w+)\}", "{%s}" % "player", path)
        if "+" in url:
            path += "{id}"
        token = re.search(r"(playerToken|adminToken|outsiderToken)\s*$", rest)
        caller = _WHO[token.group(1)] if token else "without a token"
        out.append((name, "F" + f, desc, method.upper(), "/" + path, caller, _CODE[code]))
    if len(out) != 36:
        raise SystemExit("expected 36 HTTP feature checks, found %d" % len(out))
    return out


def api_rows():
    rows = []
    for name, f, desc, method, path, caller, code in api_checks():
        n = "1" if name.endswith("a") else "2"
        tech = "Boundary value" if re.search(r"51|3 characters|six digits", desc) else "Equivalence partitioning"
        rows.append(dict(
            id="TC-%s-A%s" % (f, n), desc=desc[0].upper() + desc[1:], covers=f, type="Feature: exception or permission", wf=pkv.FEATURE[f][4],
            level="Integration", tech=tech, related=CASE_FR[name],
            pre="Disposable PostgreSQL and Redis databases created from src/Database.sql; fixture accounts (two players, a player outside the match and an "
                "administrator) and one finished match; the Web API request pipeline of API/Program.cs hosted by the check",
            proc="Automated test: IntegrationChecks --check-feature-http, check %s (src/Testing/Backend/FeatureHttpChecks.cs): %s %s %s." % (name, method, path, caller),
            data="Fixture data of the test", expected="HTTP %s." % code, auto="Auto", owner=pkv.FEATURE[f][5],
            rounds=[("", "", ""), ("", "", ""), ("Passed", DATE, CI)], final="Passed", defect="",
            note="New in v2.1. EV-30 (%s, %s): passed." % (CI_JOB, PR), old_auto="IntegrationChecks --check-feature-http"))
    return rows


# Transitions that had no test case (Report 5 v2.0 §7) and the start of the match offer seen end to end
TR_NEW = [
    ("TC-S03-04", "TR-01", "SM-03 Training attempt", "Integration", "(start) → Active: an unlocked, published lesson starts one current attempt",
     "IntegrationChecks --check-lifecycles", "The attempt is Active and is the only current attempt of the player.",
     "EV-30 (%s): \"TR-01 (start) → Active: an unlocked published lesson starts one current attempt\"." % CI_JOB),
    ("TC-S03-05", "TR-02", "SM-03 Training attempt", "Integration", "Active → Active: a checkpoint after a trial keeps the attempt active with its measurements",
     "IntegrationChecks --check-lifecycles", "The attempt stays Active and stores the measurements of the trial.",
     "EV-30 (%s): \"TR-02 Active → Active: a checkpoint after a trial keeps the attempt active with its measurements\"." % CI_JOB),
    ("TC-S03-06", "TR-03", "SM-03 Training attempt", "Integration", "Active → Abandoned: starting another lesson leaves the first attempt unfinished",
     "IntegrationChecks --check-lifecycles", "The first attempt is no longer current, is not completed and cannot be continued (HTTP 409).",
     "EV-30 (%s): \"TR-03 Active → Abandoned …\" and \"TR-03 an abandoned attempt cannot be continued (409)\"." % CI_JOB),
    ("TC-S11-04", "TR-13", "SM-11 Player report", "Integration", "(start) → PENDING: a participant reports another player of an own finished match",
     "IntegrationChecks --check-lifecycles", "The report is PENDING; a player outside the match cannot open a report.",
     "EV-30 (%s): \"TR-13 (start) → PENDING …\" and \"TR-13 a player outside the match cannot open a report\"." % CI_JOB),
    ("TC-S11-05", "TR-15", "SM-11 Player report", "Integration", "PENDING → DECLINED: a report is decided directly with a reason",
     "IntegrationChecks --check-lifecycles", "The report is DECLINED with the recorded reason and reviewer.",
     "EV-30 (%s): \"TR-15 PENDING → DECLINED: the report is decided directly with a recorded reason and reviewer\"." % CI_JOB),
    ("TC-S08-04", "TR-06", "SM-08 Game match", "System", "(start) → PREPARING: a ranked search of two players creates a match offer with a ready check",
     "Manual", "Both players see ĐÃ TÌM THẤY TRẬN with CHẤP NHẬN / HỦY and a 10-second limit; after both accept, the server prepares the match (TR-07).",
     E2E + ": Huy and Giahuy searched ranked 1v1 at the same time; both windows showed the offer \"ĐÃ TÌM THẤY TRẬN · ĐẤU ĐƠN · 1v1\" with \"TỰ HỦY SAU 10 "
     "GIÂY\"; A accepted (ĐANG GỬI…), B accepted, the lobby showed \"Đang chuẩn bị máy chủ thi đấu…\" and the match loaded (e2e/18)."),
]


def tr_rows():
    rows = []
    for cid, tr, sm, level, desc, auto, exp, note in TR_NEW:
        wf = next(t[3] for t in __import__("tc").TRANSITIONS if t[0] == tr)
        owner = next(w[2] for w in pkv.WF if w[0] == wf)
        manual = auto == "Manual"
        rows.append(dict(
            id=cid, desc=desc, covers=tr, type="State transition", wf=wf, level=level, tech="State transition", related=sm,
            pre=("Two member accounts signed in by their owner in two game windows (%s); staging" % EXE) if manual else
                "Disposable PostgreSQL and Redis databases created from src/Database.sql with the fixtures of the check",
            proc=("1. Both players select ĐẤU ĐƠN (1v1) and Tìm trận at the same time.\n2. Both accept the ready check." if manual else
                  "Automated test: %s (src/Testing/Backend/LifecycleChecks.cs)" % auto),
            data="Test accounts (no real personal data)" if manual else "Fixture data of the test", expected=exp,
            auto="Manual" if manual else "Auto", owner=owner, rounds=[("", "", ""), ("", "", ""), ("Passed", DATE, HUY if manual else CI)],
            final="Passed", defect="", note="New in v2.1. " + note, old_auto=auto))
    return rows


# Checks that already existed and passed in EV-30, registered in v2.1 for the features below their minimum (F03, F10, F18)
REG = [
    ("TC-F03-R1", "F03", "An unpublished lesson cannot be started through the current catalogue", "content", "Boundary value",
     "unpublished lesson cannot start through current catalog", "Starting the unpublished lesson is refused; the published catalogue is unchanged."),
    ("TC-F03-R2", "F03", "A new attempt of a passed drill cannot earn the first-pass reward again", "training-sync", "Equivalence partitioning",
     "new replay attempt cannot farm first-pass reward", "The new attempt is applied without a second first-pass reward."),
    ("TC-F03-R3", "F03", "An attempt keeps the catalogue version with which it started", "content", "Equivalence partitioning",
     "attempt captures immutable catalog version", "The attempt stores the catalogue version of its start; a later edit does not change it."),
    ("TC-F10-R1", "F10", "A doubles result uses the same Elo calculation as singles against the average opposing rating", "ranked-doubles", "Equivalence partitioning",
     "a doubles result uses the same Elo calculation as singles against the average opposing rating", "Each player's change equals the singles formula with the average rating of the opponents."),
    ("TC-F10-R2", "F10", "A repeated dedicated result creates one Elo row per human player", "ranked-doubles", "Equivalence partitioning",
     "repeated dedicated results create one human Elo row and finalize all seats", "One rating-ledger row per human; all seats finalised once."),
    ("TC-F10-R3", "F10", "A rated match ignores a rating sent by the client and uses the standard Elo", "hybrid", "Equivalence partitioning",
     "new rated match ignores forged client rating and uses standard Elo", "The forged client rating is ignored; the change follows the standard Elo of the stored ratings."),
    ("TC-F04-R1", "F04", "Ten completed lessons award the THOT paddle", "content", "Boundary value",
     "ten completed lessons award THOT", "The tenth completed lesson grants THOT once."),
    ("TC-F04-R2", "F04", "A shop item cannot be published without a price, with a negative price or above the price limit", "api-contract", "Boundary value",
     "shop item rejected: negative price\", \"shop item rejected: price above the limit\", \"shop item rejected: publishing without a price",
     "Each of the three items is rejected."),
    ("TC-F08-R1", "F08", "Only a friend can be invited to a private room", "room-invitations", "Equivalence partitioning",
     "cannot invite a non-friend", "The invitation to a player who is not a friend is refused."),
    ("TC-F08-R2", "F08", "An expired room invitation cannot be accepted", "room-invitations", "Boundary value",
     "expired invitations cannot be accepted", "Accepting the expired invitation is refused."),
    ("TC-F11-R1", "F11", "Match history lists a shared recording only to the participants allowed to see it", "shared-replays", "Equivalence partitioning",
     "history lists include shared recordings only for authorized participants", "Participants see the recording in their history; other players do not."),
    ("TC-F11-R2", "F11", "The stored hash of a replay chunk is checked before the download", "shared-replays", "Equivalence partitioning",
     "stored chunk hash is checked before replay download", "A chunk whose content does not match the stored hash is not served."),
    ("TC-F18-R1", "F18", "Analytics count every human player account, also beyond 1,000", "analytics", "Boundary value",
     "analytics counts all human Player accounts beyond 1000", "The count equals the number of human Player accounts of the fixture (more than 1,000)."),
    ("TC-F18-R2", "F18", "A retention cohort that is too young is shown as unavailable, not as zero", "analytics", "Boundary value",
     "young retention cohorts remain unavailable rather than zero", "The young cohort has no value (unavailable) instead of 0%."),
    ("TC-F18-R3", "F18", "The daily chart includes the days without activity", "analytics", "Equivalence partitioning",
     "daily chart includes zero-activity days", "Every day of the range is present; days without activity show 0."),
    ("TC-F18-R4", "F18", "The error heatmap counts only human evidence inside the filter", "analytics", "Decision table",
     "error heatmap aggregates human evidence only within the filter", "Bot evidence and evidence outside the date or filter are not counted."),
]

# End-to-end cases of EV-32 for features without a main path or an alternative flow of their own
E2E_NEW = [
    ("TC-F10-E1", "F10", "Feature: main path", "A ranked 2v2 match played to the end saves the result and one Elo change per player",
     "Two member accounts in a party of two; staging", "1. Huy and Giahuy form a party in ĐẤU ĐÔI (2v2) and select Tìm trận.\n2. Both accept; two ranked bots fill "
     "the other team.\n3. Play to the end and open the summary.\n4. Read the public leaderboard of the API.",
     "The summary shows the result and the Elo change; the leaderboard shows the same Elo.",
     "EV-32: match 9eb5eca8 ended 0–2 (0–11, 0–11) against player30b4f6ca65f8 / player144b9001fa77; summary Giahuy 131 → 120 (−11), Huy 100 → 100 (floor); "
     "GET /api/Profiles/leaderboard then returned Elo 120 and 100 (e2e/10–12, e2e/12b)."),
    ("TC-F10-E2", "F10", "Feature: alternative flow", "A ranked 1v1 match that ends by surrender changes Elo once for both players",
     "Two member accounts; staging", "1. Huy and Giahuy search ranked 1v1 at the same time and accept.\n2. Huy surrenders and confirms.\n3. Open both summaries.\n"
     "4. Read the public leaderboard of the API.", "Loser: loss without reward, Elo at most to the floor; winner: Elo gain; the leaderboard shows the same values once.",
     "EV-32: match fc773612; Huy 100 → 100 (floor), Giahuy 109 → 125 (+16); leaderboard afterwards 100 and 125, win/loss counts +1 each (e2e/17, e2e/17b)."),
    ("TC-F15-E1", "F15", "Feature: alternative flow", "A player account is refused at the sign-in of the admin web",
     "A verified player account without the Admin role; staging", "1. Open https://tad-min.io.vn.\n2. Sign in with the player account.",
     "The admin web refuses the account with \"Tài khoản của bạn không có vai trò Quản trị viên. Truy cập bị từ chối.\" and shows no admin page.",
     "EV-32: the admin web showed the refusal and stayed on the sign-in page (e2e/19, e-mail hidden). Defect D-50 found: the game window of the same "
     "account returned to Login with \"Phiên đăng nhập đã hết hiệu lực hoặc tài khoản đã đăng nhập trên thiết bị khác\" (e2e/20), because the "
     "admin web signs in through the normal sign-in before it checks the role (src/Frontend/src/context/AuthContext.tsx)."),
    ("TC-F03-E1", "F03", "Feature: alternative flow", "Practising a drill that was already passed gives no second first-pass reward",
     "New account that passed the serve drill online (150 Tokenpad); offline practice", "1. Sign out and choose Luyện tập ngoại tuyến.\n2. Practise the passed serve "
     "drill again and pass a new drill (Đánh bạt về cuối sân).\n3. Sign in again and read the Tokenpad balance.",
     "Only the new drill gives its first-pass reward; the repeated drill adds nothing.",
     "EV-32: after the sync message \"Đã đồng bộ tiến trình và phần thưởng\" the balance rose from 150 to 300 Tokenpad (the reward of the new drill only) and stayed "
     "300 afterwards (e2e/05, e2e/06)."),
]


def more_rows():
    rows = []
    for cid, f, desc, group, tech, line, exp in REG:
        rows.append(dict(
            id=cid, desc=desc, covers=f, type="Feature: data or rule", wf=pkv.FEATURE[f][4], level="Integration", tech=tech, related=CASE_FR[cid],
            pre="Disposable PostgreSQL and Redis databases created from src/Database.sql with the fixtures of the check",
            proc="Automated test: IntegrationChecks --check-%s, assertion \"%s\"" % (group, line), data="Fixture data of the test", expected=exp,
            auto="Auto", owner=pkv.FEATURE[f][5], rounds=[("", "", ""), ("", "", ""), ("Passed", DATE, CI)], final="Passed", defect="",
            note="Registered in v2.1 from a check that already existed; it passed in EV-30 (%s)." % CI_JOB, old_auto="IntegrationChecks --check-" + group))
    for cid, f, typ, desc, pre, proc, exp, note in E2E_NEW:
        rows.append(dict(
            id=cid, desc=desc, covers=f, type=typ, wf=pkv.FEATURE[f][4], level="System", tech="Use case testing", related=CASE_FR[cid],
            pre=pre, proc=proc, data="Test accounts (no real personal data)", expected=exp, auto="Manual", owner=pkv.FEATURE[f][5],
            rounds=[("", "", ""), ("", "", ""), ("Passed", DATE, HUY)], final="Passed", defect="D-50" if cid == "TC-F15-E1" else "",
            note="New in v2.1. " + note, old_auto="Manual"))
    return rows


# EditMode tests of EV-23 that the CI job does not run (evidence/ci_unity_editmode_bc6bc5c.txt)
CI_EXCLUDED = ("WindowsReplayBridgeTests", "ScopedRepositoryReadsReplayWithoutAccountAuthentication")


def apply(rows):
    """Apply the retest results to the v2.0 register and append the new cases."""
    for r in rows:
        em = r["old_auto"].startswith("Unity EditMode") or r["id"].startswith("TC-U")
        if em and not any(x in r["old_auto"] + r["proc"] for x in CI_EXCLUDED):
            r["auto"] = "Auto"
            r["proc"] += "\nIn CI: job Unity EditMode tests of pull request #9 (EV-31)."
            r["note"] = r["note"].replace("it runs with the Unity CLI, not in CI; ", "since v2.1 it also runs in CI on pull request #9 (EV-31); ")
    for r in rows:
        r["pr9"] = r["auto"] == "Auto" and (r["old_auto"].startswith("Unity EditMode") or r["id"].startswith("TC-U"))
    by = {r["id"]: r for r in rows}
    for cid, u in UPDATES.items():
        r = by[cid]
        if "status" in u:
            r["final"] = u["status"]
            rnd = list(r["rounds"])
            rnd[2] = (u["status"], u.get("date", DATE), u["tester"])
            r["rounds"] = rnd
        if "auto" in u:
            r["auto"] = "Auto"
            r["proc"] = re.sub(r"\nAutomated test: .*$|^Automated test: .*$", "", r["proc"]).strip()
            r["proc"] = (r["proc"] + "\n" if r["proc"] else "") + "Automated test: " + u["auto"]
        if "expected" in u:
            r["expected"] = u["expected"]
        old = r["note"]
        keep = old and not old.startswith("Not run: planned") and not old.startswith("Not run: not covered")
        r["note"] = u["note"] + ((" Earlier: " + old) if keep else "")
    for cid in PR9_ONLY:
        by[cid]["pr9"] = True
    new = api_rows() + tr_rows() + more_rows()
    for r in new:
        r["pr9"] = r["auto"] == "Auto" and (r["old_auto"].startswith("IntegrationChecks --check-feature-http") or "lifecycles" in r["old_auto"]
                                            or r["old_auto"].endswith("--check-shared-replays"))
    return rows + new


# Earlier cases whose automated check exists, or runs in CI, only on pull request #9 (not merged on 01/12/2026)
PR9_ONLY = ["TC-S02-01", "TC-S02-02", "TC-S02-03", "TC-S09-02", "TC-S09-03", "TC-S11-03", "TC-S12-02", "TC-S14-03", "TC-F11-03", "TC-F15-02",
            "TC-F20-05"]


def automation(rows):
    """(share automated in CI with pull request #9, share automated in the CI of main alone)."""
    auto = [r for r in rows if r["auto"] == "Auto"]
    return len(auto) / float(len(rows)), sum(1 for r in auto if not r.get("pr9")) / float(len(rows))


# --------------------------------------------------------------------------------------------- demo scenarios
# (result, date, evidence) of the scenarios whose state changed in the retest; the others keep their Report 5 v2.0 result
DEMO = {
    "DS-01a": ("Passed", DATE, "EV-32, variant: a new account was verified through the owner's test mailbox and signed in online, the tutorial was "
                               "finished, the serve drill was passed online (+150 Tokenpad), and a new drill was passed offline and synchronised once "
                               "after reconnecting (+150 Tokenpad once, 3/3 stars; TC-W01, TC-F14-02)."),
    "DS-02b": ("Passed", DATE, "EV-32: in a bot match at Dễ the player volleyed and stepped into the non-volley zone; the game showed MẤT LƯỢT "
                               "\"Lỗi: Đà sau Vô lê chạm vùng cấm vô lê – Bot ghi điểm\" and the coach tip \"Khi vô lê, hãy giữ cả hai chân ngoài vùng "
                               "cấm vô lê.\" (e2e/24); the fault went to the player's side."),
    "DS-04b": ("Passed", DATE, "The publish request of a Player is refused with HTTP 403 over the real request pipeline (API-F16a, EV-30), and the lesson "
                               "checks keep drafts out of the player catalogue (\"draft drills are absent from player catalog\", EV-30). On staging the "
                               "admin web refused the player account at sign-in, so no admin page was reachable (EV-32, TC-F15-E1; e2e/19); this run "
                               "found D-50."),
    "DS-01b": ("Pending", "", "Not run on staging. The rule passes in CI: a repeated attempt returns DUPLICATE (TC-S04-03, EV-08; again in EV-30, group "
                              "training-sync)."),
    "DS-03a": ("Pending", "", "Not run as written: the private 2v2 room with four accounts was not played, because four game clients on one PC ran out of "
                              "memory (EV-32, e2e/four_clients_out_of_memory_20261201.txt). Parts passed: a ranked 2v2 match of a party of two against "
                              "ranked bots was played to the end and its score and one Elo change per player were saved (EV-32, TC-F10-E1); human ranked "
                              "1v1 with Elo saved (EV-15, TC-F09-01; EV-32 ended by surrender, TC-F10-E2); a 2v2 room with three accounts (EV-17, TC-F08-04)."),
}


def _counts():
    return (sum(1 for u in UPDATES.values() if "status" in u), len(api_checks()), len(TR_NEW), len(REG), len(E2E_NEW))


def history_tc():
    upd, api, tr, reg, e2e = _counts()
    return ("Retest of %s on main @ %s and PR #9: new results of %d earlier cases; %d API exception and permission cases (TC-F01-A1 – TC-F18-A2), "
            "%d transition cases, %d cases registered from existing checks and %d end-to-end cases added; runs EV-23 – EV-33; demo scenarios and "
            "statistics updated" % (DATE, BASE, upd, api, tr, reg, e2e))


HISTORY_UT = ("The ten functions were run again in EV-23 (%s, main @ %s, 756 of 756 EditMode tests passed with Unity 6000.6.4f1); the decision tables "
              "and their results are unchanged" % (DATE, BASE))


# --------------------------------------------------------------------------------------------- NFR results (Report 5 §5)
def probe_counts():
    """(probes, ready, first UTC, last UTC) of the availability probe EV-33 at build time."""
    path = os.path.join(V2_DIR, "evidence", "uptime", "probe.csv")
    rows = [l.strip().split(",") for l in open(path, encoding="utf-8").read().splitlines()[1:] if l.strip()]
    ok = sum(1 for r in rows if r[1] == "200")
    return len(rows), ok, rows[0][0] if rows else "", rows[-1][0] if rows else ""


def nfr():
    n, ok, first, last = probe_counts()
    return {
        "NFR-02": ("10 ranked matches against ranked bots from one game window on the team laptop over home broadband (EV-35, 02/12/2026); "
                   "not the reference PC or phone",
                   "RTT p95 180 ms over 310 samples, every match relayed (per match 160–194 ms); 140.8 FPS on average on the team laptop. "
                   "EV-32 (3 matches, two clients): p95 194 ms; the one direct connection had 48–56 ms",
                   "Fail (RTT); frame rate not measured on the reference devices", "TC-N02 Failed, TC-N03 Pending; EV-35, EV-32, evidence/nfr02"),
        "NFR-03": ("2,000 virtual users for 10 minutes against staging; anonymous read mix (leaderboard, public profile, readiness) instead of the "
                   "signed-in mix, because no load-test account may sign in", "p95 1.8 s, errors 0.00%, 1,205 requests/s (150 users for 2 minutes: "
                   "p95 27 ms)", "Fail", "TC-N04 Failed; EV-26, EV-27, evidence/k6"),
        "NFR-04": ("50 requests to the AI service started on the team PC (not the staging worker log); no expert-labelled holdout data",
                   "p95 21.9 ms (indicative only); precision, recall and the tier gate not measured", "Not run under the stated condition",
                   "TC-N05, TC-N06 Pending; EV-28"),
        "NFR-05": ("External probe of /health/ready every 5 minutes from 01/12 to 15/12/2026 (running); exactly-once checks in CI; two offline drills on staging",
                   "%d of %d probes ready from %s to %s UTC; exactly-once checks passed (EV-30); the 20-attempt run and the restore drill not run"
                   % (ok, n, first[:16].replace("T", " "), last[:16].replace("T", " ")), "Running – result after 15/12/2026", "TC-N07, TC-N08, TC-N11 Pending; EV-33, EV-30, EV-32"),
        "NFR-06": ("Staging deployment and repository; API response review of 01/12/2026", "Old credentials still in the Git history (D-17, not rotated); "
                   "the API returns e-mail addresses only to the Admin role", "Fail (TC-N09)", "TC-N09 Failed, TC-N12 Passed; EV-09, EV-29"),
        "NFR-07": ("Windows 11 team PC with the build of main @ %s; Windows 10 and Android not tried" % BASE,
                   "Windows 11: starts, signs in, plays drills and online matches", "Not run on all platforms", "TC-N10 Pending; EV-32"),
        "NFR-08": ("Backend solution and test assemblies of main @ %s and PR #9" % BASE, "api-contract group passed (84 checks); EditMode 756 of 756 "
                   "(EV-23) and 753 of 753 in CI (EV-31); 871 integration checks passed (EV-30)", "Pass", "TC-N12 Passed; EV-23, EV-30, EV-31"),
    }
