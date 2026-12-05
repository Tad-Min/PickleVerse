"""Report 4 – Software Design Document (SEP490 v2). Content from Report 4 v1.7, generated from the repository
(folder trees, schema, API list) where the template asks for it."""
import collections
import re

import api_v2
import pkv
import schema
import tree
from pkv import OLD4 as T

TITLE = "Report 4 – Software Design Document"
TEMPLATE = "SEP490_Report4_Software_Design_Document_v2.docx"
OUT = "SEP490_Report4_Software_Design_Document.docx"
H1 = "II. Software Design Document"
TOOL_DATE = "28/11/2026"

V2_ROW = ("28/11/2026", "M", "Nguyễn Gia Huy",
          "v2.0 – Moved to the SEP490 v2 template (ISO/IEC 29110-5-1-2:2025): components with their communication; "
          "deployment; five ADRs in the template form (other decisions listed); technology stack with reasons; folder "
          "trees, logical table list, index list and API list generated from the repository at main @ 3a4457a "
          "(163 endpoints after the admin shop-item endpoints of pull request #7); core class design; five key "
          "interactions; three algorithms in pseudocode; UI and AI component design; design traceability FR → UI → "
          "class → entity.")

COMM = {
    "Unity game client": "Web API (HTTPS REST/JSON with JWT, synchronous; SignalR over wss for lobby events, asynchronous); dedicated game servers through Photon Cloud (Fusion, UDP); PayOS page opened in the browser",
    "Dedicated game servers": "Photon Cloud (Fusion server mode, UDP) and through it the clients; Web API (/api/Server/*, HTTP with a service key: poll, ready, heartbeat, admission, telemetry, replay, result)",
    "Web API": "Clients and admin web (REST, SignalR); PostgreSQL (Npgsql EF Core); Redis; object storage (S3 API); Gmail SMTP; AI coaching service (through HybridAiWorker); PayOS (HTTPS, signed requests and webhook)",
    "Background workers": "Run in the Web API process; PostgreSQL, Redis, AI coaching service (HTTP), Gmail SMTP, object storage",
    "AI coaching service": "Called only by HybridAiWorker: POST /v1/analyze-session with the X-AI-Key header (synchronous HTTP inside the job, asynchronous for the player)",
    "Admin web application": "Web API (HTTPS REST/JSON with the administrator's JWT); installed Windows game through the pickleverse:// link",
    "PostgreSQL 16": "Web API and its workers",
    "Redis 7.4": "Web API and its workers (queue, leases, presence, caches, SignalR backplane)",
    "Object storage": "Web API (replays from the dedicated server and post videos pass through the API)",
    "Photon Cloud": "Game client and dedicated game servers",
    "Gmail SMTP": "Mail queue of the Web API",
    "PayOS": "Web API (PayOsGateway) and the player's browser",
}

ENTITY_ATTR = {
    "ACCOUNT": "e-mail, password hash, status, e-mail verified", "ROLE": "name (Player, Admin)",
    "VERIFICATION_CODE": "purpose, code hash, expiry, wrong attempts", "PLAYER_PROFILE": "display name, character, level, XP, Elo, onboarding choice",
    "TECHNIQUE": "name", "LESSON": "code, group, order, publication status", "DRILL": "technique, target, shots, reward, prerequisite, coach text (draft and published)",
    "TRAINING_ATTEMPT": "shots, hits, timing, stars, request ID, receipt", "MATCH": "kind, mode, authority mode, status, rating policy",
    "MATCH_GAME": "game number, score of each team", "RATING_CHANGE": "Elo before, change, Elo after", "REPLAY": "manifest object key",
    "PLAYER_REPORT": "reporter, reported player, match, reason, status, decision", "SANCTION": "type, reason, expiry, actor, revocation",
    "APPEAL": "statement, status, decision", "CURRENCY": "code (Tokenpad, Elite Token), balance per player",
    "MEMBERSHIP_ORDER": "order code, amount, bonus, status, payment link, paid time", "COSMETIC": "item code, type, price, currency",
    "MISSION": "code, period (daily/weekly), target, reward", "ACHIEVEMENT": "code, target, reward", "TELEMETRY_SESSION": "source, shots, parts",
    "COACHING_RESULT": "findings, summary, recommendations, tier", "EXPERT_REVIEW": "level, error labels, data group, version",
    "ADMIN": "account with the Admin role", "POST": "text, audience, exclusions, video, replay", "VIDEO": "file, duration, owner, attached post",
    "COMMENT": "author, text", "CONVERSATION": "two members", "MESSAGE": "sender, text, client message ID, read state",
}

INDEX_WHY = {
    "VerificationEmail_User_Recent_Idx": "Latest code of a user for verification and resend (BR-03)",
    "PlayerProfiles_Leaderboard_Idx": "Leaderboard ordered by Elo (BR-39)",
    "membershiporders_one_pending_idx": "At most one pending order per player (BR-59)",
    "membershiporders_member_idx": "Membership check: a paid order exists (BR-58)",
    "GameMatches_History_Idx": "Finished matches newest first for the admin match records (FR-32)",
    "PlayerLoginDays_Day_Idx": "Daily active players and retention by day (BR-49)",
    "MatchmakingSearches_Start_Idx": "Matchmaking health by start time and state (FR-32)",
    "UserSanctions_User_Idx": "Sanctions of an account newest first (FR-28, FR-29)",
    "SocialMedia_Cleanup": "Clean-up of removed or unattached videos (NS-18, BR-53)",
    "SocialPosts_Author": "Posts of an author, paged (FR-34)",
    "SocialPostComments_Page": "Comments of a post, paged (BR-55)",
    "SocialConversationMembers_Player": "Inbox of a player (FR-35)",
    "SocialMessages_Page": "Message history paged by 20 (BR-56)",
    "Missions_Code_Key": "Unique mission code in the CMS (FR-31)",
    "Lessons_Code_Key": "Unique lesson code (MSG59)",
    "Drills_Code_Key": "Unique drill code (FR-31)",
    "PlayerTechniquesErrors_Player_Recent_Idx": "Recent errors of a player for recommendations (BR-50)",
    "TrainingSessions_Current_Idx": "One current attempt per player; a new start abandons the old one (SM-03)",
    "TrainingSessions_Player_Time_Idx": "Recent attempts for training progress (FR-10)",
    "GameMatchPlayers_Player_Idx": "Matches of a player",
    "GameMatchPlayers_ReplayWriter_Idx": "One replay writer per match (BR-64)",
    "GameMatchPlayers_History_Idx": "Last 20 matches of a player (FR-24)",
    "ai_jobs_pending_idx": "Worker claims the pending analysis jobs that are due (NS-11)",
    "ai_coaching_recent_idx": "Recent coaching sessions of a player (BR-50)",
    "AdminAudits_Target_Time_Idx": "Audit trail of a target (BR-45)",
}

CORE_CLASSES = [
    ("TrainingDirector", "Client controller (MonoBehaviour)", "BR-16, BR-17"), ("TrainingPhase", "Enum", "–"),
    ("TrainingEngine", "Domain rules (static)", "BR-18"), ("ProgressionRuntime", "Client service", "BR-21"),
    ("OfflineTrainingStore", "Client repository (local queue)", "BR-21"), ("TrainingAttempt", "Entity / data contract", "BR-21"),
    ("GameTrainingController", "Controller", "BR-19, BR-21"), ("IGameTrainingService", "Service interface", "–"),
    ("OnlineGameService", "Service", "BR-18 – BR-21, BR-29, BR-32 – BR-36"), ("IGameCatalogService", "Service interface", "BR-47"),
    ("DedicatedWorker", "Game-server controller (MonoBehaviour)", "BR-28, BR-64, BR-66"), ("DedicatedAdmission", "Domain rules (static)", "BR-62"),
    ("DedicatedWorkerController", "Controller (service key)", "BR-51"), ("DedicatedController", "Controller", "BR-62"),
    ("IDedicatedServerService", "Service interface", "–"), ("DedicatedServerService", "Service", "BR-28, BR-29, BR-62, BR-64"),
    ("DedicatedLeaseRepository", "Repository (Redis)", "BR-28"), ("DedicatedLeaseMonitor", "Background worker", "BR-28, BR-48"),
]

# FR → (class / service, entity) for the design traceability (UI comes from Report 3)
FR_DESIGN = {
    "FR-01": ("AccountScreen, AccountService, AuthController, AuthService, IEmailSender", "ACCOUNT, VERIFICATION_CODE, PLAYER_PROFILE"),
    "FR-02": ("AccountScreen, AccountService, AuthController, AuthService", "ACCOUNT, ROLE"),
    "FR-03": ("AccountScreen, AuthController, AuthService, SmtpEmailSender", "ACCOUNT, VERIFICATION_CODE"),
    "FR-04": ("PlayerProgressionMenu, GameController, OnlineGameService", "PLAYER_PROFILE"),
    "FR-05": ("Settings scene (PickleVerse.Settings)", "– (settings are stored on the device)"),
    "FR-06": ("Tutorial director (PickleVerse.LocalMatch), GameController", "PLAYER_PROFILE"),
    "FR-07": ("TrainingDirector, ProgressionRuntime, IGameCatalogService", "LESSON, DRILL"),
    "FR-08": ("TrainingDirector, TrainingEngine, GameTrainingController, OnlineGameService", "TRAINING_ATTEMPT, DRILL, CURRENCY"),
    "FR-09": ("OfflineTrainingStore, ProgressionRuntime, GameTrainingController, OnlineGameService", "TRAINING_ATTEMPT"),
    "FR-10": ("PlayerProgressionMenu, ProgressionRuntime", "TRAINING_ATTEMPT, TECHNIQUE"),
    "FR-11": ("ShotInput, ShotIntent, PaddleContact, ShotTrajectory, BallFlight", "– (no persistent entity)"),
    "FR-12": ("SinglesRules, PickleballRules, BotMatch", "MATCH, MATCH_GAME"),
    "FR-13": ("BotMatch, LocalBot, BhTreeBot, BotPolicy, BotTierProfile", "MATCH"),
    "FR-14": ("MultiplayerApp, PlayMultiplayerPresenter, GameController, OnlineGameService", "MATCH, PLAYER_PROFILE"),
    "FR-15": ("PlayMultiplayerPresenter, LobbyFriendsSidebar, PhotonRoomState, PhotonSession", "MATCH"),
    "FR-16": ("DedicatedWorker, DedicatedAdmission, NetworkMatch, NetworkPlayer, DedicatedServerService", "MATCH, MATCH_GAME, REPLAY"),
    "FR-17": ("MultiplayerApp, SurrenderDesk, SurrenderPanel, DedicatedWorker", "MATCH"),
    "FR-18": ("OnlineGameService, DedicatedServerService, GameRepository", "MATCH, MATCH_GAME, RATING_CHANGE, CURRENCY"),
    "FR-19": ("CoachingRuntime, AiCoachingController, HybridCoachingService, HybridAiWorker, engine.analyze(), TierPredictor", "TELEMETRY_SESSION, COACHING_RESULT"),
    "FR-20": ("OnlineGameService, ProgressionRuntime", "PLAYER_PROFILE, COSMETIC"),
    "FR-21": ("PlayerProgressionMenu, OnlineGameService", "MISSION, ACHIEVEMENT"),
    "FR-22": ("ShopScreen, OnlineGameService", "COSMETIC, CURRENCY"),
    "FR-23": ("ShopScreen, OnlineGameService", "COSMETIC"),
    "FR-24": ("GameMatchesController, OnlineReplaysController, IMatchReplayService, ReplayView", "MATCH, MATCH_GAME, REPLAY"),
    "FR-25": ("OfflineSocialMenu, OnlineSocialController, OnlineSocialService", "PLAYER_PROFILE"),
    "FR-26": ("OnlineSocialController, OnlineSocialService", "PLAYER_PROFILE, RATING_CHANGE"),
    "FR-27": ("GameMatchesController, IModerationService", "PLAYER_REPORT"),
    "FR-28": ("AdminModerationController, IModerationService", "SANCTION, APPEAL"),
    "FR-29": ("Users page, AdminController, ProgressResetController, IAuthService, IProgressResetService", "ACCOUNT, ROLE, SANCTION"),
    "FR-30": ("Moderation page, AdminModerationController, IModerationService, ReplayLaunchController, ReplayLaunchService", "PLAYER_REPORT, SANCTION, APPEAL"),
    "FR-31": ("CMS page, ContentController, IContentService", "LESSON, DRILL, TECHNIQUE, COSMETIC, MISSION"),
    "FR-32": ("Matches page, Analytics page, LiveMatchesController, AnalyticsController, IAnalyticsService", "MATCH"),
    "FR-33": ("Analytics page (expert review), ExpertReviewController, IExpertReviewService", "TELEMETRY_SESSION, EXPERT_REVIEW"),
    "FR-34": ("SocialLobbyMenu, SocialContentController, SocialContentService, SocialMediaService", "POST, VIDEO, COMMENT, REPLAY"),
    "FR-35": ("SocialLobbyMenu, SocialHub, SocialDirectService, SocialSessionService", "CONVERSATION, MESSAGE"),
    "FR-36": ("MembershipPanel, MembershipController, MembershipService, PayOsGateway", "MEMBERSHIP_ORDER, CURRENCY"),
}

IMPORTANT_API = [
    ("POST", "/api/Auth/register", "Create an account and send the code", "FR-01", "Anonymous"),
    ("POST", "/api/Auth/verify-email", "Verify the e-mail with the code", "FR-01", "Anonymous"),
    ("POST", "/api/Auth/login", "Sign in; returns tokens and ends other sessions", "FR-02, FR-29", "Anonymous"),
    ("GET", "/api/Auth/session", "Check that the session is still current", "FR-02", "Player"),
    ("POST", "/api/Auth/forgot-password", "Request a reset code", "FR-03", "Anonymous"),
    ("POST", "/api/Game/onboarding", "Save the experience level once", "FR-04", "Player"),
    ("GET", "/api/Game/catalog", "Published lessons and drills with version", "FR-07", "Player"),
    ("POST", "/api/Game/training/start", "Start a training attempt", "FR-08", "Player"),
    ("POST", "/api/Game/training/complete", "Complete an attempt; stars and receipt", "FR-08", "Player"),
    ("POST", "/api/Game/training/sync", "Apply queued offline attempts once", "FR-09", "Player"),
    ("POST", "/api/Game/match/bot/complete", "Settle a bot match", "FR-13, FR-18", "Player"),
    ("POST", "/api/Game/ranked/search", "Start a ranked search", "FR-14", "Player (member)"),
    ("POST", "/api/Game/ranked/poll", "Read the search and ready-check state", "FR-14", "Player (member)"),
    ("POST", "/api/Game/match/online/prepare", "Accept the ready check", "FR-14", "Player (member)"),
    ("POST", "/api/Game/lobby/invitations", "Invite a friend to a room", "FR-15", "Player (member)"),
    ("POST", "/api/Game/dedicated/ticket", "Signed ticket of the reserved game server", "FR-16", "Player"),
    ("POST", "/api/Server/complete", "Final result from the dedicated server", "FR-18", "Service key"),
    ("POST", "/api/Server/{lease}/telemetry", "Telemetry of an online match", "FR-19", "Service key"),
    ("POST", "/api/AiCoaching/telemetry", "Telemetry of a drill or bot match", "FR-19", "Player"),
    ("GET", "/api/AiCoaching/summary", "Coaching result of a session", "FR-19", "Player"),
    ("POST", "/api/Game/claim", "Claim a mission or achievement reward once", "FR-21", "Player"),
    ("POST", "/api/Game/purchase", "Buy a cosmetic item", "FR-22", "Player"),
    ("GET", "/api/Matches/{id:guid}", "Match detail of an own match", "FR-24", "Player"),
    ("GET", "/api/Game/replays/{match:guid}", "Replay of an own match", "FR-24", "Player"),
    ("POST", "/api/Matches/report", "Report a player of an own match", "FR-27", "Player"),
    ("POST", "/api/Moderation/appeals", "Submit an appeal", "FR-28", "Player, Restricted"),
    ("POST", "/api/Admin/users/ban", "Apply a sanction", "FR-29", "Admin"),
    ("POST", "/api/Admin/users/{player:guid}/progress-reset", "Reset progress groups", "FR-29", "Admin"),
    ("POST", "/api/Admin/reports/review", "Decide a player report", "FR-30", "Admin"),
    ("POST", "/api/Admin/appeals/{id:guid}/review", "Decide an appeal", "FR-30", "Admin"),
    ("POST", "/api/replay-launch/{match:guid}", "One-time ticket to open a replay in the game", "FR-30", "Admin"),
    ("POST", "/api/Admin/cms/lessons/{id:int}/publish", "Publish a lesson with its drills", "FR-31", "Admin"),
    ("PUT", "/api/Admin/cms/cosmetics/{cosmeticId:int}", "Edit or publish a shop item (pull request #7)", "FR-31", "Admin"),
    ("POST", "/api/Admin/matches/{match:guid}/stop", "Stop a live match with a reason", "FR-32", "Admin"),
    ("GET", "/api/Admin/analytics/report", "Analytics for a date range", "FR-32", "Admin"),
    ("POST", "/api/Game/social/posts", "Publish a post", "FR-34", "Player"),
    ("POST", "/api/Game/social/messages", "Send a direct message", "FR-35", "Player"),
    ("POST", "/api/Game/membership/checkout", "Create a membership order and PayOS link", "FR-36", "Player"),
    ("POST", "/api/payments/payos/webhook", "Signed payment notification of PayOS", "FR-36", "Anonymous (signature)"),
]


def changes():
    return pkv.old_changes("gen_r4") + [V2_ROW]


def write(r, h1=H1):
    r.h1(h1)
    # ================================================================== 1
    r.h2("1. Architectural Design")
    r.h3("1.1 System Architecture")
    r.p("PickleVerse uses a client–server architecture with five deployable sub-systems. The Unity game client contains the presentation, the local gameplay simulation used for training and bot matches, and an offline store. All persistent data and business rules that must be trusted are on the server side: the ASP.NET Core Web API owns accounts, progression, economy, matchmaking, moderation and payments; the Unity dedicated server owns the state of online matches; the AI coaching service analyses shot telemetry; the React administration application is a pure client of the Web API. Background workers run inside the Web API process. PostgreSQL is the system of record, Redis holds short-lived coordination data and object storage keeps replays and videos.")
    r.p(re.sub(r"\(Report 3\)", "(Report 3 §5)", T.AUTHORITY))
    r.p("Figure %d is the UML component diagram with the provided and required interfaces; Table %d gives the responsibility, technology and communication of each component." % (r.next_figure(), r.next_table()))
    r.figure("r4_architecture.png", "System architecture – UML component diagram with provided and required interfaces", width_cm=15.5)
    r.table(["Component", "Responsibility", "Technology", "Communicates with"],
            [[c[0], c[2], c[1], COMM[c[0]]] for c in T.COMPONENTS], widths=[2.6, 5.0, 3.3, 4.6], size=8, caption="Components")

    r.h3("1.2 Deployment View")
    dep = T.DEPLOY_INTRO
    dep = dep.replace("Figure 2 shows the staging deployment", "Figure %d shows the staging deployment" % r.next_figure())
    dep = dep.replace("Table 2 lists the ports", "Table %d lists the ports" % r.next_table())
    dep = dep.replace("**Status on 25/11/2026:**", "**Status on 25/11/2026:**")
    r.p(dep)
    r.p("After the v1.x reports, run 106 of 25/11/2026 deployed main @ d193a7f (pull request #7, admin shop items). The installation and configuration steps of this deployment are given in Report 6 §2.")
    r.figure("r4_deployment.png", "Deployment diagram of the staging environment", width_cm=15.5)
    r.table(["Node / container", "Image or artifact", "Port", "Notes"], [list(n) for n in T.NODES], widths=[2.8, 3.6, 2.2, 6.9], size=8,
            caption="Deployment nodes")

    r.h3("1.3 Architecture Decisions")
    dec = {d[0]: d for d in T.DECISIONS}
    adrs = [
        ("ADR-01", "2", "Photon Fusion 2 with an authoritative dedicated server", "Online matches need fair, server-decided results (Report 3 NFR-06) and stable connections for players in Vietnam; the October prototype used Netcode for GameObjects with Relay.", dec["5"][3]),
        ("ADR-02", "8", "Pool of single-match dedicated-server containers coordinated in Redis", "Several online matches must run at the same time on one host, and a crash of one match must not stop the others.", None),
        ("ADR-03", "3", "Custom fixed-step ball simulation at 120 Hz", "The ball flight must be identical on the client, the dedicated server and in replays.", None),
        ("ADR-04", "6", "Single schema file src/Database.sql without migrations during development", "The schema changed often while the features were built; schema and seed data must be reviewed in one place (AGENTS.md).", None),
        ("ADR-05", "10", "One-time lifetime membership through PayOS, confirmed by reading the order (CR-01)", "Review 1 asked how the product is financed; real money must never be credited on a forged redirect or a replayed webhook.", None),
    ]
    r.p("Five decisions are hard to reverse or have real trade-offs; they are recorded as ADRs in the form of the template. All five are implemented in main @ %s." % pkv.HEAD)
    for aid, k, title, ctx, extra in adrs:
        d = dec[k]
        reason = d[3] + ((" " + extra + ".") if extra else "")
        r.kv([
            ("ADR ID and title", "%s %s" % (aid, title)),
            ("Context", ctx),
            ("Decision", d[1] + ". " + reason),
            ("Rejected alternatives", d[2]),
            ("Consequences / trade-offs", d[4]),
            ("Status", "Accepted; implemented and in use on staging"),
        ], caption="%s – %s" % (aid, title), widths=(3.6, 11.9), size=9)
    others = [dec[k] for k in ("1", "4", "5", "7", "9", "11", "12")]
    r.p("The other design decisions of Report 4 v1.7 remain valid; they are summarised in Table %d." % r.next_table())
    r.table(["Decision", "Alternatives", "Reason", "Consequence"], [[d[1], d[2], d[3], d[4]] for d in others],
            widths=[3.4, 2.8, 5.2, 4.1], size=8, caption="Other design decisions")

    r.h3("1.4 Technology Stack")
    reasons = {
        "Game client": "Unity was registered in the proposal; uGUI because the art assets and world-space panels were built with it; Fusion after the unstable Netcode prototype (ADR-01)",
        "Game server": "The same C# simulation and rules run on the server (ADR-01, ADR-03)",
        "Web API": "One language with Unity; DTOs checked against the Unity client in IntegrationChecks (decision 1)",
        "AI service": "Python FastAPI and scikit-learn were registered in the proposal for the AI service",
        "Admin web": "React was registered in the proposal; React Query caches server state",
        "Data": "PostgreSQL, Redis and S3 storage were registered in the proposal",
        "DevOps": "Docker was registered in the proposal; Caddy gives HTTPS on the single staging host",
    }
    r.table(["Group", "Technology and version", "Purpose", "Reason"], [[s[0], s[1], s[2], reasons[s[0]]] for s in T.STACK],
            widths=[2.2, 5.2, 3.3, 4.8], size=8, caption="Technology stack")

    r.h3("1.5 Package / Module Structure")
    r.p("The folder trees below are generated from the files tracked by Git (`git ls-files`, script build/tree.py) on %s at main @ %s; the number after each folder is its count of tracked files (Unity .meta files excluded). The responsibility tables come from the assembly definitions and projects." % (TOOL_DATE, tree.head() or pkv.HEAD))
    for title, prefix, depth in tree.ROOTS:
        r.p("**%s**" % title, keep_next=True)
        r.code(tree.tree(prefix, depth), size=8)
    r.table(["Package / module", "Responsibility"], [[p[1], p[2]] for p in T.PKG_UNITY], widths=[4.0, 11.5], size=8,
            caption="Unity client assemblies")
    r.table(["Package / module", "Responsibility"], [[p[1], p[2]] for p in T.PKG_BACKEND], widths=[4.0, 11.5], size=8,
            caption="Web API projects")
    r.table(["Package / module", "Responsibility"], [[p[1], p[2]] for p in T.PKG_WEB_AI], widths=[4.0, 11.5], size=8,
            caption="Admin web and AI service modules")
    r.p("**Check against §1.1.** Every component of the components table maps to a codebase: the game client and the dedicated server are the same Unity project (the server is a Linux headless build; its code is in Multiplayer/Services), the Web API and its background workers are src/Backend (Services/Workers), the AI service is src/AiService/app and the admin web is src/Frontend. The Unity assembly PickleVerse.Rules is the folder LocalMatch/Rules, and the folder Entites keeps the original spelling of its assembly. No mismatch was found.")

    # ================================================================== 2
    r.h2("2. Data Design")
    r.h3("2.1 Conceptual Data Model")
    r.p("The conceptual model names the business entities and their relationships in business language, without data types or junction tables. It is drawn in seven views (Figures %d to %d); Table %d defines each entity in one sentence with its key business attributes." % (r.next_figure(), r.next_figure() + 6, r.next_table()))
    for png, cap in [("r3_cerd_account.png", "accounts, profiles and social relations"), ("r3_cerd_training.png", "techniques, lessons and training"),
                     ("r3_cerd_match.png", "matches, ratings and replays"), ("r3_cerd_economy.png", "currencies, cosmetics, missions and achievements"),
                     ("r3_cerd_moderation.png", "reports, sanctions and appeals"), ("r3_cerd_coaching.png", "telemetry, coaching and expert review"),
                     ("r3_cerd_feed.png", "posts, videos and messages")]:
        r.figure(png, "Conceptual ERD – " + cap, width_cm=14.5, max_height_cm=17)
    ent = pkv.old_table("gen_r3", "Entities description")["rows"]
    r.table(["Entity", "Definition", "Key business attributes"], [[e[1], e[2], ENTITY_ATTR[e[1]]] for e in ent],
            widths=[3.2, 7.6, 4.7], size=8, caption="Conceptual entities")
    r.p("Membership has no entity of its own: a player is a member when a paid MEMBERSHIP_ORDER exists.")

    r.h3("2.2 Logical Data Model")
    tables = schema.parse()
    stats = schema.summary()
    ncols = sum(len(t["columns"]) for t in tables)
    r.p("The logical model is derived from src/Database.sql and split into eight subject areas because it has %d tables (Figures %d to %d). Table %d is generated from the schema by build/schema.py on %s: for every table its primary key, its foreign keys and its UNIQUE, CHECK and index constraints. Every conceptual entity of §2.1 is traceable to one or more tables; many-to-many relations are junction tables (for example LessonDrills, PlayerCosmetics, PlayerMissions), and business rules that the database can check are CHECK, UNIQUE or partial unique constraints." % (stats["tables"], r.next_figure(), r.next_figure() + 7, r.next_table(), TOOL_DATE))
    for png, cap in [("r4_lerd_account.png", "accounts and profiles"), ("r4_lerd_social.png", "friends and blocking"), ("r4_lerd_training.png", "techniques, lessons and training"),
                     ("r4_lerd_match.png", "matches, ratings, replays and matchmaking"), ("r4_lerd_economy.png", "currencies, cosmetics, missions and achievements"),
                     ("r4_lerd_moderation.png", "reports, sanctions, appeals and audit"), ("r4_lerd_coaching.png", "telemetry, coaching and expert review"),
                     ("r4_lerd_feed.png", "posts, videos and messages")]:
        r.figure(png, "Logical ERD – " + cap, width_cm=15.0, max_height_cm=19)
    desc = {k.lower(): v for k, v in T.TABLE_DESC.items()}
    rows = []
    for t in tables:
        fks = "; ".join("%s → %s" % (c, tt) for c, tt in t["fk"]) or "–"
        cons = []
        if t["unique"]:
            cons.append("UNIQUE " + ", ".join(t["unique"]))
        if t["checks"]:
            cons.append("%d CHECK" % t["checks"])
        for iname, uniq, cols, where in t["indexes"]:
            cons.append("%sINDEX %s (%s)%s" % ("UNIQUE " if uniq else "", iname, cols, " " + where if where else ""))
        rows.append([t["name"], desc.get(t["name"].lower(), ""), ", ".join(t["pk"]) or "–", fks, "; ".join(cons) or "–"])
    r.table(["Table", "Description", "Primary key", "Foreign keys", "Constraints / indexes"], rows,
            widths=[2.6, 4.4, 2.2, 3.4, 2.9], size=7, caption="Logical data model (generated from src/Database.sql)")
    r.p("**Deliberate denormalisation and design notes:**")
    r.bullets(T.DB_NOTES)
    r.p("**Key generation rules:** account, player, match, report, sanction, appeal and order identifiers are UUIDs generated by the API; catalogue rows (roles, currencies, techniques, lessons, drills, missions, achievements, cosmetics) use SERIAL integers; high-volume logs use BIGINT or BIGSERIAL keys; junction tables use composite keys of their foreign keys.")

    r.h3("2.3 Physical Schema")
    r.p("The physical schema is the PostgreSQL 16 script %s/blob/main/src/Database.sql, the single source of schema and seed data (ADR-04). Generated summary (build/schema.py, %s): %d tables, %d columns, %d foreign keys, %d UNIQUE constraints, %d CHECK constraints and %d indexes besides the primary keys. The Npgsql EF Core model PickleVerseContext maps the same tables, and AGENTS.md requires the model to stay consistent with the script. Table %d lists the indexes and why each one exists." % (pkv.REPO_URL, TOOL_DATE, stats["tables"], ncols, stats["fks"], stats["uniques"], stats["checks"], stats["indexes"], r.next_table()))
    rows = []
    for t in tables:
        for iname, uniq, cols, where in t["indexes"]:
            rows.append([iname, t["name"], cols + ((" " + where) if where else ""), "Unique" if uniq else "Index", INDEX_WHY.get(iname, "–")])
    r.table(["Index", "Table", "Columns / condition", "Kind", "Why"], rows, widths=[4.0, 2.8, 3.8, 1.3, 3.6], size=7.5, caption="Indexes")

    # ================================================================== 3
    r.h2("3. Detailed Design")
    r.h3("3.1 Core Class Design")
    r.p("The core business domain is the training of WF-01 and the online match of WF-03, where most business rules live. Figure %d shows the training classes and Figure %d the dedicated-server coordination. Rule classes have no Unity dependencies, so the same code runs in the client, on the dedicated server and in EditMode tests. Names match the source code; getters and setters are omitted." % (r.next_figure(), r.next_figure() + 1))
    r.figure("r4_cls_training.png", "Class diagram – training and offline synchronisation", width_cm=15.5, max_height_cm=19)
    r.figure("r4_cls_dedicated.png", "Class diagram – dedicated server coordination", width_cm=15.5, max_height_cm=19)
    resp = dict(T.RESP)
    r.table(["Class", "Type", "Responsibility", "BR implemented"], [[c, t, resp.get(c, ""), br] for c, t, br in CORE_CLASSES],
            widths=[3.6, 3.0, 6.4, 2.5], size=8, caption="Core classes")
    r.p("The other class diagrams of Report 4 v1.7 (account, gameplay core, bot, online client, coaching, progress, social, membership and administration) stay in Doc/Project_report/Report/diagrams/src; the classes they contain are traced to the requirements in §4.")

    r.h3("3.2 Key Interactions")
    seq = [
        ("r4_seq_dedicated", "Allocate the dedicated server and play", "This interaction decides who owns a ranked or private match and when its result becomes final, so a mistake breaks fairness or loses results (BR-28, BR-29). The API reserves a container in Redis, issues HMAC-signed tickets, admits players, receives heartbeats and saves the result once; alternative fragments cover a busy pool, a lost lease and a repeated result."),
        ("r4_seq_surrender", "Surrender a match", "Surrender ends a match early with a loss that changes Elo, so it must need the confirmation of every human of the team (BR-66). The request is held by SurrenderDesk on the match server; fragments cover refusal, withdrawal, the 20-second timeout, a disconnected partner and the 15-second wait before a new request."),
        ("r4_seq_offline_sync", "Synchronise offline attempts", "Offline training must be applied exactly once after reconnection (BR-21, OBJ-04). Each queued attempt carries its request ID; fragments show APPLIED, DUPLICATE and REJECTED receipts and a delayed answer that cannot overwrite a newer snapshot."),
        ("r4_seq_coaching", "Analyse a session", "The AI call is asynchronous and can fail or time out (AI-01). Telemetry is stored, a job is created, HybridAiWorker calls the AI service and retries failures; the client polls until the result is ready or offers a retry after 90 seconds."),
        ("r4_seq_membership", "Buy the membership", "This is the only real-money payment and the only external integration that credits value (BR-59, BR-60). The order is signed, the PayOS page is opened in the browser, and the membership is activated only after the API has read the order from PayOS as fully paid; fragments cover cancellation, expiry, partial payment and an invalid signature."),
    ]
    for png, title, why in seq:
        r.h4(title)
        r.p(why)
        r.figure(png + ".png", "Sequence diagram – " + title, width_cm=15.5, max_height_cm=20.5)

    r.h3("3.3 Algorithm Design")
    r.p("Three algorithms carry core logic that is not CRUD: the Elo update of ranked matches, the ranked pairing window with the bot fallback, and the star score of a drill. They are given once here and implemented in EloPolicy (src/Backend/Services/Rules and My project/Assets/Scripts/Progression) and TrainingEngine.")
    r.p("**Algorithm 1: EloUpdate** (BR-23). Problem: after a ranked match, change each human player's rating according to the expected result. Input: own rating R, opponent rating Ro (in doubles the average rating of the opposing team), result S (1 win, 0 loss). Output: new rating ≥ 100. Constraints: K = 32; rating floor 100; bots receive no change; computed once per match (BR-29).", keep_next=True)
    r.code([
        "1  E <- 1 / (1 + 10^((Ro - R) / 400))",
        "2  delta <- round(32 * (S - E))          // midpoint rounded away from zero",
        "3  R' <- max(100, R + delta)",
        "4  write one rating-ledger row (R, delta, R') for the player and the match",
    ])
    r.p("**Algorithm 2: RankedPairing** (BR-24, BR-26). Problem: pair searching players of similar rating without letting a player wait for ever. Input: a search ticket with rating R, number of losses L and elapsed time t; the queue of other tickets. Output: a pairing, or a ranked bot. Constraints: window 120; after 180 s a ranked bot is assigned; in doubles available humans take priority and a party stays on one team.", keep_next=True)
    r.code([
        "1  if t < 30 s:  low <- (L >= 5 ? R - 120 : R);  high <- (L >= 5 ? R : R + 120)",
        "2  else:         low <- R - 120;  high <- R + 120",
        "3  low <- max(100, low)",
        "4  candidates <- tickets of the same mode, region and protocol with rating in [low, high]",
        "5  if candidates is not empty: offer a match to the ticket and a candidate (ready check, BR-25)",
        "6  else if t >= 180 s: bot rating <- (L >= 5 ? R - 100 : R + 120); offer a match against a ranked bot",
        "7  else: keep the ticket in the queue and retry at the next phase (the full window is covered every 30 s)",
    ])
    r.p("**Algorithm 3: DrillStars** (BR-18). Problem: score a drill attempt. Input: successes s, required target n, accuracy a = hits / shots, mean timing error m (seconds). Output: stars 0 – 3 and whether the lesson is passed.", keep_next=True)
    r.code([
        "1  passed <- (s >= n)",
        "2  if not passed: stars <- 0",
        "3  else if a >= 0.90 and m <= 0.16: stars <- 3",
        "4  else if a >= 0.80: stars <- 2",
        "5  else: stars <- 1",
        "6  best stars of the lesson <- max(best stars, stars); first pass grants the lesson reward once (BR-20)",
    ])
    r.p("Complexity: Algorithms 1 and 3 run in constant time; Algorithm 2 looks up the tickets of the rating keys of one phase in Redis, so each pass is linear in the number of tickets of those keys. Tests: the three algorithms are covered by EditMode tests designed in the Unit Test workbook (UT-02 StandardDelta, UT-04 PairingKeys, UT-05 BotElo, UT-01 TrainingEngine.Complete).")

    r.h3("3.4 Interface / API Contract")
    eps = api_v2.load()
    by_key = {(e["method"], e["route"]): e for e in eps}
    r.p("The Web API exposes %d endpoints in %d controller classes. The list is generated from the controller attributes by build/api_v2.py (%s) into Doc/Project_report/Report_v2/build/api_endpoints.json, with method, route, action, access and the client that calls it; Swagger/OpenAPI documentation is produced by the API itself. All JSON responses use the ApiResponse<T> envelope {success, message, data} and errors {success, message, code, errors}; JWT bearer authentication; HTTP 400, 401, 403, 404, 409, 429 and 503 as defined in Report 3 §5. Table %d lists the important endpoints of the core workflows and of the external integration." % (len(eps), len({e["controller"] for e in eps}), TOOL_DATE, r.next_table()))
    rows = []
    for m, path, purpose, fr, role in IMPORTANT_API:
        if (m, path) not in by_key:
            raise KeyError((m, path))
        rows.append([m, path, purpose, fr, role])
    r.table(["Method", "Path", "Purpose", "FR", "Role"], rows, widths=[1.3, 5.6, 4.6, 1.8, 2.2], size=7.5, caption="Important endpoints")
    r.table(["Item", "Design"], [list(x) for x in T.API_RULES], widths=[3.6, 11.9], size=8, caption="API conventions", first_col_bold=True)

    r.h3("3.5 UI Design")
    r.p("**Design system.** Admin web: colours are tokens of tailwind.config.js – primary #2563EB (hover #1D4ED8, soft #EAF1FF), text #383838, secondary text #686868, background #F2F2F4, cards #FFFFFF, borders #E4E4E9, destructive #DC2626; headings use Plus Jakarta Sans and body text Inter; shared components are PageHeader, DateField and Skeleton, and layouts are AdminLayout, Sidebar and ProtectedRoute. Game client: uGUI screens in Vietnamese with the project's Vietnamese fonts, the 3D court of the lobby behind the menus, lock badges on modes that need the membership, and referee calls in red (the side that lost the rally) and green (point or serve won). The interface is laid out for 16:9 and 20:9 screens and the in-match information stays at the screen edges (Report 3 §5).")
    r.p("**States.** Loading: the Loading screen while the profile, wallet, catalogue and settings load; skeleton placeholders in the admin web; \"Đang phân tích dữ liệu trận đấu…\" (analysing) in the coaching panel and \"Đang phân tích…\" in Match Detail. Empty: \"Chưa có replay\" (no replay yet) in the history, \"Chưa có thống kê cho ván này\" (no statistics for this game) in Match Detail. Error: inline red messages under the field or form (MSG01 – MSG90, Report 3 §5), the offline banner MSG28, the reconnecting overlay MSG42 and \"Phân tích chưa xong\" with **THỬ LẠI** (retry). Success: the information messages such as MSG07 (registered) and MSG83 (membership active), and the Drill Result and Match Summary popups.")
    r.p("**Representative screens.** Figures %d to %d show four screens of the core workflows. No Figma link is recorded for the final design; the screens of the release build are the reference." % (r.next_figure(), r.next_figure() + 3))
    for png, cap in [("07_training_finished.png", "UI-17 Drill Result (WF-01): target not reached"), ("21_ai_analysis.png", "UI-22 Coaching Summary after a bot match (WF-02)"),
                     ("49_ready_check.png", "UI-24 Ready Check after the match-found intro (WF-03)"), ("45_admin_moderation.png", "UI-48 Moderation page of the admin web (WF-04)")]:
        r.figure(png, cap, width_cm=13.5, max_height_cm=9.5)
    ui_def = [d for d in pkv.OLD5.DEFECTS if d[2] == "UI" and pkv.OLD5.defect_status(d[0]) == "Closed"]
    r.p("**Design changes after testing.** The playtest of 10/11/2026 and the end-to-end runs of 17–18/11/2026 led to these interface changes, each fixed and retested (defects of Report 5): " + "; ".join("%s %s" % (d[0], d[1][0].lower() + d[1][1:]) for d in ui_def) + ".")

    r.h3("3.6 AI Component Design")
    r.p("This section designs AI-01 and AI-02 of Report 3 §4.6; the adaptive bot (AI-03) is a behaviour tree of the client described in §3.4 of Report 4 v1.7 (BhTreeBot, BotPolicy, BotTierProfile).")
    r.bullets([
        "**Data flow in.** CoachingRuntime uploads the shot telemetry of a drill or bot match (POST /api/AiCoaching/telemetry); for online matches DedicatedWorker uploads it through /api/Server/{lease}/telemetry (BR-51). HybridCoachingService stores the parts and creates an analysis job when all parts are received.",
        "**Processing.** HybridAiWorker claims a pending job with a 60-second lease and calls the AI service POST /v1/analyze-session with the X-AI-Key header. main.py validates the request; engine.py computes findings for 15 error codes, the summary and at most three recommendations; tier.py adds the tier estimate only when the approved model is present.",
        "**Data flow out.** The coaching result is stored with the job; the client polls GET /api/AiCoaching/summary every 1.5 to 3 seconds for up to 90 seconds and shows the coaching panel; Match Detail shows the errors per technique and game.",
        "**Model, service and version.** Python 3.12, FastAPI, Pydantic and scikit-learn in the ai container (Docker Hub image ai-<release>) on the staging host. The calibration file is accepted only when its SHA-256 equals AI_COACHING_CALIBRATION_SHA256.",
        "**Parameters.** " + "; ".join("%s: %s (%s)" % (p[0], p[1], p[2]) for p in pkv.old_table("gen_r4", "AI coaching parameters")["rows"]) + ".",
        "**Guardrails.** Only the dedicated server submits telemetry of online matches; a drill is recommended only for an error with at least 5 opportunities; no tier below confidence 0.65 or 20 opportunities; the tier model is hidden until it passes the gate of NFR-04; the AI service is reachable only from the API network with its key.",
        "**Fallback on error or delay.** A failed call returns the job to pending with back-off, at most 10 attempts, then failed (SM-13); a lost lease returns the job to pending. The player sees \"Phân tích chưa xong\" and **THỬ LẠI** after 90 seconds and can open the analysis later; the rest of the game does not wait for the AI.",
        "**Logging for evaluation.** Telemetry sessions, jobs and results are kept in the database (aitelemetrysessions, aitelemetryparts, aianalysisjobs, aicoachingsessions); expert labels are stored in ExpertReviews and exported as datasets (FR-33) to measure precision, recall and macro-F1 (NFR-04).",
    ])

    # ================================================================== 4
    r.h2("4. Design Traceability")
    r.p("Table %d extends the matrix of Report 3 §9 with the classes or services and the entities that realise each requirement (Feature → Screen → Class/Service → Entity). A requirement can use several screens, classes and entities; an empty entity cell means that the requirement stores nothing on the server." % r.next_table())
    import r3_data
    ui_by_fr = collections.defaultdict(list)
    for n, (_, frs) in r3_data.UI_LINK.items():
        for fr in re.findall(r"FR-\d\d", frs):
            ui_by_fr[fr].append("UI-%02d" % n)
    rows = [[fr, ", ".join(ui_by_fr.get(fr, [])) or "– (no screen; non-screen settlement)", cls, ent] for fr, (cls, ent) in sorted(FR_DESIGN.items())]
    r.table(["FR", "UI", "Class / Service", "Entity"], rows, widths=[1.3, 3.2, 7.0, 4.0], size=7.5, caption="Design traceability")
