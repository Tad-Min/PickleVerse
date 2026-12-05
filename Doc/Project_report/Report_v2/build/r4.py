"""Report 4 – Software Design Document (SEP490 v2). Content from Report 4 v1.7, generated from the repository
(folder trees, schema, API list) where the template asks for it."""
import collections
import json
import os
import re

import api_v2
import pkv
import schema
import tree
from pkv import OLD4 as T
from v2lib import NEW_DIAGRAMS, V2_DIR

TITLE = "Report 4 – Software Design Document"
TEMPLATE = "SEP490_Report4_Software_Design_Document_v2.docx"
OUT = "SEP490_Report4_Software_Design_Document.docx"
H1 = "II. Software Design Document"
TOOL_DATE = "03/12/2026"

V2_ROW = ("01/12/2026", "M", "Nguyễn Gia Huy",
          "v2.0 – Moved to the SEP490 v2 template (ISO/IEC 29110-5-1-2:2025): components with their communication; "
          "deployment; five ADRs in the template form (other decisions listed); technology stack with reasons; folder "
          "trees, logical table list, index list and API list generated from the repository at main @ 3a4457a "
          "(163 endpoints after the admin shop-item endpoints of pull request #7); core class design; five key "
          "interactions; three algorithms in pseudocode; UI and AI component design; design traceability FR → UI → "
          "class → entity. Component, deployment, ERD and sequence diagrams redrawn in the Visual Paradigm notation; "
          "logical ERDs with keys and data types generated from src/Database.sql in nine views; alt fragments of the "
          "dedicated-server interaction checked against the code.")

VP_ARCH = "Doc/Project_report/Report_v2/build/vparch.py"
VP_ERD = "Doc/Project_report/Report_v2/build/diagrams_vp.py (entities from src/Database.sql)"
VP_CERD = "Doc/Project_report/Report_v2/build/diagrams_vp.py"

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
    "Gmail SMTP": "Web API (verification codes) and its mail queue (reset codes)",
    "PayOS": "Web API (PayOsGateway) and the player's browser",
}

CONCEPT = [  # (entity = table of src/Database.sql, definition, key columns) – the entities of the conceptual ERDs
    ("Roles", "A role an account can hold: Player or Admin.", "RoleId, RoleName"),
    ("Users", "A registered account identified by its e-mail, with the password hash, its role and its status (ACTIVE, SUSPENDED, BANNED).", "UserId, Email, PasswordHash, RoleId, Status"),
    ("VerificationEmail", "A one-time code that verifies the e-mail of an account, with expiry and failed attempts.", "VerificationEmailId, UserId, Token, ExpiresAt, IsVerified"),
    ("PasswordResetChallenges", "The current password-reset challenge of an account (at most one), with the code hash, expiry and failed attempts.", "UserId, TokenHash, ExpiresAt, FailedAttempts, Consumed"),
    ("RefreshTokens", "A refresh token issued at sign-in, stored as a hash, with expiry and revocation.", "TokenId, UserId, TokenHash, ExpiresAt, IsRevoked"),
    ("PlayerProfiles", "Game identity of an account: display name, character, level, XP, Elo, onboarding choice and lifetime statistics.", "UserId, PlayerName, Avatar, Level, Exp, Elo, ExperienceChoice"),
    ("Techniques", "A pickleball technique to be learnt (serve, drive, dink, volley, drop, reset, smash, footwork and others).", "TechniqueId, TechniqueName"),
    ("Lessons", "A unit of the curriculum with code, order and publication status; its drills are linked through LessonDrills.", "LessonId, Code, SortOrder, PublishStatus, ContentVersion"),
    ("Drills", "An exercise that practises one technique; Config holds the published configuration and DraftConfig the draft.", "DrillId, TechniqueId, Code, Config, DraftConfig"),
    ("TrainingSessions", "One attempt of a drill by a player with its result data; IsCurrent marks the attempt in progress (at most one per player) and Completed a finished attempt.", "AttemptId, PlayerId, LessonId, DrillId, Data, Completed, IsCurrent"),
    ("MatchmakingSearches", "One matchmaking search of a player with mode, region, protocol and state; it records the match it produced.", "SearchId, PlayerId, Mode, Region, State, MatchId"),
    ("GameMatches", "A bot, ranked, matched doubles or custom match with kind, mode, authority mode, status and rating policy.", "MatchId, Kind, Mode, AuthorityMode, Status, RatingPolicyVersion"),
    ("MatchScore", "One game (1 to 3) of a match with the score of each team; identified by the match and the game number.", "MatchId, GameNumber, TeamAScore, TeamBScore, Completed"),
    ("ratingledger", "The Elo change of one player caused by one ranked match: Elo before and after, the opponent's Elo and the rating policy.", "playerid, matchid, beforeelo, delta, afterelo"),
    ("MatchHistoryReplay", "The stored recording of a match: the object key of its manifest in the object store.", "MatchId, ObjectKey"),
    ("Currencies", "In-game currency: Tokenpad (earned by playing) and Elite Token (credited with the membership).", "CurrencyId, CurrencyName"),
    ("Cosmetics", "A purchasable or granted item (paddle, outfit, hat) with type, price and currency.", "CosmeticId, ItemCode, Type, Price, CurrencyId"),
    ("MembershipOrders", "An order of the lifetime membership with the PayOS payment link, amount, Elite Token bonus, status (PENDING, PAID, CANCELLED, EXPIRED) and payment time.", "OrderCode, PlayerId, PaymentLinkId, AmountVnd, EliteTokenBonus, Status, PaidAt"),
    ("Missions", "A daily or weekly goal with target and reward.", "MissionId, Code, Type, Target, Reward"),
    ("Achievements", "A long-term goal (wins, matches, points, streaks) with a one-time reward.", "AchievementId, AchievementCode, Type, Target, Reward"),
    ("ReportPlayerInMatch", "A report by one player about another player in a given match, with reason, status and decision.", "ReporterId, ReportedPlayerId, MatchId, Reason, Status, ReviewerId"),
    ("UserSanctions", "A restriction (suspension with expiry, or ban) applied to an account, with reason, actor and revocation data.", "SanctionId, UserId, ActorId, Restriction, ExpiresAt, RevokedAt"),
    ("SanctionAppeals", "A restricted player's written objection to one sanction, with status and decision.", "AppealId, SanctionId, UserId, Statement, Status"),
    ("aitelemetrysessions", "The shot-level telemetry of one drill or match, uploaded for analysis as a batch of parts.", "batchid, playerid, sessionid, sessiontype, partcount"),
    ("aitelemetryparts", "One uploaded part of a telemetry batch with its shots.", "batchid, partindex, shots"),
    ("aianalysisjobs", "The queued analysis job of a telemetry batch, with state, attempts and lease.", "batchid, state, attempts, leaseuntil"),
    ("aicoachingsessions", "The AI analysis of a telemetry batch: findings, summary, recommendations and optional tier.", "batchid, playerid, sessionid, result"),
    ("ExpertReviews", "An expert's labels for a telemetry batch (level, errors, data group), used to evaluate the AI.", "ReviewId, BatchId, ReviewerId, Version, Data"),
    ("SocialMedia", "An uploaded MP4 video of a player; it is attached to at most one post.", "MediaId, OwnerId, Bytes, Ready"),
    ("SocialPosts", "A post of a player in the social feed with text, audience and an optional video and shared match replay.", "PostId, AuthorId, Body, Audience, MediaId, ReplayMatchId"),
    ("SocialPostComments", "A comment of a player on a post.", "CommentId, PostId, AuthorId, Body"),
    ("SocialConversations", "The direct-message thread between two players; each pair has at most one.", "ConversationId, FirstPlayerId, SecondPlayerId"),
    ("SocialMessages", "A direct message in a conversation with the sender and the client message ID used for retries.", "MessageId, ConversationId, SenderId, ClientMessageId, Body"),
]

# Tables of the logical model that are not entities of the conceptual ERDs: a junction table is named on its relationship
# (figure key, relationship label, first entity, second entity); the other tables are not drawn (reason).
JUNCTIONS = [
    ("Friendships", "account", "friend of", "Users", "Users"), ("BlockedUsers", "account", "blocks", "Users", "Users"),
    ("FriendRequests", "account", "requests friendship", "Users", "Users"), ("LessonDrills", "training", "contains", "Lessons", "Drills"),
    ("PlayerTechniqueMastery", "training", "masters", "PlayerProfiles", "Techniques"),
    ("GameMatchPlayers", "match", "participates", "PlayerProfiles", "GameMatches"),
    ("PlayerCurrencies", "economy", "holds", "PlayerProfiles", "Currencies"), ("CosmeticPrices", "economy", "priced in", "Cosmetics", "Currencies"),
    ("PlayerCosmetics", "economy", "owns", "PlayerProfiles", "Cosmetics"), ("PlayerMissions", "economy", "progresses", "PlayerProfiles", "Missions"),
    ("PlayerAchievements", "economy", "earns", "PlayerProfiles", "Achievements"), ("SocialPostLikes", "feed", "likes", "PlayerProfiles", "SocialPosts"),
    ("SocialPostExclusions", "feed", "excludes", "PlayerProfiles", "SocialPosts"),
    ("SocialConversationMembers", "feed", "member of", "PlayerProfiles", "SocialConversations"),
]
NOT_DRAWN = [
    ("PlayerLoginDays", "activity log (retention analytics)"), ("PlayerActivityDays", "activity log (analytics)"),
    ("TechniqueReferences", "reference data of Techniques"), ("PlayerTechniquesErrors", "detail of training and match results"),
    ("PlayerLessonDrills", "best result per lesson drill, kept with TrainingSessions"), ("GameCommands", "technical idempotency log"),
    ("CurrencyTransactions", "ledger behind PlayerCurrencies"), ("ProgressRewardGrants", "log of one-time rewards"),
    ("CoachingDemoSessions", "demonstration data"), ("aicoachingprofiles", "aggregated coaching profile of a player"),
    ("ContentCatalogs", "published snapshot of the content"), ("DedicatedOperations", "operational record of dedicated matches"),
    ("AdminAudits", "audit trail"),
]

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
    "FR-01": ("AccountScreen, AccountService, AuthController, AuthService, IEmailSender", "Users, VerificationEmail, PlayerProfiles"),
    "FR-02": ("AccountScreen, AccountService, AuthController, AuthService", "Users, Roles, RefreshTokens"),
    "FR-03": ("AccountScreen, AuthController, AuthService, SmtpEmailSender", "Users, PasswordResetChallenges"),
    "FR-04": ("PlayerProgressionMenu, GameController, OnlineGameService", "PlayerProfiles"),
    "FR-05": ("Settings scene (PickleVerse.Settings)", "– (settings are stored on the device)"),
    "FR-06": ("Tutorial director (PickleVerse.LocalMatch), GameController", "PlayerProfiles"),
    "FR-07": ("TrainingDirector, ProgressionRuntime, IGameCatalogService", "Lessons, Drills"),
    "FR-08": ("TrainingDirector, TrainingEngine, GameTrainingController, OnlineGameService", "TrainingSessions, Drills, PlayerCurrencies"),
    "FR-09": ("OfflineTrainingStore, ProgressionRuntime, GameTrainingController, OnlineGameService", "TrainingSessions"),
    "FR-10": ("PlayerProgressionMenu, ProgressionRuntime", "TrainingSessions, Techniques"),
    "FR-11": ("ShotInput, ShotIntent, PaddleContact, ShotTrajectory, BallFlight", "– (no persistent entity)"),
    "FR-12": ("SinglesRules, PickleballRules, BotMatch", "GameMatches, MatchScore"),
    "FR-13": ("BotMatch, LocalBot, BhTreeBot, BotPolicy, BotTierProfile", "GameMatches"),
    "FR-14": ("MultiplayerApp, PlayMultiplayerPresenter, GameController, OnlineGameService", "MatchmakingSearches, GameMatches, GameMatchPlayers"),
    "FR-15": ("PlayMultiplayerPresenter, LobbyFriendsSidebar, PhotonRoomState, PhotonSession", "GameMatches"),
    "FR-16": ("DedicatedWorker, DedicatedAdmission, NetworkMatch, NetworkPlayer, DedicatedServerService", "GameMatches, MatchScore, MatchHistoryReplay"),
    "FR-17": ("MultiplayerApp, SurrenderDesk, SurrenderPanel, DedicatedWorker", "GameMatches"),
    "FR-18": ("OnlineGameService, DedicatedServerService, GameRepository", "GameMatches, GameMatchPlayers, MatchScore, ratingledger, PlayerCurrencies"),
    "FR-19": ("CoachingRuntime, AiCoachingController, HybridCoachingService, HybridAiWorker, engine.analyze(), TierPredictor", "aitelemetrysessions, aicoachingsessions"),
    "FR-20": ("OnlineGameService, ProgressionRuntime", "PlayerProfiles, PlayerCosmetics, ProgressRewardGrants"),
    "FR-21": ("PlayerProgressionMenu, OnlineGameService", "Missions, PlayerMissions, Achievements, PlayerAchievements"),
    "FR-22": ("ShopScreen, OnlineGameService", "Cosmetics, PlayerCosmetics, PlayerCurrencies"),
    "FR-23": ("ShopScreen, OnlineGameService", "PlayerCosmetics"),
    "FR-24": ("GameMatchesController, OnlineReplaysController, IMatchReplayService, ReplayView", "GameMatches, MatchScore, MatchHistoryReplay"),
    "FR-25": ("OfflineSocialMenu, OnlineSocialController, OnlineSocialService", "Friendships, FriendRequests, BlockedUsers"),
    "FR-26": ("OnlineSocialController, OnlineSocialService", "PlayerProfiles"),
    "FR-27": ("GameMatchesController, IModerationService", "ReportPlayerInMatch"),
    "FR-28": ("AdminModerationController, IModerationService", "UserSanctions, SanctionAppeals"),
    "FR-29": ("Users page, AdminController, ProgressResetController, IAuthService, IProgressResetService", "Users, Roles, UserSanctions"),
    "FR-30": ("Moderation page, AdminModerationController, IModerationService, ReplayLaunchController, ReplayLaunchService", "ReportPlayerInMatch, UserSanctions, SanctionAppeals"),
    "FR-31": ("CMS page, ContentController, IContentService", "Lessons, LessonDrills, Drills, Techniques, Cosmetics, Missions"),
    "FR-32": ("Matches page, Analytics page, LiveMatchesController, AnalyticsController, IAnalyticsService", "GameMatches"),
    "FR-33": ("Analytics page (expert review), ExpertReviewController, IExpertReviewService", "aitelemetrysessions, ExpertReviews"),
    "FR-34": ("SocialLobbyMenu, SocialContentController, SocialContentService, SocialMediaService", "SocialPosts, SocialMedia, SocialPostComments, MatchHistoryReplay"),
    "FR-35": ("SocialLobbyMenu, SocialHub, SocialDirectService, SocialSessionService", "SocialConversations, SocialConversationMembers, SocialMessages"),
    "FR-36": ("MembershipPanel, MembershipController, MembershipService, PayOsGateway", "MembershipOrders, PlayerCurrencies"),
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
    return pkv.old_changes("gen_r4") + [V2_ROW, ("02/12/2026", "M", "Nguyễn Gia Huy", "v2.2 – Committee review: designs of AI-03 (adaptive bot) and AI-04 (drill ranker) added to §3.6; AI service stack with ONNX Runtime; Unity 6000.6.4f1; note that Figure 20 shows the design of v1.7; UI screens of the build of main @ 2d3c2b9."), ("02/12/2026", "M", "Nguyễn Gia Huy", "v2.3 – Second committee review: both class diagrams of §3.1 redrawn from the code of main @ 95add70 in the notation of Visual Paradigm (the out-of-date single-slot design removed); folder trees generated from origin/main; deployment status (runs 106 – 129); NFR-04 and NFR-03 references in the design decisions; 28 controller files."), ("02/12/2026", "M", "Nguyễn Gia Huy", "v2.4 – Sentence on Figma removed from the representative screens; the Gmail SMTP interface lists the Web API (verification codes) and its mail queue (reset codes)."), ("03/12/2026", "M", "Nguyễn Gia Huy", "v2.5 – Conceptual ERDs redrawn with the table names of src/Database.sql and the junction tables named on the many-to-many relationships; Table of conceptual entities with key columns and a new table that places the other 27 tables; design traceability by table names; deployment diagram with pgAdmin, its HTTPS site pgadmin.tad-min.io.vn on the host Caddy and the host ports of the containers (Table 2 has a pgadmin row); object storage marked as a data store of the system; the dedicated-server sequence shows PhotonSession as the owner of StartDedicatedAsync and JoinDedicatedAsync, and its part 2 continues the numbering at 31; the schema reader no longer splits JSON defaults (Missions, Achievements); generated figures of 03/12/2026 (main @ ab7a797).")]


def write(r, h1=H1):
    r.h1(h1)
    # ================================================================== 1
    r.h2("1. Architectural Design")
    r.h3("1.1 System Architecture")
    r.p("PickleVerse uses a client–server architecture with five deployable sub-systems. The Unity game client contains the presentation, the local gameplay simulation used for training and bot matches, and an offline store. All persistent data and business rules that must be trusted are on the server side: the ASP.NET Core Web API owns accounts, progression, economy, matchmaking, moderation and payments; the Unity dedicated server owns the state of online matches; the AI coaching service analyses shot telemetry; the React administration application is a pure client of the Web API. Background workers run inside the Web API process. PostgreSQL is the system of record, Redis holds short-lived coordination data and object storage keeps replays and videos.")
    r.p(re.sub(r"\(Report 3\)", "(Report 3 §5)", T.AUTHORITY))
    r.p("Figure %d is the UML component diagram, drawn in the notation of Visual Paradigm: each component is a box with the component icon; an interface that a component provides is a ball on a short line (lollipop) labelled with its protocol, and a dashed arrow from another component to the ball means that this component uses the interface. The Background Workers component is nested in the Web API because it runs in the same process. The users and the external systems are those of the context diagram of Report 3. Table %d gives the responsibility, technology and communication of each component." % (r.next_figure(), r.next_table()))
    r.figure("r4v2_architecture.png", "System architecture – UML component diagram with provided interfaces and their users", landscape=True, source=VP_ARCH)
    r.table(["Component", "Responsibility", "Technology", "Communicates with"],
            [[c[0], c[2], c[1], COMM[c[0]]] for c in T.COMPONENTS], widths=[2.6, 5.0, 3.3, 4.6], size=8, caption="Components")

    r.h3("1.2 Deployment View")
    dep = T.DEPLOY_INTRO
    dep = dep.replace("Figure 2 shows the staging deployment", "Figure %d shows the staging deployment" % r.next_figure())
    dep = dep.replace("Table 2 lists the ports", "Table %d lists the ports" % r.next_table())
    dep = dep.replace("**Status on 25/11/2026:**", "**Status on 25/11/2026:**")
    r.p(dep)
    r.p("After the v1.x reports, runs 106 – 114 and 122 deployed main @ d193a7f to 92c40d2 (25/11 – 01/12/2026); runs 124 – 129 of the comment commits of 01/12/2026 failed in the publish job, and runs 130 and 131 of 02/12/2026 deployed main @ 19dbdb1 and ab7a797, which staging runs now (Report 6 §1). The installation and configuration steps of this deployment are given in Report 6 §2.")
    r.p("In Figure %d the nodes are three-dimensional boxes: «device» for a physical or virtual machine, «executionEnvironment» for software that hosts other elements (the Caddy host service and Docker Engine), «container» for a Docker container and «cloud service» or «service» for a provider outside the project. Artifacts installed on the players' devices carry the «artifact» stereotype. Each line is a communication path labelled with its protocol and port." % r.next_figure())
    r.figure("r4v2_deployment.png", "Deployment diagram of the staging environment", landscape=True, source=VP_ARCH)
    nodes = [list(n) for n in T.NODES]
    nodes.insert([n[0] for n in nodes].index("postgres") + 1, ["pgadmin", "dpage/pgadmin4:latest", "80/tcp (bound to PGADMIN_BIND:PGADMIN_PORT, default 127.0.0.1:15050)", "pgAdmin 4 for the administration of postgres; published by the host Caddy at https://pgadmin.tad-min.io.vn (sign-in page of pgAdmin, checked on 03/12/2026); this site is not in deploy/linux/Caddyfile of the repository"])
    r.table(["Node / container", "Image or artifact", "Port", "Notes"], nodes, widths=[2.8, 3.6, 2.2, 6.9], size=8,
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
        reason = d[3].rstrip(". ") + "." + ((" " + extra.rstrip(". ") + ".") if extra else "")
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
    r.p("The folder trees below are generated from the files tracked by Git (`git ls-tree` of origin/main, script build/tree.py) on %s at main @ %s; the number after each folder is its count of tracked files (Unity .meta files excluded). The responsibility tables come from the assembly definitions and projects." % (TOOL_DATE, tree.head() or pkv.HEAD))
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
    first, tno = r.next_figure(), r.next_table()
    r.p("The conceptual model shows the main entities of the system and the relationships between them, without attributes, data types or keys. It is drawn in seven views (Figures %d to %d) in the notation of Visual Paradigm. Every entity carries the name of its table in src/Database.sql, so that the logical model of §2.2 uses the same names: an entity is a rounded box with its name only; each relationship is a line with its name in italics and the crow's-foot cardinality at each end (two bars: exactly one; circle and bar: zero or one; circle and crow's foot: zero or many), so that it reads as a sentence, for example \"each account (Users) has exactly one role (Roles); a role is held by zero or many accounts\". A many-to-many relationship names in brackets the junction table that stores it, for example \"contains (LessonDrills)\". Table %d defines each entity in one sentence with its key columns, and Table %d shows where the other tables of the logical model are." % (first, first + 6, tno, tno + 1))
    figs = {}
    for key, png, cap in [("account", "r4v2_cerd_account.png", "accounts, profiles and social relations"), ("training", "r4v2_cerd_training.png", "techniques, lessons and training"),
                          ("match", "r4v2_cerd_match.png", "matches, ratings and replays"), ("economy", "r4v2_cerd_economy.png", "currencies, cosmetics, missions, achievements and membership"),
                          ("moderation", "r4v2_cerd_moderation.png", "reports, sanctions and appeals"), ("coaching", "r4v2_cerd_coaching.png", "telemetry, coaching and expert review"),
                          ("feed", "r4v2_cerd_feed.png", "posts, videos and messages")]:
        figs[key] = r.figure(png, "Conceptual ERD – " + cap, width_cm=15.0, max_height_cm=17, source=VP_CERD)
    r.table(["Entity (table)", "Definition", "Key columns"], [list(e) for e in CONCEPT],
            widths=[3.4, 7.6, 4.5], size=8, caption="Conceptual entities")
    desc = {k.lower(): v for k, v in T.TABLE_DESC.items()}
    rows = [[j, desc.get(j.lower(), ""), "Relationship \"%s\" between %s and %s (Figure %d)" % (lbl, e1, e2, figs[key]) if e1 != e2 else
             "Relationship \"%s\" of %s with itself (Figure %d)" % (lbl, e1, figs[key])] for j, key, lbl, e1, e2 in JUNCTIONS]
    rows += [[n, desc.get(n.lower(), ""), "Not drawn – " + why] for n, why in NOT_DRAWN]
    r.table(["Table", "Content", "In the conceptual model"], rows, widths=[3.6, 7.0, 4.9], size=8,
            caption="Other tables of the logical model")
    r.p("Membership has no table of its own: a player is a member when one of the player's MembershipOrders rows is PAID (PaidAt is set). The %d entities of the figures, the %d junction tables and the %d tables that are not drawn are the %d tables of src/Database.sql." % (len(CONCEPT), len(JUNCTIONS), len(NOT_DRAWN), len(CONCEPT) + len(JUNCTIONS) + len(NOT_DRAWN)))

    r.h3("2.2 Logical Data Model")
    tables = schema.parse()
    stats = schema.summary()
    ncols = sum(len(t["columns"]) for t in tables)
    r.p("The logical model is derived from src/Database.sql and split into nine subject areas because it has %d tables (Figures %d to %d). Table %d is generated from the schema by build/schema.py on %s: for every table its primary key, its foreign keys and its UNIQUE, CHECK and index constraints. Every conceptual entity of §2.1 is the table of the same name, and every many-to-many relationship of §2.1 is the junction table named on it (for example LessonDrills, PlayerCosmetics, PlayerMissions); business rules that the database can check are CHECK, UNIQUE or partial unique constraints." % (stats["tables"], r.next_figure(), r.next_figure() + 8, r.next_table(), TOOL_DATE))
    r.p("**Notation (Visual Paradigm).** Each table is a rounded box with its name and one row per column: the key marks (PK primary key, FK foreign key, UK unique), the column name (primary key in bold, foreign key in italics) and the PostgreSQL data type. A solid line is an identifying relationship (the foreign key is part of the primary key) and a dashed line a non-identifying one. The crow's-foot end at the referenced table shows two bars when the foreign key is NOT NULL and a circle with a bar when it may be NULL; the end at the referencing table shows a circle with a crow's foot (zero or many), or a circle with a bar when the foreign key is also the primary or a unique key (zero or one). A lighter box is a table of another subject area, shown with its primary key only. The boxes, columns, keys and lines are generated from src/Database.sql by build/schema.py; only their positions are set by hand.")
    for png, cap in [("r4v2_lerd_account.png", "accounts and profiles"), ("r4v2_lerd_social.png", "friends and blocking"),
                     ("r4v2_lerd_content.png", "techniques, lessons and drills"), ("r4v2_lerd_training.png", "training progress of the players"),
                     ("r4v2_lerd_match.png", "matches, ratings, replays and matchmaking"), ("r4v2_lerd_economy.png", "currencies, cosmetics, missions and achievements"),
                     ("r4v2_lerd_moderation.png", "reports, sanctions, appeals and audit"), ("r4v2_lerd_coaching.png", "telemetry, coaching and expert review"),
                     ("r4v2_lerd_feed.png", "posts, videos and messages")]:
        r.figure(png, "Logical ERD – " + cap, width_cm=16.5, max_height_cm=21, landscape=(png == "r4v2_lerd_training.png"), source=VP_ERD)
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
    r.figure("r4v2_cls_training.png", "Class diagram – training and offline synchronisation", width_cm=15.5, max_height_cm=21,
             source="Doc/Project_report/Report_v2/build/vpclass.py")
    r.figure("r4v2_cls_dedicated.png", "Class diagram – dedicated server coordination: worker, controllers, lease monitor, service and the Redis lease pool of ADR-02", width_cm=15.5, max_height_cm=21,
             source="Doc/Project_report/Report_v2/build/vpclass.py")
    r.p("Both class diagrams were redrawn on 02/12/2026 from the code of main @ %s in the notation of Visual Paradigm: a solid line with an open arrow is a navigable association, a dashed line with an open arrow a dependency, a dashed line with a hollow triangle a realization and a hollow diamond an aggregation. Operations of the lease pool and the worker API are those of DedicatedLeaseRepository and DedicatedWorkerController; the earlier single-slot design of Report 4 v1.7 is replaced." % pkv.RC["commit"])
    resp = dict(T.RESP)
    r.table(["Class", "Type", "Responsibility", "BR implemented"], [[c, t, resp.get(c, ""), br] for c, t, br in CORE_CLASSES],
            widths=[3.6, 3.0, 6.4, 2.5], size=8, caption="Core classes")
    r.p("The other class diagrams of Report 4 v1.7 (account, gameplay core, bot, online client, coaching, progress, social, membership and administration) stay in Doc/Project_report/Report/diagrams/src; the classes they contain are traced to the requirements in §4.")

    r.h3("3.2 Key Interactions")
    r.p("The five interactions below are drawn in the notation of Visual Paradigm: a lifeline is a rectangle named :Class (a stick figure for a person or an external system) with a dashed line below it; a thin bar on a lifeline is an activation; a solid line with a filled head is a call, numbered in order, and a dashed line with an open head is a return. A frame labelled alt holds alternative branches separated by dashed lines, each with its guard in square brackets, opt an optional branch and loop a repetition; the guards name the business rule they check. Lifelines are the classes of §3.1 and of the source code, and messages are real method names or API routes. The two longest interactions, the dedicated server and the membership payment, are drawn in two parts so that the text stays readable; the message numbers of part 2 continue those of part 1.")
    seq = [
        ("Allocate the dedicated server and play", "This interaction decides who owns a ranked or private match and when its result becomes final, so a mistake breaks fairness or loses results (BR-29). When no server is free at the ready check, the reservation waits in Redis (phase WAITING_CAPACITY) before part 1 starts. In part 1 the worker takes the reserved match and reports ready; the client asks for a ticket every 0.5 seconds until the server is ready and receives an HMAC-signed connection token, and the worker checks each joining player with the API. In part 2 the worker renews its lease with heartbeats and the API saves the result once. Alternative fragments cover a lost lease (the match is interrupted), a refused admission, a failed heartbeat and a repeated or interrupted result.",
         [("r4v2_seq_dedicated_a", "part 1: allocation, ticket and admission"), ("r4v2_seq_dedicated_b", "part 2: heartbeats, result and release")]),
        ("Surrender a match", "Surrender ends a match early with a loss that changes Elo, so it must need the confirmation of every human of the team (BR-66). The request is held by SurrenderDesk on the match server; fragments cover refusal, withdrawal, the 20-second timeout, a disconnected partner and the 15-second wait before a new request.",
         [("r4v2_seq_surrender", None)]),
        ("Synchronise offline attempts", "Offline training must be applied exactly once after reconnection (BR-21, OBJ-04). Each queued attempt carries its request ID; fragments show APPLIED, DUPLICATE and REJECTED receipts and a delayed answer that cannot overwrite a newer snapshot.",
         [("r4v2_seq_offline_sync", None)]),
        ("Analyse a session", "The AI call is asynchronous and can fail or time out (AI-01). Telemetry is stored, a job is created, HybridAiWorker calls the AI service and retries failures; the client polls until the result is ready or offers a retry after 90 seconds.",
         [("r4v2_seq_coaching", None)]),
        ("Buy the membership", "This is the only real-money payment and the only external integration that credits value (BR-59, BR-60). In part 1 the order is signed and the PayOS page is opened in the browser; in part 2 the membership is activated only after the API has read the order from PayOS as fully paid. Fragments cover an existing membership, a pending order, an invalid signature, a partial payment, and a cancelled or expired order.",
         [("r4v2_seq_membership_a", "part 1: checkout"), ("r4v2_seq_membership_b", "part 2: payment confirmation")]),
    ]
    with open(os.path.join(NEW_DIAGRAMS, "r4v2_seq_layout.json"), encoding="utf-8") as f:
        seq_layout = json.load(f)
    for title, why, figs in seq:
        r.h4(title)
        r.p(why)
        for png, part in figs:
            r.figure(png + ".png", "Sequence diagram – " + title + ((", " + part) if part else ""), width_cm=16.5, max_height_cm=21.3,
                     landscape=seq_layout[png]["landscape"])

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
    r.p("**Representative screens.** Figures %d to %d show four screens of the core workflows. The screens of the release build are the reference." % (r.next_figure(), r.next_figure() + 3))
    shots = os.path.join(V2_DIR, "screenshots")
    for png, cap in [(os.path.join(shots, "v2_13_drill_result.png"), "UI-17 Drill Result (WF-01): target not reached"), (os.path.join(shots, "v2_22_ai_analysis.png"), "UI-22 Coaching Summary after a bot match (WF-02)"),
                     (os.path.join(shots, "v2_27_ready_check.png"), "UI-24 Ready Check after the match-found intro (WF-03)"), ("45_admin_moderation.png", "UI-48 Moderation page of the admin web (WF-04)")]:
        r.figure(png, cap + (" (Windows build of main @ 2d3c2b9, 01/12/2026)" if png.startswith(shots) else ""), width_cm=13.5, max_height_cm=9.5,
                 source=("Doc/Project_report/Report_v2/screenshots/" + os.path.basename(png)) if png.startswith(shots) else None)
    ui_def = [d for d in pkv.OLD5.DEFECTS if d[2] == "UI" and pkv.OLD5.defect_status(d[0]) == "Closed"]
    r.p("**Design changes after testing.** The playtest of 10/11/2026 and the end-to-end runs of 17–18/11/2026 led to these interface changes, each fixed and retested (defects of Report 5): " + "; ".join("%s %s" % (d[0], d[1][0].lower() + d[1][1:]) for d in ui_def) + ".")

    r.h3("3.6 AI Component Design")
    r.p("This section designs AI-01 and AI-02 of Report 3 §4.6; AI-03 and AI-04 are designed at the end of the section.")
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

    r.p("**AI-03 Adaptive bot (client).** BhTreeBot drives the bot with the Unity Behavior graph BhTree/Bot Behavior through a BehaviorGraphAgent: the graph waits, serves, chooses a shot, predicts the contact point, moves and recovers. BotTierProfile gives the parameters of the tier chosen from the player's Elo (BR-31): beginner from 100 Elo – reaction 0.28 s, aim error 0.30, aggressiveness 0.25; intermediate from 500 – 0.15 s, 0.16, 0.50; advanced from 2,000 – 0.08 s, 0.08, 0.75. The aggressiveness is the probability of an attacking shot. Fixed levels use the same graph with fixed profiles; the bot runs only in the client and sends no data. Tests: BotContactChanceTests, AdaptiveBotGraphTests, HybridAiTests (EditMode).")
    r.p("**AI-04 Drill ranker (AI service).** engine.recommend_drills calls MiniLmDrillRanker.rank only when the first eligible technique has at least two published alternatives with a profile (profiles exist for the six serve, dink and volley drills). The ranker encodes the English error description and the drill descriptions with all-MiniLM-L6-v2 (model.onnx and tokenizer.json in /app/minilm, one ONNX Runtime CPU thread, at most 128 tokens), orders the drills by cosine similarity and returns them; the rules keep the prerequisites, the error order and the tier priority. A lock allows one inference at a time per container; when it is busy, disabled or fails, the rule order is used. The Dockerfile pins the model revision and SHA-256 digests and runs smoke_minilm.py offline before the image is published.")

    # ================================================================== 4

    r.h2("4. Design Traceability")
    r.p("Table %d extends the matrix of Report 3 §9 with the classes or services and the entities that realise each requirement (Feature → Screen → Class/Service → Entity). A requirement can use several screens, classes and entities; an empty entity cell means that the requirement stores nothing on the server." % r.next_table())
    import r3_data
    ui_by_fr = collections.defaultdict(list)
    for n, (_, frs) in r3_data.UI_LINK.items():
        for fr in re.findall(r"FR-\d\d", frs):
            ui_by_fr[fr].append("UI-%02d" % n)
    rows = [[fr, ", ".join(ui_by_fr.get(fr, [])) or "– (no screen; non-screen settlement)", cls, ent] for fr, (cls, ent) in sorted(FR_DESIGN.items())]
    r.table(["FR", "UI", "Class / Service", "Entity (table)"], rows, widths=[1.3, 3.2, 7.0, 4.0], size=7.5, caption="Design traceability")
