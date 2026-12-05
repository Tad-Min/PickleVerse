"""Report 3 – Software Requirement Specification (SEP490 v2). Content from Report 3 v1.7 and BM04 V1.0."""
import re

import old3
import pkv
import r3_data as D

TITLE = "Report 3 – Software Requirement Specification"
TEMPLATE = "SEP490_Report3_Software_Requirement_Specification_v2.docx"
OUT = "SEP490_Report3_Software_Requirement_Specification.docx"
H1 = "II. Software Requirement Specification"

V2_ROW = ("01/12/2026", "M", "Nguyễn Gia Huy",
          "v2.0 – Moved to the SEP490 v2 template (ISO/IEC 29110-5-1-2:2025): business glossary; actors with goals and "
          "frequency; BR-01 to BR-66 classified with type, source, enforcement and exceptions; business flows with the BR "
          "at every decision; use-case list with the core workflow and full specifications of the core-workflow use cases; "
          "FR-01 to FR-36 as one statement each with MoSCoW priority and Given/When/Then; lifecycles of the training "
          "attempt, game match and player report; NS-01 to NS-22; AI features; UI-01 to UI-50; external interfaces; "
          "NFR-12 consolidated into NFR-01 to NFR-08 (ISO/IEC 25010); constraints C-01 to C-08; traceability BR → UC → FR → UI.")

REFERENCES = [
    'USA Pickleball, "Official Rulebook 2024." https://usapickleball.org/what-is-pickleball/official-rules/ (accessed 11 Nov. 2026).',
    'K. E. Wiegers and J. Beatty, Software Requirements, 3rd ed. Microsoft Press, 2013.',
    'ISO/IEC 25010:2023, Systems and software engineering – Systems and software Quality Requirements and Evaluation (SQuaRE) – Product quality model.',
    'Photon Engine, "Fusion 2 Documentation." https://doc.photonengine.com/fusion/current (accessed 11 Nov. 2026).',
]

CORE_FR = ["FR-01", "FR-02", "FR-03", "FR-04", "FR-05", "FR-06", "FR-07", "FR-08", "FR-09", "FR-10", "FR-11", "FR-12",
           "FR-13", "FR-14", "FR-15", "FR-16", "FR-17", "FR-18", "FR-19", "FR-20", "FR-21", "FR-23", "FR-24", "FR-25",
           "FR-26", "FR-27", "FR-28", "FR-29", "FR-30", "FR-31", "FR-32"]


def changes():
    return pkv.old_changes("gen_r3") + [V2_ROW, ("02/12/2026", "M", "Nguyễn Gia Huy", "v2.2 – Committee review: state machines of §4.4 redrawn in the notation of Visual Paradigm with the transition IDs TR-01 – TR-17, which are also added to the transition tables; activity diagrams WF-01 and WF-03 split into two parts and WF-02, the overall flow and the use case overview made readable at ≥ 6 pt; AI-04 drill ranker (MiniLM) added to §4.6; BR-44 allows a direct decision from PENDING; BR-50 refers to NFR-04."), ("02/12/2026", "M", "Nguyễn Gia Huy", "v2.3 – Second committee review: no change of requirements; the corrected NFR references of v2.2 are kept."), ("02/12/2026", "M", "Nguyễn Gia Huy", "v2.4 – Goals of Email Service, Photon Cloud, PayOS and the time actor (Background workers) in §2; the time actor described from the hosted services of the Web API (matchmaking and the mission cycle run on requests); verification codes are sent during the request and reset codes through the mail queue; the sentence on Figma removed from §5."), ("03/12/2026", "M", "Nguyễn Gia Huy", "v2.5 – Context diagram and §6: the S3-compatible object store is a container of the system, not an external system (three external systems; the S3 API is an internal interface); MSG28 quotes the offline banner as implemented; ranked singles are paired by the API when a search is polled (there is no matchmaking worker); §4.4 states how each lifecycle state is stored. The dedicated server sends heartbeats every 5 seconds on a 45-second lease (DedicatedWorker, DedicatedServerSettings); 8 seconds is the heartbeat of the clients.")]


def expand_ids(text, prefix):
    """'UC-01 to UC-08, UC-79' → ['UC-01', …, 'UC-08', 'UC-79']; also 'BR-09 to BR-14'."""
    out = []
    for a, b in re.findall(r"%s-(\d\d)\s*(?:to|–)\s*%s-(\d\d)" % (prefix, prefix), text):
        out += ["%s-%02d" % (prefix, n) for n in range(int(a), int(b) + 1)]
    out += re.findall(r"%s-\d\d" % prefix, text)
    seen, res = set(), []
    for x in out:
        if x not in seen:
            seen.add(x)
            res.append(x)
    return sorted(res)


def fr_brs(f):
    return expand_ids(f["labels"].get("Business rules", ""), "BR")


def feature_of(fr):
    for fid, _, frs, *_ in pkv.OLD3.TRACE:
        if fid.startswith("F") and fr in expand_ids(frs, "FR"):
            return fid
    return None


def wf_of_fr(fr):
    f = feature_of(fr)
    return pkv.FEATURE[f][4] if f else None


def write(r, h1=H1, refs=True):
    frs = old3.frs()
    ucs = old3.ucs()
    uc_by_fr = {}
    for u in ucs:
        for fr in expand_ids(u["fr"], "FR"):
            uc_by_fr.setdefault(fr, []).append(u["id"])
    uc_actor = {u["id"]: u["actors"] for u in ucs}
    screens = pkv.old_table("gen_r3", "Screen descriptions")["rows"]
    ui_by_fr = {}
    for row in screens:
        n = int(row[0])
        for fr in re.findall(r"FR-\d\d", D.UI_LINK[n][1]):
            ui_by_fr.setdefault(fr, []).append("UI-%02d" % n)

    r.h1(h1)
    # ================================================================== 1
    r.h2("1. Introduction")
    r.p("**Purpose.** This specification states what release 1.0 of PickleVerse must do and how well, so that the team can design it (Report 4), test it (Report 5) and demonstrate it at the defence. It is written for the supervisor, the review committee and the team. **Scope.** The scope is the feature groups and the four core workflows WF-01 to WF-04 of Report 1 §5: a player learns and practises (WF-01), plays a bot and gets a tip (WF-02), plays online and saves the result (WF-03), and an administrator reviews a report and publishes a lesson (WF-04). Release 1.0 consists of five deployable parts – the Unity game client for Windows and Android, the Unity dedicated game server, the ASP.NET Core Web API with PostgreSQL and Redis, the Python AI coaching service and the React administration web application. The game and the admin web are in Vietnamese; interface labels are quoted as they appear, with their English meaning in brackets at the first occurrence.")
    r.p("The system context diagram (Figure %d) is a level-0 data flow diagram: the system is one process with no internal detail, surrounded by two human actors and three external systems, and every arrow is a named flow of data: Photon Cloud provides the real-time session and relay service, Gmail SMTP delivers one-time codes, and PayOS hosts the payment page of the membership and confirms payments. The S3-compatible object store that keeps replays and post videos runs as a container of the system (s3-storage, Report 4 §1.2), so it is part of process 0 and not an external entity." % r.next_figure())
    ctx = r.figure("r3v2_context.png", "System context diagram (level-0 data flow diagram) of PickleVerse release 1.0", width_cm=15.5)
    gl = [row for row in pkv.old_table("gen_r3", "Definitions and acronyms")["rows"]
          if row[0] not in ("API, JWT, OTP, HMAC", "BR, FR, NFR, UC, MSG", "Photon Fusion", "Dedicated server", "PayOS")]
    gl += [
        ["Lesson", "A unit of the curriculum that groups one or more drills; it is unlocked when its prerequisite lesson is passed"],
        ["Stars", "Score of a drill from 0 to 3, computed from hits and timing (BR-18)"],
        ["Mission / streak", "A daily or weekly goal with a reward; the daily streak counts consecutive days with at least one finished match"],
        ["Ranked match / ranked bot", "A match that changes Elo; a ranked bot is a computer opponent assigned when no human is found within 180 seconds"],
        ["Sanction / appeal", "A suspension or ban of an account; a restricted player's written objection to one sanction"],
        ["Replay", "The stored recording of a match that can be played back"],
        ["Surrender / forfeit", "Ending a match early with a loss: by confirmation of every human of a team, or by leaving or not returning within 30 seconds"],
    ]
    r.table(["Term", "Definition"], gl, widths=[3.6, 11.9], size=9, caption="Business glossary", first_col_bold=True)

    # ================================================================== 2
    r.h2("2. Actors & User Classes")
    act = {row[1]: row[2] for row in pkv.old_table("gen_r3", "Actors")["rows"]}
    rows = [
        ["Visitor", "Human, primary", act["Visitor"], "Create an account, sign in, recover a password, train offline on a known device", "Once per device and account; offline training whenever no connection is available"],
        ["Player", "Human, primary", act["Player"], "Learn the rules, improve technique with feedback, play bot and online matches, follow progress, meet other players", "Every play session; daily missions renew every day at 07:00"],
        ["Restricted Player", "Human, primary", act["Restricted Player"], "Understand the sanction and appeal it", "Only while a sanction is active"],
        ["Administrator", "Human, primary", act["Administrator"], "Keep accounts, content and matches in order; decide reports and appeals; read analytics; label sessions", "During moderation and content work; no fixed schedule is recorded"],
        ["Email Service", "External system, secondary", act["Email Service"], "Accept each code e-mail of the Web API (reset codes through its mail queue) and deliver it to the player's mailbox, so that the account can be verified or the password reset", "Each registration, resend and password reset"],
        ["Photon Cloud", "External system, secondary", act["Photon Cloud"], "Provide the shared lobby and the rooms of online play, and carry the match packets between the game clients and the dedicated server, directly or through its relay", "Every online room and match"],
        ["PayOS", "External system, secondary", act["PayOS"], "Take the payment of a membership order on its own page and report the order as paid, cancelled or expired through a signed webhook and the order query, so that the membership is activated only after full payment", "Each membership order and payment"],
        ["Background workers", "Time actor", "Hosted services inside the Web API process that start work without a user request, on a timer or when a job is queued: the password-reset mail queue, the AI analysis worker, the dedicated-server lease monitor, sanction expiry, analytics projection and video clean-up (§4.5)", "Finish the work that no person starts: send queued reset e-mails, analyse sessions, end matches whose server lease has expired, lift expired sanctions, keep analytics current and delete stale videos", "Continuously: AI jobs every second, leases and analytics every 5 s, sanctions every 15 s, clean-up every 10 minutes; e-mails as soon as they are queued"],
    ]
    r.table(["Actor", "Type", "Description", "Goals", "Frequency of use"], rows, widths=[2.4, 2.2, 5.0, 3.3, 2.6], size=8.5,
            caption="Actors and user classes")
    r.p("Player and Restricted Player are specialisations of Visitor and inherit the visitor use cases. The time actor stands for the behaviour that is started by the clock or by a queue instead of by a person; it is shown so that every non-screen function of §4.5 has an initiator. Matchmaking and the daily mission cycle are not background workers: pairs are formed while the searching clients poll, and the mission period is computed when missions are read or updated. **Stakeholders who are not actors:** the supervisor (Mr. Lại Đức Hùng), who approves scope changes; the review committees, who assess the product at the reviews and the defence; the team members as developers and testers. Clubs, academies and coaches are not stakeholders of release 1.0 (Report 1 §10).")

    # ================================================================== 3
    r.h2("3. Business Rules")
    r.p("Table %d lists every business rule once; requirements, use cases and tests refer to them by ID. The type follows Wiegers [2]: fact, constraint, action enabler, computation or inference. Enforcement names where the rule is checked: a hard rule is enforced by the system, a soft rule only by policy. Numeric thresholds that were spread over the feature descriptions are collected here." % r.next_table())
    rows = []
    for bid, group, text in pkv.OLD3.BR:
        t, src, enf, exc = D.BR_META[bid]
        rows.append([bid, text, t, src, enf, exc])
    r.table(["ID", "Rule", "Type", "Source", "Enforcement (hard/soft)", "Exceptions"], rows,
            widths=[1.3, 6.2, 2.1, 2.4, 1.9, 1.6], size=7.5, caption="Business rules")

    # ================================================================== 4
    r.h2("4. Functional Requirements")
    r.h3("4.1 Business Flows")
    r.p("The overall flow (Figure %d) links the four core workflows: a new player registers and learns (WF-01), plays a bot and reads the tip (WF-02), buys the membership and plays online (WF-03), and may report a misbehaving player, whom an administrator reviews; administrators also publish the lessons that players train on (WF-04). Each diagram has one lane per business actor and one lane for the system, and the business rule that decides each branch is written at the decision point." % r.next_figure())
    r.figure("r3v2_overall_flow.png", "Overall business flow of PickleVerse", width_cm=15.5, max_height_cm=23)
    flows = [
        ("WF-01 Learn and sync a drill", "r3v2_act_wf01.png", "The trigger is the start of a registration. The visitor registers, verifies the e-mail and signs in; at the first sign-in a beginner is sent to the tutorial (BR-07). The player selects an unlocked drill (BR-19) and plays all trials; online, the Web API recomputes the stars and grants the first-pass reward once (BR-18, BR-20). Offline, the completed run is stored on the device and uploaded after reconnection, and a run already applied returns DUPLICATE (BR-21). The result is a passed drill whose first reward stays saved."),
        ("WF-02 Play a bot and get a tip", "r3v2_act_wf02.png", "The trigger is the choice of a bot difficulty. The player plays rallies against the bot, whose behaviour depends on its level or the player's Elo (BR-31); the singles rules decide faults and points (BR-10, BR-14) and the match ends when a side has won two games. The result and rewards are saved (BR-29, BR-32), the telemetry is analysed and the coaching panel shows the faults and recommended drills when the analysis is ready within 90 seconds (BR-50); otherwise the player can retry. The result is a match in the history and a tip that leads to a drill."),
        ("WF-03 Play online and save the result", "r3v2_act_wf03.png", "The trigger is joining a room or starting a ranked search. Every human player must be a member (BR-58). Ranked singles pairs players by Elo or assigns a ranked bot after 180 seconds (BR-24, BR-26); ranked doubles fills free seats with ranked bots; a private room is started by its host. All required humans must accept the ready check (BR-25). The dedicated server plays the match; it ends normally, as a forfeit or surrender (BR-28, BR-66) or as interrupted (BR-48), and the Web API saves scores, Elo and rewards once (BR-23, BR-29, BR-64)."),
        ("WF-04 Review a report and publish a lesson (part 1: report, sanction and appeal)", "r3v2_act_wf04a.png", "The trigger is a report sent by a player from the match history (BR-41). An administrator reviews the evidence and replay and accepts or declines the report with a reason (BR-44); accepting may apply a suspension or ban (BR-42), which restricts the account. The restricted player can submit one appeal (BR-43); accepting it revokes the sanction. The result is a saved report decision."),
        ("WF-04 Review a report and publish a lesson (part 2: publish a lesson)", "r3v2_act_wf04b.png", "The trigger is an administrator opening a lesson draft (BR-45). The drafts of its drills are saved when the expected version matches, otherwise the editor must reload (BR-47). Publishing needs at least one drill and published prerequisites (BR-19, BR-47); the game then loads the new catalogue and shows the lesson to eligible players. The result is a published lesson that is visible in the game."),
    ]
    # v2.2: WF-01 and WF-03 are drawn in two parts and WF-02 with wrapped labels, so that the text is at least 6 pt in print
    parts = {"r3v2_act_wf01.png": [("r3v2_act_wf01a.png", "part 1: account and tutorial", 9.0), ("r3v2_act_wf01b.png", "part 2: drill and synchronisation", 15.5)],
             "r3v2_act_wf02.png": [("r3v2_act_wf02c.png", "", 15.5)],
             "r3v2_act_wf03.png": [("r3v2_act_wf03a.png", "part 1: find a match", 15.5), ("r3v2_act_wf03b.png", "part 2: play and save the result; (A) continues part 1", 15.5)]}
    for title, png, text in flows:
        r.h4(title)
        r.p(text)
        for p2, part, width in parts.get(png, [(png, "", 15.0)]):
            r.figure(p2, "Activity diagram – " + title + (" (%s)" % part if part else ""), width_cm=width, max_height_cm=20.5)

    # ------------------------------------------------------------------ 4.2
    r.h3("4.2 Use Cases")
    r.p("The 81 use cases are grouped into eight packages (P1 – P8). Figure %d gives the overview and the following figures show each package with its actors and the «include» and «extend» relationships; package P4 is drawn in three parts for readability. Table %d lists every use case with the core workflow it belongs to; a use case without a workflow belongs to an extension feature (Report 1 §5.1)." % (r.next_figure(), r.next_table() if False else r.tbl_no + 1))
    for png, cap in [("r3v2_uc_overview.png", "Use case overview by package"), ("r3v2_uc_p1_account.png", "Use cases P1 – Account and onboarding"),
                     ("r3v2_uc_p2_learning.png", "Use cases P2 – Learning and coaching"), ("r3v2_uc_p3_online.png", "Use cases P3 – Online match"),
                     ("r3v2_uc_p4a_social.png", "Use cases P4 (part 1) – History, ranking and friends"), ("r3v2_uc_p4b_economy.png", "Use cases P4 (part 2) – Missions, achievements and shop"),
                     ("r3v2_uc_p4c_feed.png", "Use cases P4 (part 3) – Social feed and messages"), ("r3v2_uc_p5_restricted.png", "Use cases P5 – Account restriction"),
                     ("r3v2_uc_p6_admin_users.png", "Use cases P6 – Admin: users and moderation"), ("r3v2_uc_p7_admin_content.png", "Use cases P7 – Admin: content"),
                     ("r3v2_uc_p8_admin_monitor.png", "Use cases P8 – Admin: monitoring and analytics")]:
        r.figure(png, cap, width_cm=15.0, max_height_cm=23 if png == "r3v2_uc_overview.png" else 19)
    rows = []
    for u in ucs:
        wfs = sorted({w for fr in expand_ids(u["fr"], "FR") for w in [wf_of_fr(fr)] if w})
        rows.append([u["id"], u["name"], u["actors"], u["desc"], ", ".join(wfs) if wfs else "–"])
    r.table(["ID", "Use case", "Actor", "Description", "Core workflow"], rows, widths=[1.3, 3.1, 2.3, 7.0, 1.8], size=8,
            caption="Use case list")
    r.p("**Use case specifications.** The use cases of the core workflows are specified below, grouped by the functional requirement that realises them so that use cases of the same pattern are specified once. Messages MSGxx are listed in §5 (Table of application messages). Use cases outside the core workflows (shop UC-41, UC-42; expert review UC-67, UC-68; social feed and messages UC-69 – UC-75; membership UC-77, UC-78) are described in Table %d and by their requirements FR-22, FR-33 to FR-36 in §4.3." % r.tbl_no)
    for code in CORE_FR:
        f = frs[code]
        ids = f["labels"].get("Related use cases", "")
        actors = sorted({a.strip() for uc in expand_ids(ids, "UC") for a in uc_actor.get(uc, "").split(",") if a.strip()})
        pre, post = D.UC_COND[code]
        normal = "\n".join("%d. %s" % (k, s) for k, s in enumerate(f["normal"], 1)) or "–"
        alt = "\n".join(x for x in f["exceptions"] if x.startswith("A")) or "–"
        exc = "\n".join(x for x in f["exceptions"] if x.startswith("E")) or "–"
        r.h4("%s – %s" % (code, f["title"]))
        r.p(f["labels"].get("Function description", ""), size=10)
        r.kv([
            ("Use case ID and name", ids),
            ("Actor", ", ".join(actors) or "Player"),
            ("Trigger", f["labels"].get("Function trigger", "")),
            ("Pre-condition", pre),
            ("Post-condition", post),
            ("Normal flow", normal),
            ("Alternative flows", alt),
            ("Exceptions", exc),
            ("Business rules", ", ".join(fr_brs(f)) or "–"),
        ], widths=(3.4, 12.1), size=8.5)

    # ------------------------------------------------------------------ 4.3
    r.h3("4.3 Functional Requirements")
    r.p("Each requirement in Table %d is one verifiable statement linked to its actor, use cases and business rules. **Must** marks the requirements of the mandatory features F01 – F18 of BM04; **Should** marks the extensions asked for at Review 1 (shop, social feed, messages, membership); **Could** marks the expert-review tool. Acceptance criteria are written as Given/When/Then and reuse the acceptance criteria and demo scenarios of BM04 where they exist." % r.next_table())
    rows = []
    for code in sorted(frs):
        f = frs[code]
        stmt, prio, acc = D.FR_REQ[code]
        ucl = uc_by_fr.get(code, [])
        actors = sorted({a.strip() for uc in ucl for a in uc_actor.get(uc, "").split(",") if a.strip() and a.strip() not in ("Email Service", "Photon Cloud", "PayOS")})
        rows.append([code, stmt, ", ".join(actors) or "Player", ", ".join(ucl) or "–", ", ".join(fr_brs(f)) or "–", prio, acc])
    r.table(["ID", "Requirement", "Actor", "UC", "BR", "Priority", "Acceptance criteria"], rows,
            widths=[1.2, 4.2, 1.6, 1.7, 1.7, 1.2, 4.5], size=7.5, caption="Functional requirements")
    r.p("Role-based permissions are given as a role × function matrix in Table %d; an X means the role can use the screen or activity." % r.next_table())
    auth = pkv.old_table("gen_r3", "Screen authorization")
    r.table(["Function", "Visitor", "Player", "Restricted Player", "Administrator"], [[a.strip()] + rest for a, *rest in auth["rows"]],
            widths=[8.3, 1.6, 1.6, 2.2, 1.8], size=8, caption="Role × function matrix")

    # ------------------------------------------------------------------ 4.4
    r.h3("4.4 Entity Lifecycle")
    r.p("Three entities have a lifecycle that decides a core workflow: the training attempt (WF-01), the game match (WF-03) and the player report (WF-04). Their states are business states; each transition names its event, its guard with the business rule, the resulting state and the actor. Every valid and forbidden transition is tested in Report 5. The other lifecycles modelled in Report 4 v1.7 (SM-01, SM-02, SM-04 – SM-07, SM-09, SM-10, SM-12 – SM-16) keep their diagrams in Doc/Project_report/Report/diagrams and their transition tests in the Test Cases workbook.")
    tr_ids = {"SM-03": ["TR-01", "TR-02", "TR-03", "TR-04", "TR-05"],
              "SM-08": ["TR-06", "TR-07", "TR-08", "TR-08", "TR-09", "TR-10", "TR-11", "TR-12"],
              "SM-11": ["TR-13", "TR-14", "TR-15", "TR-15", "TR-16", "TR-17"]}
    r.p("Each diagram labels its transitions with the IDs TR-01 – TR-17 used by the transition tables below and by the test cases of Report 5 §7; a label reads \"ID event [guard] / action\".")
    for sm, name, wf, png, trans, forb in D.LIFECYCLES:
        r.h4("%s %s (%s)" % (sm, name, wf))
        r.figure(png, "State machine – %s (%s)" % (name.lower(), sm), width_cm=15.5, max_height_cm=13,
                 source="Doc/Project_report/Report_v2/build/vpstate.py")
        ids = tr_ids[sm]
        if len(ids) != len(trans):
            raise SystemExit("transition IDs do not match the table of " + sm)
        r.table(["ID", "From", "Event", "Guard (BR)", "To", "Actor"], [[i] + list(t) for i, t in zip(ids, trans)],
                widths=[1.3, 2.1, 2.0, 6.0, 2.2, 1.9], size=8.5, caption="Transitions of the %s" % name.lower())
        r.p("**Forbidden transitions:**")
        r.bullets(forb)
        r.p("**Stored as:** " + D.LIFECYCLE_STORAGE[sm])

    # ------------------------------------------------------------------ 4.5
    r.h3("4.5 Non-Screen Functions")
    r.p("The system has scheduled workers, queue processing, an internal AI API and payment webhooks. Table %d describes each non-screen function with its trigger, input, output and business rules." % r.next_table())
    r.table(["ID", "Function", "Trigger", "Input", "Output", "BR"],
            [["NS-%02d" % k] + list(x) for k, x in enumerate(D.NS, 1)], widths=[1.2, 2.6, 3.1, 2.6, 4.6, 1.4], size=7.5,
            caption="Non-screen functions")

    # ------------------------------------------------------------------ 4.6
    r.h3("4.6 AI Feature Requirements")
    r.p("The product contains four AI features: from the AI layer of the register the technique coaching (rules over in-game telemetry), the tier estimate (a gated machine-learning model) and the adaptive bot opponent (a behaviour tree), and, since 30/11/2026, a drill ranker that reorders the recommended drills with a small sentence-embedding model. No external AI provider is used: the coaching service runs in the project's own container and the bot runs in the game client.")
    r.kv([
        ("AI feature ID and name", "AI-01 Technique coaching (FR-19, NS-11, NS-12)"),
        ("Input / output", "Input: the shot telemetry of one drill or match – timing, contact, landing and position of each shot – uploaded by the client, or by the dedicated server for online matches (BR-51). Output: every fault in the measured criteria with its number of errors and opportunities, a short summary and at most three recommended drills. The player sees the number of shots, the clean shots and their rate, the faults with their frequency per technique and one piece of advice, and can open a recommended drill."),
        ("Acceptance threshold", "Server processing ≤ 1 s at the 95th percentile and the popup within 5 s online; each rule-based finding precision ≥ 0.80 and recall ≥ 0.70 on expert-labelled holdout sessions (NFR-04)."),
        ("On error / uncertainty / timeout", "A drill is recommended only for an error with at least 5 opportunities in the current and recent sessions (BR-50); the fault is still listed. The worker retries a failed job (at most 10 attempts, 60-second lease); the panel polls for up to 90 seconds, then shows \"Phân tích chưa xong\" (analysis not finished) with **THỬ LẠI**, and the player can open the analysis later."),
        ("Human role", "The player decides whether to follow a recommendation. Administrators acting as pickleball experts label sessions (FR-33) to calibrate the rule thresholds; the service accepts only the calibration file whose hash is configured (AI_COACHING_CALIBRATION_SHA256)."),
        ("Data sent outside", "None. Telemetry stays in the project's database and its AI service; it is linked to the player account and is not sent to any external AI provider."),
    ], caption="AI-01 Technique coaching")
    r.kv([
        ("AI feature ID and name", "AI-02 Tier estimate (FR-19; BM04 F06)"),
        ("Input / output", "Input: eight features of the player's sessions (mean_abs_timing, late_rate, early_rate, kitchen_rate, momentum_rate, target_rate, recovery_rate, input_error_rate). Output: a tier – beginner, intermediate or advanced – with its confidence, shown in the coaching result."),
        ("Acceptance threshold", "The model is approved only with real expert data, at least 10 holdout players per tier, macro-F1 ≥ 0.70 and at least 0.05 above the majority baseline (NFR-04, BM04 N02)."),
        ("On error / uncertainty / timeout", "No tier is returned when the confidence is below 0.65 or the session has fewer than 20 shot opportunities; while the model is not approved, only the rule-based findings are shown (Report 1 §10, LI-05)."),
        ("Human role", "Experts label the level of sessions for training and evaluation (FR-33); the team approves the model against the gate before it is shown."),
        ("Data sent outside", "None (same service as AI-01)."),
    ], caption="AI-02 Tier estimate")
    r.kv([
        ("AI feature ID and name", "AI-03 Adaptive bot opponent (FR-13; BM04 F05)"),
        ("Input / output", "Input: the player's Elo. Output: the bot tier – beginner below 500, intermediate below 2,000, otherwise advanced (BR-31) – which sets its shot choice, aggression and error settings in a behaviour tree (Unity Behavior)."),
        ("Acceptance threshold", "With the same start data, a change of Elo or difficulty changes the shot choice, attack and error settings (BM04 F05)."),
        ("On error / uncertainty / timeout", "The fixed levels Easy, Medium and Hard are always available; the adaptive option needs the membership (BR-58)."),
        ("Human role", "The player chooses the difficulty."),
        ("Data sent outside", "None; the bot runs in the game client."),
    ], caption="AI-03 Adaptive bot opponent")
    r.kv([
        ("AI feature ID and name", "AI-04 Drill ranker (FR-19; added by commit 7aa156f of 30/11/2026)"),
        ("Input / output", "Input: the technique and error code chosen by the rules (AI-01), with the number of errors and opportunities, and the published alternative drills of that technique. Output: the same drills in a new order. The sentence-embedding model all-MiniLM-L6-v2 (ONNX Runtime, CPU) compares an English description of the error with an English description of each drill; it never adds, removes or unlocks a drill and does not change the order of the errors or the tier priority."),
        ("Acceptance threshold", "The image build runs an offline ranking check (smoke_minilm.py) and stops when it fails; the checkpoint and the tokenizer are pinned to a revision and verified by SHA-256. No accuracy threshold against expert data has been set yet; it is measured with the AI-01 holdout of NFR-04."),
        ("On error / uncertainty / timeout", "One inference runs per request and one at a time per container; a busy or unavailable ranker, or a missing model file, falls back to the rule order. /ready reports drillRanker separately from the tier model. The ranker is on by default in the Docker image and is switched off with AI_ENABLE_DRILL_RANKER=false."),
        ("Human role", "The team writes the drill and error descriptions (DRILL_PROFILES, ISSUES in minilm.py); the player chooses whether to open a recommendation."),
        ("Data sent outside", "None. The model is downloaded once at image build time from Hugging Face (Apache-2.0 licence, copied into the image); requests are processed inside the AI container."),
    ], caption="AI-04 Drill ranker")

    # ================================================================== 5
    r.h2("5. User Interface Requirements")
    r.p("The screen flows of the game client and of the admin web are shown in Figures %d and %d. Table %d lists the screens with their actor and the requirements they serve. The screens of the release build are the reference and are shown with the user guides in Report 6." % (r.next_figure(), r.next_figure() + 1, r.next_table()))
    r.figure("r3v2_screenflow_game.png", "Screen flow of the game client", width_cm=15.5)
    r.figure("r3_screenflow_admin.png", "Screen flow of the administration web application", width_cm=15.5)
    rows = [["UI-%02d" % int(row[0]), "%s (%s)" % (row[2], row[1]), D.UI_LINK[int(row[0])][0], D.UI_LINK[int(row[0])][1]] for row in screens]
    r.table(["UI ID", "Screen", "Actor", "Linked FR"], rows, widths=[1.4, 6.6, 3.3, 4.2], size=8.5, caption="Screens")
    r.p("UI-13 (Music Room) is the only screen without a functional requirement: the music player of the lobby is part of FE-06 in Report 1 but was never specified as a requirement. It is kept as a missing requirement to add in the next version rather than removed from the list.")
    r.p("**General UI requirements.**")
    ev = pkv.recorded("gen_r3")["events"]
    ui_general = next(e for e in ev if e["kind"] == "bullets" and e["items"][0].startswith("The game interface is in Vietnamese"))["items"]
    common = next(e for e in ev if e["kind"] == "bullets" and e["items"][0].startswith("Language:"))["items"]
    r.bullets(ui_general + common)
    r.p("Messages are referred to by code in the use cases; Table %d lists them with their type, context and Vietnamese text." % r.next_table())
    msg = pkv.old_table("gen_r3", "Application messages")
    r.table(["Code", "Type", "Context", "Content"], [row[1:] for row in msg["rows"]], widths=[1.4, 2.6, 4.6, 6.9], size=7.5,
            caption="Application messages")

    # ================================================================== 6
    r.h2("6. External Interfaces")
    r.p("Each row of Table %d matches an arrow of the context diagram (Figure %d) or a device the client depends on." % (r.next_table(), ctx))
    r.table(["System / device", "Interface type", "Data exchanged", "Direction", "Notes"], [
        ["Photon Cloud", "Photon Fusion 2.1.3 real-time session service; UDP", "Session registration, input and state packets; relayed packets and connection events", "Both", "Protocol version 22 since 21/11/2026; dedicated servers on UDP ports from 3669"],
        ["Gmail SMTP", "SMTP with STARTTLS, port 587", "Verification and password-reset codes", "Out", "Verification codes sent during the request; reset codes from a background mail queue (NS-01)"],
        ["PayOS", "HTTPS API (x-client-id, x-api-key) with HMAC-SHA256 signatures; signed webhook to POST /api/payments/payos/webhook", "Payment request and order query; payment link, order status and webhook", "Both", "Production address api-merchant.payos.vn; the payment page opens in the player's browser (LI-14)"],
        ["Player PC", "Keyboard and mouse; Windows 10/11", "Movement, shot keys, interface input", "In", "Game controllers are not supported in release 1.0"],
        ["Android phone", "Multi-touch screen; Android 8.0+ ARM64", "Virtual joystick and shot buttons", "In", "No video picker in the Android build (LI-12)"],
        ["Administrator's browser", "HTTPS (TLS 1.3 on staging) and the game link scheme pickleverse://", "Admin web pages; one-time replay link to the installed Windows game", "Both", "Latest Chrome or Edge at ≥ 1366×768"],
    ], widths=[2.6, 3.4, 3.8, 1.5, 4.2], size=8.5, caption="External interfaces")
    r.p("Internal interfaces between the parts of the system – the REST/JSON Web API (ApiResponse envelope, JWT), the AI service API POST /v1/analyze-session (X-AI-Key), the dedicated server ↔ Web API calls (service key, HMAC-signed tickets), the SignalR social hub and the S3 API of the object store (HTTP inside the Docker network: replay manifests and chunks, MP4 videos checked with ffprobe, 20-minute playback links) – are designed in Report 4 §1.1 and §3.4.")

    # ================================================================== 7
    r.h2("7. Quality Requirements")
    r.p("Table %d gives eight measurable quality requirements classified by ISO/IEC 25010:2023 [3], including security and access control. They consolidate the twelve NFRs of Report 3 v1.7 without changing any threshold (column Earlier NFR) and carry the quality targets N01 – N06 of BM04. Where BM04 states a different target (N04: Android 9 and iOS 14; N05: AES-256 at rest), the lower target of this table is explained in Report 1 §10." % r.next_table())
    r.table(["ID", "Characteristic", "Metric", "Threshold", "Condition", "Method"],
            [[n[0], n[1] + "\n(earlier %s; BM04 %s)" % (n[6], n[7]), n[2], n[3], n[4], n[5]] for n in D.NFR_V2],
            widths=[1.2, 2.6, 2.9, 3.6, 2.8, 2.4], size=7.5, caption="Quality requirements")

    # ================================================================== 8
    r.h2("8. Constraints")
    r.p("The constraints in Table %d are imposed on the team; technology choices of the team are recorded as ADRs in Report 4 §1.3." % r.next_table())
    r.table(["ID", "Constraint", "Source"], [list(c) for c in D.CONSTRAINTS], widths=[1.2, 10.0, 4.3], size=9, caption="Constraints")

    # ================================================================== 9
    r.h2("9. Requirements Traceability")
    br_frs = {}
    for code, f in frs.items():
        for b in fr_brs(f):
            br_frs.setdefault(b, []).append(code)
    br_ns = {}
    for k, x in enumerate(D.NS, 1):
        for b in expand_ids(x[4], "BR"):
            br_ns.setdefault(b, []).append("NS-%02d" % k)
    rows = []
    gaps = []
    for bid, _, _ in pkv.OLD3.BR:
        fl = sorted(br_frs.get(bid, []))
        ul = sorted({u for fr in fl for u in uc_by_fr.get(fr, [])})
        il = sorted({i for fr in fl for i in ui_by_fr.get(fr, [])})
        if not fl:
            ns = br_ns.get(bid)
            gaps.append(bid)
            rows.append([bid, "–", "– (enforced by %s)" % ", ".join(ns) if ns else "– (no FR names this rule; see below)", "–"])
        else:
            rows.append([bid, ", ".join(ul) or "–", ", ".join(fl), ", ".join(il) or "–"])
    r.p("Table %d starts the traceability matrix BR → UC → FR → UI; Report 4 §4 adds the classes and entities, and Report 5 §7 the test cases. Every business rule appears once. A rule that no functional requirement names is enforced by a non-screen function (§4.5) or is explained after the table; every Must FR has at least one use case." % r.next_table())
    r.table(["BR", "UC", "FR", "UI"], rows, widths=[1.3, 6.0, 3.6, 4.6], size=7.5, caption="Traceability BR → UC → FR → UI")
    no_owner = [b for b in gaps if b not in br_ns]
    if no_owner:
        r.p("Rules without a requirement or a non-screen function: %s. They are enforced in the code (Report 4) and verified by the test cases that name them in Report 5, but no functional requirement of v1.7 cites them; they are recorded here as gaps to close in the next version of this specification." % ", ".join(no_owner))

    if refs:
        r.h2("References")
        r.references(REFERENCES)
