"""Report 1 – Project Introduction (SEP490 v2). Content from Report 1 v1.6, the proposal and BM04 V1.0."""
import pkv

TITLE = "Report 1 – Project Introduction"
TEMPLATE = "SEP490_Report1_Project_Introduction_v2.docx"
OUT = "SEP490_Report1_Project_Introduction.docx"
H1 = "II. Project Introduction"

REFERENCES = [
    'Tuoi Tre News, "Rapid rise of pickleball in Vietnam marked by growing pains in organization," 15 Mar. 2025. https://tuoitrenews.vn/news/sports/20250315/rapid-rise-of-pickleball-in-vietnam-marked-by-growing-pains-in-organization/85232.html (accessed 11 Nov. 2026).',
    'T. Nga, "Vietnam catches pickleball fever," VnExpress International, 23 Jul. 2024. https://e.vnexpress.net/news/life/trend/vietnam-catches-pickleball-fever-4771953.html (accessed 12 Nov. 2026).',
    'Voice of Vietnam (VOV), "Vietnam among world\'s top 10 fastest-growing pickleball nations," 12 Oct. 2026. https://english.vov.vn/en/sports/vietnam-among-worlds-top-10-fastest-growing-pickleball-nations-post1340523.vov (accessed 12 Nov. 2026).',
    'Dan Tri International, "Hanoi pickleball court owners face slump in demand," 8 Apr. 2026. https://dtinews.dantri.com.vn/print/20260408102840844.htm (accessed 12 Nov. 2026).',
    'Microsoft Store, "Pickleball Smash." https://www.xbox.com/games/store/pickleball-smash/9N4DL8WL5DV2 (accessed 11 Nov. 2026).',
    'Gematsu, "Pickleball Smash – release dates." https://www.gematsu.com/games/pickleball-smash (accessed 11 Nov. 2026).',
    'Meta Quest Store, "Eleven Pickleball," For Fun Labs. https://www.meta.com/experiences/eleven-pickleball (accessed 11 Nov. 2026).',
    'Apple App Store, "PB Vision," Pickleball Vision AI Inc. https://apps.apple.com/us/app/pb-vision/id6467020610 (accessed 11 Nov. 2026).',
    'Ministry of Sport, "AI now assisting pickleball players improve their game with the launch of PB Vision." https://ministryofsport.com/ai-now-assisting-pickleball-players-improve-their-game-with-the-launch-of-pb-vision/ (accessed 11 Nov. 2026).',
    'GFA26SE111, "PickleVerse – Capstone Project Register (proposal)," FPT University, 2026.',
]

V2_ROW = ("01/12/2026", "M", "Nguyễn Gia Huy",
          "v2.0 – Moved to the SEP490 v2 template (ISO/IEC 29110-5-1-2:2025): problems PB-01 to PB-04 with evidence, "
          "solution per problem, feature groups with the core workflows WF-01 to WF-04, quality summary, objectives "
          "OBJ-01 to OBJ-05, deliverables, work packages WP1 to WP6, applied theory and the changes from the approved "
          "register in one table. Content kept from v1.6; the exclusions LI-01 to LI-14 are split between §5.3 and §10.")

FE = None  # filled from the old Report 1 table


V21_ROW = ("01/12/2026", "M", "Nguyễn Gia Huy", "v2.1 – Baseline note: the commits of 29–30/11/2026 were tested on 01/12/2026 (Report 5 v2.1).")


def changes():
    return pkv.old_changes("gen_r1") + [V2_ROW, V21_ROW, ("02/12/2026", "M", "Nguyễn Gia Huy", "v2.2 – Committee review (Doc/Project_report/Report_v2/review): FE-10 refers to NFR-04; load-test result in the register changes (Table 12); Android APK status in the deliverables; the IDs LI-03, LI-05 – LI-08, LI-10 and LI-11 explained."), ("02/12/2026", "M", "Nguyễn Gia Huy", "v2.3 – Second committee review: baseline note on the 11 commits of 01/12/2026, the release candidate of 95add70 and defect D-51."), ("02/12/2026", "M", "Nguyễn Gia Huy", "v2.4 – Values entered by the team: project code and group (Table 1), project team without the supervisor row (Table 2), dates on which the supervisor agreed to the changes (Table 12)."), ("03/12/2026", "M", "Nguyễn Gia Huy", "v2.5 – Consistency check against main @ ab7a797 (Doc/Project_report/Report_v2/review/PKV_Xung-dot-bao-cao_20261203.md): the S3-compatible object store is a container of the system, so the context diagram has three external systems; e-mail and Web API wording; state of main after 02/12/2026 (D-51 fixed in 19dbdb1, CI runs 130 – 131 passed and deployed).")]


def write(r, h1=H1, refs=True):
    fe = pkv.old_table("gen_r1", "Major features")["rows"]
    li = {row[0]: row[1] for row in pkv.old_table("gen_r1", "Limitations")["rows"]}
    comparison = pkv.old_table("gen_r1", "Comparison")

    r.h1(h1)
    # ------------------------------------------------------------------ 1
    r.h2("1. Project Information")
    r.kv([
        ("Project name (English)", pkv.PROJECT_EN),
        ("Project name (Vietnamese)", pkv.PROJECT_VN),
        ("Project code", pkv.CODE),
        ("Group name / Class / Semester", "Group %s" % pkv.CODE),
        ("Software type (web, mobile, desktop, AI-enabled)", "AI-enabled 3D multiplayer sports game for Windows desktop and Android, with a web API, a real-time dedicated game server, an AI coaching service and an administration web application"),
        ("Repository link", pkv.REPO_URL + " (public repository)"),
        ("Running system link", "Admin web %s; Web API %s/api (HTTPS since 13/11/2026); dedicated game servers on tad-min.io.vn, UDP from port 3669. The game client is installed from the release package (Report 6 §1)." % (pkv.STAGING, pkv.STAGING)),
        ("Document folder link", pkv.DOC_URL + " (Report_v2 for these reports, Report for the v1.x reports)"),
    ], caption="Project information", widths=(4.6, 10.9), headers=("Field", "Value"))
    r.p("**Baseline of this version.** Reports 1–7 v2.1 describe the product at main @ %s (26/11/2026); Report 5 v2.1 adds the retest of main @ %s of 01/12/2026. %s" % (pkv.HEAD, pkv.ORIGIN_HEAD, pkv.post_baseline_text()))

    # ------------------------------------------------------------------ 2
    r.h2("2. Project Team")
    r.p("The team has four software engineering students and one supervisor. Each member leads one end-to-end core workflow, as committed in the Review 2 form BM04 (V1.0 of 07/11/2026), and one or more technical areas; the leader also coordinates planning, meetings and submissions. Detailed responsibilities are in Report 2 §4.")
    rows = [[n, c, role, mail, area] for n, c, role, mail, area in pkv.TEAM]
    r.table(["Full name", "Student code", "Role", "Email", "Main area"], rows, widths=[3.2, 1.9, 2.0, 4.0, 4.4],
            caption="Project team", size=9)

    # ------------------------------------------------------------------ 3
    r.h2("3. Context & Problem Statement")
    r.p("**Current situation.** Pickleball has become one of the fastest-growing recreational sports in Vietnam. Local press reported that the number of regular players nearly doubled during 2024 to about 30,000 [1], that more than 200 new courts opened in Hanoi alone in the first seven months of 2024 [2], and that Vietnam was listed among the ten fastest-growing pickleball nations by registered-player growth on the DUPR rating platform [3]. The sport attracts office workers, university students and older adults because the court is small and the basic strokes are easy to start with. The growth is not matched by structured learning: most newcomers learn by imitating other players on public courts, qualified coaches are scarce and private lessons are expensive. Recent reports that some courts in central Hanoi are now under-used [4] suggest that players who do not progress tend to drop the sport.")
    r.p("The project idea was proposed by the team members, who are themselves beginner and casual players, and was registered as a student-initiated capstone topic. The users are individual Vietnamese beginners and casual players. The proposal named pickleball clubs, academies and community sport centres only as a possible later market; the project does not target them (§10).")
    r.p("**Current alternatives.** The team studied three products that either simulate pickleball or help players improve their technique, because together they cover the three ideas that PickleVerse combines: an accessible pickleball game, a realistic training simulator and AI-based technique analysis. Pickleball Smash (1PXL Games / GameMill, 2023) is an arcade game for consoles and PC with mini-games, local multiplayer and no technique feedback [5], [6]. Eleven Pickleball (For Fun Labs) is a physics-based VR simulator for Meta Quest with a ball machine and online play [7]. PB Vision analyses filmed real games with computer vision and gives shot statistics and ratings after the game [8], [9]. Table %d compares them with PickleVerse." % r.next_table())
    r.table(comparison["headers"], comparison["rows"], widths=[3.4, 2.6, 2.6, 2.8, 4.1], size=8.5,
            caption="Comparison of existing systems with PickleVerse", first_col_bold=True)
    r.p("The problems that the product addresses are listed in Table %d. Each problem gives its cause, its impact on the player and the evidence the team has; where no survey or interview was made, this is stated." % r.next_table())
    r.table(["ID", "Problem", "Cause", "Impact", "Evidence"], [list(p) for p in pkv.PB],
            widths=[1.4, 3.0, 3.6, 3.6, 3.9], size=8.5, caption="Problems addressed by PickleVerse")
    r.p("The system context diagram in Figure %d is drawn as a level-0 data flow diagram: PickleVerse is one process (0) with no internal detail, and each arrow is a flow of data between the system and an external entity. It shows the people who use the system and the external systems it depends on: players use the game client on a PC or an Android phone, administrators use the admin web, and the system exchanges data with the Photon cloud, the Gmail SMTP service and the PayOS payment provider. Replays and post videos are kept in the system's own S3-compatible object store, a container of the deployment (Report 4 §1.2), so it is part of process 0 and is not drawn." % r.next_figure())
    r.figure("r3v2_context.png", "System context diagram (level-0 data flow diagram) of PickleVerse release 1.0: the whole system as process 0 in the centre, the external entities around it and the data that flows in each direction", width_cm=15.5)

    # ------------------------------------------------------------------ 4
    r.h2("4. Proposed Solution")
    r.p("PickleVerse is a 3D pickleball game for Windows and Android in which a player learns the official rules through an interactive tutorial, trains each core technique with short graded drills, receives technique feedback computed from the game's own shot telemetry, and applies the skills in matches against bots and other players online, with an Elo rating that pairs players of similar level. Training works offline after the first sign-in. Administrators manage accounts, lessons, matches, player reports and analytics from a web application. The product is free for learning; online play, private rooms and the adaptive bot need a one-time membership (49,000 VND through PayOS), the financing model decided after Review 1 (change request CR-01).")
    r.table(["Problem", "Solution", "Expected value"], [
        ["PB-01", "17-step tutorial; 15 lessons on 12 techniques with drills scored 0–3 stars; AI coaching after each drill and bot match that reports every detected fault with its frequency, one piece of advice and at most three recommended drills (FE-02, FE-05).", "A beginner learns the rules and controls without help and sees which fault to correct after each drill (OBJ-01, OBJ-02)."],
        ["PB-02", "Ranked singles and ranked doubles with Elo pairing, a match-found ready check and a ranked bot after 180 seconds without a human opponent; private rooms by code or invitation; friends, social feed and messages (FE-04, FE-07).", "Players of a similar level find a match within the search time and play on an authoritative server (OBJ-03, OBJ-05)."],
        ["PB-03", "Bot matches at three fixed levels and an adaptive bot; offline training after one online sign-in, synchronised exactly once on reconnection (FE-02, FE-03).", "Practice continues without a court, a partner or a connection, and no offline attempt is lost or counted twice (OBJ-04)."],
        ["PB-04", "One Vietnamese-language application on devices the players already own, with operator tools for content, moderation and analytics (FE-01, FE-09).", "Teaching, feedback and play are available in one product at no cost for learning (OBJ-01, OBJ-05)."],
    ], widths=[1.7, 8.0, 5.8], size=9, caption="Problems and the proposed solution")

    # ------------------------------------------------------------------ 5
    r.h2("5. Scope")
    r.h3("5.1 Functional Scope")
    r.p("The features are grouped by actor and subsystem in Table %d. The four core workflows WF-01 to WF-04 are the end-to-end flows committed in BM04 and demonstrated at the defence; each has a main and an exception demo scenario (Report 5 §6). MVP marks the features committed as mandatory in BM04 (F01–F18); an extension is a feature added after the registration or Review 1." % r.next_table())
    r.table(["Feature group", "Actor", "Core workflow", "MVP / Extension"], [
        ["Learning: account and onboarding, tutorial and technique training, offline training, levels, items and daily rewards (FE-01, FE-02, FE-06; F01–F04, F13, F14)", "Visitor, Player", "WF-01 Learn and sync a drill", "MVP"],
        ["Practice and coaching: bot matches, AI coaching, progress and replay (FE-03, FE-05, FE-06, FE-07; F05, F06, F11)", "Player", "WF-02 Play a bot and get a tip", "MVP"],
        ["Online play: ranked singles and doubles, private rooms, dedicated server, result and Elo, friends and leaderboard (FE-04, FE-07; F07–F10, F12)", "Player, Host, Guest", "WF-03 Play online and save the result", "MVP"],
        ["Administration and moderation: accounts and sanctions, lesson publishing, match care, player reports and appeals, analytics (FE-08, FE-09; F15–F18)", "Administrator, Player, Restricted player", "WF-04 Review a report and publish a lesson", "MVP"],
        ["Social feed, direct messages and whispers (FE-07, after Review 1)", "Player", "–", "Extension"],
        ["Expert review of AI results and dataset export (FE-10)", "Administrator", "–", "Extension"],
        ["Membership with PayOS payment (FE-11, change request CR-01)", "Player, PayOS", "– (precondition of WF-03)", "Extension"],
    ], widths=[7.6, 2.8, 3.2, 1.9], size=9, caption="Functional scope by feature group")
    r.p("The eleven major features of release 1.0 are summarised in Table %d; Report 3 refines them into use cases UC-01 to UC-81 and functional requirements FR-01 to FR-36." % r.next_table())
    r.table(["ID", "Feature", "Description"], fe, widths=[1.4, 3.0, 11.1], size=8.5, caption="Major features of PickleVerse 1.0")

    r.h3("5.2 Quality Requirements Summary")
    r.p("Five quality attributes matter most for this product. Their metrics and thresholds are written in Report 3 §7 (NFR-01 to NFR-08) and follow the quality targets N01–N06 of BM04.")
    r.bullets([
        "**Performance efficiency (time behaviour).** A rally is decided in fractions of a second: network delay or a low frame rate changes the outcome of a shot, so online round-trip time and frame rate are measured (NFR-02, N01).",
        "**Functional suitability of the AI coaching.** A wrong tip teaches the wrong technique; findings must reach agreed precision and recall, and the tier estimate is shown only after its model passes a gate (NFR-04, N02).",
        "**Reliability.** Players lose trust when a result, a reward or an offline attempt is lost or counted twice; every result is applied exactly once and online services must be available (NFR-05, N03, N06).",
        "**Security.** Online play, rankings and payments are only fair when tokens, results and payments cannot be forged; the dedicated server alone decides match outcomes (NFR-06, N05).",
        "**Interaction capability and compatibility.** The users are beginners on their own PCs and phones; they must learn the game without help, in Vietnamese, on Windows and Android (NFR-01, NFR-07, N04).",
    ])

    r.h3("5.3 Limitations & Exclusions")
    r.p("Table %d lists what a reader might expect but is not built in release 1.0, with the reason. Deviations from the registered proposal (LI-03, LI-05 – LI-08, LI-10, LI-11) are recorded separately in §10, which is why the IDs of Table %d are not consecutive. The exclusions of the BM04 form (ranked seasons, tournaments and spectators; real video, AR and a coach portal; cash payments and club tools) are included." % (r.next_table(), r.next_table()))
    excl = ["LI-01", "LI-02", "LI-04", "LI-09", "LI-12", "LI-13", "LI-14"]
    r.table(["ID", "Limitation or exclusion"], [[k, li[k]] for k in excl], widths=[1.4, 14.1], size=8.5,
            caption="Limitations and exclusions")

    # ------------------------------------------------------------------ 6
    r.h2("6. Project Objectives")
    r.p("The objectives in Table %d are measurable; their targets come from the quality targets of BM04 and the NFRs of Report 3. No current value is known for OBJ-01 to OBJ-04 because no measurement was made before the project. Report 7 §VIII.1 compares each objective with the measured result." % r.next_table())
    r.table(["ID", "Objective", "Linked problem", "Metric", "Target", "How measured"], [list(o) for o in pkv.OBJ],
            widths=[1.5, 3.3, 1.7, 3.2, 3.0, 2.8], size=8.5, caption="Project objectives")

    # ------------------------------------------------------------------ 7
    r.h2("7. Deliverables")
    r.p("The team commits to deliver the products of the registered proposal (game client, Web API, multiplayer server, AI service, admin web and technical documentation) and the documents and packages of the SEP490 course. Due dates are the course milestones of Report 2 §10; Week 1 starts on Monday 07/09/2026.")
    r.table(["Deliverable", "Format", "Location", "Due"], [
        ["Game client (Windows and Android)", "Windows 64-bit build (PickleVerse.exe); Android APK (ARM64) – no usable APK yet: the APKs of 12/11 and 14/11/2026 use protocol 18 and were never installed on a phone (Report 6 §1, risk R-06)", "Release package; source in My project/", "Full package 06/12/2026 (Week 13)"],
        ["Dedicated game server", "Unity Linux headless build in a Docker image", "Docker Hub tadminm/pickelverse (server-<release>); source in My project/", "Full package 06/12/2026"],
        ["Web API and database", "ASP.NET Core service in a Docker image; SQL script", "src/Backend; src/Database.sql; Docker Hub (api-<release>)", "Full package 06/12/2026"],
        ["AI coaching service", "Python FastAPI service in a Docker image", "src/AiService; Docker Hub (ai-<release>)", "Full package 06/12/2026"],
        ["Administration web application", "React web application in a Docker image", "src/Frontend; Docker Hub (web-<release>); " + pkv.STAGING, "Full package 06/12/2026"],
        ["Source code repository", "Git repository", pkv.REPO_URL, "Final package 20/12/2026"],
        ["Test suite and results", "Unity EditMode tests, IntegrationChecks, pytest; Test Cases and Unit Test workbooks", "src/Testing; Doc/Project_report/Report_v2", "With each package; final 06/12/2026"],
        ["Deployment package", "Docker Compose files, deployment scripts, GitHub Actions workflow", "deploy/, docker-compose*.yml, .github/workflows/dockerhub.yml", "Full package 06/12/2026"],
        ["Reports 1–7", "Word documents with PDF exports", "Doc/Project_report/Report_v2", "Report 1 13/09/2026 … Report 7 20/12/2026 (Report 2 §10)"],
        ["Defence slides", "Presentation file", "Delivered with the final package", "Week 15 (14–20/12/2026)"],
    ], widths=[3.4, 4.1, 4.6, 3.4], size=8.5, caption="Deliverables")
    r.p("No trained AI model is delivered as a separate artefact: the coaching service uses its rule engine, and its tier model stays gated until it passes NFR-04 (§10, LI-05).")

    # ------------------------------------------------------------------ 8
    r.h2("8. Work Packages")
    r.p("The work is split into six packages by product part. Each package groups the items of the work breakdown structure in Report 2 §2 and has one lead; the four workflow packages follow the workflow owners of BM04.")
    r.table(["Package", "Goal", "Output", "Lead"], [
        ["WP1 Gameplay core and art", "A playable 3D court with ball physics, shots, singles rules, characters, animation, courts, audio and the in-game interface", "Fixed-step ball simulation (120 Hz), seven shot kinds, rules engine, 20 animation clips, courts and stadium, paddles with effects, music (WBS 2.1, 3, 14)", "Nguyễn Gia Huy"],
        ["WP2 Learning (WF-01)", "A beginner registers, completes the tutorial, practises drills and synchronises offline training", "Account and onboarding, settings, tutorial, 15 lessons with drills, offline store and synchronisation, levels, items, missions and streaks (WBS 4, 5, 9)", "Trần Nguyễn Hiếu Thuận"],
        ["WP3 Practice and coaching (WF-02)", "A player plays a bot and receives a tip that leads to a drill", "Fixed-level and adaptive bots, telemetry capture, AI coaching service and panel, progress and replay (WBS 6, 8, 10.2)", "Nguyễn Gia Huy"],
        ["WP4 Online play (WF-03)", "Two or four players play a ranked or private match whose server result and Elo are saved once", "Photon Fusion session, matchmaking with ready check and bot fill, dedicated server pool, reconnection, surrender, Elo, friends, leaderboard, social feed, membership (WBS 7, 10, 16)", "Nguyễn Văn Thành Đạt"],
        ["WP5 Administration (WF-04)", "An administrator reviews a report and publishes a lesson", "Admin web: users, sanctions, progress reset, content, live matches, reports and appeals, analytics, expert review (WBS 11, 12, 13)", "Huỳnh Trung Kiên"],
        ["WP6 Platform, testing and documents", "The system is deployed, tested and documented", "Layered Web API and schema, Docker environment, CI/CD pipeline, test suites, Reports 1–7 (WBS 1, 2.2–2.4, 15)", "Nguyễn Văn Thành Đạt (platform); Trần Nguyễn Hiếu Thuận (testing); Huỳnh Trung Kiên (planning)"],
    ], widths=[2.8, 4.0, 6.1, 2.6], size=8.5, caption="Work packages")

    # ------------------------------------------------------------------ 9
    r.h2("9. Applied Theory & Practice")
    r.bullets([
        "Apply iterative and incremental development (two-week iterations with a demonstration) to the planning and delivery of the product, as declared in the register (Report 2 §3).",
        "Apply UML 2 modelling – use case, activity, state machine, class, sequence, component and deployment diagrams written in PlantUML – to the requirements and design (Reports 3 and 4).",
        "Apply the Elo rating model (K-factor 32, floor 100) to ranked matchmaking and the leaderboard (BR-23, BR-24).",
        "Apply behaviour trees (Unity Behavior) to the adaptive bot opponent, whose tier follows the player's Elo (BR-31).",
        "Apply an authoritative dedicated-server architecture with signed tickets to online matches, so that clients cannot decide results (NFR-06).",
        "Apply a fixed-step numerical simulation of ball flight and bounce at 120 Hz to obtain deterministic rallies and replays.",
        "Apply rule-based classification with a gated machine-learning tier model (scikit-learn) to technique feedback from in-game telemetry (Report 3 §4.6).",
        "Apply a layered architecture (API → Services → Repositories → Entities) with a unit of work and Entity Framework Core to the Web API (Report 4 §1).",
        "Apply ISO/IEC 29110 (Basic profile) and ISO/IEC 25010 to the structure of these reports and to the quality requirements.",
    ])

    # ------------------------------------------------------------------ 10
    r.h2("10. Changes from Approved Register")
    r.p("The registration form V1.0 is the version in the repository since 23/10/2026; it was not approved at Review 2, because the team did not attend the session (BM04 V1.0 records the conclusion Re-review) and no later version was issued. Table %d records every difference between that form and this report. The Review 1 comments were given by the committee; the last column gives the date on which the supervisor agreed to each change, as entered by the team." % r.next_table())
    A26, O02 = "26/09/2026", "02/10/2026"
    r.table(["Register item", "Original content", "New content", "Reason", "Agreed with supervisor on"], [
        ["Backend API technology", "Spring Boot (Java) or Python FastAPI", "ASP.NET Core Web API on .NET 10 (LI-08)", "The team writes C# for Unity; one language lets the IntegrationChecks compare the API with the Unity client", O02],
        ["Multiplayer technology", "Unity Netcode for GameObjects with a dedicated server", "Photon Fusion 2 (shared lobby) with an authoritative Unity dedicated server (LI-08)", "Netcode with Relay gave unstable connections in the October prototype", O02],
        ["Game UI technology", "Unity UI Toolkit", "uGUI (LI-08)", "Existing screens and assets were built with uGUI", O02],
        ["Ball physics", "Unity physics", "Custom fixed-step simulation instead of PhysX (LI-08)", "Deterministic replay and server authority", O02],
        ["Elo update", "Elo updated after each match", "Elo changes only in Ranked Singles, Ranked Bot and ranked doubles (LI-03)", "Practice and private-room results would make the rating meaningless", O02],
        ["Onboarding self-assessment", "Self-assessment with a starting-tier classifier", "One-time choice Beginner/Experienced; the tier model is gated (LI-05)", "Too little real player data to validate a classifier", O02],
        ["Platforms", "Windows 10+, Android 9.0+, iOS 14.0+", "Windows 10/11 and Android 8.0 (API 26) on ARM64; no iOS build (LI-06)", "No Apple build machine or developer account", O02],
        ["Encryption at rest", "Data encrypted at rest (AES-256)", "One-way hashing of secrets (BCrypt, SHA-256, HMAC); database, backups and replays not encrypted (LI-10)", "Not implemented in release 1.0; disk encryption of the host is planned", O02],
        ["Frame rate", "Stable 60 FPS on mid-range devices", "60 FPS on the reference PC; 30 FPS average on a mid-range Android phone (LI-11)", "Thermal budget of phones", O02],
        ["Scalability", "2,000 concurrent players and 500 concurrent live matches", "One match per game-server container; capacity equals the number of containers (LI-07). Load test of 01/12/2026: the Web API kept 0% errors but missed p95 ≤ 500 ms at 2,000 virtual users (p95 1.8 s; Report 5, EV-27)", "500 matches would need 500 containers", O02],
        ["Deployment", "GCP Cloud Run / AWS EC2 and a VM/container fleet", "One staging host (Ubuntu 24.04) with Docker Compose and Caddy, deployed by GitHub Actions", "Cost and the 14-week schedule", O02],
        ["Target customers", "Beginners and casual players; possible B2B customers (clubs, academies, sport centres)", "Individual players only; no club role (LI-02)", "Review 1 comment 6; the team confirmed that clubs are not a target", A26],
        ["Financing", "Not described; cash payments placed in a later phase", "One-time membership 49,000 VND through PayOS (CR-01, FE-11, implemented 22/11/2026)", "Review 1 comment 7 asked how the product is financed", A26],
        ["Social features", "Friends list, match history and leaderboard", "Added social feed with posts, replays and videos, likes, comments, direct messages and whispers (FE-07)", "Review 1 comment 4", A26],
        ["Match scheduling", "–", "Not adopted (LI-13)", "Review 1 suggestion; real-time play does not need appointments", A26],
        ["Expert review", "–", "Added FE-10: shot labelling and dataset export for evaluating the AI coaching", "Needed to measure NFR-04", O02],
    ], widths=[2.6, 3.2, 4.1, 3.6, 2.0], size=8, caption="Changes from the approved register")

    if refs:
        r.h2("References")
        r.references(REFERENCES)
