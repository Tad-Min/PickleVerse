"""Report 7 – Final Project Report (SEP490 v2): cover, abstract, acknowledgement, acronyms, the final versions of
Reports 1–6 as chapters I–III and V–VII, chapter IV (not applicable), the conclusion and the references."""
import re

from docx.enum.text import WD_ALIGN_PARAGRAPH
from docx.oxml.ns import qn
from docx.shared import Pt

import gen_xlsx
import pkv
import r1
import r2
import r3
import r4
import r5
import r6
import repo_stats
import retest
import tc
from v2lib import V2Report

TITLE = "Report 7 – Final Project Report"
TEMPLATE = "SEP490_Report7_Final_Project_Report_v2.docx"
OUT = "SEP490_Report7_Final_Project_Report.docx"

ACK = [
    "We would like to express our sincere gratitude to our supervisor, Mr. Lại Đức Hùng, for his guidance throughout the capstone project. His questions about scope, requirements and evidence shaped the way we planned the work, designed the system and reported our results.",
    "We thank FPT University and the lecturers of the Software Engineering programme for the knowledge and the learning environment that made this project possible, and the members of the review committees for their comments at Review 1, which helped us improve both the product and the documents.",
    "We also acknowledge the open-source communities and tool vendors whose work we built on, in particular Unity, Photon, the .NET, PostgreSQL, Redis, FastAPI and React communities, and the authors of PlantUML and Pillow, with which our diagrams were drawn.",
    "Finally, we thank our families and friends for their patience and support during the many evenings of development and testing.",
]

ACRONYMS = [
    ("ADR", "Architecture Decision Record (Report 4 §1.3)"), ("AI", "Artificial Intelligence"), ("API", "Application Programming Interface"),
    ("BM04", "Review 2 commitment form of the course (V1.0 of 07/11/2026)"), ("BR", "Business Rule (BR-01 to BR-66)"),
    ("CI/CD", "Continuous Integration / Continuous Delivery"), ("CMS", "Content Management System (lesson, item and mission management in the admin web)"),
    ("CR", "Change Request (CR-01: membership)"), ("DFD", "Data Flow Diagram; the system context diagram is a level-0 DFD"),
    ("DS", "Demo Scenario (DS-01a to DS-04b)"), ("Elo", "Rating system used for ranked matches (K-factor 32, floor 100)"),
    ("ERD", "Entity Relationship Diagram"), ("EV", "Evidence item of a test run (Report 5)"), ("F01–F18", "Mandatory features of the Review 2 commitment"),
    ("FE", "Major feature of Report 1 (FE-01 to FE-11)"), ("FR", "Functional Requirement (FR-01 to FR-36)"), ("HMAC", "Hash-based Message Authentication Code"),
    ("JWT", "JSON Web Token"), ("LI", "Limitation or exclusion of Report 1"), ("MSG", "Application message (MSG01 to MSG90)"),
    ("NFR", "Non-Functional (quality) Requirement (NFR-01 to NFR-08)"), ("NS", "Non-Screen function (NS-01 to NS-22)"),
    ("NVZ / kitchen", "Non-volley zone, the area within 2.13 m of the net where volleys are not allowed"), ("OBJ", "Project objective (OBJ-01 to OBJ-05)"),
    ("OTP", "One-Time Password"), ("PB", "Problem of Report 1 (PB-01 to PB-04)"), ("QO", "Quality objective of Report 2 (QO-01 to QO-08)"),
    ("RACI", "Responsibility matrix: Do, Review, Support, Inform"), ("RTT", "Round-Trip Time"), ("SM", "State machine of Report 4 v1.7"),
    ("SRS", "Software Requirement Specification"), ("SDD", "Software Design Document"), ("TC", "Test Case"), ("TR", "Transition of a main entity (TR-01 to TR-17)"),
    ("UAT", "User Acceptance Test"), ("UC", "Use Case (UC-01 to UC-81)"), ("UI", "User Interface; UI-xx is a screen of Report 3"),
    ("WBS", "Work Breakdown Structure"), ("WF", "Core workflow (WF-01 to WF-04)"), ("XP", "Experience points"),
]


def _set_cell(cell, text, bold=False, size=12, center=True):
    for p in cell.paragraphs[1:]:
        p._element.getparent().remove(p._element)
    p = cell.paragraphs[0]
    for run in list(p.runs):
        run._element.getparent().remove(run._element)
    run = p.add_run(text)
    run.bold = bold
    run.font.size = Pt(size)
    if center:
        p.alignment = WD_ALIGN_PARAGRAPH.CENTER


def _cover(r):
    doc = r.doc
    for t in doc.tables[:3]:
        for row in t.rows:
            for cell in row.cells:
                txt = cell.text.strip()
                if txt == "[Project name]":
                    _set_cell(cell, pkv.PROJECT_EN, bold=True, size=16)
                elif txt == "<Group Name>":
                    _set_cell(cell, pkv.CODE, bold=True, size=14)
    info = doc.tables[2]
    for row in info.rows:
        label = row.cells[0].text.strip()
        if label == "Group Members":
            cell = row.cells[-1]
            _set_cell(cell, "", center=False)
            members = ["%s – %s%s" % (n, c, " (Leader)" if role == "Leader" else "") for n, c, role, _, _ in pkv.TEAM]
            for k, m in enumerate(members):
                para = cell.paragraphs[0] if k == 0 else cell.add_paragraph()
                para.add_run(m).font.size = Pt(12)
        elif label == "Supervisor":
            _set_cell(row.cells[-1], "Mr. Lại Đức Hùng", center=False)
        elif label == "Ext Supervisor":
            _set_cell(row.cells[-1], "None", center=False)
        elif label == "Capstone Project code":
            _set_cell(row.cells[-1], pkv.CODE, center=False)
    for p in doc.paragraphs[:25]:
        if "Hanoi" in p.text:
            runs = p.runs
            runs[0].text = "- Ho Chi Minh City, 12/2026 -"
            for run in runs[1:]:
                run.text = ""


def _renumber(elements, offset):
    for el in elements:
        for t in el.iter(qn("w:t")):
            if t.text and re.search(r"\[\d+\]", t.text):
                t.text = re.sub(r"\[(\d+)\]", lambda m: "[%d]" % (int(m.group(1)) + offset), t.text)


def build():
    r = V2Report(TEMPLATE, final=True)
    _cover(r)
    rows = tc.build()
    passed = sum(1 for x in rows if x["final"] == "Passed")
    failed = sum(1 for x in rows if x["final"] == "Failed")
    pending = sum(1 for x in rows if x["final"] == "Pending")
    thr, _, _ = r5._stats()
    cov = tc.coverage(rows)
    feats = [c for c in cov if c["kind"] == "Feature"]
    main_ok = sum(1 for c in feats if c["main_passed"])
    demo_ok = sum(1 for d in pkv.DEMO if gen_xlsx.demo_result(d[0])[0] == "Passed")
    fixed = sum(1 for d in pkv.OLD5.DEFECTS if pkv.OLD5.defect_status(d[0]) in ("Closed", "Fixed"))
    open_major = [d[0] for d in pkv.OLD5.DEFECTS if pkv.OLD5.defect_open(d[0]) and pkv.SEVERITY[d[3]] == "Major"]
    open_crit = [d[0] for d in pkv.OLD5.DEFECTS if pkv.OLD5.defect_open(d[0]) and pkv.SEVERITY[d[3]] == "Critical"]
    no_alt = [c["id"] for c in feats if c["by"]["Feature: alternative flow"] == 0]

    r.h1("Abstract")
    r.p("Pickleball is growing quickly in Vietnam, but most beginners learn by imitation, without feedback, partners of their level or a court when they want to practise. PickleVerse is a 3D pickleball game for Windows (and Android, not yet delivered) in which a player learns the rules in a 17-step tutorial, trains twelve techniques in 15 lessons scored with 0–3 stars, receives coaching computed from the game's own shot telemetry, and plays bot matches and online ranked or private matches on authoritative dedicated servers with an Elo rating. Administrators manage accounts, lessons, matches, reports and appeals and read analytics in a web application; a one-time membership paid through PayOS finances the online part.")
    r.p("The product consists of a Unity client and dedicated server, an ASP.NET Core Web API with PostgreSQL (60 tables) and Redis, a Python coaching service and a React admin web, deployed to a staging host by a GitHub Actions pipeline. Its requirements comprise 81 use cases, 36 functional requirements, 66 business rules and 8 quality requirements. On main @ %s (retest of 01/12/2026), all 756 automated unit tests passed; of the %d registered test cases %d passed, %d failed and %d are pending, the main-path test passed for %d of the 18 mandatory features, and %d of the 8 demo scenarios passed on staging. %d defects were found, %d of them fixed. The online round-trip time (p95 180 ms over ten matches, all through the Photon relay) and the API response time under 2,000 virtual users (p95 1.8 s) missed their targets, and usability, AI accuracy and availability have not been measured yet, so the project objectives OBJ-01 to OBJ-03 remain open. The project has no research component." % (retest.BASE, len(rows), passed, failed, pending, main_ok, demo_ok, len(pkv.OLD5.DEFECTS), fixed))

    r.h1("Acknowledgement")
    for t in ACK:
        r.p(t)

    r.h1("Definition and Acronyms")
    r.table(["Acronym", "Definition"], [list(a) for a in ACRONYMS], widths=[3.4, 12.1], size=9, first_col_bold=True, caption="Definitions and acronyms")

    # ------------------------------------------------------------------ chapters I–III
    r.page_break()
    r1.write(r, "I. Project Introduction", refs=False)
    r.page_break()
    r2.write(r, "II. Project Management Plan")
    r.page_break()
    before = len(r.body)
    r3.write(r, "III. Software Requirement Specification", refs=False)
    _renumber(list(r.body)[before - 1:-1], len(r1.REFERENCES))

    # ------------------------------------------------------------------ chapter IV
    r.page_break()
    r.h1("IV. Research Component")
    r.na("the project has no research component: it is a software product built from known techniques (Report 1 §9), and no research question, experiment or evaluation design was registered.")

    # ------------------------------------------------------------------ chapters V–VII
    r.page_break()
    r4.write(r, "V. Software Design Description")
    r.page_break()
    r5.write(r, "VI. Software Testing Documentation")
    r.page_break()
    r6.write(r, "VII. Release Package & User Guides")

    # ------------------------------------------------------------------ chapter VIII
    r.page_break()
    r.h1("VIII. Conclusion")
    r.h2("1. Achievements vs Objectives")
    r.p("Table %d compares every objective of Report 1 §6 with the measured result. The system runs on the staging host tad-min.io.vn (admin web and Web API over HTTPS, dedicated game servers over UDP) with the Windows build of main @ %s (01/12/2026); the evidence is in Report 5." % (r.next_table(), retest.BASE))
    r.table(["Objective", "Target", "Result", "Status (met / partly / not met)", "Evidence"], [
        ["OBJ-01 A first-time player learns the rules and controls without help", "≥ 8 of 10 first-time testers", "The usability test has not been run; the tutorial and the serve lesson work (TC-F02-01, TC-F03-01 passed)", "Not met (not measured)", "TC-N01 pending; Report 5 §5"],
        ["OBJ-02 Technique feedback is fast and trustworthy", "≤ 1 s p95; precision ≥ 0.80, recall ≥ 0.70; tier gate", "The coaching works end to end after drills and bot matches (TC-F06-01 to TC-F06-04 passed); 50 analyses took p95 21.9 ms on the team PC, not on the staging worker; accuracy was not measured; the tier model stays gated", "Partly met", "TC-N05, TC-N06 pending; EV-20, EV-28"],
        ["OBJ-03 Players of a similar level play smooth online matches", "RTT p95 ≤ 100 ms; ≥ 60 FPS PC, ≥ 30 FPS phone", "Ranked and private matches run on the dedicated server (EV-15, EV-17, EV-20, EV-32); RTT p95 180 ms over ten matches on 02/12/2026, all through the Photon relay (EV-35); the one direct connection of EV-32 had 48–56 ms; the frame rate was not measured on the reference devices", "Not met", "TC-N02 failed, TC-N03 pending; EV-35, EV-32"],
        ["OBJ-04 Offline practice is never lost or counted twice", "100% of 20 queued attempts applied once", "Exactly-once synchronisation passes in CI for single, repeated and parallel submissions (EV-08, EV-30); two offline drills were applied once on staging (EV-32); the 20-attempt run is pending", "Partly met", "TC-S04-03, TC-F14-02, TC-N11"],
        ["OBJ-05 The four core workflows run end to end on staging", "8 of 8 scenarios; ≥ 90% system tests; 0 open Critical/Major", "%d of 8 scenarios passed; pass rate %s of the applicable cases; %d open Critical and %d open Major defects (%s)" % (demo_ok, r5._fmt(thr[7][2]), len(open_crit), len(open_major), ", ".join(open_crit + open_major) or "none"), "Met" if demo_ok == 8 and not open_crit and not open_major else "Not met", "Test Cases workbook v2.1; Report 5 §3, §6"],
    ], widths=[3.4, 2.8, 4.8, 2.0, 2.5], size=8, caption="Achievements against the project objectives")

    r.h2("2. Limitations & Future Work")
    r.table(["Limitation", "Category", "Impact", "Priority", "Next step"], [
        ["NFR-02 (round-trip time) and NFR-03 (API response time under 2,000 users) failed; NFR-01, NFR-04 (accuracy), NFR-05 and NFR-07 are not measured yet; NFR-06 failed on the exposed credentials", "Testing / performance", "OBJ-01 to OBJ-03 cannot be shown; players behind a relayed connection get about 160–190 ms (EV-35); the API slows to p95 1.8 s above about 1,000 users; the security of the public repository depends on rotating the old credentials (D-17)", "High", "Find why the clients connect through the Photon relay instead of directly to the game server, and profile the API and database under load; run the usability test and the frame-rate captures on the reference devices; finish the uptime probe (15/12/2026); rotate the exposed values and record the rotation"],
        ["No Android build can be released and no iOS build exists", "Product / technology", "Players on phones cannot use version 1.0; the Android APKs use an old online protocol and were never tested on a device", "High", "Build a new APK from the current main and run TC-N03 and TC-N10 on a reference phone"],
        ["The EditMode suite and the new API checks run in CI only on pull request #9, which is not merged; %d features have no alternative-flow test through the user interface; the payment path is tested in CI only on that pull request (D-49 fixed there)" % len(no_alt), "Testing", "%s of the cases run in CI once pull request #9 is merged (%.1f%% in the CI of main today); all 18 features have at least 7 test cases, but %s lack an alternative flow" % (r5._fmt(thr[8][2]), retest.automation(rows)[1] * 100, ", ".join(no_alt)), "Medium", "Merge pull request #9 so that the EditMode job and the groups feature-http, lifecycles, password-recovery, membership and replay-launch run on main; add the missing alternative-flow tests"],
    ], widths=[3.6, 1.8, 3.6, 1.4, 5.1], size=8, caption="Limitations and future work")

    r.h2("3. AI Usage Statement")
    r.p("Table %d is the final declaration of the AI tools used to build the product and its documents; it follows the policy of Report 2 §8. The declaration is the same as the policy: the three tools declared on 19/11/2026 (Report 2 v1.5) are still the only tools in the project records, and Anthropic Claude Code was also used to move Reports 1–7 to the SEP490 v2 templates on 28/11–01/12/2026, with every figure recomputed from the test register and the repository. The team built and can defend the design, the game rules, the server authority, the database and the test evidence; every generated output was reviewed by the member who used the tool." % r.next_table())
    r.table(["Work item", "AI tool", "Extent of use", "Verified by"], [
        ["Web API layering, EF Core model, dedicated-server and multiplayer fixes, AI coaching rules, CI/CD scripts", "OpenAI Codex (Codex 6.2 sol)", "Code suggestions, refactoring and test drafts; handover notes after each session", "Nguyễn Văn Thành Đạt – diff review; IntegrationChecks, FastAPI tests and EditMode suite before commit"],
        ["Game UI screens, defect fixes D-02 to D-34, ready check, art direction, shaders, paddle effects, coaching panel, referee calls, surrender, admin shop items", "Anthropic Claude Code (Claude Opus 5.5)", "Code suggestions and changes reviewed by the member", "Nguyễn Gia Huy – retests EV-15 to EV-22 and EV-32; green CI run before deployment"],
        ["Report generators, PlantUML sources and drafts of Reports 1–7 (v1.x, v2.0 and v2.1), test evidence write-ups; the new IntegrationChecks groups lifecycles and feature-http, the CI job for the EditMode suite and the load-test script of 01/12/2026", "Anthropic Claude Code (Claude Opus 5.5)", "First drafts, generators and test code; figures recomputed from the test lists, the CI logs and the repository", "Nguyễn Gia Huy – text read in full against the product; test code reviewed in pull request #9 and run in CI (EV-30, EV-31)"],
        ["Base meshes and animation clips of the player characters", "Meshy AI (web service)", "Generated from text prompts (Doc/Proccess/duration_animation.md)", "Nguyễn Gia Huy – rigging, retargeting and timing corrected in Blender"],
    ], widths=[5.0, 3.0, 3.6, 3.9], size=8, caption="AI usage statement")
    r.p("**AI inside the product** is listed separately in Report 3 §4.6: the technique coaching (rules over telemetry), the gated tier model and the adaptive bot (behaviour tree). After the baseline, commit 7aa156f (30/11/2026) added a MiniLM drill ranker (all-MiniLM-L6-v2 on ONNX Runtime) that reorders drill alternatives, with the rule order as fallback; it was tested on 01/12/2026 with the AI-service suite (EV-24) and the timing run EV-28, in which the ranker was enabled.")

    r.h2("4. Individual Contribution")
    st = repo_stats.collect()
    r.p("Table %d is generated from the repository with `git shortlog -sn origin/main` (main @ %s) and from the GitHub REST API of the public repository (pull requests, their reviews and closed issues) by build/repo_stats.py on 03/12/2026. The main areas are those of Report 2 §4. No pull request has a recorded review, so the column PRs reviewed is zero for every member." % (r.next_table(), st["head"]))
    areas = {m[0]: m[4] for m in pkv.TEAM}
    rows_c = []
    for name, *_ in pkv.TEAM:
        rows_c.append([name, areas[name], str(st["commits"].get(name, 0)),
                       ("%d (#%s)" % (len(st["merged"][name]), ", #".join(str(n) for n in sorted(st["merged"][name])))) if name in st["merged"] else "0",
                       str(len(st["reviewed"].get(name, []))), ("%d (#%s)" % (len(st["closed"][name]), ", #".join(str(n) for n in st["closed"][name]))) if name in st["closed"] else "0"])
    r.table(["Member", "Main areas", "Commits", "PRs merged", "PRs reviewed", "Issues closed"], rows_c, widths=[3.2, 5.6, 1.5, 2.3, 1.4, 1.5], size=8,
            caption="Individual contribution")
    testers = {}
    for x in rows:
        for st_, _, who in x["rounds"]:
            if st_ and who:
                testers[who] = testers.get(who, 0) + 1
    r.p("**Documents and testing.** The first complete versions v0.2 of Reports 1–5 (06/11/2026) were written by Nguyễn Văn Thành Đạt; the versions from v1.0 to v2.0 and their generators were committed by Nguyễn Gia Huy (Records of Changes; Report 2 §4 assigns the document owners). In the Test Cases workbook the recorded results were produced by %s. Trần Nguyễn Hiếu Thuận is the test lead in the plan; the repository holds 6 commits of his account (anhbathung), including pull request #8 (Blue Phoenix paddle). Commits of Huỳnh Trung Kiên are fewer than his share of the admin web because the admin web source was later committed by other members; git blame on 25/11/2026 attributed 3,067 of 4,984 admin web lines to him (Report 2 v1.7)." % ", ".join("%s (%d results)" % (k, v) for k, v in sorted(testers.items(), key=lambda kv: -kv[1])))

    r.h2("5. Acceptance Record")
    r.na("there is no real customer or partner: the product addresses individual players, and its acceptance is the run of the demo scenarios with the supervisor (Report 5 §6).")

    r.h1("References")
    r.references(r1.REFERENCES + r3.REFERENCES)
    return r.save(OUT, TITLE)
