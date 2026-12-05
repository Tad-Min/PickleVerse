"""Builds SEP490_Report5_Test_Cases.xlsx and SEP490_Report5_Unit_Test.xlsx on the v2 workbook templates.

All rows come from the test register (tc.py) and the unit-test designs of Report 5 v1.10; nothing is typed
by hand except the committed numbers of BM04 and the counts that the template asks to type.
"""
import copy
import os
import re
import subprocess

from openpyxl import load_workbook
from openpyxl.worksheet.datavalidation import DataValidation

import pkv
import retest
import tc
from v2lib import REPO, TESTING_TEMPLATE_DIR, V2_DIR

ISSUE = "01/12/2026"
O = pkv.OLD5
TC_OUT = os.path.join(V2_DIR, "SEP490_Report5_Test_Cases.xlsx")
UT_OUT = os.path.join(V2_DIR, "SEP490_Report5_Unit_Test.xlsx")
EM_ROOT = os.path.join(REPO, "src", "Testing", "Unity", "EditMode")

BM04_COMMITTED = 116
BM04_WF = {"WF-01": (21, 1, 13), "WF-02": (6, 1, 12), "WF-03": (15, 1, 12), "WF-04": (12, 1, 15)}

RUN_ROWS = [
    ("EV-01", "11/11/2026", "main @ 7f8ee32", "Team PC, Unity CLI", "Unity EditMode suite", 515, 515, 0, 0, "Doc/Project_report/Report/evidence/editmode_results_20261111.json", "Nguyễn Gia Huy"),
    ("EV-06", "11/11/2026", "main @ 5963501", "Team PC, Unity CLI", "Unity EditMode suite", 516, 516, 0, 0, "Doc/Project_report/Report/evidence/editmode_results_20261111_5963501.json", "Nguyễn Gia Huy"),
    ("EV-08", "13/11/2026", "main @ d9200cc", "GitHub Actions run 30 (PostgreSQL 16, Redis 7.4)", "12 IntegrationChecks groups, FastAPI tests, admin web type check, build, publish, deploy", "", "", 0, "", "github.com/Tad-Min/PickleVerse/actions/runs/43385071385; evidence/ci_runs_20261113.json", "GitHub Actions"),
    ("EV-11", "17/11/2026", "main @ 96ff8e9", "GitHub Actions run 52", "15 IntegrationChecks groups, FastAPI tests, admin web type check, build, publish, deploy", "", "", 0, "", "github.com/Tad-Min/PickleVerse/actions/runs/44028526455; evidence/ci_runs_20261117.json", "GitHub Actions"),
    ("EV-12", "16/11/2026", "source of bc53722–1b64424", "Team PC, Unity CLI", "Unity EditMode suite", 522, 522, 0, 0, "evidence/editmode_results_20261116_1b64424.json", "Nguyễn Gia Huy"),
    ("EV-18", "25/11/2026", "main @ adcb4e2 + fixes of D-33 and D-34", "Team PC, Unity CLI", "Unity EditMode suite (12 assemblies)", 730, 730, 0, 0, "evidence/editmode_results_20261125_adcb4e2.json", "Nguyễn Gia Huy"),
    ("EV-19", "25/11/2026", "main @ adcb4e2", "GitHub Actions run 103", "16 IntegrationChecks groups, dedicated-server build, publish, deploy (FastAPI and admin web checks skipped: unchanged)", "", "", 0, "", "github.com/Tad-Min/PickleVerse/actions/runs/45550426329; evidence/ci_runs_20261125.json", "GitHub Actions"),
    ("EV-22", "26/11/2026", "main @ 3a4457a", "Team PC, Unity CLI", "Unity EditMode suite (12 assemblies)", 753, 753, 0, 0, "Doc/Project_report/Report_v2/evidence/editmode_20261126_3a4457a.xml", "Nguyễn Gia Huy"),
]
ROUNDS = [("Round 1", "09–13/11/2026", "main @ 7f8ee32 / 5963501 / d9200cc; staging", "Playtest EV-02, UI check EV-03, fix check EV-07, CI EV-08, transport check EV-09, Android build EV-10"),
          ("Round 2", "16–18/11/2026", "main @ 96ff8e9 and the fix builds of 18/11/2026; staging", "Window test EV-13, end-to-end runs EV-15 and EV-16, defect retest EV-17, EditMode EV-12"),
          ("Round 3", "25/11–01/12/2026", "main @ adcb4e2 (+ fixes of D-33 and D-34), 3a4457a and 2d3c2b9 (Windows build PickleVerse-main-2d3c2b9); PR #9 in CI; staging",
           "EditMode EV-18, EV-22 and EV-23, CI EV-19, EV-25, EV-30 and EV-31, end-to-end runs EV-20 and EV-32, court probe EV-21, load tests EV-26 and EV-27, "
           "AI timing EV-28, privacy review EV-29, availability probe EV-33")]

DEMO_RESULT = {
    "DS-01a": ("Pending", "", "Not run as written: registration needs a test mailbox. Parts run: offline drill applied once after sign-in (EV-15, TC-F14-02)."),
    "DS-01b": ("Pending", "", "Not run on staging. The same rule passes in CI on a disposable database: a repeated attempt returns DUPLICATE (TC-S04-03, EV-08)."),
    "DS-02a": ("Passed", "25/11/2026", "EV-20: a bot match played to the end on the Windows build; history saved and the coaching panel showed the faults and drills (TC-W02, TC-F06-04)."),
    "DS-02b": ("Pending", "", "Not run on staging. The kitchen-volley fault is covered by EditMode tests (TC-U02 and the rules tests of F05)."),
    "DS-03a": ("Pending", "", "Not run as written with four accounts. Parts passed: human ranked 1v1 with Elo saved (EV-15, TC-F09-01); 2v2 room with three accounts (EV-17, TC-F08-04)."),
    "DS-03b": ("Passed", "25/11/2026", "EV-20: nobody accepted the ready check; the offer closed and Elo stayed unchanged (TC-F07-05). A decline is also covered by TC-S06-03."),
    "DS-04a": ("Passed", "18/11/2026", "EV-17: report decided with a suspension and an appeal accepted (TC-W04); lesson published and visible after a client restart in EV-15 (TC-F16-01)."),
    "DS-04b": ("Pending", "", "Not run on staging with a Player session. At service level a player cannot run admin operations (TC-F15-02, partly)."),
}


def demo_result(sid):
    """Result of a demo scenario: the retest of 01/12/2026 where it changed, else Report 5 v2.0."""
    return retest.DEMO.get(sid, DEMO_RESULT[sid])


def _clear(ws, rows, cols):
    for r in rows:
        for c in cols:
            ws.cell(r, c).value = None


def _creator(path):
    out = subprocess.run(["git", "-C", REPO, "log", "--diff-filter=A", "--format=%an", "--", path], capture_output=True, text=True, encoding="utf-8").stdout.strip().splitlines()
    name = out[-1] if out else ""
    return {"Kienht7704": "Huỳnh Trung Kiên", "anhbathung": "Trần Nguyễn Hiếu Thuận"}.get(name, name)


def _test_file(test):
    base = test.split("(")[0].split(" ")[0].split(".")[-1]
    for root, _, files in os.walk(EM_ROOT):
        for f in files:
            if f.endswith(".cs"):
                with open(os.path.join(root, f), encoding="utf-8", errors="replace") as fh:
                    if "void " + base in fh.read():
                        return os.path.relpath(os.path.join(root, f), REPO).replace("\\", "/")
    return ""


def cover(ws, title_suffix, history):
    ws["B4"] = pkv.PROJECT_EN
    ws["F4"] = "Nguyễn Gia Huy"
    ws["B5"] = pkv.CODE
    ws["F5"] = history[-1][0]
    ws["F6"] = history[-1][1]
    ws["B7"] = ("main @ %s (30/11/2026) for the runs EV-23 to EV-33 of 01/12/2026 (new checks on PR #9, based on it); release candidate 95add70 for EV-35 of 02/12/2026; main @ %s for EV-22; "
                "the earlier results are on the builds named in the evidence" % (retest.BASE, pkv.HEAD))
    for k, row in enumerate(history):
        for c, v in enumerate(row):
            ws.cell(11 + k, 1 + c).value = v


# ====================================================================== Test Cases workbook
def test_cases():
    wb = load_workbook(os.path.join(TESTING_TEMPLATE_DIR, "SEP490_Report5_Test_Cases_v2.xlsx"))
    rows = tc.build()
    cover(wb["Cover"], "Test Cases", [
        ("11/11/2026", "1.0", "Report5_Test Report.xlsx", "A", "First register with 114 cases and the results of Round 1 (Report 5 v1.0)", "Report 5 v1.0"),
        ("25/11/2026", "1.10", "Report5_Test Report.xlsx", "M", "154 cases with the results up to 25/11/2026 (Report 5 v1.10)", "Report 5 v1.10"),
        (ISSUE, "2.0", "All sheets", "A", "Register moved to the SEP490 v2 workbook: committed items of BM04; covers, type, level, technique and owner of every case; results placed in rounds by date; 11 component cases registered from the EditMode run EV-22; demo scenarios, test runs and statistics", "Report 5 v2.0"),
        (ISSUE, "2.1", "Test Cases, Demo Scenarios, Test Runs, Test Statistics", "M", retest.history_tc(), "Report 5 v2.1"),
        ("02/12/2026", "2.2", "Test Cases, Test Statistics", "M", "TC-F20-03 (purchase of the membership through PayOS with real money) passed: payment by the account owner on staging, PayOS page and return page captured (evidence/payos, 02/12/2026); NFR cases refer to the NFR IDs of Report 3 v2; run EV-35 (NFR-02 over 10 online matches: RTT p95 180 ms, TC-N02 still Failed)", "Report 5 v2.4"),
        ("03/12/2026", "2.3", "Test Cases", "M", "Workflow cases TC-W01 – TC-W04 named with the workflow IDs WF-01 – WF-04 of Report 3", "Report 5 v2.5"),
        ("05/12/2026", "2.4", "Test Cases, Commitment, Test Statistics", "M", "Consolidated repeated assertions, corrected test levels and added pending system and HTTP transition cases.", "Test case review"),
        ("05/12/2026", "2.5", "Test Cases, Test Runs, Test Statistics", "M", "Automated five HTTP transition cases and recorded the isolated local run EV-36.", "Local test evidence"),
        ("06/12/2026", "2.6", "Test Cases, Test Runs, Test Statistics", "M", "Automated eight Integration cases and the membership webhook System case. Recorded local run EV-37.", "Local test evidence"),
        ("06/12/2026", "2.7", "Test Cases, Test Runs, Test Statistics", "M", "Automated six Admin Web System cases and recorded the local Chromium run EV-38.", "Local test evidence"),
    ])
    ws = wb["Cover"]
    for row in (17, 18, 19, 20):
        for column in range(1, 7):
            ws.cell(row, column)._style = copy.copy(ws.cell(15, column)._style)
        ws.row_dimensions[row].height = 64

    # ------------------------------------------------------------ Commitment
    ws = wb["Commitment"]
    ws["D5"] = BM04_COMMITTED
    items = tc.commitment()
    _clear(ws, range(12, 112), range(1, 6))
    for k, (iid, kind, item, wf, owner) in enumerate(items):
        r = 12 + k
        ws.cell(r, 1).value = iid
        ws.cell(r, 2).value = kind
        ws.cell(r, 3).value = item
        ws.cell(r, 4).value = wf or None
        ws.cell(r, 5).value = owner
        covers = "'Test Cases'!$C$6:$C$305"
        types = "'Test Cases'!$D$6:$D$305"
        levels = "'Test Cases'!$F$6:$F$305"
        if kind == "Feature":
            for col, case_type, level in ((9, "main path", "System"), (10, "alternative flow", "System"),
                                          (12, "exception or permission", "Integration")):
                ws.cell(r, col).value = (
                    f'=IF($B{r}="Feature",COUNTIFS({covers},$A{r},{types},"Feature: {case_type}",{levels},"{level}"),"")'
                )
        if kind == "Transition":
            cases = f'COUNTIFS({covers},$A{r},{types},"State transition",{levels},"Integration")'
            ws.cell(r, 13).value = f'=IF($A{r}="","",IF({cases}>=F{r},"Yes","No"))'

    # ------------------------------------------------------------ Test Cases
    ws = wb["Test Cases"]
    _clear(ws, range(6, 306), [c for c in range(1, 27) if c != 24])
    order = [i[0] for i in items]
    head = {i[0]: "%s – %s" % (i[0], i[2].split(" – ")[0] if i[1] == "Feature" else i[2]) for i in items}
    groups = {}
    for row in rows:
        groups.setdefault(row["covers"] if row["covers"] in order else "Other", []).append(row)
    r = 6
    for key in order + ["Other"]:
        if key not in groups:
            continue
        ws.cell(r, 1).value = head.get(key, "Other – extension features (shop excluded): social feed, messages, membership; listed, not counted")
        r += 1
        for row in sorted(groups[key], key=lambda x: x["id"]):
            vals = [row["id"], row["desc"], row["covers"], row["type"], row["wf"] or None, row["level"], row["tech"], row["related"],
                    row["pre"], row["proc"], row["data"], row["expected"], row["auto"], row["owner"]]
            for c, v in enumerate(vals, 1):
                ws.cell(r, c).value = v
            for k, (st, dt, who) in enumerate(row["rounds"]):
                ws.cell(r, 15 + 3 * k).value = st or None
                ws.cell(r, 16 + 3 * k).value = dt or None
                ws.cell(r, 17 + 3 * k).value = who or None
            ws.cell(r, 25).value = row["defect"] or None
            ws.cell(r, 26).value = row["note"]
            r += 1
    if r > 306:
        raise SystemExit("too many rows")

    # ------------------------------------------------------------ Demo Scenarios
    ws = wb["Demo Scenarios"]
    _clear(ws, range(6, 66), range(1, 11))
    for k, (sid, wf, typ, pre, steps, exp, who) in enumerate(pkv.DEMO):
        res, date, ev = demo_result(sid)
        for c, v in enumerate([sid, wf, typ, pre, steps, exp, who, res, date or None, ev], 1):
            ws.cell(6 + k, c).value = v

    # ------------------------------------------------------------ Test Runs
    ws = wb["Test Runs"]
    ws["D4"] = ("No single command yet. Unity: ./src/Testing/Sync-UnityTests.ps1, then unity test \"<path>/My project\" --mode EditMode; "
                "API and database: ./scripts/Invoke-FunctionalChecks.ps1 -Build -Check <groups> (CI runs the IntegrationChecks groups of "
                ".github/workflows/dockerhub.yml); AI service: python -m pytest -q in src/AiService; admin web: npm run type-check in src/Frontend.")
    _clear(ws, range(6, 40), range(1, 12))
    r = 6
    local_run = ("EV-36", "05/12/2026", "Local checkout based on main @ 03ac51e3", "Isolated local PostgreSQL 16, Redis 7.4 and Kestrel",
                 "Feature and lifecycle HTTP checks including TC-S03-07, TC-S03-08 and TC-S08-05 to TC-S08-07",
                 49, 49, 0, 0, "artifacts/testing/feature-http.log", "Local test stack")
    transitions_run = ("EV-37", "06/12/2026", "Local checkout based on main @ 03ac51e3", "Isolated local PostgreSQL 16, Redis 7.4 and Kestrel",
                       "Nine register cases across moderation, content, matchmaking, social, multiplayer and membership",
                       9, 9, 0, 0, "artifacts/testing/integration-transitions/*.log", "Local test stack")
    browser_run = ("EV-38", "06/12/2026", "Local checkout based on main @ 03ac51e3", "Chromium, Admin Web, Kestrel, PostgreSQL 16 and Redis 7.4",
                   "Six Admin Web System cases across sign-in, users, progress reset, lesson CMS and analytics",
                   6, 6, 0, 0, "artifacts/testing/admin-browser.log", "Local test stack")
    for run in RUN_ROWS + retest.RUNS + [local_run, transitions_run, browser_run]:
        for c, v in enumerate(run, 1):
            ws.cell(r, c).value = v if v != "" else None
        r += 1
    for k, (name, dates, version, evidence) in enumerate(ROUNDS):
        executed = [x for x in rows if x["rounds"][k][0]]
        passed = sum(1 for x in executed if x["rounds"][k][0] == "Passed")
        failed = sum(1 for x in executed if x["rounds"][k][0] == "Failed")
        for c, v in enumerate([name, dates, version, "Staging tad-min.io.vn, Windows builds, CI and Unity CLI as named in the evidence",
                               "Test cases of this register whose result is dated in this round", len(executed), passed, failed, 0,
                               evidence + " (Doc/Project_report/Report/evidence and Report_v2/evidence)", "Nguyễn Gia Huy; GitHub Actions"], 1):
            ws.cell(r, c).value = v
        r += 1

    # ------------------------------------------------------------ Test Statistics
    ws = wb["Test Statistics"]
    ucs = __import__("old3").ucs()
    passed_fr = {fr for x in rows if x["final"] == "Passed" for fr in re.findall(r"(?<![A-Z])FR-\d\d", x["related"])}
    done = [u for u in ucs if all(fr in passed_fr for fr in re.findall(r"FR-\d\d", u["fr"]))]
    ws["D7"] = round(len(done) / float(len(ucs)), 4)
    ws["I7"] = ("Type completed / submitted use cases, from the Project Completion Report; checked in the demo. PickleVerse: %d of %d use cases "
                "whose functional requirements all have a passed test case" % (len(done), len(ucs)))
    ws["D8"] = len(done)
    ws["I8"] = "Medium use cases with 3 to 7 transactions. PickleVerse: count of completed use cases; the use cases were not classified by number of transactions"
    sev = {d[0]: pkv.SEVERITY[d[3]] for d in O.DEFECTS}
    ws["D9"] = sum(1 for d in O.DEFECTS if sev[d[0]] == "Critical" and O.defect_open(d[0]))
    ws["D10"] = sum(1 for d in O.DEFECTS if sev[d[0]] == "Major" and O.defect_open(d[0]))
    ws["I13"] = "Includes planned cases. See Passed and Test Runs for results."
    ws["I15"] = "Auto includes historical PR #9 jobs and local automation. Verify on the submission run."
    for base, wf in zip((47, 52, 57, 62), ("WF-01", "WF-02", "WF-03", "WF-04")):
        ws.cell(base, 2).value = wf
        f, e, s = BM04_WF[wf]
        ws.cell(base + 1, 3).value = f
        ws.cell(base + 2, 3).value = e
        ws.cell(base + 3, 3).value = s
    ws["B67"] = None
    for k, name in enumerate([m[0] for m in pkv.TEAM]):
        ws.cell(76 + k, 2).value = name
    ws["B80"] = None
    wb.save(TC_OUT)
    return TC_OUT, rows


# ====================================================================== Unit Test workbook
def _layout(ws, start, end, groups):
    """Writes group headers in column B and values in column D from row `start`; returns {value index: row}."""
    rowmap, r = {}, start
    for gname, idxs in groups:
        ws.cell(r, 2).value = gname
        r += 1
        for i, val in idxs:
            ws.cell(r, 4).value = val
            rowmap[i] = r
            r += 1
    if r - 1 > end:
        raise SystemExit("layout overflow %d > %d" % (r - 1, end))
    return rowmap


def _groups(pairs):
    out = []
    for i, (g, v) in enumerate(pairs):
        if not out or out[-1][0] != g:
            out.append((g, []))
        out[-1][1].append((i, v))
    return out


def unit_tests(tc_rows):
    wb = load_workbook(os.path.join(TESTING_TEMPLATE_DIR, "SEP490_Report5_Unit_Test_v2.xlsx"))
    cover(wb["Cover"], "Unit Test", [
        ("11/11/2026", "1.0", "Report5_Unit Test.xlsx", "A", "Ten functions with decision tables, results of EV-01", "Report 5 v1.0"),
        ("25/11/2026", "1.10", "Report5_Unit Test.xlsx", "M", "Results of EV-18; the time-out case of UT-06 removed with its rule on 15/11/2026", "Report 5 v1.10"),
        (ISSUE, "2.0", "All sheets", "A", "Moved to the SEP490 v2 workbook: one sheet per function with covers, test file, creator and executor; results of EV-22 (main @ 3a4457a); TC ID of the counted cases", "Report 5 v2.0"),
        (ISSUE, "2.1", "Statistics", "M", retest.HISTORY_UT, "Report 5 v2.1"),
    ])
    tpl = wb["Function1"]
    by_test = {}
    for x in tc_rows:
        for name in re.findall(r"[A-Z]\w+Tests\.(\w+)", x.get("old_auto", "") + " " + x["proc"]):
            by_test.setdefault(name, x["id"])
    fns = wb["Functions"]
    stats = wb["Statistics"]
    fns["D6"] = ("1. C# (Unity 6000.6.4f1; 6000.6.2f1 until 29/11/2026; .NET Standard 2.1)\n2. Unity Test Framework 1.8.0 (NUnit), EditMode\n3. No mocking library; pure rule "
                 "classes with fixture data; temporary folders for the stores\n4. ./src/Testing/Sync-UnityTests.ps1, then unity test \"<path>/My project\" --mode EditMode")
    stats["B6"] = ("Ten core functions of the gameplay, training, Elo, matchmaking, ready check, economy and offline store; results of the EditMode run "
                   "EV-22 on main @ %s (26/11/2026, 753 of 753 tests passed); run again in EV-23 on main @ %s (01/12/2026, 756 of 756 passed)."
                   % (pkv.HEAD, retest.BASE))
    _clear(fns, range(10, 30), range(1, 9))
    _clear(stats, range(11, 40), range(1, 10))
    for k, u in enumerate(O.UNIT):
        name = u["code"]
        ws = wb.copy_worksheet(tpl)
        ws.title = name
        ws["C2"] = name
        ws["K2"] = "%s.%s" % (u["cls"], u["fn"])
        test_names = [c[3] for c in u["cases"]]
        tfile = _test_file(test_names[0])
        ws["C3"] = _creator(tfile) if tfile else ""
        ws["K3"] = "Nguyễn Gia Huy (Unity CLI)"
        frs = re.findall(r"FR-\d\d", u["req"])
        brs = re.findall(r"BR-\d\d", u["req"])
        feature = pkv.feature_of_fr(", ".join(frs)) or ""
        if u["code"] in ("UT-09",):
            feature = "F04"
        ws["C4"] = "%s; %s" % (feature or ", ".join(frs), ", ".join(brs))
        ws["C5"] = "%s (function under test: My project/Assets/Scripts/%s)" % (tfile, u["file"])
        brtext = {b[0]: b[2] for b in pkv.OLD3.BR}
        ws["C6"] = " ".join("%s: %s" % (b, brtext[b]) for b in brs)
        _clear(ws, range(11, 45), range(2, 21))
        ws["A11"] = "Condition"
        ws["A28"] = "Confirm"
        crow = _layout(ws, 11, 27, _groups(u["cond"]))
        frow = _layout(ws, 28, 44, _groups(u["conf"]))
        for j, (typ, conds, confs, test) in enumerate(u["cases"]):
            col = 6 + j
            for i in conds:
                ws.cell(crow[i], col).value = "O"
            for i in confs:
                ws.cell(frow[i], col).value = "O"
            ws.cell(45, col).value = typ
            ws.cell(46, col).value = "P"
            ws.cell(47, col).value = "26/11/2026"
            base = test.split("(")[0].split(" ")[0]
            ws.cell(49, col).value = by_test.get(base)
        for col in range(6 + len(u["cases"]), 21):
            for rr in range(45, 50):
                ws.cell(rr, col).value = None
        ws.data_validations.dataValidation = []
        for rng, f in (("F11:T44", '"O"'), ("F45:T45", '"N,A,B"'), ("F46:T46", '"P,F"')):
            dv = DataValidation(type="list", formula1=f, allow_blank=True)
            dv.add(rng)
            ws.add_data_validation(dv)
        r = 10 + k
        fns.cell(r, 1).value = k + 1
        fns.cell(r, 2).value = "='%s'!C4" % name
        fns.cell(r, 3).value = u["cls"]
        fns.cell(r, 4).value = "='%s'!K2" % name
        fns.cell(r, 5).value = "='%s'!C2" % name
        fns.cell(r, 6).value = name
        fns.cell(r, 7).value = "%s (%s)" % (u["fn"], u["req"])
        fns.cell(r, 8).value = next((v for g, v in u["cond"] if g == "Precondition"), "–")
        for c in range(1, 9):
            fns.cell(r, c)._style = copy.copy(fns.cell(10, c)._style)
        sr = 11 + k
        stats.cell(sr, 1).value = k + 1
        for c, (col, ref) in enumerate([("B", "C2"), ("C", "A8"), ("D", "C8"), ("E", "F8"), ("F", "K8"), ("G", "L8"), ("H", "M8"), ("I", "N8")], 2):
            stats.cell(sr, c).value = "='%s'!%s" % (name, ref)
        for c in range(1, 10):
            stats.cell(sr, c)._style = copy.copy(stats.cell(11, c)._style)
    last = 11 + len(O.UNIT) - 1
    sub = last + 2
    stats.cell(sub, 2).value = "Sub total"
    for c, col in zip(range(3, 10), "CDEFGHI"):
        stats.cell(sub, c).value = "=SUM(%s11:%s%d)" % (col, col, last)
    for k, (label, formula, note) in enumerate([("Test coverage", "=IFERROR((C%d+D%d)/I%d,\"\")" % (sub, sub, sub), "executed / total"),
                                                ("Test successful coverage", "=IFERROR(C%d/I%d,\"\")" % (sub, sub), "passed / total"),
                                                ("Normal case", "=IFERROR(F%d/I%d,\"\")" % (sub, sub), ""),
                                                ("Abnormal case", "=IFERROR(G%d/I%d,\"\")" % (sub, sub), ""),
                                                ("Boundary case", "=IFERROR(H%d/I%d,\"\")" % (sub, sub), "")]):
        rr = sub + 2 + k
        stats.cell(rr, 2).value = label
        stats.cell(rr, 4).value = formula
        stats.cell(rr, 4).number_format = "0.0%"
        stats.cell(rr, 5).value = note or None
    for name in ("Function1", "Function2", "Example"):
        del wb[name]
    wb.save(UT_OUT)
    return UT_OUT


if __name__ == "__main__":
    out, rows = test_cases()
    print(out, len(rows))
    print(unit_tests(rows))
