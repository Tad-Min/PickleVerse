"""Report 5 – Software Test Documentation (SEP490 v2). Figures come from the Test Cases and Unit Test workbooks
(tc.py, gen_xlsx.py) and the evidence of Report 5 v1.10; nothing is estimated."""
import collections
import os
import re
import xml.etree.ElementTree as ET

from openpyxl import load_workbook

import gen_xlsx
import old3
import pkv
import r3
import retest
import r3_data as D
import tc
from v2lib import V2_DIR

TITLE = "Report 5 – Software Test Documentation"
TEMPLATE = "SEP490_Report5_Test_Documentation_v2.docx"
OUT = "SEP490_Report5_Test_Documentation.docx"
H1 = "II. Testing Documentation"
O = pkv.OLD5

V2_ROW = ("01/12/2026", "M", "Nguyễn Gia Huy",
          "v2.0 – Moved to the SEP490 v2 template (ISO/IEC 29110-5-1-2:2025) with the workbooks SEP490_Report5_Test_Cases.xlsx and "
          "SEP490_Report5_Unit_Test.xlsx v2.0: environment and test data; 165 registered cases (152 counted against the 116 committed in "
          "BM04), each with covers, type, level, technique and owner; 11 component cases registered from the EditMode run EV-22 "
          "(main @ 3a4457a, 753 of 753 passed); test report against the thresholds; defects by severity; NFR results; demo scenarios; "
          "coverage of BR, transitions and FR. No result was changed.")


def v21_row():
    upd, api, tr, reg, e2e = retest._counts()
    return ("01/12/2026", "M", "Nguyễn Gia Huy",
            "v2.1 – Retest of 01/12/2026 on main @ %s (the commits of 29–30/11/2026) and on pull request #9: EditMode, AI-service, admin-web and "
            "CI runs (EV-23 – EV-25), load tests (EV-26, EV-27), AI timing (EV-28), privacy review (EV-29), new CI checks and the EditMode suite in CI "
            "(EV-30, EV-31), an end-to-end run on staging (EV-32) and the availability probe (EV-33, running). New results of %d earlier cases; %d API "
            "exception and permission cases, %d transition cases, %d cases registered from existing checks and %d end-to-end cases added; D-34 closed; "
            "NFR-02 and NFR-03 measured and failed; TC-F11-03 expected result corrected to HTTP 404." % (retest.BASE, upd, api, tr, reg, e2e))


def changes():
    return pkv.old_changes("gen_r5") + [V2_ROW, v21_row(), ("02/12/2026", "M", "Nguyễn Gia Huy", "v2.2 – Committee review: the automated share is stated with and without pull request #9 (63.0% / 16.7%); the pass rate is marked as combining several builds."), ("02/12/2026", "M", "Nguyễn Gia Huy", "v2.3 – Second committee review: defect D-51 (Play button without a readable label) found on the release candidate of 02/12/2026."), ("02/12/2026", "M", "Nguyễn Gia Huy", "v2.4 – TC-F20-03 (membership bought through PayOS with real money) passed: payment run by the account owner on staging, PayOS page and return page captured (evidence/payos, 02/12/2026); the NFR cases refer to the NFR IDs of Report 3 v2 (TC-N03 to NFR-02); run EV-35 repeats the NFR-02 measurement over 10 online matches (RTT p95 180 ms, all relayed: TC-N02 stays Failed). D-50, D-51 and the CI of main stay open: GitHub had no commit after main @ 95add70 and no CI run after run 129 when this version was issued."), ("03/12/2026", "M", "Nguyễn Gia Huy", "v2.5 – D-51 fixed in 19dbdb1 (02/12/2026, CI run 130) and waiting for a retest on a new Windows build; CI of main green again (runs 130 – 131); workflow cases named with WF-01 – WF-04; D-50 stays open (no change of the sign-in after 95add70); uptime probes counted up to 03/12/2026.")]


def _stats():
    wb = load_workbook(gen_xlsx.TC_OUT, data_only=True)
    st = wb["Test Statistics"]
    thr = []
    for r in range(7, 18):
        thr.append([st.cell(r, c).value for c in (2, 3, 4, 5)])
    lvl = []
    for r in range(35, 40):
        lvl.append([st.cell(r, c).value for c in range(2, 10)])
    return thr, lvl, wb["Commitment"]


def _fmt(v):
    if isinstance(v, float):
        return "%.1f%%" % (v * 100) if v <= 1 else "%g" % v
    return "" if v is None else str(v)


def write(r, h1=H1):
    rows = tc.build()
    counted_ids = {i[0] for i in tc.commitment()}
    thr, lvl, com = _stats()

    r.h1(h1)
    # ================================================================== 1
    r.h2("1. Test Environment & Test Data")
    r.kv([
        ("Environment", "Staging host tad-min.io.vn (Ubuntu 24.04, Docker Engine and Docker Compose, Caddy with HTTPS): Web API, AI service, dedicated game-server container(s), PostgreSQL 16, Redis 7.4, S3-compatible storage and admin web; API and admin web on https://tad-min.io.vn since 13/11/2026. Game client: Windows builds of the named commits on a Windows 11 Home PC with keyboard and mouse, several player windows driven on one PC (at most two at a time: four clients ran out of memory on 01/12/2026); Unity Editor 6000.6.2f1 until 26/11 and 6000.6.4f1 from 01/12/2026 (EV-23, CI). Admin web: latest Chrome and Edge. No Android phone has been used yet."),
        ("Tools and versions", "Unity Test Framework 1.8.0 (NUnit, EditMode) through the Unity CLI 1.0.0-beta.17 with the Pipeline package 0.9.0-exp.1; IntegrationChecks console harness (in-house; 16 check groups in CI on 25/11/2026, 19 on pull request #9 on 01/12/2026, including an HTTP harness that hosts the real request pipeline of the Web API); game-ci/unity-builder 5.0.1 running the EditMode suite in CI (EV-31); pytest 8.x with httpx for the AI service; Swagger UI (Swashbuckle 10.3.1); k6 v2.4.0 (EV-26, EV-27); the client option -pkvNetworkDiagnostics, which logs the Photon Fusion round-trip time and frame rate every 5 s (EV-32); Unity Profiler (planned); GitHub Actions (hosted runner ubuntu-24.04); Microsoft Excel for the workbooks; a PowerShell script with Win32 calls to drive and capture several player windows (EV-13, EV-15, EV-32)."),
        ("Test levels and types applied (who, when)", "Component (unit): rule, scoring, Elo, input, economy, offline-store and protocol classes, by each module owner, run with the Unity CLI before each merge (Nguyễn Gia Huy ran EV-01 to EV-23) and, on pull request #9, in CI (EV-31). Integration (API): IntegrationChecks on a disposable PostgreSQL and Redis in every CI run that changes the backend, Unity scripts or AI service (Nguyễn Văn Thành Đạt); since pull request #9 also over HTTP through the real request pipeline (EV-30). System: use-case tests through the game and the admin web on staging in Rounds 1–3 (09–13/11, 16–18/11, 25/11–01/12/2026), led by Trần Nguyễn Hiếu Thuận with the feature owners; the end-to-end run of 01/12/2026 (EV-32) by Nguyễn Gia Huy. Acceptance: the four workflow cases TC-W01 – TC-W04 and the demo scenarios DS-01a – DS-04b, owned by the workflow owners; the session with the supervisor is planned for 07–11/12/2026. Types: functional, rules and physics, UI, API contract, security, performance, network resilience, compatibility, AI quality, regression."),
        ("Command to run all tests", "There is no single command yet; on pull request #9 the GitHub Actions workflow runs all automated suites (IntegrationChecks, FastAPI tests, admin web checks and the Unity EditMode suite). Unity: `./src/Testing/Sync-UnityTests.ps1`, then `unity test \"<path>/My project\" --mode EditMode`. API and database: `./scripts/Invoke-FunctionalChecks.ps1 -Build -Check <groups>` (the CI validate job runs the IntegrationChecks groups of .github/workflows/dockerhub.yml). AI service: `python -m pytest -q` in src/AiService. Admin web: `npm run type-check` in src/Frontend."),
        ("Test data / seed", "src/Database.sql creates the schema and the seed data in one transaction: roles, currencies, 15 lessons with their drills, 12 techniques, 4 paddles, 17 missions, 10 achievements and 10 ranked bot accounts. IntegrationChecks create a disposable database from the same file and seed their own fixtures. System tests use the team's test accounts, signed in by their owners (the tester never typed a password); since 22/11/2026 online cases need member accounts. No real personal data is used in the test data; e-mail addresses of test accounts are not printed in the reports."),
        ("Reset procedure", "Disposable databases are dropped after each IntegrationChecks group. On staging, data created by a test is removed or restored afterwards where the system allows it (posts, friendships, lesson text, names, sanctions); audit records, match histories and messages are kept. The development database may be dropped and recreated from src/Database.sql (AGENTS.md); the staging deployment takes a pg_dump before each release."),
        ("Not tested and why", "iOS (no build, Report 1 LI-06); Android devices (no reference phone yet; the APKs use protocol 18 while the servers use 22); refunds (none in version 1.0, LI-14); real payments beyond one payment by an account owner (PayOS runs against its production address); load beyond the containers started on staging (LI-07); Photon Cloud and Gmail themselves (tested through their integration points); accuracy of the tier model (no expert-labelled real data yet, NFR-04); the private 2v2 room with four accounts (four clients do not fit on one PC; DS-03a); Windows 10 (NFR-07); the signed-in endpoints under load (no load-test account may sign in, NFR-03)."),
    ], caption="Test environment and test data", widths=(4.0, 11.5), headers=("Item", "Description"), size=8.5)

    # ================================================================== 2
    r.h2("2. Test Cases & Test Procedures")
    r.p("Every test case states its level and design technique: boundary value for numeric thresholds, equivalence partitioning for value groups, decision table for combined conditions, state transition for the lifecycles of Report 3 §4.4 and use case testing for user flows. The register is **SEP490_Report5_Test_Cases.xlsx v2.1** (%d test cases with procedure, data, expected result, rounds, defect and evidence); the decision tables of the component tests are in **SEP490_Report5_Unit_Test.xlsx v2.1** (10 functions, 65 unit test cases)." % len(rows))
    nfeat = len(pkv.FEATURES)
    cov = tc.coverage(rows)
    feats = [c for c in cov if c["kind"] == "Feature"]
    four = [c for c in feats if c["by"]["Feature: main path"] >= 1 and c["by"]["Feature: alternative flow"] >= 1
            and c["by"]["Feature: data or rule"] >= 3 and c["by"]["Feature: exception or permission"] >= 2]
    no_alt = [c["id"] for c in feats if c["by"]["Feature: alternative flow"] == 0]
    other = sum(1 for x in rows if x["type"] == "Other")
    upd, napi, ntr, nreg, ne2e = retest._counts()
    r.p("**Counting against the Review 2 commitment.** BM04 committed 116 test cases. The workbook lists %d committed items – %d mandatory features, 4 workflows, %d transitions of the three lifecycles of Report 3 §4.4 and 8 NFRs – whose minimum is %s test cases (7 per feature, 1 per workflow, transition and NFR); %s test cases are counted. %d cases of extension features (social feed, messages, membership, expert review) are listed with type Other and are not counted. All %d features now have at least 7 test cases. A feature has the full mix only with 1 main path, 1 alternative or exception flow, 3 data or rule tests and 2 API exception or permission tests: %d features have it; %s have no alternative-flow test case through the user interface (Table %d). In v2.1 the %d API exception and permission cases TC-F01-A1 – TC-F18-A2 were written and run over HTTP (EV-30), %d transition cases closed the transitions without a test, and %d cases were registered from checks that already existed and passed in EV-30, as the eleven component cases TC-U01 – TC-U11 had been registered from EV-22 in v2.0." % (
        len(counted_ids), nfeat, len(tc.TRANSITIONS), _fmt(com["D4"].value), _fmt(com["D6"].value), other, sum(1 for c in feats if c["covered"]), len(four),
        ", ".join(no_alt) or "none", r.next_table() + 1, napi, ntr, nreg))
    r.p("Table %d gives in full the counted test cases – the cases of the core workflows, of every business rule they exercise and of every transition – with the same TC IDs as the workbook; the procedure, test data and rounds of each case are in the workbook." % r.next_table())
    trows = []
    for x in rows:
        if x["covers"] not in counted_ids:
            continue
        trows.append([x["id"], x["desc"], x["level"], x["tech"], "%s; %s" % (x["covers"], x["related"]), "Fixture data of the test" if x["level"] == "Component" else "Test accounts and seed data (see workbook)",
                      x["expected"], x["auto"]])
    trows.sort(key=lambda t: (t[4].split(";")[0], t[0]))
    r.table(["TC ID", "Objective", "Level", "Technique", "Covers (F / WF / TR / NFR), FR / BR", "Test data", "Expected result", "Auto / Manual"],
            trows, widths=[1.5, 3.0, 1.5, 1.5, 2.0, 1.6, 3.4, 1.0], size=6.5, caption="Counted test cases")
    r.p("Coverage of the committed items (sheet Commitment, minimum per item and actual count by type) is given in Table %d." % r.next_table())
    crow = []
    for rr in range(12, 12 + len(counted_ids)):
        v = [com.cell(rr, c).value for c in (1, 6, 7, 8, 9, 10, 11, 12, 13)]
        crow.append([_fmt(x) if x is not None else "–" for x in v])
    r.table(["Item", "Min", "Actual", "Passed", "Main path", "Alt. flow", "Data / rule", "Exception / permission", "Covered"], crow,
            widths=[1.6, 1.1, 1.3, 1.3, 1.6, 1.6, 1.6, 2.4, 1.6], size=7.5, caption="Committed items and their test cases")

    # ================================================================== 3
    r.h2("3. Test Report")
    r.p("The figures below are copied from the sheet Test Statistics of SEP490_Report5_Test_Cases.xlsx v2.2 (calculated on %s). They come from the runs of the sheet Test Runs: the manual rounds 1–3 (09–13/11, 16–18/11 and 25/11–01/12/2026) on staging and the Windows builds named in the evidence, the CI runs EV-08, EV-11, EV-19, EV-25, EV-30 and EV-31, and the EditMode runs EV-01 to EV-23. The latest runs are **EV-23** (EditMode, main @ %s) and **EV-30 / EV-31** (CI of pull request #9, based on main @ %s) of 01/12/2026. Results dated 01/12/2026 are on main @ %s; the earlier results are on the baseline of Report 1 §1 or the builds named in the evidence." % (gen_xlsx.ISSUE, retest.BASE, retest.BASE, retest.BASE))
    r.table(["Criterion", "Threshold", "Actual", "Met"], [[a, _fmt(b), ("%.1f%%" % (c * 100)) if isinstance(b, float) and b <= 1 and isinstance(c, (int, float)) else _fmt(c), d] for a, b, c, d in thr], widths=[8.0, 2.2, 2.6, 2.7], size=8.5,
            caption="Eligibility thresholds (Defense 1.1)")
    r.p("The row Automated in CI counts the cases that run in CI with the jobs of pull request #9 (open on 01/12/2026); in the CI of main alone the share is %.1f%%, so this threshold is met only when the pull request is merged. The pass rate combines results on several builds (the baseline 3a4457a, the fix builds named in the evidence and main @ %s); a full regression run on one release candidate is planned for milestone M08." % (retest.automation(rows)[1] * 100, retest.BASE))
    r.table(["Level", "Total", "Passed", "Failed", "Skipped", "Notes"], [
        ["Component", _fmt(lvl[0][2]), _fmt(lvl[0][3]), _fmt(lvl[0][4]), _fmt((lvl[0][5] or 0) + (lvl[0][6] or 0)), "Minimum %s; EditMode tests run with the Unity CLI (EV-23) and, on pull request #9, in CI (EV-31)" % _fmt(lvl[0][1])],
        ["Integration", _fmt(lvl[1][2]), _fmt(lvl[1][3]), _fmt(lvl[1][4]), _fmt((lvl[1][5] or 0) + (lvl[1][6] or 0)), "Minimum %s; %s run in CI (IntegrationChecks)" % (_fmt(lvl[1][1]), _fmt(lvl[1][7]))],
        ["System", _fmt(lvl[2][2]), _fmt(lvl[2][3]), _fmt(lvl[2][4]), _fmt((lvl[2][5] or 0) + (lvl[2][6] or 0)), "Minimum %s; failed: %s" % (_fmt(lvl[2][1]), ", ".join("%s (%s)" % (x["id"], x["covers"]) for x in rows if x["level"] == "System" and x["final"] == "Failed") or "none")],
        ["Acceptance", _fmt(lvl[3][2]), _fmt(lvl[3][3]), _fmt(lvl[3][4]), _fmt((lvl[3][5] or 0) + (lvl[3][6] or 0)), "Pending: " + (", ".join(x["id"] for x in rows if x["level"] == "Acceptance" and x["final"] == "Pending") or "none")],
        ["UAT demo scenarios", _fmt(lvl[4][2]), _fmt(lvl[4][3]), _fmt(lvl[4][4]), _fmt(lvl[4][5]), "Not counted as test cases (§6)"],
    ], widths=[2.6, 1.4, 1.4, 1.4, 1.6, 7.1], size=8.5, caption="Results by test level (Skipped = Pending + N/A)")
    xml = ET.parse(os.path.join(V2_DIR, "evidence", "editmode_20261201_2d3c2b9.xml")).getroot()
    asm = [(s.get("name").replace(".dll", ""), int(s.get("testcasecount")), int(s.get("passed")), int(s.get("failed")))
           for s in xml.iter("test-suite") if s.get("type") == "Assembly"]
    r.p("**Automated suites.** The Unity EditMode suite passed in full in every recorded run: 515 tests (EV-01), 516 (EV-06), 522 (EV-12), 730 (EV-18), 753 (EV-22, main @ %s) and %d on main @ %s with Unity 6000.6.4f1 (EV-23, 01/12/2026), by assembly in Table %d; in CI the new job of pull request #9 ran 753 of them and all passed (EV-31); the three tests it does not run are the two WindowsReplayBridgeTests, compiled only for the Windows editor, and one asynchronous WebReplayTests test that the synchronous runner leaves out (evidence/ci_unity_editmode_bc6bc5c.txt). The ten decision tables of the Unit Test workbook (65 cases: 23 normal, 16 abnormal, 26 boundary) all passed. In CI, the seven pushes to main after the baseline (runs 108–114, EV-25) succeeded, and pull request #9 ran 19 IntegrationChecks groups with 871 assertions (EV-30) – among them the new groups lifecycles and feature-http – and then 22 groups with 964 assertions (EV-34), adding the groups password-recovery, membership and replay-launch that were not in the pipeline (D-49, fixed on the pull request); all passed on disposable PostgreSQL 16 and Redis 7.4 databases, and a group stops at its first failed assertion. Code coverage has not been measured." % (pkv.HEAD, sum(a[1] for a in asm), retest.BASE, r.next_table()))
    r.table(["Test assembly", "Tests", "Passed", "Failed"], [[a, str(b), str(c), str(d)] for a, b, c, d in sorted(asm)] +
            [["**Total**", "**%d**" % sum(a[1] for a in asm), "**%d**" % sum(a[2] for a in asm), "**%d**" % sum(a[3] for a in asm)]],
            widths=[8.0, 2.4, 2.4, 2.4], size=8.5, sub_rows=(len(asm),), caption="Unity EditMode results by assembly (EV-23)")
    main_ok = sum(1 for c in feats if c["main_passed"])
    demo_ok = sum(1 for d in pkv.DEMO if gen_xlsx.demo_result(d[0])[0] == "Passed")
    pend = sum(1 for x in rows if x["covers"] in counted_ids and x["final"] == "Pending")
    pend_nfr = sum(1 for x in rows if x["type"] == "NFR" and x["final"] == "Pending")
    sev_open = collections.Counter(pkv.SEVERITY[d[3]] for d in O.DEFECTS if O.defect_open(d[0]))
    fr_ok = {fr for x in rows if x["final"] == "Passed" for fr in re.findall(r"(?<![A-Z])FR-\d\d", x["related"])}
    fr_missing = [c for c in sorted(D.FR_REQ) if c not in fr_ok]
    r.p("**Conclusion against the quality objectives of Report 2.** QO-01 (≥ 90%% of the counted cases passed): the overall pass rate of the applicable cases is %s; %d counted cases are still pending (%d of them NFR measurements). QO-02: the main-path test passes for %d of the 18 mandatory features and %d of the 8 demo scenarios pass on staging. QO-03 (≥ 50%% automated in CI): %s with the CI jobs of pull request #9, but only %.1f%% in the CI of main until that pull request is merged (the EditMode job and the groups lifecycles, feature-http, online-social, shared-replays, password-recovery, membership and replay-launch run only there). QO-04: %d open Critical and %d open Major defects (course threshold: 0 Critical, ≤ 3 Major; stricter target 0 Major). QO-05: %d of %d functional requirements have a passed case%s. QO-06: all EditMode tests pass; the 100%% method coverage was not measured. QO-07 and QO-08 are tracked in Report 2." % (
        _fmt(thr[7][2]), pend, pend_nfr, main_ok, demo_ok, _fmt(thr[8][2]), retest.automation(rows)[1] * 100, sev_open.get("Critical", 0), sev_open.get("Major", 0),
        len(D.FR_REQ) - len(fr_missing), len(D.FR_REQ), (" (%s has none)" % ", ".join(fr_missing)) if fr_missing else ""))

    # ================================================================== 4
    r.h2("4. Defect Summary")
    r.p("Severities are those of the SEP490 template: **Critical** – a show-stopper, a user cannot complete a use case; **Major** – an obvious coding-logic defect (High in the Review 2 commitment and in Report 5 v1.x); **Minor** (Medium); **Cosmetic** (Low). The defect register is the sheet Defects of the tracking workbook (Doc/Project_report/Report/PickleVerse_Project_Tracking.xlsx); defects D-01 to D-49 were found in Round 1, the checks of 11–17/11/2026 and the end-to-end runs of 17–18/11 and 25/11/2026. The retest of 01/12/2026 found D-50 (TC-F15-E1) and closed D-34 (EV-32, EV-30); the release candidate of 02/12/2026 showed D-51. The tracking workbook keeps its state of 25/11/2026 (49 defects); the state below is the current one.")
    sev = collections.OrderedDict((k, [0, 0, 0]) for k in ("Critical", "Major", "Minor", "Cosmetic"))
    for d in O.DEFECTS:
        s = pkv.SEVERITY[d[3]]
        st = O.defect_status(d[0])
        sev[s][0] += 1
        if st in ("Closed", "Fixed"):
            sev[s][1] += 1
        if O.defect_open(d[0]):
            sev[s][2] += 1
    r.table(["Severity", "Found", "Fixed", "Open"], [[k, str(a), str(b), str(c)] for k, (a, b, c) in sev.items()] +
            [["**Total**", "**%d**" % sum(v[0] for v in sev.values()), "**%d**" % sum(v[1] for v in sev.values()), "**%d**" % sum(v[2] for v in sev.values())]],
            widths=[4.0, 3.8, 3.8, 3.9], size=9, sub_rows=(4,), caption="Defects by severity")
    closed = [d[0] for d in O.DEFECTS if O.defect_status(d[0]) == "Closed"]
    waiting = [d[0] for d in O.DEFECTS if O.defect_status(d[0]) == "Fixed"]
    r.p("Fixed counts the defects closed after a retest (%d) and those fixed in code that wait for their retest (%s); D-12 was accepted as designed and is neither fixed nor open. The open defects are listed in Table %d with their impact. No decision to accept any of them for the release has been taken yet: they are planned or decided at the planning of Iteration 6." % (len(closed), ", ".join(waiting), r.next_table()))
    impact = {
        "D-13": "Bot balance not validated; the Hard bot may be too easy.", "D-17": "Old credentials readable in the public Git history until they are rotated.",
        "D-22": "Android players cannot share training videos.", "D-32": "A wrong message after an accepted appeal; signing in again works.",
        "D-35": "The replay shows another court.", "D-36": "A misleading analytics figure for administrators.", "D-37": "Coaching figures can mislead the player.",
        "D-38": "Internal account name shown for a bot.", "D-39": "Silhouettes instead of portraits in private rooms.", "D-40": "An invite button for a friend already in the room.",
        "D-41": "A wrong message when a room ready check expires.", "D-42": "A doubles serving label in singles.", "D-43": "A cut footer text in the shop at 960 × 540.",
        "D-44": "An unclear fault message for beginners.", "D-45": "The admin match history lacks players and winner.", "D-46": "Two waiting players can wait up to 30 s longer than needed.",
        "D-47": "An inactive match occupies a game-server container for two hours.", "D-48": "The Dragon Ruby paddle is not on sale on staging.",
        "D-49": "The payment path has no automatic regression test.",
        "D-50": "A player who opens the admin web by mistake is signed out of the game; the unused tokens stay valid until they expire.",
        "D-51": "New players may not recognise the main Play button of the menu.",
    }
    r.table(["ID", "Summary", "Severity", "Impact"], [[d[0], d[1], pkv.SEVERITY[d[3]], impact.get(d[0], "")] for d in O.DEFECTS if O.defect_open(d[0])],
            widths=[1.3, 7.4, 1.6, 5.2], size=7.5, caption="Open defects")

    # ================================================================== 5
    r.h2("5. Non-Functional Test Results")
    nfr_case = collections.defaultdict(list)
    for x in rows:
        if x["type"] == "NFR":
            nfr_case[x["covers"]].append(x)
    out = []
    meas = retest.nfr()
    for n in D.NFR_V2:
        cases = nfr_case.get(n[0], [])
        if n[0] in meas:
            cond, res, status, ev = meas[n[0]]
        else:
            res = ", ".join("%s %s" % (c["id"], c["final"]) for c in cases)
            cond = "Not measured under the stated condition"
            ev = "; ".join(re.sub(r"^Earlier NFR-\d\d \(Report 3 v1.7\)\. ", "", c["note"])[:260] for c in cases)
            status = "Fail" if any(c["final"] == "Failed" for c in cases) else "Not run"
        out.append([n[0], n[3], cond, res, status, ev])
    r.p("Table %d gives the state of each quality requirement of Report 3 §7 after the measurements of 01–02/12/2026. NFR-02 (10 online matches on 02/12/2026) and NFR-03 were measured and failed; NFR-06 still fails on the credentials in the Git history; NFR-08 passes; the availability probe of NFR-05 runs until 15/12/2026; NFR-01, the frame-rate part of NFR-02, NFR-04 and NFR-07 are not measured under the stated condition. Where the condition differs from Report 3, the actual condition is stated and the result is not counted as a pass." % r.next_table())
    r.table(["NFR", "Threshold", "Actual condition", "Result", "Pass / Fail", "Evidence"], out, widths=[1.3, 3.6, 2.2, 2.2, 1.5, 4.7], size=7,
            caption="Non-functional test results")

    # ================================================================== 6
    r.h2("6. Validation Results")
    r.p("There is no real customer. The demo scenarios of BM04 were run by the team members on staging with their own test accounts (signed in by the account owners) and the admin account; no external user took part, and the supervisor has not yet witnessed a run (planned 07–11/12/2026). The scenarios were run again on 01/12/2026 with the Windows build of main @ %s (EV-32). Feedback came from the team's playtest of 10/11/2026 and the end-to-end runs; it led to the defect fixes of 18/11 and 25/11/2026 (Report 2 §3). Table %d gives the result of each scenario." % (retest.BASE, r.next_table()))
    r.table(["Scenario", "Workflow", "Type", "Expected result", "Result on staging", "Evidence"],
            [[s[0], s[1], s[2], s[5], gen_xlsx.demo_result(s[0])[0] + (" (%s)" % gen_xlsx.demo_result(s[0])[1] if gen_xlsx.demo_result(s[0])[1] else ""), gen_xlsx.demo_result(s[0])[2]]
             for s in pkv.DEMO], widths=[1.4, 1.3, 1.5, 3.6, 2.0, 5.7], size=7.5, caption="Demo scenarios")
    sys_rows = [x for x in rows if x["level"] == "System" and x["final"] in ("Passed", "Failed")]
    sys_rate = sum(1 for x in sys_rows if x["final"] == "Passed") / float(len(sys_rows))
    r.p("**Against the objectives of Report 1:** OBJ-01 is not measured (usability test with 10 students pending); OBJ-02 is not met yet – the analysis time was only timed on the team PC (p95 21.9 ms) and the accuracy needs expert-labelled data; OBJ-03 is not met – the round-trip time p95 was 180 ms over ten matches on 02/12/2026, all relayed through Photon (EV-35; the one direct connection of EV-32 had 48–56 ms), and the frame rate was not measured on the reference devices; OBJ-04 is partly shown – exactly-once synchronisation passes in CI and two offline drills were applied once on staging, but the 20-attempt run is pending; OBJ-05 is %s – %d of 8 scenarios pass on staging and %.1f%% of the executed system tests passed. The results are compared again in Report 7 §VIII.1." % (
        "met" if demo_ok == 8 and sys_rate >= 0.9 else "not met yet", demo_ok, sys_rate * 100))

    # ================================================================== 7
    r.h2("7. Coverage & Traceability Matrix")
    frs = old3.frs()
    fr_cases = collections.defaultdict(list)
    for x in rows:
        for fr in re.findall(r"(?<![A-Z])FR-\d\d", x["related"]):
            fr_cases[fr].append(x)
    br_frs = collections.defaultdict(list)
    for code, f in frs.items():
        for b in r3.fr_brs(f):
            br_frs[b].append(code)
    mrows, br_cov, fr_cov, tr_cov = [], 0, 0, 0
    for bid, _, _ in pkv.OLD3.BR:
        fl = sorted(br_frs.get(bid, []))
        cs = sorted({c["id"] for fr in fl for c in fr_cases[fr]})
        passed = sum(1 for fr in fl for c in fr_cases[fr] if c["final"] == "Passed")
        br_cov += 1 if passed else 0
        mrows.append([bid, ", ".join(fl), ", ".join(cs) or "–", "Covered" if passed else "Not covered"])
    for tid, ent, text, wf in tc.TRANSITIONS:
        cs = [x for x in rows if x["covers"] == tid]
        ok = any(c["final"] == "Passed" for c in cs)
        tr_cov += 1 if ok else 0
        mrows.append(["%s %s" % (tid, text), "–", ", ".join(c["id"] for c in cs) or "–", "Covered" if ok else ("Pending" if cs else "No test (gap)")])
    for code in sorted(frs):
        cs = fr_cases.get(code, [])
        ok = any(c["final"] == "Passed" for c in cs)
        if D.FR_REQ[code][1] == "Must":
            fr_cov += 1 if ok else 0
        mrows.append([code + " (%s)" % D.FR_REQ[code][1], code, ", ".join(sorted({c["id"] for c in cs})) or "–", "Covered" if ok else "Not covered"])
    must = sum(1 for v in D.FR_REQ.values() if v[1] == "Must")
    gaps = [tid for tid, _, _, _ in tc.TRANSITIONS if not any(c["final"] == "Passed" for c in rows if c["covers"] == tid)]
    must_missing = [c for c, v in D.FR_REQ.items() if v[1] == "Must" and not any(x["final"] == "Passed" for x in fr_cases.get(c, []))]
    r.p("Table %d completes the matrix of Report 3 §9 and Report 4 §4 with the test cases and their result. A business rule is counted as covered when a passed test case relates to a functional requirement that enforces it (coverage through the requirement, not by condition); a transition when a passed test case covers it; a functional requirement when a passed test case relates to it. Coverage: **%d of %d business rules**, **%d of %d transitions** (%s) and **%d of %d Must functional requirements** (%s)." % (
        r.next_table(), br_cov, len(pkv.OLD3.BR), tr_cov, len(tc.TRANSITIONS),
        ("without a passed case: " + ", ".join(gaps)) if gaps else "the six transitions without a test case in v2.0 are covered since v2.1",
        fr_cov, must, ("no passed case: " + ", ".join(must_missing)) if must_missing else "each has a passed case"))
    r.table(["BR / Transition / FR", "FR", "Test cases", "Result"], mrows, widths=[3.6, 2.4, 7.5, 2.0], size=7, caption="Coverage and traceability matrix")
