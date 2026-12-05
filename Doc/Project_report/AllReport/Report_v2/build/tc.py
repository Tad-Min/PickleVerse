"""Test-case register of the SEP490 v2 Test Cases workbook and Report 5.

Every row is a real test case of Report 5 v1.10 (Doc/Project_report/Report/build/r5_cases.py) with its real
result. The v2 fields are derived as follows:
* Covers – the one committed item of the Review 2 commitment BM04: a mandatory feature F01–F18 (from the FR of
  the case and Report 3 Appendix A), a workflow WF-01–WF-04, a transition TR-xx of the three lifecycles of
  Report 3 §4.4, or an NFR-xx of Report 3 v2. Cases of extension features (shop, social feed, messages,
  membership, expert review) are kept with type 'Other', so they are listed but not counted.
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
EXT_OWNER = {"FR-22": "Nguyễn Gia Huy", "FR-33": "Nguyễn Văn Thành Đạt", "FR-34": "Nguyễn Văn Thành Đạt", "FR-35": "Nguyễn Văn Thành Đạt", "FR-36": "Nguyễn Văn Thành Đạt"}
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
        auto = "Auto" if "CI validate job" in c["auto"] or c["auto"].startswith("IntegrationChecks") else "Manual"
        procedure = c["steps"]
        if c["auto"] != "Manual":
            procedure = (procedure + "\nAutomated test: " + c["auto"]) if procedure else "Automated test: " + c["auto"]
        rnd = [("", "", "")] * 3
        if c["status"] != "Pending":
            k = _round(c["date"]) or 1
            rnd = list(rnd)
            rnd[k - 1] = (c["status"], c["date"], c["tester"])
        level = LEVEL[c["level"]]
        rows.append(dict(id=cid, desc=c["desc"], covers=covers, type=typ, wf=wf, level=level, tech=_technique(c, typ),
                         related=fr, pre=c["pre"], proc=procedure, data="As stated in the procedure (test accounts and seed data; no real personal data)" if c["level"] != "Unit" else "Fixture data of the test",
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
