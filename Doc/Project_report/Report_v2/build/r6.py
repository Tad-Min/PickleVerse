"""Report 6 – Software User Guides (SEP490 v2). Content from Report 6 v1.8, updated to the baseline main @ 3a4457a."""
import os
import re

import pkv
from v2lib import V2_DIR  # noqa: F401

TITLE = "Report 6 – Software User Guides"
TEMPLATE = "SEP490_Report6_Software_User_Guides_v2.docx"
OUT = "SEP490_Report6_Software_User_Guides.docx"
H1 = "II. Release Package & User Guides"

V2_ROW = ("01/12/2026", "M", "Nguyễn Gia Huy",
          "v2.0 – Moved to the SEP490 v2 template (ISO/IEC 29110-5-1-2:2025): deliverable package with version and location of "
          "every artefact at the baseline main @ 3a4457a; system requirements; numbered installation steps; environment variables "
          "without values; demo accounts per actor without passwords; user documentation by core workflow WF-01 to WF-04 with "
          "expected results and common errors; operation and maintenance; troubleshooting. Diagrams in English.")


V21_ROW = ("01/12/2026", "M", "Nguyễn Gia Huy", "v2.1 – Windows build of main @ 2d3c2b9 (01/12/2026) added to the deliverable package; reports and workbooks v2.1.")


def changes():
    return pkv.old_changes("gen_r6") + [V2_ROW, V21_ROW, ("02/12/2026", "M", "Nguyễn Gia Huy", "v2.2 – Committee review: 25 game screenshots replaced by the interface of main @ 2d3c2b9 (01/12/2026), the others marked; Unity 6000.6.4f1 for developers; activity diagrams of WF-01 to WF-03 readable at ≥ 6 pt."), ("02/12/2026", "M", "Nguyễn Gia Huy", "v2.3 – Second committee review: deliverable package lists the release candidate built from main @ 95add70 (02/12/2026) and the CI status of main (runs 124 – 129 failed in the publish step, staging on 92c40d2); 11 more screenshots of the release candidate (window frame, offline menu, two tutorial steps, friends, leaderboard, missions, collection, three settings pages); every game screenshot now shows the new interface; Android note and pipeline status dated 02/12/2026; reference device of NFR-02."), ("02/12/2026", "M", "Nguyễn Gia Huy", "v2.4 – Link of the defence slides entered by the team (Table 1); the diagram sources include the Python drawing scripts; package version v2.4."), ("03/12/2026", "M", "Nguyễn Gia Huy", "v2.5 – State of main after the release candidate: D-51 fixed in 19dbdb1, staging runs ab7a797 (runs 130 – 131); timing feedback and offline banner quoted as in the game; the pgAdmin site pgadmin.tad-min.io.vn of the staging Caddy, which is not in deploy/linux/Caddyfile; the pipeline status of §2.2 C brought to 03/12/2026 (it still showed run 103); package version v2.5.")]


def _ev(i):
    return pkv.recorded("gen_r6")["events"][i]


def _steps_between(h4_title):
    """Numbered steps, paragraphs and figures under an old h4 heading of Report 6 v1.8."""
    ev = pkv.recorded("gen_r6")["events"]
    start = next(i for i, e in enumerate(ev) if e["kind"] == "h4" and e["text"] == h4_title)
    out = []
    for e in ev[start + 1:]:
        if e["kind"] in ("h1", "h2", "h3", "h4"):
            break
        out.append(e)
    return out


def clean(text):
    """Removes the figure and table numbers of Report 6 v1.8 and maps its section numbers to this version."""
    text = re.sub(r"\s*\((?:see )?Figures? \d+(?:\s*(?:and|–)\s*\d+)?\)", "", text)
    text = re.sub(r",? shown in Figure \d+,?", ",", text)
    text = text.replace("The variables are listed in Table 3;", "The variables are listed in the environment variables table below;")
    text = text.replace("§3.4", "§3.3").replace("(§3.1)", "(§3)")
    return text


# Screenshots of the Windows build of main @ 2d3c2b9 (new user interface, 01/12/2026) that replace the v1.8 screenshots of the
# game; captions given here replace the old ones. Game screenshots without a replacement are marked as the earlier interface.
NEW_SHOTS = {
    "01_login.png": ("v2_01_login.png", "First screen after installation – Login"),
    "29_register.png": ("v2_05_register.png", "Register screen"),
    "32_register_validation.png": ("v2_06_register_validation.png", "Validation message on the Register screen"),
    "30_verify_email.png": ("v2_07_verify_email.png", "E-mail verification with the six-digit code"),
    "31_forgot_password.png": ("v2_08_forgot_password.png", "Forgot password screen"),
    "08_lesson_catalog.png": ("v2_11_lesson_catalog.png", "Lesson catalogue (Học viện PickleVerse)"),
    "04_training_entry.png": ("v2_12_lesson_briefing.png", "Lesson briefing with target, reward and star rules"),
    "07_training_finished.png": ("v2_13_drill_result.png", "Drill result – target not reached"),
    "02_menu_offline.png": ("v3_14_menu_offline.png", "Menu in offline training mode; the Play button at the bottom left has no readable label in this build (defect D-51, fixed by 19dbdb1 after the screenshot)"),
    "33_tutorial.png": ("v3_09_tutorial_step1.png", "Tutorial – step 1 of 17: the court"),
    "34_tutorial_step.png": ("v3_10_tutorial_net_fault.png", "Tutorial – step 4 of 17: fault when the ball does not cross the net"),
    "13_social.png": ("v3_29_friends.png", "Friends drawer with the own Elo position, used to find, message and invite friends"),
    "14_leaderboard.png": ("v3_34_leaderboard.png", "Elo leaderboard"),
    "35_login_window_frame.png": ("v3_35_login_window_frame.png", "Login in a 960 × 540 window with the PickleVerse frame (title bar, – and ×)"),
    "03_progression.png": ("v2_15_progress.png", "Training progress after practising"),
    "16_mode_selection.png": ("v2_17_mode_selection.png", "Mode selection of a player without membership (locks on Đấu online and Tạo phòng)"),
    "17_bot_setup.png": ("v2_18_bot_setup.png", "Bot match setup"),
    "18_botmatch_intro.png": ("v2_19_botmatch_intro.png", "Bot match – introduction"),
    "19_botmatch_rally.png": ("v2_20_botmatch_rally.png", "Bot match – rally against the Easy bot"),
    "20_botmatch_victory.png": ("v2_21_botmatch_result.png", "Match result"),
    "21_ai_analysis.png": ("v2_22_ai_analysis.png", "AI coaching panel after a bot match"),
    "12_history.png": ("v2_23_match_detail.png", "Match detail opened from the history"),
    "48_membership.png": ("v2_25_membership_locked.png", "Membership panel opened from a locked mode"),
    "28_searching.png": ("v2_26_searching.png", "Searching for a singles opponent"),
    "49_ready_check.png": ("v2_27_ready_check.png", "Ready check after the match-found intro"),
    "27_online_lobby.png": ("v2_28_doubles_room.png", "Online lobby – doubles room with the room code and the friends column"),
    "52_surrender_ask.png": ("v2_30_surrender_ask.png", "Surrender box of the player who asked, doubles"),
    "53_surrender_partner.png": ("v2_31_surrender_partner.png", "The same request seen by the doubles partner"),
    "50_referee_calls.png": ("v2_32_referee_call.png", "Referee call after a non-volley-zone fault in a bot match"),
    "51_match_summary.png": ("v2_33_match_summaries.png", "Match summaries of a ranked 1v1 that one player surrendered: the player who surrendered (left) and the winner (right)"),
}
OLD_GAME_SHOTS = {"15_missions.png",
                  "22_shop.png", "23_collection.png", "24_settings.png", "25_settings_controls.png", "36_settings_display.png"}
NEW_DIR = os.path.join(V2_DIR, "screenshots")


def build_label(new):
    return "release candidate built from main @ 95add70, 02/12/2026" if new.startswith("v3_") else "Windows build of main @ 2d3c2b9, 01/12/2026"


def new_figure(r, new, cap):
    r.figure(os.path.join(NEW_DIR, new), cap + " (%s)" % build_label(new), width_cm=13.5, max_height_cm=9.5,
             source="Doc/Project_report/Report_v2/screenshots/" + new)


# Screens of the release candidate that illustrate Table "Other player functions" (no figure in v1.8 of this place)
OTHER_SHOTS = [("v3_15_missions.png", "Daily missions and the daily streak"), ("v3_23_collection.png", "Collection of paddle skins"),
               ("v3_24_settings.png", "Settings – overview with sign-out and quit"), ("v3_25_settings_controls.png", "Settings – key binding (PC)"),
               ("v3_36_settings_display.png", "Settings – display mode and window size")]


def _figure(r, path, caption):
    name = os.path.basename(path)
    if name in NEW_SHOTS:
        new, cap = NEW_SHOTS[name]
        new_figure(r, new, cap)
    elif name in OLD_GAME_SHOTS:
        r.figure(path, caption + " – user interface before main @ 2d3c2b9 (not yet recaptured with the new interface)", width_cm=13.5, max_height_cm=9.5)
    else:
        r.figure(path, caption, width_cm=13.5, max_height_cm=9.5)


def _emit(r, events):
    for e in events:
        if e["kind"] == "numbered":
            r.numbered([clean(x) for x in e["items"]])
        elif e["kind"] == "p":
            r.p(clean(e["text"]))
        elif e["kind"] == "figure":
            _figure(r, e["path"], e["caption"])
        elif e["kind"] == "bullets":
            r.bullets([clean(x) for x in e["items"]])


def write(r, h1=H1):
    r.h1(h1)
    # ================================================================== 1
    r.h2("1. Deliverable Package")
    r.p("Table %d lists exactly what is delivered. No release tag exists yet: every software artefact is identified by its commit, and the release will be tagged v1.0 at milestone M08 (06/12/2026) on the commit used at the defence. The reports describe the baseline main @ %s (26/11/2026); the package lists the release candidate built on %s from main @ %s, the latest commit of main when it was built. %s %s." % (r.next_table(), pkv.HEAD, pkv.RC["built"], pkv.RC["commit"], pkv.post_baseline_text(), pkv.RC["ci"]))
    r.table(["Artefact", "Version / tag", "Location", "Notes"], [
        ["Source code – Unity game client and dedicated server", "main @ %s (no tag)" % pkv.RC["commit"], pkv.REPO_URL + " – My project/", "Unity 6000.6.4f1 (6000.6.2f1 until 65d484e of 29/11/2026); 15 runtime assemblies"],
        ["Source code – Web API", "main @ %s" % pkv.RC["commit"], "src/Backend", "ASP.NET Core on .NET 10, 4 projects (API, Services, Repositories, Entities)"],
        ["Source code – AI coaching service", "main @ %s" % pkv.RC["commit"], "src/AiService", "Python 3.12, FastAPI; no trained model is delivered: the tier model stays gated (Report 3 AI-02)"],
        ["Source code – admin web", "main @ %s" % pkv.RC["commit"], "src/Frontend", "React 18, TypeScript 5, Vite 5"],
        ["Test code", "main @ %s" % pkv.RC["commit"], "src/Testing", "Unity EditMode tests, IntegrationChecks, pytest, admin web session test"],
        ["Database script", "main @ %s" % pkv.RC["commit"], "src/Database.sql", "60 tables, 89 foreign keys and the seed data in one transaction"],
        ["Deployment and CI files", "main @ %s" % pkv.RC["commit"], "deploy/, docker-compose*.yml, .github/workflows/dockerhub.yml", "Docker Compose stacks, Caddyfile, release scripts, GitHub Actions workflow"],
        ["Server images", "Docker Hub tags <component>-<commit>-<run>-<attempt>", "Docker Hub tadminm/pickelverse (api, ai, web, server)", "Run 131 deployed main @ ab7a797 on 02/12/2026 (the release now on staging; run 130 deployed 19dbdb1 the same day); runs 124 – 129 for the comment commits of 01/12/2026 failed in the publish step (§2.2 C). Earlier releases: run 122 (92c40d2), run 103 (adcb4e2), run 106 (d193a7f), runs 108 – 114 (3a4457a – 2d3c2b9); not recorded in these reports"],
        ["Windows game build – release candidate", "Built %s from main @ %s with Unity %s" % (pkv.RC["built"], pkv.RC["commit"], pkv.RC["unity"]), "Team PC, folder and zip PickleVerse-main-%s (%s MB; SHA-256 %s; provenance file and build log beside it; not in the repository)" % (pkv.RC["commit"], pkv.RC["zip_mb"], pkv.RC["sha"]), "Build succeeded (14 scenes, 0 errors); started and used for the user-guide screenshots of Report 6 v2.3; known defect D-51 (Play button label), fixed on main by 19dbdb1 after this build, so the build for the defence must be made from a later commit. To be published with the release package"],
        ["Windows game build (baseline)", "Built 26/11/2026 from main @ %s" % pkv.HEAD, "Team PC, folder PickleVerse-main-03cada5 (build output, not in the repository)", "Smoke-started after the build; the EditMode suite of the same commit passed (EV-22)"],
        ["Windows game build of the retest", "Built 01/12/2026 from main @ 2d3c2b9 with Unity 6000.6.4f1", "Team PC, folder and zip PickleVerse-main-2d3c2b9 (252.2 MB; SHA-256 7221D6D5…21BE14C; provenance file beside it; not in the repository)", "Used for the end-to-end run EV-32 on staging (Report 5 v2.1); the EditMode suite of the same commit passed (EV-23). Superseded by the release candidate"],
        ["Android game build", "None usable", "–", "The APKs of 12/11 and 14/11/2026 use protocol 18 (servers: 22) and were never installed on a phone; a new APK is needed (Report 1 LI-11)"],
        ["Reports 1–7 and test workbooks", "v2.5 of 03/12/2026", "Doc/Project_report/Report_v2 (PDF exports in Report_v2/pdf)", "SEP490 v2 templates; v1.x versions kept in Doc/Project_report/Report"],
        ["Project records", "Status of 25/11/2026", "Doc/Project_report/Report/PickleVerse_Project_Tracking.xlsx, PickleVerse_Project_Schedule.xml", "WBS, backlog, issues, defects, Q&A; MS Project XML schedule"],
        ["Diagram sources", "v2.3", "Doc/Project_report/Report_v2/diagrams, Doc/Project_report/Report_v2/build (vp*.py) and Doc/Project_report/Report/diagrams", "PlantUML sources, Python drawing scripts (Pillow) and PNG renders"],
        ["Running system", "Staging release on tad-min.io.vn", pkv.STAGING + " (admin web), " + pkv.STAGING + "/api (Web API)", "Dedicated game servers on UDP from port 3669"],
        ["Defence slides", "Planned", "https://www.canva.com/design/DAHcPHu6a-M/-wXwRrc9s1sLPF4HOwy8Hw/edit", "Prepared for milestone M10 (Week 15)"],
    ], widths=[3.4, 3.0, 4.6, 4.5], size=8, caption="Deliverable package")

    # ================================================================== 2
    r.h2("2. Installation & Configuration")
    r.p("The steps below install the game for a player and deploy the server system on a Linux host. They were written from the deployments of 08–25/11/2026 on the staging host and from the team's development set-up; they have not yet been tried by a person outside the team on a clean machine.")
    r.h3("2.1 System Requirements")
    req = {row[0]: row[1] for row in pkv.old_table("gen_r6", "System requirements")["rows"]}
    r.kv([
        ("Hardware", "Player PC: " + req["Player PC"] + ". Player phone: " + req["Player phone"] + ". Server host: " + req["Server host"]),
        ("Software", "Administrator: " + req["Administrator"] + ". Developer PC: " + req["Developer PC"]),
        ("External services / accounts", req["External services"]),
    ], caption="System requirements", widths=(3.6, 11.9), headers=("Item", "Requirement"), size=8.5)
    r.h3("2.2 Installation Steps")
    r.p("**A. Install the game on Windows**", keep_next=True)
    _emit(r, _steps_between("2.2.1 Install the game on Windows"))
    r.p("**B. Install the game on Android**", keep_next=True)
    _emit(r, _steps_between("2.2.2 Install the game on Android"))
    r.p("**C. Deploy the server (CI/CD pipeline and manual release)**", keep_next=True)
    _emit(r, _steps_between("2.2.3 Deploy the server (CI/CD pipeline and manual release)"))
    env = pkv.old_table("gen_r6", "Server environment variables")
    r.p("The host `.env` file holds the variables of Table %d; their values are secrets of the deployment and are never written in a document or committed to the repository." % r.next_table())
    r.table(["Variable", "Meaning"], env["rows"], widths=[5.6, 9.9], size=8, caption="Environment variables of the server host")
    r.p("**D. Initialise the database and create the first administrator**", keep_next=True)
    _emit(r, _steps_between("2.2.4 Initialise the database and create the first administrator"))
    r.p("**E. Set up a local development environment**", keep_next=True)
    _emit(r, _steps_between("2.2.5 Set up a local development environment"))
    r.p("**Check that the installation succeeded:** `GET https://<host>/health/ready` returns HTTP 200 with the status ready; the admin web opens and accepts an Admin account; the game signs in, opens the Menu and plays the serve drill; a ranked search reaches the ready check.")

    r.h3("2.3 Configuration & Demo Data")
    r.p("The seed data of src/Database.sql provides the content of the demo – 15 lessons with their drills, 12 techniques, 4 paddles, 17 missions, 10 achievements – and 10 ranked bot accounts, which can never sign in (BR-04). No player or administrator account is seeded. The accounts of Table %d are prepared before a demo; passwords are never written in documents: each account is signed in by its owner, and the tester never types a password." % r.next_table())
    r.table(["Actor", "Username", "Password", "Purpose in demo"], [
        ["Visitor", "– (no account)", "–", "Register a new account and verify the e-mail (WF-01); needs a reachable test mailbox"],
        ["Player", "Team test account of its owner (e-mail address not published)", "Not written; entered by the account owner", "Tutorial, drills, offline training, bot match and coaching (WF-01, WF-02)"],
        ["Player with membership (two to four accounts)", "Team member accounts that already have the membership", "Not written; entered by the account owners", "Ranked singles and doubles, private rooms, surrender, history and replay (WF-03)"],
        ["Restricted player", "A team test account suspended from the admin web for the demo", "Not written", "Decision and appeal (WF-04)"],
        ["Administrator", "Account granted the Admin role with step D.3", "Not written", "Reports, sanctions, appeals, lessons, matches, analytics (WF-04)"],
    ], widths=[3.0, 4.2, 3.4, 4.9], size=8.5, caption="Demo accounts")
    r.p("**Reset.** Data created during a demo is removed or restored afterwards where the system allows it (posts, friendships, lesson text, names, sanctions). Progress of a test player can be reset by group from the Users page (FR-29). The development database can be recreated from src/Database.sql.")

    # ================================================================== 3
    r.h2("3. User Documentation by Workflow")
    r.p("PickleVerse has two applications: players use the game client on Windows or Android, and administrators use the admin web. Figure %d shows how a player moves between the screens of the game. The game and the admin web are in Vietnamese; this guide quotes the labels as they appear on the screen with their English meaning in brackets the first time. Table %d gives the default controls." % (r.next_figure(), r.next_table()))
    r.figure("r3v2_screenflow_game.png", "Screen flow of the game client", width_cm=15.5)
    ctrl = pkv.old_table("gen_r6", "Default controls")
    r.table(ctrl["headers"], ctrl["rows"], widths=[3.6, 5.0, 6.9], size=8.5, caption="Default controls")
    r.p("The shot is decided when the first shot key is released, so press the key early and release it just before the ball reaches the paddle. A release that is too early or too late produces the feedback \"Bạn thả nút hơi sớm. Hãy đợi bóng tiến gần hơn.\" or \"Bạn thả nút hơi muộn. Hãy chuẩn bị vợt và thả nút sớm hơn.\" (you released the key a little early: wait for the ball to come closer / a little late: prepare the paddle and release earlier).")

    wf_text = {
        "WF-01": ("3.1 WF-01 Learn and Sync a Drill", "r3v2_act_wf01.png",
                  "**Who and when.** A new player, on the first days of use, and later whenever the player trains – also without a connection.",
                  ["Step 1 – Register and verify the e-mail", "Step 2 – Sign in and choose the experience level", "Step 3 – Complete the tutorial", "Step 4 – Practise a drill", "Step 5 – Train offline and synchronise"],
                  "A verified account, a completed tutorial and a passed drill whose stars and first reward stay saved; an offline result is applied once after reconnection.",
                  "No e-mail code (check the spam folder, resend after 60 seconds); wrong code (request a new one after 5 wrong attempts); a locked lesson (pass its prerequisite first); offline results not synchronised (select Đăng nhập on the banner)."),
        "WF-02": ("3.2 WF-02 Play a Bot and Get a Tip", "r3v2_act_wf02.png",
                  "**Who and when.** A player who wants to apply the techniques in a match, without a partner.",
                  ["Step 1 – Set up the match", "Step 2 – Play the match", "Step 3 – Read the result and the coaching"],
                  "A finished match in the history with its Tokenpad and XP, and a coaching panel whose faults and recommended drills match the shots of the match.",
                  "The adaptive bot is locked (it needs the membership); the bot card is disabled offline; the analysis is not ready after 90 seconds (select THỬ LẠI); a serve timer fault after 10 seconds."),
        "WF-03": ("3.3 WF-03 Play Online and Save the Result", "r3v2_act_wf03.png",
                  "**Who and when.** A member who wants to play against other people – ranked or with friends.",
                  ["Step 1 – Get the membership", "Step 2 – Find a ranked match", "Step 3 – Play ranked doubles or with friends in a private room", "Step 4 – Play, reconnect and see the result"],
                  "A match played on the dedicated server whose score both sides see, saved once with one Elo entry per human in a ranked match.",
                  "The mode is locked (membership); a wrong room code; every game server busy (wait in the lobby); a declined ready check closes the offer; a lost connection longer than 30 seconds is a forfeit."),
        "WF-04": ("3.4 WF-04 Review a Report and Publish a Lesson", "r3v2_act_wf04a.png",
                  "**Who and when.** An administrator, when a player report or an appeal arrives and when lessons are changed.",
                  ["Step 1 – Sign in to the admin web", "Step 2 – Manage user accounts", "Step 3 – Review reports and appeals", "Step 4 – Manage lessons and content", "Step 5 – Monitor matches", "Step 6 – Read analytics and label coaching sessions"],
                  "A saved report decision with its reason (and a sanction when chosen), and a published lesson that players see in the game.",
                  "A Player account is refused (HTTP 403); a sanction on the own account is refused; a reset while the player plays is refused; a save after another administrator's change asks to reload; an expired replay ticket (select Xem replay again)."),
    }
    for wf in ("WF-01", "WF-02", "WF-03", "WF-04"):
        title, png, who, steps, result, errors = wf_text[wf]
        r.h3(title)
        r.p(who)
        split = {"r3v2_act_wf01.png": [("r3v2_act_wf01a.png", " (part 1: account and tutorial)", 9.0), ("r3v2_act_wf01b.png", " (part 2: drill and synchronisation)", 15.5)],
                 "r3v2_act_wf02.png": [("r3v2_act_wf02c.png", "", 15.5)],
                 "r3v2_act_wf03.png": [("r3v2_act_wf03a.png", " (part 1: find a match)", 15.5), ("r3v2_act_wf03b.png", " (part 2: play and save the result)", 15.5)]}
        for p2, part, width in split.get(png, [(png, "", 14.5)]):
            r.figure(p2, "Activity diagram – " + title[4:] + part, width_cm=width, max_height_cm=20.5)
        if wf == "WF-04":
            r.figure("r3v2_act_wf04b.png", "Activity diagram – WF-04 part 2: publish a lesson", width_cm=13.5, max_height_cm=14)
        for s in steps:
            r.p("**%s**" % s, keep_next=True)
            _emit(r, _steps_between(s))
        r.label("Expected result", result)
        r.label("Common errors", errors)
    other = pkv.old_table("gen_r6", "Other player functions")
    r.p("Other player functions are summarised in Table %d." % r.next_table())
    r.table(["Function", "How to use"], [[a, clean(b)] for a, b in other["rows"]], widths=[3.4, 12.1], size=8, caption="Other player functions")
    shots = [x for x in OTHER_SHOTS if os.path.exists(os.path.join(NEW_DIR, x[0]))]
    if shots:
        r.p("Figures %d to %d show some of these screens in the release candidate." % (r.next_figure(), r.next_figure() + len(shots) - 1))
        for new, cap in shots:
            new_figure(r, new, cap)

    # ================================================================== 4
    r.h2("4. Operation & Maintenance")
    r.bullets([
        "**Monitoring.** `GET https://<host>/health/ready` reports the readiness of the API; the AI service has its own /ready endpoint inside the Docker network. Logs: `docker compose logs <service>` on the host for api, ai, web, server and the databases; the API, workers and dedicated server write structured logs without passwords, tokens or codes. The admin web shows live matches and the matchmaking health.",
        "**Backup and restore.** Every deployment takes a PostgreSQL dump into .deploy/backups and checks it with pg_restore before the new release starts. A daily backup with an off-host copy is not set up yet (Report 2, risk register). To restore, stop the API, restore the dump with pg_restore into an empty database and start the stack again; replays and videos are in the S3 storage volume of the host.",
        "**Updating versions.** A push to main builds, publishes and deploys the changed images (§2.2 C). Schema changes are never applied by the deployment: apply the difference of src/Database.sql to the staging database by hand in the same step, then check the menu, a lesson, the shop and the membership panel. Add a new shop item only after every player has a game build that contains it. A new game build must use the same online protocol as the servers.",
        "**AI service.** The coaching service accepts only the calibration file whose SHA-256 equals AI_COACHING_CALIBRATION_SHA256; the tier model is used only after it passes the gate of NFR-04. Expert labels are exported from the admin web to recalibrate the rules.",
        "**Common incidents.** All game-server containers busy: raise PKV_GAME_REPLICAS within the host's CPU and memory. A dedicated server that stops renewing its lease: the lease monitor ends its match as interrupted. PayOS not configured: the membership panel says that payment is unavailable (PKV_PAYOS_ENABLED=false). A secret exposed: rotate it on the host and record the rotation (risk R-02).",
    ])

    # ================================================================== 5
    r.h2("5. Troubleshooting")
    t = pkv.old_table("gen_r6", "Troubleshooting")
    r.table(["Problem", "Cause", "Resolution"], [[a, b, clean(c)] for a, b, c in t["rows"]], widths=[5.0, 4.6, 5.9], size=8, caption="Troubleshooting")
