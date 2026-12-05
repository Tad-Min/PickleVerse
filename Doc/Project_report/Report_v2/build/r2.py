"""Report 2 – Project Management Plan (SEP490 v2). Content from Report 2 v1.7, BM04 V1.0 and the repository."""
import collections

import pkv

TITLE = "Report 2 – Project Management Plan"
TEMPLATE = "SEP490_Report2_Project_Management_Plan_v2.docx"
OUT = "SEP490_Report2_Project_Management_Plan.docx"
H1 = "II. Project Management Plan"

V2_ROW = ("01/12/2026", "M", "Nguyễn Gia Huy",
          "v2.0 – Moved to the SEP490 v2 template (ISO/IEC 29110-5-1-2:2025): quality objectives QO-01 to QO-08; "
          "tasks and estimation from the WBS with method and capacity; iterations with demo goal and gate; RACI; tools; "
          "the eight main risks R-01 to R-08 (one caused by AI use); verification and validation; AI usage and "
          "verification policy; version control strategy with the pull requests #2 to #8; delivery table and project "
          "records. Repository figures at the baseline main @ 3a4457a (26/11/2026) and the commits of 29–30/11/2026 listed.")

ADDED = ("4.6", "4.7", "7.6", "7.7", "7.8", "8.4", "10.4", "10.5", "12.7", "14.4", "14.5", "14.6", "16.1")
NAMES = [("Kiên", "Huỳnh Trung Kiên"), ("Đạt", "Nguyễn Văn Thành Đạt"), ("Huy", "Nguyễn Gia Huy"), ("Thuận", "Trần Nguyễn Hiếu Thuận")]


V21_ROW = ("01/12/2026", "M", "Nguyễn Gia Huy", "v2.1 – Status of the commits of 29–30/11/2026 after the retest of 01/12/2026 (Report 5 v2.1); pull request #9 "
           "(new tests and the EditMode job in CI) added to the branching rule.")


def status_text():
    """Repository status computed with git (the same figures as Report 7 §VIII.4)."""
    import repo_stats
    st = repo_stats.collect()
    total = sum(st["commits"].values())
    who = ", ".join("%d by %s" % (n, m) for m, n in sorted(st["commits"].items(), key=lambda x: -x[1]))
    return ("**Status on 03/12/2026.** The reports describe the baseline main @ %s (26/11/2026). main is now at %s with %d commits: %s "
            "(git shortlog). " % (pkv.HEAD, st["head"], total, who) + pkv.post_baseline_text())


def changes():
    return pkv.old_changes("gen_r2") + [V2_ROW, V21_ROW, ("02/12/2026", "M", "Nguyễn Gia Huy", "v2.2 – Committee review: repository status computed with git (main @ 95add70, 11 commits of 01/12/2026); Unity 6000.6.4f1; k6 and the CI jobs of pull request #9; diagram tools; milestone M07, M09 and iteration It-6 status; risk R-03 refers to NFR-03."), ("02/12/2026", "M", "Nguyễn Gia Huy", "v2.3 – Second committee review: status of M09 (all game screenshots of the new interface); CI of main red since run 124 (risk R-07 context in Report 6)."), ("02/12/2026", "M", "Nguyễn Gia Huy", "v2.4 – Values entered by the team: owners of a task (§5), model of OpenAI Codex in the tool and AI-usage tables, verifiers of the requirement drafts, diagrams, documents and 3D assets; the defect register record names D-51."), ("03/12/2026", "M", "Nguyễn Gia Huy", "v2.5 – Repository status recomputed on 03/12/2026 (main @ ab7a797); CI runs 130 – 131 passed and deployed staging; e-mail wording; package version v2.5.")]


def wbs():
    """The two-level WBS of Report 2 v1.7 (Table 1) as (group id, group name, [(id, name, complexity, md, owner)])."""
    t = pkv.old_table("gen_r2", "Work breakdown structure")
    groups, cur = [], None
    for row in t["rows"]:
        a, b, c, d, e = row
        if a.startswith("**") and b.startswith("**") and "Total" not in b:
            cur = (a.strip("*"), b.strip("*"), [])
            groups.append(cur)
        elif a and cur is not None:
            cur[2].append((a, b, c, int(d), e))
    return groups


def write(r, h1=H1):
    groups = wbs()
    total = sum(i[3] for _, _, items in groups for i in items)
    counts = collections.Counter(i[2] for _, _, items in groups for i in items)
    added = sum(i[3] for _, _, items in groups for i in items if i[0] in ADDED)

    r.h1(h1)
    # ------------------------------------------------------------------ 1
    r.h2("1. Project Objectives")
    r.p("The project objectives OBJ-01 to OBJ-05 are defined in Report 1 §6: a first-time player learns the game without help, technique feedback is fast and trustworthy, online matches are smooth, offline practice is never lost or counted twice, and the four core workflows run end to end on staging. The overall objective is to deliver, by Week 14 (13/12/2026), a deployed and tested release 1.0 in which these objectives can be measured. Table %d adds the quality objectives of the project, with the threshold agreed in the Review 2 commitment BM04 or in Report 2 v1.7 and the data source used to check them." % r.next_table())
    r.table(["ID", "Quality objective", "Threshold", "Data source"], [
        ["QO-01", "System and acceptance tests pass", "≥ 90% of the counted test cases passed (BM04 §8)", "Test Cases workbook, sheets Test Runs and Test Statistics (Report 5 §3)"],
        ["QO-02", "Main feature cases of every core workflow pass", "All main feature cases of WF-01 to WF-04; 8 of 8 demo scenarios (BM04 §6)", "Test Cases workbook, sheet Demo Scenarios (Report 5 §6)"],
        ["QO-03", "Tests are automated", "≥ 50% of the counted test cases run automatically (BM04 §8)", "Test Cases workbook, column Auto/Manual; GitHub Actions validate job"],
        ["QO-04", "No serious defect is open at release", "0 open Critical and 0 open Major (High) defects", "Defect register: sheet Defects of the tracking workbook; Report 5 §4"],
        ["QO-05", "Every Must functional requirement is verified", "Each Must FR covered by at least one passed test case", "Coverage matrix of Report 5 §7"],
        ["QO-06", "Unit tests protect the rules", "100% of public methods of the rule, scoring, Elo, input and economy classes have unit tests; the whole EditMode suite passes before a merge", "Unity Test Framework result files (Report 5 §3)"],
        ["QO-07", "The main branch stays deployable", "Every push to main has a green CI run before the next merge", "GitHub Actions runs of .github/workflows/dockerhub.yml"],
        ["QO-08", "Milestones are delivered on time", "100% of the remaining milestones M07–M10 on time (M01–M05 were late)", "Milestone table (§10) and the LMS submission records"],
    ], widths=[1.4, 4.0, 5.4, 4.7], size=9, caption="Quality objectives")
    r.p("The release criteria of version 1.0 are QO-01 to QO-05. The defect estimate of the plan (about 120 defects: 20 in reviews, 30 in unit tests, 25 in integration tests, 35 in system tests and 10 in acceptance tests) is used to judge whether a test stage finds fewer defects than expected, which usually means that its testing is too shallow.")

    # ------------------------------------------------------------------ 2
    r.h2("2. Tasks & Estimation")
    r.p("The tasks come from the work packages WP1–WP6 of Report 1 §8 and are listed per feature in the two-level work breakdown structure of Table %d. **Method:** each task is classified as Simple, Medium or Complex and estimated in person-days (one person-day = eight hours of one member) by analogy with the actual effort of the October prototypes. The items marked “added” were added for the work of 15–25/11/2026, including the social feature and the membership asked for at Review 1; their effort was estimated from the size of their commits and must be confirmed by the owners. The estimates do not separate work done with AI coding assistants; the assistants were used for boilerplate code and first drafts of documents (§8). The owners of a task are the members responsible for it." % r.next_table())
    rows, sub = [], []
    for gid, gname, items in groups:
        s = sum(i[3] for i in items)
        sub.append(len(rows))
        rows.append(["**%s %s**" % (gid, gname), "", "**%d**" % s, "", ""])
        for iid, iname, cx, md, owner in items:
            method = "Commit size (added)" if iid in ADDED else "Analogy"
            rows.append(["", "%s %s" % (iid, iname), "%d (%s)" % (md, cx), method, owner])
    rows.append(["**Total**", "", "**%d**" % total, "", ""])
    sub.append(len(rows) - 1)
    r.table(["Work package / Feature", "Task", "Estimate (person-days)", "Method", "Owner"], rows,
            widths=[3.4, 7.1, 2.0, 1.7, 1.3], size=8, sub_rows=sub, caption="Tasks and estimation (work breakdown structure)")
    r.p("The estimate covers %d tasks (%d Simple, %d Medium and %d Complex) and totals **%d person-days**, of which %d person-days are the added items. **Team capacity** is four members × 14 weeks × 5 working days = 280 person-days, so the plan is **%d person-days over capacity**. What is deferred to absorb the overrun is decided at the planning of Iteration 6; the first candidate is FE-10 (expert review), which is not part of the core workflows." % (sum(counts.values()), counts["Simple"], counts["Medium"], counts["Complex"], total, added, total - 280))
    load = collections.Counter()
    for _, _, items in groups:
        for _, _, _, md, owner in items:
            people = [k for k, _ in NAMES] if owner == "All" else [x.strip() for x in owner.split(",")]
            for p in people:
                load[p] += md / len(people)
    cap = 14 * 5
    r.p("The load per member (Table %d) is uneven: until Iteration 4 the two most loaded members worked beyond the planned hours, which is one reason why documents were late. The corrective action for Iterations 5 and 6 assigns new work first to Huỳnh Trung Kiên and Trần Nguyễn Hiếu Thuận – system and acceptance testing, test data and seed accounts, the remaining UI defects, the admin web and the documents – while Nguyễn Văn Thành Đạt and Nguyễn Gia Huy review it and fix the defects in the modules only they know." % r.next_table())
    r.table(["Member", "Estimated effort of owned tasks (person-days)", "Capacity (person-days)", "Load"],
            [[full, "%.1f" % load[k], str(cap), "%.0f%%" % (load[k] * 100.0 / cap)] for k, full in NAMES] +
            [["**Total**", "**%.0f**" % sum(load.values()), "**%d**" % (cap * 4), "**%.0f%%**" % (sum(load.values()) * 100.0 / (cap * 4))]],
            widths=[5.0, 4.6, 3.2, 2.7], size=9, sub_rows=(4,), caption="Estimated load per member")

    # ------------------------------------------------------------------ 3
    r.h2("3. Schedule & Iterations")
    r.p("The team works in two-week iterations; each iteration starts with planning from the backlog in the tracking workbook and ends with a demonstration to the team and, at review weeks, to the supervisor. Week 1 starts on Monday 07/09/2026. The iterations in Table %d are reconstructed from the repository history: the architecture changed three times (Netcode for GameObjects prototype → Photon Fusion in shared mode → authoritative dedicated server; local JSON files → Web API and PostgreSQL), which explains why the early milestones were late. The gate of an iteration is the course milestone due at its end (§10)." % r.next_table())
    it = pkv.old_table("gen_r2", "Iterations and actual progress")["rows"]
    goals = {
        "It-0": ("Proposal registered; team, repository and tools ready", "M01 Report 1 (13/09) – late, 06/11"),
        "It-1": ("Unity project with camera and rigged characters running", "M02 Report 2 (20/09) – late, 06/11"),
        "It-2": ("A singles bot match with the rules is playable end to end", "M03 Report 3 (27/09) and M04 Report 4 (11/10) – late, 06/11"),
        "It-3": ("An online match through Photon Fusion with accounts on the Web API", "M05 Software Package 1 / Review 2 (25/10) – 2 days late"),
        "It-4": ("A match on the dedicated server and coaching after a drill, deployed on staging", "M06 Software Package 2 (08/11) – on time"),
        "It-5": ("WF-01 to WF-04 run end to end on staging with the defect fixes", "M07 Software Package 3 / Review 3 (22/11) – late, not closed on 01/12"),
        "It-6": ("Acceptance scenarios DS-01a to DS-04b pass on the release package", "M08 Full package (06/12), M09 Report 6 (13/12), M10 Report 7 and defence (20/12)"),
    }
    rows = []
    for name, dates, results, status in it:
        key = name.split()[0]
        g, gate = goals[key]
        if key == "It-6":  # status on 01/12/2026
            results = results + "; started 30/11: retest of main @ 2d3c2b9 on staging and in CI (Report 5 v2.1), committee review of the reports (v2.2)"
            status = "In progress"
        rows.append([name, dates, g, results + " (%s)" % status, gate])
    r.table(["Iteration", "Dates", "Demo goal", "Main items", "Gate"], rows, widths=[2.0, 2.0, 3.0, 6.3, 2.2], size=8,
            caption="Iterations")
    r.p("Figure %d places the iterations and the course milestones, including the deadlines of Reports 1–7, on the calendar; the red line marks the status date of the schedule (25/11/2026). The schedule is kept in MS Project XML (Doc/Project_report/Report/PickleVerse_Project_Schedule.xml); the team leader updates it and the supervisor sees it at the review meetings." % r.next_figure())
    r.figure("r2_gantt.png", "Gantt chart: iterations It-0 to It-6, the milestones M01–M10 with the deadlines of Reports 1–7, and the status date", width_cm=15.5)

    # ------------------------------------------------------------------ 4
    r.h2("4. Team & Responsibilities")
    raci = pkv.old_table("gen_r2", "Responsibility assignment matrix")
    r.p("Table %d assigns every work item and deliverable. D = Do (the one accountable member who does the work), R = Review, S = Support, I = Informed; every row has exactly one D, and the reviewer is never the doer. Each member owns one core workflow, which that member demonstrates at the reviews; the workflow owners and supporting members follow BM04. Workflow ownership is an accountability for acceptance, not a measure of implementation effort: the repository history shows that Nguyễn Gia Huy and Nguyễn Văn Thành Đạt wrote most of the code (Report 7 §VIII.4)." % r.next_table())
    rows = [[row[0].replace("Workflow W0", "WF-0")] + row[1:] for row in raci["rows"]]
    r.table(["Work item", "Huỳnh Trung Kiên (SE184454)", "Nguyễn Văn Thành Đạt (SE184450)", "Nguyễn Gia Huy (SE184439)", "Trần Nguyễn Hiếu Thuận (SE184471)"],
            rows, widths=[6.3, 2.3, 2.3, 2.3, 2.3], size=8.5, caption="Responsibility assignment (RACI)")

    # ------------------------------------------------------------------ 5
    r.h2("5. Resources, Tools & Infrastructure")
    r.table(["Category", "Tool / resource", "Purpose", "Version / plan"], [
        ["Game engine", "Unity Editor and Unity CLI", "Game client, dedicated server build, EditMode tests", "Unity 6000.6.4f1 since 29/11/2026 (6000.6.2f1 before 65d484e)"],
        ["Game libraries", "Photon Fusion; Unity Behavior; Input System; uGUI", "Real-time sessions; bot behaviour graph; input; interface", "Fusion 2.1.3 (Photon free plan); Behavior 1.0.16"],
        ["Backend", "ASP.NET Core Web API with Npgsql Entity Framework Core", "Accounts, progress, matches, content, moderation, payments", ".NET 10"],
        ["AI service", "Python FastAPI with scikit-learn", "Coaching rule engine and gated tier model", "Python 3.12"],
        ["Admin web", "React, TypeScript, Vite, React Query", "Administration web application", "React 18, TypeScript 5, Vite 5"],
        ["Data", "PostgreSQL; Redis; S3-compatible object storage", "Relational data; queue, leases, presence, cache; replays and post videos", "PostgreSQL 16; Redis 7.4"],
        ["External services", "Photon Cloud; Gmail SMTP; PayOS", "Session relay; verification e-mails; membership payment", "Team accounts"],
        ["IDE", "Visual Studio Code, Visual Studio, pgAdmin 4, Docker Desktop", "Code, database administration, local containers", "Current versions on the members' PCs"],
        ["Art and audio", "Blender; Meshy AI; Figma", "Rigging and animation; base character meshes; interface mock-ups", "Web service (Meshy)"],
        ["Diagramming and documents", "PlantUML with Graphviz (activity, use case, class, screen-flow diagrams and Gantt chart); Python with Pillow in the notation of Visual Paradigm (architecture, deployment, ERD, sequence and state machine diagrams); Microsoft Word and Excel; python-docx", "UML diagrams and ERDs; reports and workbooks; report generators", "PlantUML 1.2026.10"],
        ["Version control", "Git and GitHub (repository Tad-Min/PickleVerse)", "Source code, documents, pull requests", "Public repository"],
        ["CI / hosting", "GitHub Actions; Docker and Docker Compose; Docker Hub; staging host tad-min.io.vn with Caddy", "Plan, check, build, publish and deploy jobs; container images; HTTPS reverse proxy", "Ubuntu 24.04 host; Docker Hub repository tadminm/pickelverse"],
        ["Testing", "Unity Test Framework; IntegrationChecks console harness; pytest; Swagger UI", "Unit, integration, API and load tests", "k6 v2.4.0 for the load test (NFR-03, Report 5 EV-26, EV-27); formerly planned for the load test (NFR-03)"],
        ["Project management", "Tracking workbook (WBS, Backlog, Issues, Defects, Q&A) and MS Project XML schedule", "Backlog, progress, issues, defects, meeting questions", "Doc/Project_report/Report"],
        ["AI assistant", "OpenAI Codex (coding agent)", "Code suggestions, refactoring, test drafts, CI/CD scripts", "Codex 6.2 sol"],
        ["AI assistant", "Anthropic Claude Code", "Code suggestions for game UI and defect fixes; report generators and first drafts of documents; test runs and evidence write-ups", "Claude Opus 5.5"],
        ["Devices", "Members' Windows PCs; no Android test phone yet; no GPU server", "Development and Windows tests; the Android device test is pending (R-06)", "Reference PC of NFR-02 not yet available"],
    ], widths=[2.4, 4.4, 5.0, 3.7], size=8.5, caption="Resources, tools and infrastructure")

    # ------------------------------------------------------------------ 6
    r.h2("6. Risks")
    old = {row[0]: row for row in pkv.old_table("gen_r2", "Project risks")["rows"]}
    pick = [("R-01", "1"), ("R-02", "2"), ("R-03", "3"), ("R-04 (AI)", "7"), ("R-05", "16"), ("R-06", "12"), ("R-07", "17"), ("R-08", "18")]
    r.p("Table %d lists the eight project-specific risks with the highest impact that are still open; R-04 is caused by the use of AI assistants. Likelihood and impact are High, Medium or Low; the owner is named in the mitigation. Risks are reviewed in the weekly tracking meeting, and a risk that occurs is recorded as an issue in the Issues sheet of the tracking workbook. The other eleven risks of Report 2 v1.7 (Table 5) stay in that register: Photon free plan, Unity tests outside CI, database reset, scarce data for the AI tier model, latency, schedule slip, single staging host, membership paywall, the closed CI risk, moderation of user content and payment checks outside the pipeline." % r.next_table())
    rows = []
    for new_id, k in pick:
        _, desc, impact, poss, trigger, resp, owner = old[k]
        rows.append([new_id, desc, poss, impact, resp + " (owner: %s)" % pkv.SHORT.get(owner, owner), trigger])
    r.table(["ID", "Risk", "Likelihood", "Impact", "Mitigation", "Signal"], rows,
            widths=[1.3, 4.8, 1.5, 1.2, 4.4, 2.3], size=7.5, caption="Risks")

    # ------------------------------------------------------------------ 7
    r.h2("7. Verification & Validation")
    r.label("Definition of Done", "A backlog item is done when (1) its code is in the main branch, (2) its unit tests pass and the existing EditMode and Python suites still pass, (3) the related API, database and UI changes are consistent with src/Database.sql and the API clients, (4) it works on the staging server after a green CI run, and (5) Reports 3, 4 and 5 and the test cases are updated.")
    r.label("Review and merge", "The rule planned from Iteration 5 is that every change goes through a pull request with one reviewer and a green CI run. In practice most commits are still pushed directly to main: pull requests #2 to #6 were opened and merged on 21/11/2026 by the repository owner, #7 (admin shop items) on 25/11/2026 and #8 (Blue Phoenix paddle) on 26/11/2026 by their authors, all without a recorded review (GitHub API, 01/12/2026); #9 (new tests and CI jobs, 01/12/2026) is open. Coding rules are written in AGENTS.md: the layered backend (API → Services → Repositories → Entities), data access only through the unit of work, ApiResponse<T> envelopes, one schema source (src/Database.sql) and no secrets in source files.")
    r.label("Automated CI gates", "On each push to main the GitHub Actions workflow dockerhub.yml plans the checks that the changed files need, runs the IntegrationChecks groups against PostgreSQL and Redis, the FastAPI tests and the admin web type check, builds the Unity Linux dedicated server, publishes the changed images to Docker Hub, smoke-tests the four image digests and deploys them to staging after a verified database dump. The Unity EditMode suite is run with the Unity CLI before each merge and its result file is stored with the commit hash (753 tests passed on main @ 3a4457a on 26/11/2026, EV-22; 756 on main @ 2d3c2b9 on 01/12/2026, EV-23). Pull request #9 (01/12/2026) adds a CI job that runs the suite with game-ci/unity-builder (753 tests, EV-31) and seven IntegrationChecks groups (EV-30, EV-34); they become CI gates of main only when the pull request is merged.")
    r.label("Document reviews", "Each report section is written by its owner (D in the RACI table of §4) and reviewed by the member marked R against the code and the test results before submission; the supervisor reviews the reports at the review meetings.")
    r.label("Iteration demos and acceptance", "Each iteration ends with a demonstration of its demo goal (§3). Acceptance is the run of the four core workflows end to end on staging with their main and exception scenarios DS-01a to DS-04b (BM04), recorded in Report 5 §6.")

    # ------------------------------------------------------------------ 8
    r.h2("8. AI Usage & Verification Policy")
    r.p("Table %d states for each activity the AI tool, what it is used for, who verifies the output and how. The rule for every activity is the same: the member who uses the tool reviews the whole output before it is committed, generated code must pass the existing automated tests, and figures quoted in reports are taken from real runs." % r.next_table())
    r.table(["Activity", "AI tool", "Used for", "Verified by", "Verification method"], [
        ["Requirements writing", "Anthropic Claude Code (Claude Opus 5.5)", "First drafts of the requirement text of Reports 1 and 3 from the code, the proposal and BM04; checks of the reports for issues", "Nguyễn Gia Huy", "Text read in full against the product and the source; requirements checked against the test cases of Report 5"],
        ["Code generation", "OpenAI Codex (Codex 6.2 sol)", "Web API layering and EF Core model, dedicated-server and multiplayer fixes, AI coaching rules, GitHub Actions and Docker Hub release scripts", "Nguyễn Văn Thành Đạt", "Diff reviewed; IntegrationChecks, FastAPI tests and the EditMode suite run before commit; results noted in Remember/PickleVerse_Codex_Handover.md"],
        ["Code generation", "Anthropic Claude Code (Claude Opus 5.5)", "Lobby, menu, HUD and match-result screens; defect fixes (D-02 to D-34); ready check, art direction, shaders and paddle effects, coaching panel, referee calls, surrender, admin shop items", "Nguyễn Gia Huy", "Every change reviewed and retested by the member (EV-15 to EV-21); CI pipeline green before deployment"],
        ["Test generation", "OpenAI Codex; Anthropic Claude Code", "Drafts of EditMode tests and IntegrationChecks groups; test runs and evidence write-ups", "Nguyễn Văn Thành Đạt; Nguyễn Gia Huy", "Tests read and run; a new test must fail without the change it protects; results stored with the commit hash"],
        ["Diagrams / documents", "Anthropic Claude Code (Claude Opus 5.5)", "PlantUML sources, report generators (python-docx, openpyxl) and first drafts of Reports 1–7", "Nguyễn Gia Huy; Huỳnh Trung Kiên", "Figures recomputed from the test-case lists and the repository; diagrams compared with the code; text read in full"],
        ["3D assets", "Meshy AI (web service)", "Base meshes and animation clips of the player characters from text prompts (Doc/Proccess/duration_animation.md)", "Nguyễn Gia Huy; Trần Nguyễn Hiếu Thuận", "Rigging, retargeting and timing corrected in Blender; checked in matches and in the tutorial"],
    ], widths=[2.3, 2.6, 4.4, 2.2, 4.0], size=8, caption="AI usage and verification")
    r.p("**Activities without AI.** Scope and priority decisions, the workflow ownership and acceptance of results are made by the team and the supervisor. No AI tool is declared in the project records for the admin web work of Huỳnh Trung Kiên, the music and sound effects, or the user-interface and test-lead work of Trần Nguyễn Hiếu Thuận. AI inside the product (the coaching service) is specified in Report 3 §4.6 and is not part of this policy.")

    # ------------------------------------------------------------------ 9
    r.h2("9. Version Control Strategy")
    r.bullets([
        "**Repository and structure.** One public GitHub repository, Tad-Min/PickleVerse: the Unity client and dedicated server in `My project/`, the Web API, AI service, admin web and tests in `src/`, deployment files in `deploy/` and the Docker Compose files, the CI workflow in `.github/workflows/dockerhub.yml`, and the documents in `Doc/`.",
        "**Branching.** Members commit to `main`; feature branches are used occasionally (`realtime-AI-response` for the coaching work, `claude/…` branches for pull requests #7 and #8, `test/api-lifecycle-editmode-ci` for pull request #9 of 01/12/2026, open when these reports were issued). The planned rule is a branch `feature/<item-id>-<short-name>` or `fix/<defect-id>` merged through a pull request with one reviewer and a green CI run; it has been followed only for pull requests #2 to #9 and without reviewers.",
        "**Commit rules.** Commit messages follow Conventional Commits (`feat:`, `fix:`, `test:`, `docs:`, `art:`) and name the defect or backlog item; the rule is not enforced (51% of the commits on main used it on 25/11/2026). A commit that changes only documents is marked `[skip ci]`, because every push to main is built and deployed.",
        "**Protection of main.** Main is not protected by a branch rule; the CI pipeline runs on every push and the deploy job skips a release when main already has a newer commit. A red run is fixed before the next merge.",
        "**Tags.** No tags are used yet; the review packages are to be tagged `review-3` and `v1.0`, and the Review 2 package retrospectively at the commit of 27/10/2026.",
        "**Documents and diagram sources.** Reports, workbooks and their generators are in `Doc/Project_report` (`Report_v2` for this version, `Report` for v1.x); every diagram is generated from text: PlantUML sources in `diagrams/src`, or the Python scripts `build/vpdraw.py`, `vparch.py`, `diagrams_vp.py` and `vpstate.py` for the figures in the notation of Visual Paradigm (the sequence diagrams are read from their PlantUML sources), so each figure can be regenerated and reviewed as text.",
        "**Secrets.** Connection strings, the JWT key, SMTP, Photon, PayOS and service keys are supplied through environment variables and the server `.env` file. Until 13/11/2026 development credentials were committed in `appsettings.json` (defect D-17); commit be556a1 removed them, but the old values remain in the history of the public repository and must be rotated (R-02).",
        "**Backup.** GitHub holds the repository; Docker Hub holds every released image; the deployment takes a database dump before each release and checks it with pg_restore, on the same host, so an off-host daily backup is still open (risk register: single staging host).",
        status_text(),
    ])

    # ------------------------------------------------------------------ 10
    r.h2("10. Deliverables & Delivery Instructions")
    ms = pkv.old_table("gen_r2", "Project deliverables and milestones")["rows"]
    r.p("Table %d lists the course milestones with their due date and actual status; the deliverables are the same as in Report 1 §7. Documents are delivered as Word files with PDF exports through the FPT University LMS one day before each deadline; software is delivered as the repository at a named commit, the Docker Hub images and the game client builds (Report 6 §1)." % r.next_table())
    rows = []
    status_v22 = {  # status on 01/12/2026 (committee review v2.2)
        "M07": ("Late", "not closed on 01/12/2026", "the retest of 01/12/2026 (Report 5 v2.1, EV-23 – EV-34) replaces the system and load tests of this package"),
        "M09": ("In progress", "v2.5 of 03/12/2026", "user guide shows the interface of main @ 2d3c2b9 and of the release candidate 95add70 in every game screenshot; to be confirmed with the build used at the defence"),
    }
    for mid, name, due, actual, status, notes in ms:
        if mid in status_v22:
            status, actual, notes = status_v22[mid]
        fmt = "Word + PDF" if name.startswith("Report") else "Repository commit, images, builds; Word + PDF updates"
        rows.append(["%s %s" % (mid, name), due, fmt, "FPT University LMS; GitHub", "%s (%s)%s" % (status, actual, ("; " + notes) if notes else "")])
    r.table(["Deliverable", "Due", "Format", "Delivery channel", "Status"], rows, widths=[4.2, 1.8, 2.6, 2.2, 4.7], size=8,
            caption="Deliverables and delivery")
    r.p("The SEP490 v2 version of Reports 1–7 and of the two test workbooks is delivered in Doc/Project_report/Report_v2 (01/12/2026).")

    # ------------------------------------------------------------------ 11
    r.h2("11. Project Records")
    base = pkv.REPO_URL + "/blob/main/"
    r.p("The project records are kept in the repository and generated or exported by tools; Table %d links them instead of copying their content." % r.next_table())
    r.table(["Record", "Tool", "Link"], [
        ["Progress status", "Tracking workbook, sheets WBS and Backlog (30 backlog items); MS Project XML schedule (96 tasks)", base + "Doc/Project_report/Report/PickleVerse_Project_Tracking.xlsx; " + base + "Doc/Project_report/Report/PickleVerse_Project_Schedule.xml"],
        ["Meeting records", "Tracking workbook, sheet Q&A (questions and decisions of the supervisor meetings)", base + "Doc/Project_report/Report/PickleVerse_Project_Tracking.xlsx"],
        ["Change requests", "Backlog item PB-22 for CR-01 (membership); Report 1 §10", base + "Doc/Project_report/Report/PickleVerse_Project_Tracking.xlsx"],
        ["Defect register", "Tracking workbook, sheet Defects (49 defects up to 25/11/2026; D-50 of 01/12/2026 and D-51 of 02/12/2026 in Report 5 §4); Test Cases workbook; Report 5 §4", base + "Doc/Project_report/Report/PickleVerse_Project_Tracking.xlsx; " + base + "Doc/Project_report/Report_v2/SEP490_Report5_Test_Cases.xlsx"],
        ["Issues", "Tracking workbook, sheet Issues (20 issues); GitHub issue #1", base + "Doc/Project_report/Report/PickleVerse_Project_Tracking.xlsx; " + pkv.REPO_URL + "/issues"],
        ["Pull requests and CI runs", "GitHub pull requests #2–#9; GitHub Actions runs of dockerhub.yml", pkv.REPO_URL + "/pulls?q=is%3Apr; " + pkv.REPO_URL + "/actions"],
        ["Review forms", "Review 2 forms BM01–BM04 and the review notes of 25/11/2026", base + "Doc/Project_report/Review"],
    ], widths=[2.8, 5.6, 7.1], size=8.5, caption="Project records")
