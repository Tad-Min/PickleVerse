"""Test-case register of the SEP490 v2 Test Cases workbook and Report 5.

The register starts from the cases and results of Report 5 v1.10. Later reviews append cases and evidence.
The v2 fields are derived as follows:
* Covers – the one committed item of the Review 2 commitment BM04: a mandatory feature F01–F18 (from the FR of
  the case and Report 3 Appendix A), a workflow WF-01–WF-04, a transition TR-xx of the three lifecycles of
   Report 3 §4.4, or an NFR-xx of Report 3 v2. Cases of extension features (shop, social feed, messages,
   membership) are kept with type 'Other', so they are listed but not counted.
* Level – Unit → Component; the other levels keep their name.
* Auto – 'Auto' only for the checks that run in the GitHub Actions pipeline; EditMode tests run with the Unity
  CLI and are 'Manual' in the sense of the template, with the test name in the procedure.
* Rounds – Round 1 = 09–13/11/2026, Round 2 = 16–18/11/2026, Round 3 = 25–26/11/2026; the result is placed in
  the round of its date and the history is kept in the note.
"""
import re

import pkv

O = pkv.OLD5

OLD_NFR = {"NFR-01": "NFR-01", "NFR-02": "NFR-02", "NFR-03": "NFR-02", "NFR-04": "NFR-03", "NFR-05": "NFR-04", "NFR-06": "NFR-04",
           "NFR-07": "NFR-05", "NFR-08": "NFR-05", "NFR-11": "NFR-05", "NFR-09": "NFR-06", "NFR-10": "NFR-07", "NFR-12": "NFR-08"}
NFR_OWNER = {"NFR-01": "Trần Nguyễn Hiếu Thuận", "NFR-02": "Nguyễn Gia Huy", "NFR-03": "Nguyễn Văn Thành Đạt", "NFR-04": "Nguyễn Văn Thành Đạt",
             "NFR-05": "Nguyễn Văn Thành Đạt", "NFR-06": "Huỳnh Trung Kiên", "NFR-07": "Nguyễn Gia Huy", "NFR-08": "Nguyễn Văn Thành Đạt"}
NFR_ITEM = {
    "NFR-01": "Interaction capability: ≥ 8 of 10 first-time testers finish the tutorial in ≤ 5 min and pass the serve lesson within 3 attempts",
    "NFR-02": "Time behaviour: RTT p95 ≤ 100 ms; ≥ 60 FPS on the reference PC, ≥ 30 FPS on the reference phone",
    "NFR-03": "Capacity: 2,000 virtual users, p95 ≤ 500 ms, errors < 1%",
    "NFR-04": "AI coaching: ≤ 1 s p95; precision ≥ 0.80, recall ≥ 0.70; tier gate",
    "NFR-05": "Reliability: ≥ 99.5% availability; exactly-once results and offline sync; restore ≤ 1 h",
    "NFR-06": "Security: tokens, secrets, HTTPS, roles, payment checks, server authority; e-mail never shown to players",
    "NFR-07": "Compatibility: Windows 10/11 and Android 8.0+ smoke test; Chrome and Edge",
    "NFR-08": "Maintainability: no reverse layer reference; core rule tests pass",
}
NFR_ORDER = ["NFR-0%d" % i for i in range(1, 9)]

# Transitions of Report 3 §4.4 (SM-03, SM-08, SM-11): ID → (entity, transition, workflow)
TRANSITIONS = [
    ("TR-01", "Training attempt", "(start) → Active: start of an unlocked, published lesson", "WF-01"),
    ("TR-02", "Training attempt", "Active → Active: checkpoint after a trial", "WF-01"),
    ("TR-03", "Training attempt", "Active → Abandoned: another attempt started", "WF-01"),
    ("TR-04", "Training attempt", "Active → Completed–Passed: reward once; a repeated request is DUPLICATE", "WF-01"),
    ("TR-05", "Training attempt", "Active → Completed–Failed: no currency", "WF-01"),
    ("TR-06", "Game match", "(start) → PREPARING: offer created", "WF-03"),
    ("TR-07", "Game match", "PREPARING → PLAYING: all required players accepted", "WF-03"),
    ("TR-08", "Game match", "PREPARING → CANCELLED: decline, timeout or failed start", "WF-03"),
    ("TR-09", "Game match", "PLAYING → FINISHED: trusted server result saved once", "WF-03"),
    ("TR-10", "Game match", "PLAYING → FINISHED: forfeit or surrender", "WF-03"),
    ("TR-11", "Game match", "PLAYING → FINISHED (interrupted): admin stop or lease lost", "WF-03"),
    ("TR-12", "Game match", "FINISHED → FINISHED: repeated result ignored", "WF-03"),
    ("TR-13", "Player report", "(start) → PENDING: report of an own finished match", "WF-04"),
    ("TR-14", "Player report", "PENDING → CHECKING: review started", "WF-04"),
    ("TR-15", "Player report", "PENDING → ACCEPTED / DECLINED: decided with a reason", "WF-04"),
    ("TR-16", "Player report", "CHECKING → ACCEPTED: accepted with a reason, sanction", "WF-04"),
    ("TR-17", "Player report", "CHECKING → DECLINED: declined with a reason", "WF-04"),
]
TR_OF_CASE = {"TC-S03-01": "TR-04", "TC-S03-02": "TR-05", "TC-S03-03": "TR-04", "TC-S06-03": "TR-08", "TC-S07-01": "TR-07", "TC-S07-02": "TR-10",
              "TC-S08-01": "TR-09", "TC-S08-02": "TR-11", "TC-S08-03": "TR-12",
              "TC-S11-01": "TR-14", "TC-S11-02": "TR-16", "TC-S11-03": "TR-17"}
# State tests of other lifecycles: rule tests of the feature whose behaviour they check
SM_FEATURE = {"SM-01": "F15", "SM-02": "F01", "SM-04": "F14", "SM-05": "F05", "SM-06": "F07", "SM-07": "F09", "SM-09": "F09",
              "SM-10": "F16", "SM-12": "F17", "SM-13": "F06", "SM-14": "F12"}
EXT_OWNER = {"FR-22": "Nguyễn Gia Huy", "FR-34": "Nguyễn Văn Thành Đạt", "FR-35": "Nguyễn Văn Thành Đạt", "FR-36": "Nguyễn Văn Thành Đạt"}
TYPE = {"Main": "Feature: main path", "Rule": "Feature: data or rule", "Exception": "Feature: exception or permission"}
LEVEL = {"Unit": "Component", "Integration": "Integration", "System": "System", "Acceptance": "Acceptance"}


def _date_key(d):
    m = re.match(r"(\d\d)/(\d\d)/(\d{4})", d or "")
    return (int(m.group(3)), int(m.group(2)), int(m.group(1))) if m else None


def _round(d):
    k = _date_key(d)
    if not k:
        return None
    if k <= (2026, 11, 13):
        return 1
    if k <= (2026, 11, 18):
        return 2
    return 3


def _technique(c, typ):
    if typ == "State transition" or c["kind"] == "State":
        return "State transition"
    if c["kind"] in ("Main", "Exception", "Workflow"):
        return "Use case testing"
    if c["kind"] == "NFR":
        return "Other"
    text = c["desc"] + " " + c["expected"]
    if re.search(r"boundar|≥|≤|within|after \d|\d+\s*(s|seconds|minutes|stars?)\b|\d/\d|at \d", text, re.I):
        return "Boundary value"
    if re.search(r" and | or ", c["desc"]):
        return "Decision table"
    return "Equivalence partitioning"


def build():
    rows = []
    for c in O.CASES:
        cid = c["id"]
        fr = c["fr"]
        if fr == "FR-33":  # Expert Review was removed from PickleVerse.
            continue
        frs = re.findall(r"FR-\d\d", fr)
        typ = TYPE.get(c["kind"])
        wf = ""
        note = c["note"]
        if c["kind"] == "Workflow":
            covers = "WF-0" + cid[-1]
            typ = "E2E workflow"
            wf = covers
            owner = next(w[2] for w in pkv.WF if w[0] == covers)
        elif c["kind"] == "NFR":
            covers = OLD_NFR[fr.split()[0]]
            typ = "NFR"
            owner = NFR_OWNER[covers]
            if covers != fr.split()[0]:
                note = ("Earlier %s (Report 3 v1.7). " % fr.split()[0]) + note
        elif c["kind"] == "State":
            sm = fr.split()[0]
            if cid in TR_OF_CASE:
                covers = TR_OF_CASE[cid]
                typ = "State transition"
                wf = next(t[3] for t in TRANSITIONS if t[0] == covers)
                owner = next(w[2] for w in pkv.WF if w[0] == wf)
            else:
                covers = SM_FEATURE[sm]
                typ = "Feature: data or rule"
                wf = pkv.FEATURE[covers][4]
                owner = pkv.FEATURE[covers][5]
                note = ("State test of %s, counted as a rule test of %s. " % (fr, covers)) + note
        else:
            m = re.match(r"TC-F(\d\d)-", cid)
            f = ("F" + m.group(1)) if m and 1 <= int(m.group(1)) <= 18 else None
            if f:
                covers = f
                wf = pkv.FEATURE[f][4]
                owner = pkv.FEATURE[f][5]
            else:
                covers = frs[0] if frs else fr
                typ = "Other"
                owner = EXT_OWNER.get(covers, "")
                note = "Extension feature (%s), not a committed item of the Review 2 commitment; listed, not counted. " % covers + note
        if typ == "Feature: exception or permission" and c["level"] == "System":
            typ = "Feature: alternative flow"  # exception flow of the use case, tested through the user interface
        auto = "Auto" if "CI validate job" in c["auto"] or c["auto"].startswith("IntegrationChecks") else "Manual"
        procedure = c["steps"]
        related = fr
        if c["kind"] == "NFR" and covers != fr.split()[0]:
            procedure = procedure.replace("method of %s " % fr.split()[0], "method of %s " % covers)
            related = covers
        if c["auto"] != "Manual":
            procedure = (procedure + "\nAutomated test: " + c["auto"]) if procedure else "Automated test: " + c["auto"]
        rnd = [("", "", "")] * 3
        if c["status"] != "Pending":
            k = _round(c["date"]) or 1
            rnd = list(rnd)
            rnd[k - 1] = (c["status"], c["date"], c["tester"])
        level = LEVEL[c["level"]]
        rows.append(dict(id=cid, desc=c["desc"], covers=covers, type=typ, wf=wf, level=level, tech=_technique(c, typ),
                         related=related, pre=c["pre"], proc=procedure, data="As stated in the procedure (test accounts and seed data; no real personal data)" if c["level"] != "Unit" else "Fixture data of the test",
                         expected=c["expected"], auto=auto, owner=owner, rounds=rnd, final=c["status"], defect=defects_of(cid), note=note,
                         old_auto=c["auto"]))
    return rows


def defects_of(cid):
    return ", ".join(d[0] for d in O.DEFECTS if cid in d[4])


def commitment():
    """Committed items: (ID, kind, item, workflow, owner)."""
    items = [(f[0], "Feature", f[1] + " – " + f[3], f[4], f[5]) for f in pkv.FEATURES]
    items += [(w[0], "Workflow", w[1], w[0], w[2]) for w in pkv.WF]
    for tid, ent, text, wf in TRANSITIONS:
        items.append((tid, "Transition", "%s: %s" % (ent, text), wf, next(w[2] for w in pkv.WF if w[0] == wf)))
    items += [(n, "NFR", NFR_ITEM[n], "", NFR_OWNER[n]) for n in NFR_ORDER]
    return items


MIN = {"Feature": 7, "Workflow": 1, "Transition": 1, "NFR": 1}


def coverage(rows=None):
    rows = rows or build()
    out = []
    for iid, kind, item, wf, owner in commitment():
        mine = [r for r in rows if r["covers"] == iid and (r["type"].startswith("Feature") if kind == "Feature" else
                                                             r["type"] == {"Workflow": "E2E workflow", "Transition": "State transition", "NFR": "NFR"}[kind])]
        passed = [r for r in mine if r["final"] == "Passed"]
        by = {t: sum(1 for r in mine if r["type"] == t) for t in ("Feature: main path", "Feature: alternative flow", "Feature: data or rule", "Feature: exception or permission")}
        main_passed = any(r["type"] == "Feature: main path" and r["final"] == "Passed" for r in mine)
        out.append(dict(id=iid, kind=kind, item=item, wf=wf, owner=owner, min=MIN[kind], actual=len(mine), passed=len(passed),
                        by=by, covered=len(mine) >= MIN[kind], main_passed=main_passed, cases=[r["id"] for r in mine]))
    return out


if __name__ == "__main__":
    import collections
    rows = build()
    print(len(rows), collections.Counter(r["type"] for r in rows), collections.Counter(r["level"] for r in rows), collections.Counter(r["auto"] for r in rows))
    for c in coverage(rows):
        print(c["id"], c["kind"], c["actual"], "/", c["min"], "passed", c["passed"], c["by"], "covered" if c["covered"] else "NOT", c["cases"])


# ------------------------------------------------------------------ v2.0 additions
# Unit tests that already exist in the EditMode suite and passed in the run of main @ 3a4457a on 26/11/2026
# (EV-22, 753 of 753). They are registered as test cases for the features whose unit-test minimum was not
# reached by the cases of Report 5 v1.10. Nothing was written or run for this register beyond that run.
EV22 = "26/11/2026"
EM_DIR = "src/Testing/Unity/EditMode/"
EXTRA = [
    ("TC-U01", "F02", "Tutorial is required until it is finished or deferred", "FR-06", "Equivalence partitioning",
     "LocalMatch/TutorialTests.cs", "TutorialTests.IntroductionOnlyRequiredUntilFinishedOrExplicitlyDeferred",
     "A new profile needs the introduction; after Skip or completion it is not required again."),
    ("TC-U02", "F02", "A volley in the kitchen is a fault and a shot after the bounce is legal (tutorial rally)", "FR-06, FR-12, BR-13", "Equivalence partitioning",
     "LocalMatch/TutorialTests.cs", "TutorialTests.KitchenVolleyIsFlaggedAndBounceShotIsLegal",
     "A volley from inside the non-volley zone returns Fault.KitchenVolley; the same position after the bounce is not a fault."),
    ("TC-U03", "F02", "Volley practice starts only after the two mandatory bounces", "FR-06, BR-12", "Boundary value",
     "LocalMatch/TutorialTests.cs", "TutorialTests.VolleyPracticeStartsAfterTwoMandatoryBounces",
     "The prepared tutorial rally is live at stroke 3, after the return and the third shot have bounced."),
    ("TC-U04", "F03", "The curriculum has 15 drills covering all 12 skills with valid targets and rewards", "FR-07, FR-08, BR-20", "Equivalence partitioning",
     "Progression/TrainingTests.cs", "TrainingTests.CurriculumCoversFifteenDrillsAndAllTwelveSkills",
     "15 lessons, 12 distinct skills, 0 < required ≤ trials, reward ≥ 150 Tokenpad and valid key masks for every drill; 2 doubles drills."),
    ("TC-U05", "F06", "No tip is produced from missing or earlier rally data", "FR-19, BR-50", "Equivalence partitioning",
     "Progression/QuickCoachingRulesTests.cs", "QuickCoachingRulesTests.MissingAndEarlierRallyDataDoNotProduceTips",
     "Null telemetry, data of an earlier rally and an empty shot record all return no tip."),
    ("TC-U06", "F08", "A custom match cannot start while a position swap is open", "FR-15, BR-30, BR-63", "Decision table",
     "Editor/MultiplayerRoomServiceTests.cs", "MultiplayerRoomServiceTests.CustomStartWaitsForPendingPositionSwap",
     "With a pending swap CanStartCustom is false; after the swap is closed it is true."),
    ("TC-U07", "F11", "Match history keeps the latest 20 matches with their game scores", "FR-24", "Boundary value",
     "Progression/ProgressionTests.cs", "ProgressionTests.HistoryKeepsLatestTwentyAndPerGameScores",
     "After 21 results the history has 20 entries, the newest first, each with its per-game scores."),
    ("TC-U08", "F11", "An expired, wrong-match or disposed replay grant cannot read a replay", "FR-24, BR-40, BR-65", "Equivalence partitioning",
     "Replays/WebReplayTests.cs", "WebReplayTests.ExpiredWrongMatchAndDisposedGrantsCannotRead",
     "An expired grant and a grant for another match are refused (InvalidDataException); a disposed repository refuses to read (ApiException)."),
    ("TC-U09", "F12", "Rank tier boundaries follow the Elo thresholds", "FR-26, BR-27", "Boundary value",
     "Progression/ProgressionTests.cs", "ProgressionTests.RankBoundaries (13 cases)",
     "100 and 499 → Đồng; 500 and 999 → Bạc; 1000 and 1999 → Vàng; 2000 and 3499 → Bạch Kim; 3500 and 4999 → Kim Cương; 5000 and 6999 → Cao Thủ; 7000 → Huyền Thoại."),
    ("TC-U10", "F13", "Results of the same day and duplicates count once for the daily streak", "FR-21, BR-34, BR-35", "Boundary value",
     "Progression/DailyStreakTests.cs", "DailyStreakTests.SameDayAndDuplicateCountOnce",
     "The same result applied twice and a second result 23 hours later on the same Vietnam day leave the streak at 1."),
    ("TC-U11", "F13", "The streak day changes at 07:00 Vietnam time (UTC midnight)", "FR-21, BR-34", "Boundary value",
     "Progression/DailyStreakTests.cs", "DailyStreakTests.UtcMidnightIsVietnamSeven",
     "A result at 23:59 UTC and one on the next UTC day count as two consecutive days."),
]


def extra_rows():
    rows = []
    for tid, f, desc, related, tech, path, test, expected in EXTRA:
        rows.append(dict(id=tid, desc=desc, covers=f, type="Feature: data or rule", wf=pkv.FEATURE[f][4], level="Component", tech=tech,
                         related=related, pre="Unity EditMode test assembly compiled from main @ 3a4457a",
                         proc="Automated test: Unity EditMode – %s (%s%s); run with the Unity CLI" % (test, EM_DIR, path),
                         data="Fixture data of the test", expected=expected, auto="Manual", owner=pkv.FEATURE[f][5],
                         rounds=[("", "", ""), ("", "", ""), ("Passed", EV22, "Nguyễn Gia Huy")], final="Passed", defect="",
                         note="EV-22 (26/11/2026, main @ 3a4457a, 753 of 753 EditMode tests passed). Registered in v2.0 from the existing suite; "
                              "it runs with the Unity CLI, not in CI; no decision table in the Unit Test workbook.", old_auto=test))
    return rows


_build_v1 = build


CONSOLIDATED_CASES = {"TC-F04-R1", "TC-F11-A1", "TC-S03-03"}

CASE_CORRECTIONS = {
    "TC-F04-02": dict(type="Feature: data or rule", tech="Decision table"),
    "TC-F04-03": dict(note="The THOT assertion from TC-F04-R1 is covered by this case. EV-30 also checked that rereading the state does not grant THOT again."),
    "TC-F11-03": dict(
        proc="1. Sign in as player C, who did not take part in a finished match between A and B.\n"
             "2. Send GET /api/Game/replays/{matchId} with C's token.\n"
             "Automated test: IntegrationChecks --check-feature-http, assertion API-F11a.",
        note="EV-30: API-F11a passed. The API returns 404 to avoid revealing another player's match. TC-F11-A1 used the same assertion."),
    "TC-F13-03": dict(desc="A catalogue or achievement reward can be claimed only once"),
    "TC-F14-03": dict(note="The NUnit test also listed under TC-S03-03 supplies a DUPLICATE receipt to the local store twice. "
                          "Use TC-S03-07 to verify the server receipt and reward through HTTP."),
    "TC-F15-02": dict(
        desc="A restricted session cannot use an endpoint outside the appeals scope", level="Component",
        tech="Decision table", related="FR-02, BR-04",
        pre="Middleware test with an authenticated restricted session carrying an Admin role claim.",
        proc="1. Invoke the scope middleware with the restricted session on an endpoint without AllowRestrictedSession.\n"
             "2. Verify the endpoint delegate was not reached.\n"
             "Automated test: IntegrationChecks --check-moderation, assertion 'scope middleware blocks all unmarked endpoints even with an admin role claim'.",
        expected="HTTP 403. The endpoint delegate is not executed.", old_auto="IntegrationChecks --check-moderation", pr9=False,
        note="The moderation assertion passed in EV-30. TC-F15-A1 retains the separate HTTP check for a normal Player token on the admin endpoint."),
    "TC-S03-01": dict(note="EV-31 covers local Unity scoring and repeat-practice rewards. TC-S03-07 covers the HTTP transition and retry."),
    "TC-S03-02": dict(note="Local Unity evidence for a failed attempt. TC-S03-08 covers the HTTP transition and the server balance."),
}

SYSTEM_REVIEW_CASES = [
    ("TC-F02-E1", "F02", "Feature: alternative flow", "FR-12, BR-13",
     "An illegal volley in the kitchen loses the rally",
     "A game build with a signed-in player in a singles practice match. Record the match score before the rally.",
     "1. With the player inside the non-volley zone, hit the incoming ball before it bounces.\n"
     "2. Observe the fault call and check whose turn it is to serve next.",
     "The UI identifies the kitchen fault against the player. The rally ends and the next serve follows side-out scoring."),
    ("TC-F04-E1", "F04", "Feature: main path", "FR-20, FR-23, BR-37",
     "Complete the THOT milestone and equip the awarded paddle",
     "A signed-in player with nine distinct passed lessons, one unlocked unpassed lesson and no THOT paddle.",
     "1. Pass the unlocked lesson from the game client.\n2. Open the owned paddle list, select THOT and press TRANG BỊ.\n"
     "3. Return to the menu and enter a practice match.",
     "THOT appears once in the owned list. The client shows it as the only equipped paddle and uses it in the match."),
    ("TC-F04-E2", "F04", "Feature: alternative flow", "FR-20, BR-37",
     "Repeating a passed lesson at nine distinct passes does not unlock THOT",
     "A signed-in player with nine distinct passed lessons and no THOT paddle.",
     "1. Pass one of the nine lessons again from the game client.\n2. Reopen training progress and the owned paddle list.",
     "The number of distinct passed lessons stays at nine. THOT is not added and the equipped paddle stays unchanged."),
    ("TC-F05-E1", "F05", "Feature: alternative flow", "FR-13, BR-58",
     "A non-member cannot start an adaptive bot match and can still play the fixed bot",
     "A signed-in player with no active membership.",
     "1. Open the bot setup screen and attempt to select the adaptive mode.\n2. Select a fixed difficulty and start a practice match.",
     "The adaptive option is locked and no adaptive match starts. The fixed-difficulty match can start."),
    ("TC-F11-E1", "F11", "Feature: alternative flow", "FR-24",
     "A match without a replay still shows its result in history",
     "A signed-in participant with a finished test match that has a saved score and no playable replay.",
     "1. Open match history and select the finished match.\n2. Read the saved result and inspect the replay control.",
     "The saved result and score are visible. The replay cannot be opened and the history screen stays usable."),
    ("TC-F12-E1", "F12", "Feature: alternative flow", "FR-25, BR-38",
     "Blocking a friend removes the friendship and unblocking does not restore it",
     "Two signed-in accounts that are friends. Keep both clients open.",
     "1. From A's social UI, block B and reload the friend lists on both clients.\n2. Unblock B from A's blocked list and reload both friend lists.",
     "B is listed as blocked after step 1 and the friendship disappears on both clients. Unblocking clears the block without restoring the friendship."),
    ("TC-F13-E1", "F13", "Feature: alternative flow", "FR-21, BR-35",
     "Reopening a claimed daily mission does not allow a second reward",
     "A signed-in player with a completed, unclaimed daily mission. Record the starting balance and the listed reward.",
     "1. Open NHIỆM VỤ and claim that mission.\n2. Reopen the mission screen and check the claim control and the balance.",
     "The balance increases by the mission reward once. The same mission is shown as claimed and cannot add another reward."),
    ("TC-F14-E1", "F14", "Feature: alternative flow", "FR-09, BR-21",
     "The game retries a committed offline attempt when its first response is lost",
     "A cached test account and one unpassed drill. On the test stack, capture the first sync response after the server commits and withhold it from the client.",
     "1. Finish the drill offline and reconnect.\n2. Withhold the first sync response and let the same client retry the same attempt.\n"
     "3. Open training progress and read the balance after the retry.",
     "The retry returns DUPLICATE for the same attempt and clears it from the queue. The first-pass reward and result are displayed once."),
]

API_REVIEW_CASES = [
    ("TC-S03-07", "TR-04", "FR-08, FR-09, BR-20, BR-21", "A passing online attempt is completed by sync and its retry is deduplicated",
     "An authenticated player with an unlocked, unpassed drill and a known reward. Use a disposable database.",
     "1. Start the drill via POST /api/Game/training/start and capture the active attempt ID.\n"
     "2. Submit passing measurements for that ID through POST /api/Game/training/sync.\n3. Resend the identical sync request.",
     "The first response is APPLIED with the passing stars. The attempt is completed and the reward is applied once. The retry returns DUPLICATE with unchanged stars, balance and XP.",
     "The HTTP assertion verifies the recorded completion, stars and reward, plus the duplicate receipt after retry."),
    ("TC-S03-08", "TR-05", "FR-08, BR-20", "Completing a failed drill records the attempt without granting currency",
     "An authenticated player with an unlocked drill and a known starting balance. Use valid measurements below the pass threshold.",
     "1. Start the drill via POST /api/Game/training/start.\n2. Complete the active attempt via POST /api/Game/training/complete with the below-threshold measurements.\n"
     "3. Read the completed attempt and the player balance.",
     "The attempt is completed as failed, with the result recorded and no currency granted.",
     "The HTTP assertion verifies the stored failed attempt and unchanged balance. TC-S03-02 covers the local Unity behavior."),
    ("TC-S08-05", "TR-06", "FR-14", "A fresh ranked match offer enters PREPARING",
     "Two authenticated member accounts with compatible Elo and a ready dedicated worker on a disposable stack.",
     "1. Start compatible searches and poll until both accounts receive the same ranked roster.\n"
     "2. Submit the matched roster to POST /api/Game/match/online/offer before anyone accepts.",
     "The API returns a shared match in PREPARING with a ready-check deadline and allAccepted false. Neither player has started playing.",
     "The HTTP assertion checks the ready deadline and stored PREPARING status for a ranked offer between two member accounts."),
    ("TC-S08-06", "TR-07", "FR-14, FR-16", "A ranked offer starts only after both humans accept",
     "A PREPARING ranked 1v1 offer with a ready dedicated worker and two authenticated members.",
     "1. A accepts via POST /api/Game/match/online/prepare. Try POST /api/Game/match/online/start using the host token before B accepts.\n"
     "2. B accepts and the host repeats the start operation.",
     "The first start does not move the match to PLAYING. After both accept and the host starts, the match reaches PLAYING with the same match ID.",
     "The HTTP assertion checks both the 409 response for early start and the stored PLAYING status after both accept."),
    ("TC-S08-07", "TR-08", "FR-14", "A declined, expired or failed-start offer cannot enter PLAYING",
     "Dedicated ranked 1v1 offer with two authenticated members. Use a separate PREPARING offer for each variant.",
     "1. A accepts. For the first offer, B calls POST /api/Game/ranked/cancel.\n"
     "2. For a fresh offer, leave B unaccepted until the ready deadline and poll the search.\n"
     "3. For a fresh offer, release the assigned worker lease before the match starts and poll the search.\n"
     "4. Attempt POST /api/Game/match/online/start on each affected match ID and inspect the stored match status.",
     "The stored status is CANCELLED for each variant and the match cannot enter PLAYING. No completed result or Elo change is recorded.",
     "The HTTP assertions check rejection and the stored CANCELLED status for all three variants. TC-S06-03 and DS-03b cover related client behavior."),
]


LOCAL_AUTOMATED_RETESTS = {
    "TC-S01-03": ("moderation", "Ban a fixture account, sign in for appeals, submit an appeal and have an admin accept it.",
                  "The stored account is ACTIVE, the retained ban has a revocation reason and a new sign-in grants game access."),
    "TC-S06-01": ("feature-http", "Start ranked searches over HTTP with two authenticated fixture players in one region and poll both searches.",
                  "The first search starts in SEARCHING and both polls return MATCHED with the same roster containing both users."),
    "TC-S07-02": ("online-multiplayer", "Start a player-hosted singles match. Refresh one player's heartbeat before the reconnect window expires, then advance past the window.",
                  "The match is FINISHED, the disconnected player forfeits and the opponent receives one win, including after a repeated heartbeat."),
    "TC-S10-03": ("content", "Edit a published drill, then request publication with the version from before the edit.",
                  "Publish returns an HTTP 409 error from the service. The latest draft and prior published drill remain intact."),
    "TC-S11-01": ("moderation", "Start admin review of a pending report in the moderation service.",
                  "The report is stored as CHECKING with the admin and review reason. No sanction exists for the report."),
    "TC-S11-02": ("moderation", "Accept a report already in CHECKING and request a sanction while the match is active.",
                  "The ACCEPTED decision, linked sanction and dedicated stop operation are all stored."),
    "TC-S14-01": ("online-social", "Send a friend request, then concurrently accept the same request twice as the recipient.",
                  "The request is ACCEPTED and both friend lists show one friendship."),
    "TC-S14-02": ("online-social", "Send a fresh friend request and decline it as the recipient.",
                  "The request is DECLINED and disappears from both friend lists."),
    "TC-F20-04": ("membership", "POST an empty application/json body and an unsigned JSON object to /api/payments/payos/webhook.",
                  "The empty body gets 400 and the unsigned object gets 403. Orders and currency credits are unchanged and the merchant adapter receives no lookup."),
    "TC-F15-01": ("admin-browser", "Sign in as an admin, open the users page and search for a fixture player by email.",
                  "The dashboard opens. The matching row shows the player's role, active status, Elo and play time."),
    "TC-F15-03": ("admin-browser", "Start a ranked search for a fixture player. In the Admin Web, select only the ranking group and preview the reset. Cancel the search, preview again and confirm.",
                  "The first preview blocks confirmation. The second permits the reset. Elo and the ranked streak reset, learning progress remains and one audit entry records the ranking group."),
    "TC-F15-E1": ("admin-browser", "Sign in to the Admin Web with valid player credentials and attempt to open the users page.",
                  "The sign-in screen shows the administrator-role message and redirects access to the users page back to sign-in."),
    "TC-F16-03": ("admin-browser", "Open the same lesson in two admin sessions. Save in the first, then try saving and publishing from the stale second session.",
                  "Both stale operations receive 409 and show the reload message. After reloading, the description saved in the first session is present."),
    "TC-F18-02": ("admin-browser", "Enter 01/01/2025 and 11/11/2026 in the analytics date fields.",
                  "The report request gets 400 and shows the 366-day limit below the dates. The invalid report is absent."),
    "TC-F18-03": ("admin-browser", "Sign in to the Admin Web and compare the dashboard cards with the live summary response.",
                  "The values for total users, daily active users, matches, play time and pending reports are visible and match the API."),
}


def reviewed_cases(rows):
    active = [r for r in rows if r["id"] not in CONSOLIDATED_CASES]
    for row in active:
        prior_note = row["note"]
        row.update(CASE_CORRECTIONS.get(row["id"], {}))
        if row["id"] in {"TC-F04-03", "TC-F14-03", "TC-S03-01", "TC-S03-02"} and prior_note:
            row["note"] = row["note"] + " Earlier evidence: " + prior_note
        if row["id"] in LOCAL_AUTOMATED_RETESTS:
            group, procedure, expected = LOCAL_AUTOMATED_RETESTS[row["id"]]
            runner = "IntegrationChecks --check-" + group
            evidence = "EV-38" if group == "admin-browser" else "EV-37"
            stack = "Chromium and the isolated API, PostgreSQL and Redis stack" if group == "admin-browser" else "Isolated PostgreSQL and Redis test stack"
            row.update(pre=stack, data="Disposable test fixtures.",
                       proc=procedure + "\nAutomated test: " + runner + ", assertion " + row["id"] + ".",
                       expected=expected, auto="Auto", old_auto=runner, pr9=True,
                       note=prior_note + f" {evidence} passed on the isolated local test stack (06/12/2026).")
            if group != "admin-browser" and not row["rounds"][2][0]:
                row["rounds"][2] = ("Passed", "06/12/2026", "Local test stack")

    for cid, feature, kind, related, desc, pre, proc, expected in SYSTEM_REVIEW_CASES:
        wf, owner = pkv.FEATURE[feature][4:6]
        active.append(dict(id=cid, desc=desc, covers=feature, type=kind, wf=wf, level="System", tech="Use case testing",
                           related=related, pre=pre, proc=proc, data="Test account and fixtures described in the preconditions.",
                           expected=expected, auto="Manual", owner=owner, rounds=[("", "", "")] * 3, final="Pending",
                           defect="", note="Pending on the next release candidate.", old_auto="Manual"))

    for cid, transition, related, desc, pre, proc, expected, note in API_REVIEW_CASES:
        wf = next(t[3] for t in TRANSITIONS if t[0] == transition)
        owner = next(w[2] for w in pkv.WF if w[0] == wf)
        active.append(dict(id=cid, desc=desc, covers=transition, type="State transition", wf=wf, level="Integration",
                           tech="State transition", related=related, pre=pre,
                           proc=proc + "\nAutomated test: IntegrationChecks --check-feature-http, assertion " + cid + ".",
                           data="Disposable API test fixtures.", expected=expected, auto="Auto", owner=owner,
                           rounds=[("", "", ""), ("", "", ""), ("Passed", "05/12/2026", "Local test stack")], final="Passed",
                           defect="", note="EV-36 passed locally on the isolated PostgreSQL and Redis stack. " + note,
                           old_auto="IntegrationChecks --check-feature-http", pr9=True))
    return active


def build():  # noqa: F811
    import retest  # v2.1: results of the retest of 01/12/2026 and the new cases
    return reviewed_cases(retest.apply(_build_v1() + extra_rows()))
