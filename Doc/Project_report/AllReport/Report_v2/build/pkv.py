"""Shared facts and identifiers of the PickleVerse reports (SEP490 v2).

Everything here is taken from the earlier reports (Doc/Project_report/Report, v1.x of 25/11/2026), the
Review 2 commitment BM04 V1.0 (07/11/2026), the registered proposal and the repository. The old report
data modules are imported read-only from Doc/Project_report/Report/build.
"""
import json
import os
import sys

from v2lib import HERE, OLD_BUILD

if OLD_BUILD not in sys.path:
    sys.path.insert(0, OLD_BUILD)

import r3_tail as OLD3      # noqa: E402  NFR, BR, MSG, TRACE
import r4_text as OLD4      # noqa: E402  components, nodes, packages, stack, decisions, states
import r5_cases as OLD5     # noqa: E402  test cases, defects, unit-test designs, evidence
from report_lib import AI_USAGE, UI_GLOSS  # noqa: E402,F401

PROJECT_EN = "PickleVerse – Multiplayer Pickleball Skill-Training and Match Game with AI Coaching"
PROJECT_VN = "PickleVerse – Game Huấn Luyện Kỹ Thuật và Thi Đấu Pickleball Nhiều Người Chơi Tích Hợp AI"
CODE = "GFA26SE111"
ABBR = "PKV"
REPO_URL = "https://github.com/Tad-Min/PickleVerse"
DOC_URL = "https://github.com/Tad-Min/PickleVerse/tree/main/Doc/Project_report"
STAGING = "https://tad-min.io.vn"
HEAD = "3a4457a"          # main on 28/11/2026 (Blue Phoenix paddle, PR #8)
REPORTED_HEAD = "adcb4e2"  # main of the v1.x reports and of Report 5 v1.10 (25/11/2026)

SUPERVISOR = ("Lại Đức Hùng", "–", "Supervisor", "Hungld5@fe.edu.vn", "Supervision of scope, schedule and report quality")
TEAM = [
    ("Huỳnh Trung Kiên", "SE184454", "Leader", "kienht7704@gmail.com",
     "Planning and tracking; admin web application; music and sound effects; owner of WF-04"),
    ("Nguyễn Văn Thành Đạt", "SE184450", "Member", "nguyenvanthanhdat44@gmail.com",
     "Web API and database; online multiplayer and dedicated server; AI coaching service; CI/CD; owner of WF-03"),
    ("Nguyễn Gia Huy", "SE184439", "Member", "huyngse184439@fpt.edu.vn",
     "Unity gameplay, ball physics and rules; training and tutorial; bot; 3D art and in-game UI; owner of WF-02"),
    ("Trần Nguyễn Hiếu Thuận", "SE184471", "Member", "hieuthuan833@gmail.com",
     "Unity user interface (login, loading, settings); character assets; test lead; owner of WF-01"),
]
SHORT = {"Kiên": "Huỳnh Trung Kiên", "Đạt": "Nguyễn Văn Thành Đạt", "Huy": "Nguyễn Gia Huy", "Thuận": "Trần Nguyễn Hiếu Thuận"}

# Core workflows (BM04 W01–W04 become WF-01–WF-04)
WF = [
    ("WF-01", "Learn and sync a drill", "Trần Nguyễn Hiếu Thuận", "Nguyễn Gia Huy", "Visitor / Player", "Start registration",
     "A passed drill and its first reward stay saved.", "Account Unverified → Verified. Attempt Queued → APPLIED.",
     ["F01", "F02", "F03", "F04", "F13", "F14"], "r4_act_w01.png"),
    ("WF-02", "Play a bot and get a tip", "Nguyễn Gia Huy", "Nguyễn Văn Thành Đạt", "Player", "Choose bot difficulty",
     "A result stays in history and a tip leads to a drill.", "Bot PreServe → Rally → Settling → MatchOver.",
     ["F05", "F06", "F11"], "r4_act_w02.png"),
    ("WF-03", "Play online and save the result", "Nguyễn Văn Thành Đạt", "Nguyễn Gia Huy", "Host / Players", "Join a room or start a ranked search",
     "A server result is saved. Rated play writes one eligible Elo entry.", "Search SEARCHING → MATCHED. Match PREPARING → PLAYING → FINISHED.",
     ["F07", "F08", "F09", "F10", "F12"], "r4_act_w03.png"),
    ("WF-04", "Review a report and publish a lesson", "Huỳnh Trung Kiên", "Trần Nguyễn Hiếu Thuận", "Player / Admin", "Send a report or open a lesson draft",
     "A report decision is saved. A separate check proves lesson publishing.", "Report PENDING → final. Lesson DRAFT → PUBLISHED.",
     ["F15", "F16", "F17", "F18"], "r4_act_w04.png"),
]
WF_NAME = {w[0]: w[1] for w in WF}

# Mandatory features of BM04 (acceptance criteria verbatim from the form)
FEATURES = [
    ("F01", "Account and onboarding", "Visitor / Player", "Sign up, Sign in or reset the password. Verify email. First level choice", "WF-01", "Trần Nguyễn Hiếu Thuận"),
    ("F02", "Rules and controls", "Player", "Finish the tutorial and sign in again. The account keeps its completed status.", "WF-01", "Trần Nguyễn Hiếu Thuận"),
    ("F03", "Guided drills", "Player", "Run a drill for each of five core skills. Passed drills show 1–3 stars. Locked drills stay closed.", "WF-01", "Nguyễn Gia Huy"),
    ("F04", "Levels and items", "Player", "Save XP and unlocks. Give THOT at 10 passed lessons and GEMSTONE at level 25 once. Equip owned items.", "WF-01", "Nguyễn Văn Thành Đạt"),
    ("F05", "Adaptive bot", "Player", "With the same start data, change Elo or difficulty. Check shot choice, attack settings and error settings.", "WF-02", "Nguyễn Gia Huy"),
    ("F06", "Coaching and tier", "Player", "Show a tip and drill for checked shot data. Show a starting tier only when N02 passes.", "WF-02", "Nguyễn Văn Thành Đạt"),
    ("F07", "Quick match", "Players", "Offer the same mode to eligible players. All required players must accept. A decline closes the offer.", "WF-03", "Nguyễn Văn Thành Đạt"),
    ("F08", "Private rooms", "Host / Guest", "Join a singles or doubles room by code or invite. A wrong code fails. The host starts play.", "WF-03", "Nguyễn Văn Thành Đạt"),
    ("F09", "Dedicated play", "Players", "Play 1v1 and 2v2 with the same server score. Rejoin before the limit or show the server end result.", "WF-03", "Nguyễn Văn Thành Đạt"),
    ("F10", "Result and Elo", "Players", "Save one result. The current rated modes update Elo once. The scope wording needs confirmation.", "WF-03", "Nguyễn Văn Thành Đạt"),
    ("F11", "Progress and replay", "Player", "Show own accuracy, time, mastery, badges and history. Deny a replay to an outside player.", "WF-02", "Nguyễn Gia Huy"),
    ("F12", "Friends and ranks", "Player", "Accept a friend request. Check blocking and room invites. Order seeded ratings by Elo.", "WF-03", "Trần Nguyễn Hiếu Thuận"),
    ("F13", "Daily and streak rewards", "Player", "Claim an eligible daily or streak reward once. A repeat adds zero.", "WF-01", "Nguyễn Gia Huy"),
    ("F14", "Offline practice", "Player", "After sign-in and download, finish a cached drill offline. Sync it once on reconnect.", "WF-01", "Trần Nguyễn Hiếu Thuận"),
    ("F15", "Admin and accounts", "Admin", "Search and change accounts. Enforce role, sanction and reset rules. Deny Player access.", "WF-04", "Huỳnh Trung Kiên"),
    ("F16", "Lesson publishing", "Admin", "Save drill and reference data. Publish shows the drill. Unpublish hides it.", "WF-04", "Huỳnh Trung Kiên"),
    ("F17", "Match care and reports", "Player / Admin", "Show live or ended matches. Handle a stop, report and appeal with a saved decision.", "WF-04", "Huỳnh Trung Kiên"),
    ("F18", "Admin charts", "Admin", "For seeded dates, active users, retention, lessons, error and queue figures match the known values.", "WF-04", "Huỳnh Trung Kiên"),
]
FEATURE = {f[0]: f for f in FEATURES}

# Feature → FR and UC (Report 3 v1.7 Appendix A, from r3_tail.TRACE)
TRACE = {t[0]: t for t in OLD3.TRACE}

# Demo scenarios of BM04 (verbatim)
DEMO = [
    ("DS-01a", "WF-01", "Main", "New email, staging mail, unlocked serve drill", "Verify and sign in online. Finish tutorial and load serve. Go offline, pass and reconnect.", "One saved pass and one eligible first reward.", "Trần Nguyễn Hiếu Thuận"),
    ("DS-01b", "WF-01", "Exception", "A passed attempt was applied", "Resend its unchanged ID and data.", "DUPLICATE. Stars and balance stay the same.", "Trần Nguyễn Hiếu Thuận"),
    ("DS-02a", "WF-02", "Main", "Bot build, supported shot error and eligible drill", "Play to a result. Open history and coaching. Check the tip and eligible drill.", "One saved match. The tip matches the observed error.", "Nguyễn Gia Huy"),
    ("DS-02b", "WF-02", "Exception", "Player stands in the kitchen", "Volley before the ball bounces.", "The correct side gets the kitchen fault result.", "Nguyễn Gia Huy"),
    ("DS-03a", "WF-03", "Main", "Four accounts for private 2v2. Two eligible players for ranked 1v1.", "Finish both matches. Check scores. Record Elo for the rated run.", "Both teams see the saved score. Rated play adds one eligible Elo entry.", "Nguyễn Văn Thành Đạt"),
    ("DS-03b", "WF-03", "Exception", "Two players have a match offer", "One player declines before start.", "The offer closes and the match cannot start.", "Nguyễn Văn Thành Đạt"),
    ("DS-04a", "WF-04", "Main", "Admin, an eligible report and a valid lesson draft", "Check the report decision. In a separate check, publish the lesson and refresh the game.", "The report decision is saved. The published lesson is visible.", "Huỳnh Trung Kiên"),
    ("DS-04b", "WF-04", "Exception", "A Player session and a draft lesson", "Try to publish as Player.", "HTTP 403. The draft stays hidden.", "Huỳnh Trung Kiên"),
]

# BM04 quality targets N01–N06 and the Report 3 v2 NFRs that carry them
BM04_NFR = [
    ("N01", "Play speed", "< 100 ms RTT. ≤ 16.7 ms frame time.", "Nguyễn Gia Huy", "NFR-02"),
    ("N02", "Coaching", "Quick tip and full drill feedback ≤ 1 s. Tier macro-F1 ≥ 0.70 and +0.05 vs baseline. Error P ≥ 80%, R ≥ 70%.", "Nguyễn Văn Thành Đạt", "NFR-04"),
    ("N03", "Service load", "2,000 players and 500 live matches. Uptime ≥ 99.5% over 30 proposed days.", "Nguyễn Văn Thành Đạt", "NFR-03, NFR-05"),
    ("N04", "Devices and language", "Win 10+, Android 9+, iOS 14+. All listed game flows and VN screens pass.", "Nguyễn Gia Huy", "NFR-07"),
    ("N05", "Security", "Deny all invalid access and client results. AES-256 for agreed storage.", "Huỳnh Trung Kiên", "NFR-06"),
    ("N06", "Offline sync", "One saved attempt and one eligible reward. A retry adds zero.", "Trần Nguyễn Hiếu Thuận", "NFR-05"),
]

# Problems (Report 1 §3), from the product background and the study of existing systems in Report 1 v1.6
PB = [
    ("PB-01", "Beginners learn the fundamentals without structured feedback.",
     "Most newcomers learn by imitating other players on the court; qualified coaches are scarce and private lessons are expensive.",
     "Incorrect fundamentals – an overhand or late serve, dinks that float too high, volleys inside the non-volley zone – are reinforced and are difficult to correct later.",
     "Press reports on the growth of the sport in Vietnam [1], [2]; the experience of the team members, who are themselves beginner and casual players. No survey or interview was carried out."),
    ("PB-02", "Casual players find it hard to meet partners of a similar level.",
     "Players meet on public courts without a rating or a way to find opponents of the same level.",
     "Matches between very different levels give little practice; players who do not progress tend to drop the sport.",
     "Registered proposal (context); the experience of the team members; press report on under-used courts in central Hanoi [4]. No survey was carried out."),
    ("PB-03", "Players cannot practise when no court is available.",
     "Court time depends on weather, cost and schedule.",
     "Practice stops between court sessions, so the fundamentals are not repeated often enough.",
     "Registered proposal (context); the experience of the team members. No usage data was collected."),
    ("PB-04", "Existing products do not combine teaching, feedback and play for Vietnamese beginners.",
     "Arcade games do not teach technique; a VR simulator needs a headset; video analysis needs a filmed game on a real court and is partly paid; none has a Vietnamese interface.",
     "A Vietnamese beginner who wants to learn at home, at low cost and in Vietnamese has no suitable product.",
     "The team's study of Pickleball Smash, Eleven Pickleball and PB Vision (Table 3) [5]–[9]."),
]

OBJ = [
    ("OBJ-01", "A first-time player learns the rules and controls without outside help.", "PB-01, PB-04",
     "Testers who finish the 17-step tutorial in ≤ 5 min and pass the serve lesson within 3 attempts", "≥ 8 of 10 first-time testers",
     "Moderated usability test (NFR-01, TC-N01)"),
    ("OBJ-02", "Technique feedback after a drill or a match is fast and trustworthy.", "PB-01",
     "Analysis time (p95); precision and recall of each rule-based finding; tier model gate", "≤ 1 s; precision ≥ 0.80 and recall ≥ 0.70; tier shown only when macro-F1 ≥ 0.70 and +0.05 over the baseline",
     "Timing of 50 analysis requests; holdout evaluation against expert labels (NFR-04, TC-N05, TC-N06)"),
    ("OBJ-03", "Players of a similar level play smooth online matches.", "PB-02",
     "Round-trip time p95 over 10 online matches; average frame rate", "≤ 100 ms; ≥ 60 FPS on the reference PC and ≥ 30 FPS on the reference Android phone",
     "Fusion RTT log and Unity Profiler capture (NFR-02, TC-N02, TC-N03)"),
    ("OBJ-04", "Practice without a connection is never lost and never counted twice.", "PB-03",
     "Offline attempts synchronised exactly once; rewards per attempt", "100% of 20 queued attempts applied once; a retry adds zero",
     "Offline–online test and retry checks (NFR-05, TC-N11, TC-F14-02, IntegrationChecks --check-training-sync)"),
    ("OBJ-05", "The four core workflows run end to end on staging.", "PB-01 – PB-04",
     "Demo scenarios passed; system test pass rate; open Critical/Major defects", "8 of 8 scenarios (DS-01a – DS-04b); ≥ 90% of system tests passed; 0 open Critical or Major defects",
     "Acceptance runs on staging and the Test Runs sheet of the Test Cases workbook (Report 5 §3, §6)"),
]

# Defect severity of the Review 2 commitment → SEP490 v2 severity
SEVERITY = {"Critical": "Critical", "High": "Major", "Medium": "Minor", "Low": "Cosmetic"}


def recorded(mod):
    """Events recorded from an old report generator (record_old.py)."""
    with open(os.path.join(HERE, "old", mod + ".json"), encoding="utf-8") as f:
        return json.load(f)


def old_table(mod, caption):
    for e in recorded(mod)["events"]:
        if e["kind"] == "table" and (e.get("caption") or "").startswith(caption):
            return e
    raise KeyError(caption)


def old_changes(mod):
    return [tuple(c) for c in recorded(mod)["changes"]]


def feature_of_fr(fr_text):
    """First BM04 feature whose functional requirements include one of the FRs named in fr_text."""
    import re
    frs = re.findall(r"FR-\d\d", fr_text or "")
    for f, *_ in FEATURES:
        t = TRACE.get(f)
        if not t:
            continue
        own = re.findall(r"FR-\d\d", t[2])
        if any(x in own for x in frs):
            return f
    return None
