BEGIN;

-- Kích hoạt extension pgcrypto để sinh UUID ngẫu nhiên
CREATE EXTENSION IF NOT EXISTS "pgcrypto";

--#region Authentication-Users
CREATE TABLE Roles (
    RoleId SERIAL PRIMARY KEY,
    RoleName VARCHAR(32) NOT NULL UNIQUE,
    Description VARCHAR(254) NOT NULL
);

CREATE TABLE Users (
    UserId UUID PRIMARY KEY DEFAULT gen_random_uuid(),
    Email VARCHAR(254) NOT NULL UNIQUE,
    IsVerified BOOLEAN NOT NULL DEFAULT FALSE,
    PasswordHash VARCHAR(254) NOT NULL,
    AuthVersion INT NOT NULL DEFAULT 0 CHECK (AuthVersion >= 0),
    RoleId INT NOT NULL,
    Status VARCHAR(20) NOT NULL DEFAULT 'ACTIVE' CHECK (Status IN ('ACTIVE', 'BANNED', 'SUSPENDED')),
    CreatedAt TIMESTAMPTZ NOT NULL DEFAULT CURRENT_TIMESTAMP,
    CONSTRAINT FK_Users_Roles FOREIGN KEY (RoleId) REFERENCES Roles(RoleId)
);

-- BEGIN ADMIN PROFILE SCHEMA
CREATE TABLE IF NOT EXISTS public.AdminProfiles (
    UserId UUID PRIMARY KEY CONSTRAINT FK_AdminProfiles_Users REFERENCES public.Users(UserId) ON DELETE CASCADE,
    FullName VARCHAR(160) NOT NULL CHECK (length(btrim(FullName)) > 0),
    DateOfBirth DATE,
    Gender VARCHAR(16) CHECK (Gender IN ('MALE', 'FEMALE', 'OTHER')),
    Address VARCHAR(500),
    PhoneNumber VARCHAR(32)
);
-- END ADMIN PROFILE SCHEMA

CREATE TABLE RefreshTokens (
    TokenId SERIAL PRIMARY KEY,
    UserId UUID NOT NULL,
    TokenHash VARCHAR(254) NOT NULL UNIQUE,
    ExpiresAt TIMESTAMPTZ NOT NULL,
    IsRevoked BOOLEAN NOT NULL DEFAULT FALSE,
    CreatedAt TIMESTAMPTZ NOT NULL DEFAULT CURRENT_TIMESTAMP,
    CONSTRAINT FK_RefreshTokens_Users FOREIGN KEY (UserId) REFERENCES Users(UserId) ON DELETE CASCADE
);

CREATE TABLE VerificationEmail (
    UserId UUID NOT NULL REFERENCES Users(UserId) ON DELETE CASCADE,
    Purpose VARCHAR(16) NOT NULL CHECK (Purpose IN ('VERIFY_EMAIL', 'RESET_PASSWORD')),
    ChallengeId UUID NOT NULL,
    TokenHash VARCHAR(64) NOT NULL,
    CreatedAt TIMESTAMPTZ NOT NULL,
    ExpiresAt TIMESTAMPTZ NOT NULL,
    FailedAttempts INT NOT NULL DEFAULT 0 CHECK (FailedAttempts >= 0),
    Consumed BOOLEAN NOT NULL DEFAULT FALSE,
    PRIMARY KEY (UserId, Purpose)
);

CREATE TABLE PlayerProfiles (
    UserId UUID PRIMARY KEY,
    Avatar VARCHAR(80) NOT NULL DEFAULT 'initial',
    PlayerName VARCHAR(18) NOT NULL UNIQUE,
    Elo INT NOT NULL DEFAULT 100 CHECK (Elo >= 100),
    IsMale BOOLEAN NOT NULL DEFAULT TRUE,
    TimePlayedSeconds BIGINT NOT NULL DEFAULT 0,
    Level INT NOT NULL DEFAULT 1 CHECK (Level >= 1),
    Exp INT NOT NULL DEFAULT 0 CHECK (Exp >= 0),
    WinStreak INT NOT NULL DEFAULT 0 CHECK (WinStreak >= 0),
    DayStreak INT NOT NULL DEFAULT 0 CHECK (DayStreak >= 0),
    WinCount INT NOT NULL DEFAULT 0 CHECK (WinCount >= 0),
    LoseCount INT NOT NULL DEFAULT 0 CHECK (LoseCount >= 0),
    Revision BIGINT NOT NULL DEFAULT 0,
    LearningEpoch BIGINT NOT NULL DEFAULT 0,
    LearningResetAt TIMESTAMPTZ,
    MissionEpoch BIGINT NOT NULL DEFAULT 0,
    EconomyEpoch BIGINT NOT NULL DEFAULT 0,
    ExperienceChoice VARCHAR(20) CHECK (ExperienceChoice IN ('NEW','EXPERIENCED')),
    TutorialCompleted BOOLEAN NOT NULL DEFAULT FALSE,
    TutorialSkipped BOOLEAN NOT NULL DEFAULT FALSE,
    TutorialCheckpoint INT NOT NULL DEFAULT 0 CHECK(TutorialCheckpoint BETWEEN 0 AND 17),
    DailyStreakEnabledAt TIMESTAMPTZ NULL,
    RankWinStreak INT NOT NULL DEFAULT 0,
    RankLossStreak INT NOT NULL DEFAULT 0,
    BestWinStreak INT NOT NULL DEFAULT 0,
    LifetimeMatches BIGINT NOT NULL DEFAULT 0,
    LifetimePoints BIGINT NOT NULL DEFAULT 0,
    LifetimeReturns BIGINT NOT NULL DEFAULT 0,
    LifetimeServes BIGINT NOT NULL DEFAULT 0,
    LifetimeBotMatches BIGINT NOT NULL DEFAULT 0,
    LifetimeHumanMatches BIGINT NOT NULL DEFAULT 0,
    LifetimeHumanWins BIGINT NOT NULL DEFAULT 0,
    LifetimeRankedWins BIGINT NOT NULL DEFAULT 0,
    LifetimeDoublesWins BIGINT NOT NULL DEFAULT 0,
    LifetimeHigherRatedWins BIGINT NOT NULL DEFAULT 0,
    CONSTRAINT FK_PlayerProfiles_Users FOREIGN KEY (UserId) REFERENCES Users(UserId) ON DELETE CASCADE
);

CREATE TABLE MembershipOrders (
    OrderCode BIGINT PRIMARY KEY CHECK (OrderCode BETWEEN 1 AND 9007199254740991),
    PlayerId UUID NOT NULL REFERENCES PlayerProfiles(UserId) ON DELETE CASCADE,
    PaymentLinkId VARCHAR(64) NOT NULL UNIQUE,
    CheckoutUrl VARCHAR(512) NOT NULL,
    AmountVnd INT NOT NULL CHECK (AmountVnd > 0),
    EliteTokenBonus INT NOT NULL CHECK (EliteTokenBonus >= 0),
    Status VARCHAR(16) NOT NULL CHECK (Status IN ('PENDING', 'PAID', 'CANCELLED', 'EXPIRED')),
    CreatedAt TIMESTAMPTZ NOT NULL,
    ExpiresAt TIMESTAMPTZ NOT NULL CHECK (ExpiresAt > CreatedAt),
    PaidAt TIMESTAMPTZ,
    LastCheckedAt TIMESTAMPTZ,
    CHECK ((Status = 'PAID') = (PaidAt IS NOT NULL))
);
CREATE UNIQUE INDEX membershiporders_one_pending_idx ON MembershipOrders(PlayerId) WHERE Status = 'PENDING';
CREATE INDEX membershiporders_member_idx ON MembershipOrders(PlayerId, PaidAt) WHERE PaidAt IS NOT NULL;
--#endregion

--#region Social-Friendships
CREATE TABLE FriendRequests (
    RequestId SERIAL PRIMARY KEY,
    SenderId UUID NOT NULL,
    ReceiverId UUID NOT NULL,
    Status VARCHAR(20) NOT NULL DEFAULT 'PENDING' CHECK (Status IN ('PENDING', 'ACCEPTED', 'DECLINED')),
    CreatedAt TIMESTAMPTZ NOT NULL DEFAULT CURRENT_TIMESTAMP,
    RespondedAt TIMESTAMPTZ NULL,
    CONSTRAINT CHK_FriendRequests_Self CHECK (SenderId != ReceiverId),
    CONSTRAINT UQ_Sender_Receiver UNIQUE (SenderId, ReceiverId),
    CONSTRAINT FK_FriendRequests_Sender FOREIGN KEY (SenderId) REFERENCES Users(UserId) ON DELETE CASCADE,
    CONSTRAINT FK_FriendRequests_Receiver FOREIGN KEY (ReceiverId) REFERENCES Users(UserId) ON DELETE CASCADE
);

CREATE TABLE Friendships (
    UserId1 UUID NOT NULL,
    UserId2 UUID NOT NULL,
    CreatedAt TIMESTAMPTZ NOT NULL DEFAULT CURRENT_TIMESTAMP,
    PRIMARY KEY (UserId1, UserId2),
    CONSTRAINT CHK_Friendship_Order CHECK (UserId1 < UserId2),
    CONSTRAINT FK_Friendships_User1 FOREIGN KEY (UserId1) REFERENCES Users(UserId) ON DELETE CASCADE,
    CONSTRAINT FK_Friendships_User2 FOREIGN KEY (UserId2) REFERENCES Users(UserId) ON DELETE CASCADE
);

CREATE TABLE BlockedUsers (
    UserId UUID NOT NULL,
    BlockedUserId UUID NOT NULL,
    CreatedAt TIMESTAMPTZ NOT NULL DEFAULT CURRENT_TIMESTAMP,
    PRIMARY KEY (UserId, BlockedUserId),
    CONSTRAINT CHK_Block_Self CHECK (UserId != BlockedUserId),
    CONSTRAINT FK_BlockedUsers_User FOREIGN KEY (UserId) REFERENCES Users(UserId) ON DELETE CASCADE,
    CONSTRAINT FK_BlockedUsers_Blocked FOREIGN KEY (BlockedUserId) REFERENCES Users(UserId) ON DELETE CASCADE
);
--#endregion

--#region Match-History
CREATE SEQUENCE GameMatches_History_Seq;
CREATE TABLE GameMatches (
    AuthorityMode VARCHAR(16) NOT NULL DEFAULT 'shared' CHECK (AuthorityMode IN ('shared', 'dedicated')),
    ServerHeartbeatAt TIMESTAMPTZ NULL,
    MatchId UUID PRIMARY KEY,
    Kind VARCHAR(32) NOT NULL,
    Status VARCHAR(20) NOT NULL DEFAULT 'PREPARING' CHECK(Status IN ('PREPARING','PLAYING','FINISHED','CANCELLED')),
    RatingPolicyVersion VARCHAR(64) NOT NULL DEFAULT 'legacy-v1',
    Mode SMALLINT NOT NULL DEFAULT 1 CHECK (Mode IN (1,2)),
    PhotonSession VARCHAR(100),
    SearchId UUID,
    Region VARCHAR(30),
    Night BOOLEAN NOT NULL DEFAULT FALSE,
    Venue SMALLINT NOT NULL DEFAULT 0 CHECK (Venue IN (0,1)),
    CreatedAt TIMESTAMPTZ NOT NULL DEFAULT CURRENT_TIMESTAMP,
    UpdatedAt TIMESTAMPTZ NOT NULL DEFAULT CURRENT_TIMESTAMP,
    StartedAt TIMESTAMPTZ NULL,
    EndedAt TIMESTAMPTZ NULL,
    Sequence BIGINT UNIQUE,
    CONSTRAINT CHK_GameMatches_Finished CHECK (Status <> 'FINISHED' OR (EndedAt IS NOT NULL AND Sequence IS NOT NULL))
);

CREATE TABLE PlayerLoginDays (
    PlayerId UUID NOT NULL REFERENCES Users(UserId) ON DELETE CASCADE,
    Day DATE NOT NULL,
    FirstAt TIMESTAMPTZ NOT NULL,
    LastAt TIMESTAMPTZ NOT NULL,
    PRIMARY KEY(PlayerId,Day)
);
CREATE INDEX PlayerLoginDays_Day_Idx ON PlayerLoginDays(Day,PlayerId);
CREATE TABLE PlayerActivityDays (
    PlayerId UUID NOT NULL REFERENCES PlayerProfiles(UserId) ON DELETE CASCADE,
    Day DATE NOT NULL,
    Seconds BIGINT NOT NULL CHECK(Seconds>=0),
    PRIMARY KEY(PlayerId,Day)
);
CREATE TABLE MatchmakingSearches (
    SearchId UUID PRIMARY KEY,
    PlayerId UUID NOT NULL REFERENCES PlayerProfiles(UserId) ON DELETE CASCADE,
    Mode INT NOT NULL CHECK(Mode IN (1,2)),
    Region VARCHAR(30) NOT NULL,
    Protocol INT NOT NULL,
    State VARCHAR(20) NOT NULL CHECK(State IN ('SEARCHING','MATCHED','BOT','CANCELLED','TIMEOUT')),
    StartedAt TIMESTAMPTZ NOT NULL,
    LastSeenAt TIMESTAMPTZ NOT NULL,
    EndedAt TIMESTAMPTZ,
    WaitMilliseconds BIGINT CHECK(WaitMilliseconds>=0),
    MatchId UUID,
    CancelledAfterAssignment BOOLEAN NOT NULL DEFAULT FALSE
);
CREATE INDEX MatchmakingSearches_Start_Idx ON MatchmakingSearches(StartedAt,State);

CREATE TABLE ReportPlayerInMatch (
    ReporterId UUID NOT NULL,       
    ReportedPlayerId UUID NOT NULL,  
    MatchId UUID NOT NULL,      
    Reason VARCHAR(254) NOT NULL,
    Status VARCHAR(20) NOT NULL DEFAULT 'PENDING' CHECK (Status IN ('PENDING', 'CHECKING', 'ACCEPTED', 'DECLINED')),
    CreatedAt TIMESTAMPTZ NOT NULL DEFAULT CURRENT_TIMESTAMP,
    UpdatedAt TIMESTAMPTZ NOT NULL DEFAULT CURRENT_TIMESTAMP,
    ReviewerId UUID REFERENCES Users(UserId),
    DecisionReason VARCHAR(2000),
    PRIMARY KEY (ReporterId, ReportedPlayerId, MatchId),
    CONSTRAINT CHK_CannotReportSelf CHECK (ReporterId != ReportedPlayerId),
    CONSTRAINT FK_Report_Reporter FOREIGN KEY (ReporterId) REFERENCES PlayerProfiles(UserId) ON DELETE CASCADE,
    CONSTRAINT FK_Report_ReportedPlayer FOREIGN KEY (ReportedPlayerId) REFERENCES PlayerProfiles(UserId) ON DELETE CASCADE,
    CONSTRAINT FK_Report_GameMatches FOREIGN KEY (MatchId) REFERENCES GameMatches(MatchId) ON DELETE CASCADE
);

-- BEGIN REPORT CATEGORY SCHEMA
CREATE TABLE IF NOT EXISTS ReportCategories (
    Id INTEGER GENERATED ALWAYS AS IDENTITY PRIMARY KEY,
    Code VARCHAR(32) NOT NULL,
    Name VARCHAR(80) NOT NULL,
    Description VARCHAR(255) NOT NULL,
    SortOrder SMALLINT NOT NULL,
    IsDelete BOOLEAN NOT NULL DEFAULT FALSE
);

CREATE UNIQUE INDEX IF NOT EXISTS ReportCategories_ActiveCode_Idx ON ReportCategories(Code) WHERE NOT IsDelete;
CREATE UNIQUE INDEX IF NOT EXISTS ReportCategories_ActiveSortOrder_Idx ON ReportCategories(SortOrder) WHERE NOT IsDelete;

CREATE TABLE IF NOT EXISTS ReportPlayerInMatchCategories (
    ReporterId UUID NOT NULL,
    ReportedPlayerId UUID NOT NULL,
    MatchId UUID NOT NULL,
    CategoryId INTEGER NOT NULL REFERENCES ReportCategories(Id) ON DELETE RESTRICT,
    PRIMARY KEY (ReporterId, ReportedPlayerId, MatchId, CategoryId),
    FOREIGN KEY (ReporterId, ReportedPlayerId, MatchId)
        REFERENCES ReportPlayerInMatch(ReporterId, ReportedPlayerId, MatchId) ON DELETE CASCADE
);

CREATE OR REPLACE FUNCTION protect_report_category_history() RETURNS TRIGGER
LANGUAGE plpgsql AS $$
BEGIN
    IF TG_OP = 'DELETE' THEN
        RAISE EXCEPTION 'Archive report categories by setting IsDelete to true';
    END IF;
    IF (NEW.Id, NEW.Code, NEW.Name, NEW.Description, NEW.SortOrder)
        IS DISTINCT FROM (OLD.Id, OLD.Code, OLD.Name, OLD.Description, OLD.SortOrder)
        OR (OLD.IsDelete AND NOT NEW.IsDelete) THEN
        RAISE EXCEPTION 'Insert a new report category version instead of editing an existing one';
    END IF;
    RETURN NEW;
END;
$$;

DROP TRIGGER IF EXISTS ReportCategories_ProtectHistory ON ReportCategories;
CREATE TRIGGER ReportCategories_ProtectHistory
    BEFORE UPDATE OR DELETE ON ReportCategories
    FOR EACH ROW EXECUTE FUNCTION protect_report_category_history();

CREATE OR REPLACE FUNCTION revise_report_category(category_id INTEGER, new_name TEXT, new_description TEXT, new_sort_order INTEGER)
RETURNS INTEGER LANGUAGE plpgsql AS $$
DECLARE
    previous_code ReportCategories.Code%TYPE;
    new_id INTEGER;
BEGIN
    UPDATE ReportCategories SET IsDelete = TRUE WHERE Id = category_id AND NOT IsDelete
        RETURNING Code INTO previous_code;
    IF NOT FOUND THEN
        RAISE EXCEPTION 'Active report category % was not found', category_id;
    END IF;

    INSERT INTO ReportCategories (Code, Name, Description, SortOrder)
    VALUES (previous_code, new_name, new_description, new_sort_order)
    RETURNING Id INTO new_id;
    RETURN new_id;
END;
$$;

INSERT INTO ReportCategories (Code, Name, Description, SortOrder)
SELECT seed.Code, seed.Name, seed.Description, seed.SortOrder
FROM (VALUES
    ('afk', 'Rời trận/AFK', 'Mất kết nối hoặc không tích cực tham gia.', 1),
    ('team-sabotage', 'Phá đội', 'Cố tình không đánh bóng hoặc phá rối đồng đội.', 2),
    ('cheating', 'Gian lận', 'Sử dụng mã lệnh hoặc phần mềm bên thứ ba không được phép.', 3),
    ('rank-manipulation', 'Thao túng xếp hạng', 'Cày thuê, dàn xếp kết quả hoặc cố ý tụt Elo.', 4),
    ('inappropriate-name', 'Tên không phù hợp', 'Tên tài khoản không phù hợp hoặc mang tính xúc phạm.', 5),
    ('other', 'Khác', 'Hành vi ngoài các nhóm trên.', 6)
) AS seed(Code, Name, Description, SortOrder)
WHERE NOT EXISTS (SELECT 1 FROM ReportCategories AS category WHERE category.Code = seed.Code)
ORDER BY seed.SortOrder
ON CONFLICT (Code) WHERE NOT IsDelete DO NOTHING;
-- END REPORT CATEGORY SCHEMA

CREATE TABLE UserSanctions (
    SanctionId UUID PRIMARY KEY,
    UserId UUID NOT NULL REFERENCES Users(UserId),
    ActorId UUID NOT NULL REFERENCES Users(UserId),
    Restriction VARCHAR(20) NOT NULL CHECK(Restriction IN ('BANNED','SUSPENDED')),
    Reason VARCHAR(2000) NOT NULL,
    CreatedAt TIMESTAMPTZ NOT NULL,
    ExpiresAt TIMESTAMPTZ,
    RevokedAt TIMESTAMPTZ,
    RevokedBy UUID REFERENCES Users(UserId),
    RevocationReason VARCHAR(2000),
    ReportMatchId UUID REFERENCES GameMatches(MatchId),
    ReporterId UUID REFERENCES Users(UserId),
    CHECK(ExpiresAt IS NULL OR ExpiresAt > CreatedAt),
    CHECK(Restriction <> 'SUSPENDED' OR ExpiresAt IS NOT NULL)
);
CREATE INDEX UserSanctions_User_Idx ON UserSanctions(UserId,CreatedAt DESC);
CREATE TABLE SanctionAppeals (
    AppealId UUID PRIMARY KEY,
    SanctionId UUID NOT NULL UNIQUE REFERENCES UserSanctions(SanctionId),
    UserId UUID NOT NULL REFERENCES Users(UserId),
    Statement VARCHAR(4000) NOT NULL,
    Status VARCHAR(20) NOT NULL CHECK(Status IN ('PENDING','CHECKING','ACCEPTED','DECLINED')),
    CreatedAt TIMESTAMPTZ NOT NULL,
    UpdatedAt TIMESTAMPTZ NOT NULL,
    ReviewerId UUID REFERENCES Users(UserId),
    DecisionReason VARCHAR(2000)
);

CREATE TABLE SocialMedia (
    MediaId UUID PRIMARY KEY,
    OwnerId UUID NOT NULL REFERENCES PlayerProfiles(UserId) ON DELETE CASCADE,
    Bytes BIGINT NOT NULL CHECK (Bytes BETWEEN 1 AND 250000000),
    CreatedAt TIMESTAMPTZ NOT NULL,
    Ready BOOLEAN NOT NULL DEFAULT FALSE,
    Deleted BOOLEAN NOT NULL DEFAULT FALSE
);
CREATE INDEX SocialMedia_Cleanup ON SocialMedia (CreatedAt);

CREATE TABLE SocialPosts (
    PostId BIGINT GENERATED ALWAYS AS IDENTITY PRIMARY KEY,
    AuthorId UUID NOT NULL REFERENCES PlayerProfiles(UserId) ON DELETE CASCADE,
    Body VARCHAR(2000) NOT NULL,
    Audience VARCHAR(20) NOT NULL CHECK (Audience IN ('community','private','friends','friends_except')),
    MediaId UUID UNIQUE REFERENCES SocialMedia(MediaId) ON DELETE SET NULL,
    ReplayMatchId UUID REFERENCES GameMatches(MatchId) ON DELETE CASCADE,
    CreatedAt TIMESTAMPTZ NOT NULL,
    EditedAt TIMESTAMPTZ,
    CHECK (length(btrim(Body)) > 0 OR MediaId IS NOT NULL OR ReplayMatchId IS NOT NULL)
);
CREATE INDEX SocialPosts_Author ON SocialPosts (AuthorId, PostId DESC);

CREATE TABLE SocialPostExclusions (
    PostId BIGINT NOT NULL REFERENCES SocialPosts(PostId) ON DELETE CASCADE,
    PlayerId UUID NOT NULL REFERENCES PlayerProfiles(UserId) ON DELETE CASCADE,
    PRIMARY KEY (PostId, PlayerId)
);
CREATE TABLE SocialPostLikes (
    PostId BIGINT NOT NULL REFERENCES SocialPosts(PostId) ON DELETE CASCADE,
    PlayerId UUID NOT NULL REFERENCES PlayerProfiles(UserId) ON DELETE CASCADE,
    PRIMARY KEY (PostId, PlayerId)
);
CREATE TABLE SocialPostComments (
    CommentId BIGINT GENERATED ALWAYS AS IDENTITY PRIMARY KEY,
    PostId BIGINT NOT NULL REFERENCES SocialPosts(PostId) ON DELETE CASCADE,
    AuthorId UUID NOT NULL REFERENCES PlayerProfiles(UserId) ON DELETE CASCADE,
    Body VARCHAR(1000) NOT NULL CHECK (length(btrim(Body)) > 0),
    CreatedAt TIMESTAMPTZ NOT NULL
);
CREATE INDEX SocialPostComments_Page ON SocialPostComments (PostId, CommentId DESC);

CREATE TABLE SocialConversations (
    ConversationId UUID PRIMARY KEY,
    FirstPlayerId UUID NOT NULL REFERENCES PlayerProfiles(UserId) ON DELETE CASCADE,
    SecondPlayerId UUID NOT NULL REFERENCES PlayerProfiles(UserId) ON DELETE CASCADE,
    UpdatedAt TIMESTAMPTZ NOT NULL,
    CHECK (FirstPlayerId < SecondPlayerId),
    UNIQUE (FirstPlayerId, SecondPlayerId)
);
CREATE TABLE SocialConversationMembers (
    ConversationId UUID NOT NULL REFERENCES SocialConversations(ConversationId) ON DELETE CASCADE,
    PlayerId UUID NOT NULL REFERENCES PlayerProfiles(UserId) ON DELETE CASCADE,
    ReadThrough BIGINT NOT NULL DEFAULT 0 CHECK (ReadThrough >= 0),
    PRIMARY KEY (ConversationId, PlayerId)
);
CREATE INDEX SocialConversationMembers_Player ON SocialConversationMembers (PlayerId);
CREATE TABLE SocialMessages (
    MessageId BIGINT GENERATED ALWAYS AS IDENTITY PRIMARY KEY,
    ConversationId UUID NOT NULL REFERENCES SocialConversations(ConversationId) ON DELETE CASCADE,
    SenderId UUID NOT NULL REFERENCES PlayerProfiles(UserId) ON DELETE CASCADE,
    ClientMessageId UUID NOT NULL,
    Body VARCHAR(1000) NOT NULL CHECK (length(btrim(Body)) > 0),
    CreatedAt TIMESTAMPTZ NOT NULL,
    UNIQUE (SenderId, ClientMessageId),
    FOREIGN KEY (ConversationId, SenderId) REFERENCES SocialConversationMembers(ConversationId, PlayerId) ON DELETE CASCADE
);
CREATE INDEX SocialMessages_Page ON SocialMessages (ConversationId, MessageId DESC);

CREATE TABLE MatchHistoryReplay (
    MatchId UUID PRIMARY KEY,
    ObjectKey VARCHAR(500) NOT NULL,
    CONSTRAINT FK_MatchHistoryReplay_GameMatches FOREIGN KEY (MatchId) REFERENCES GameMatches(MatchId) ON DELETE CASCADE
);
--#endregion

--#region Economy-Cosmetics
CREATE TABLE Currencies (
    CurrencyId SERIAL PRIMARY KEY,
    CurrencyName VARCHAR(254) NOT NULL UNIQUE,
    Description VARCHAR(254) NOT NULL
);

CREATE TABLE PlayerCurrencies (
    PlayerId UUID NOT NULL,
    CurrencyId INT NOT NULL,
    Amount INT NOT NULL DEFAULT 0 CHECK (Amount >= 0),
    PRIMARY KEY (PlayerId, CurrencyId),
    CONSTRAINT FK_PlayerCurrencies_PlayerProfiles FOREIGN KEY (PlayerId) REFERENCES PlayerProfiles(UserId) ON DELETE CASCADE,
    CONSTRAINT FK_PlayerCurrencies_Currencies FOREIGN KEY (CurrencyId) REFERENCES Currencies(CurrencyId)
);

CREATE TABLE Cosmetics (
    CosmeticId SERIAL PRIMARY KEY,
    CurrencyId INT NOT NULL,
    ItemCode VARCHAR(50) NOT NULL UNIQUE,
    CosmeticName VARCHAR(254) NOT NULL,
    Description VARCHAR(254) NOT NULL,
    Price INT NOT NULL DEFAULT 99999 CHECK (Price >= 0),
    Type VARCHAR(25) NOT NULL,
    Config JSONB NOT NULL DEFAULT '{}'::jsonb,
    CONSTRAINT FK_Cosmetics_Currencies FOREIGN KEY (CurrencyId) REFERENCES Currencies(CurrencyId)
);

CREATE TABLE PlayerCosmetics (
    PlayerId UUID NOT NULL,
    CosmeticId INT NOT NULL,
    Equipped BOOLEAN NOT NULL DEFAULT FALSE,
    PRIMARY KEY (PlayerId, CosmeticId),
    CONSTRAINT FK_PlayerCosmetics_PlayerProfiles FOREIGN KEY (PlayerId) REFERENCES PlayerProfiles(UserId) ON DELETE CASCADE,
    CONSTRAINT FK_PlayerCosmetics_Cosmetics FOREIGN KEY (CosmeticId) REFERENCES Cosmetics(CosmeticId)
);
--#endregion

--#region Achievements-Missions
CREATE TABLE Achievements (
    AchievementId SERIAL PRIMARY KEY,
    AchievementCode VARCHAR(50) NOT NULL UNIQUE,
    AchievementName VARCHAR(254) NOT NULL,
    Description VARCHAR(254) NOT NULL,
    Type VARCHAR(25) NOT NULL,
    Target INT NOT NULL,
    Reward JSONB NOT NULL DEFAULT '{"Exp": 0, "Currency": 0}'::jsonb
);

CREATE TABLE PlayerAchievements (
    PlayerId UUID NOT NULL,
    AchievementId INT NOT NULL,
    Progress INT NOT NULL DEFAULT 0,
    IsClaimed BOOLEAN NOT NULL DEFAULT FALSE,
    ClaimedAt TIMESTAMPTZ NULL,
    PRIMARY KEY (PlayerId, AchievementId),
    CONSTRAINT FK_PlayerAchievements_PlayerProfiles FOREIGN KEY (PlayerId) REFERENCES PlayerProfiles(UserId) ON DELETE CASCADE,
    CONSTRAINT FK_PlayerAchievements_Achievements FOREIGN KEY (AchievementId) REFERENCES Achievements(AchievementId)
);

CREATE TABLE Missions (
    MissionId SERIAL PRIMARY KEY,
    MissionName VARCHAR(254) NOT NULL,
    Description VARCHAR(254) NOT NULL,
    Type VARCHAR(25) NOT NULL,
    Target INT NOT NULL,
    Reward JSONB NOT NULL DEFAULT '{"Exp": 0, "Currency": 0}'::jsonb,
    Code VARCHAR(50),
    Config JSONB NOT NULL DEFAULT '{}'::jsonb
);

CREATE TABLE PlayerMissions (
    PlayerId UUID NOT NULL,
    MissionId INT NOT NULL,
    Progress INT NOT NULL DEFAULT 0,
    IsClaimed BOOLEAN NOT NULL DEFAULT FALSE,
    ClaimedAt TIMESTAMPTZ NULL,
    PeriodKey VARCHAR(8) NOT NULL DEFAULT '',
    CurrentStreak INT NOT NULL DEFAULT 0,
    PRIMARY KEY (PlayerId, MissionId, PeriodKey),
    CONSTRAINT FK_PlayerMissions_PlayerProfiles FOREIGN KEY (PlayerId) REFERENCES PlayerProfiles(UserId) ON DELETE CASCADE,
    CONSTRAINT FK_PlayerMissions_Missions FOREIGN KEY (MissionId) REFERENCES Missions(MissionId)
);
--#endregion

--#region Training & AI Coaching
CREATE TABLE Techniques (
    TechniqueId SERIAL PRIMARY KEY,
    TechniqueName VARCHAR(254) NOT NULL UNIQUE,
    Description VARCHAR(254) NOT NULL
);

CREATE TABLE TechniqueReferences (
    ReferenceId UUID PRIMARY KEY,
    TechniqueId INT NOT NULL REFERENCES Techniques(TechniqueId),
    Version BIGINT NOT NULL CHECK(Version>0),
    Data JSONB NOT NULL,
    CreatedAt TIMESTAMPTZ NOT NULL,
    UNIQUE(TechniqueId,Version)
);

-- Bài học là nhóm; mỗi bài học chứa nhiều bài tập (Drills) qua LessonDrills.
CREATE TABLE Lessons (
    LessonId SERIAL PRIMARY KEY,
    LessonName VARCHAR(254) NOT NULL,
    Description VARCHAR(254) NOT NULL,
    Code VARCHAR(50),
    SortOrder INT NOT NULL DEFAULT 0,
    PublishStatus VARCHAR(20) NOT NULL DEFAULT 'PUBLISHED' CHECK (PublishStatus IN ('DRAFT','PUBLISHED','UNPUBLISHED')),
    ContentVersion BIGINT NOT NULL DEFAULT 1 CHECK (ContentVersion > 0)
);

-- Bài tập là đơn vị người chơi luyện; Config là bản đã xuất bản (NULL nếu chưa xuất bản), DraftConfig là bản đang soạn.
CREATE TABLE Drills (
    DrillId SERIAL PRIMARY KEY,
    TechniqueId INT NOT NULL,
    DrillName VARCHAR(254) NOT NULL,
    Description VARCHAR(254) NOT NULL,
    Code VARCHAR(50),
    Config JSONB,
    DraftConfig JSONB,
    CONSTRAINT FK_Drills_Techniques FOREIGN KEY (TechniqueId) REFERENCES Techniques(TechniqueId) ON DELETE CASCADE
);

CREATE TABLE LessonDrills (
    LessonId INT NOT NULL,
    DrillId INT NOT NULL,
    Target INT NOT NULL,
    SortOrder INT NOT NULL DEFAULT 0,
    PRIMARY KEY (LessonId, DrillId),
    CONSTRAINT FK_LessonDrills_Lessons FOREIGN KEY (LessonId) REFERENCES Lessons(LessonId) ON DELETE CASCADE,
    CONSTRAINT FK_LessonDrills_Drills FOREIGN KEY (DrillId) REFERENCES Drills(DrillId) ON DELETE CASCADE
);

CREATE TABLE PlayerTechniqueMastery (
    PlayerId UUID NOT NULL,
    TechniqueId INT NOT NULL,
    TotalAttempts INT NOT NULL DEFAULT 0,
    TotalErrors INT NOT NULL DEFAULT 0,
    MasteryScore SMALLINT GENERATED ALWAYS AS (
        CASE 
            WHEN TotalAttempts = 0 THEN 0 
            ELSE CAST(((TotalAttempts - TotalErrors) * 100) / TotalAttempts AS SMALLINT)
        END
    ) STORED,
    LastUpdatedAt TIMESTAMPTZ NOT NULL DEFAULT CURRENT_TIMESTAMP,
    PRIMARY KEY (PlayerId, TechniqueId),
    CONSTRAINT FK_PlayerTechniqueMastery_PlayerProfiles FOREIGN KEY (PlayerId) REFERENCES PlayerProfiles(UserId) ON DELETE CASCADE,
    CONSTRAINT FK_PlayerTechniqueMastery_Techniques FOREIGN KEY (TechniqueId) REFERENCES Techniques(TechniqueId) ON DELETE CASCADE
);

CREATE TABLE PlayerTechniquesErrors (
    ErrorLogId SERIAL PRIMARY KEY,
    PlayerId UUID NOT NULL,
    TechniqueId INT NOT NULL,
    MatchId UUID NULL,
    LessonId INT NULL,
    ErrorType VARCHAR(50) NOT NULL,
    CoachingTip TEXT NOT NULL,
    CreatedAt TIMESTAMPTZ NOT NULL DEFAULT CURRENT_TIMESTAMP,
    CONSTRAINT FK_PlayerTechniquesErrors_PlayerProfiles FOREIGN KEY (PlayerId) REFERENCES PlayerProfiles(UserId) ON DELETE CASCADE,
    CONSTRAINT FK_PlayerTechniquesErrors_Techniques FOREIGN KEY (TechniqueId) REFERENCES Techniques(TechniqueId) ON DELETE CASCADE,
    CONSTRAINT FK_PlayerTechniquesErrors_GameMatches FOREIGN KEY (MatchId) REFERENCES GameMatches(MatchId) ON DELETE SET NULL,
    CONSTRAINT FK_PlayerTechniquesErrors_Lessons FOREIGN KEY (LessonId) REFERENCES Lessons(LessonId) ON DELETE SET NULL
);

CREATE TABLE PlayerLessonDrills (
    PlayerId UUID NOT NULL,
    LessonId INT NOT NULL,
    DrillId INT NOT NULL,
    Score INT NOT NULL DEFAULT 0,
    IsClaimedReward BOOLEAN NOT NULL DEFAULT FALSE,
    Attempts INT NOT NULL DEFAULT 0,
    Retries INT NOT NULL DEFAULT 0,
    Completions INT NOT NULL DEFAULT 0,
    Trials INT NOT NULL DEFAULT 0,
    Successes INT NOT NULL DEFAULT 0,
    Seconds DOUBLE PRECISION NOT NULL DEFAULT 0,
    BestAccuracy DOUBLE PRECISION NOT NULL DEFAULT 0,
    Errors JSONB NOT NULL DEFAULT '[]'::jsonb,
    PRIMARY KEY (PlayerId, LessonId, DrillId),
    CONSTRAINT FK_PlayerLessonDrills_PlayerProfiles FOREIGN KEY (PlayerId) REFERENCES PlayerProfiles(UserId) ON DELETE CASCADE,
    CONSTRAINT FK_PlayerLessonDrills_LessonDrills FOREIGN KEY (LessonId, DrillId) REFERENCES LessonDrills(LessonId, DrillId) ON DELETE CASCADE
);
--#endregion

--#region Online Game Services
CREATE UNIQUE INDEX IF NOT EXISTS Lessons_Code_Key ON Lessons(Code);
CREATE UNIQUE INDEX IF NOT EXISTS Drills_Code_Key ON Drills(Code);
CREATE UNIQUE INDEX IF NOT EXISTS Missions_Code_Key ON Missions(Code);
CREATE TABLE IF NOT EXISTS CosmeticPrices (
    CosmeticId INT NOT NULL REFERENCES Cosmetics(CosmeticId) ON DELETE CASCADE,
    CurrencyId INT NOT NULL REFERENCES Currencies(CurrencyId),
    Price INT NOT NULL CHECK(Price >= 0),
    PRIMARY KEY(CosmeticId, CurrencyId)
);
CREATE TABLE IF NOT EXISTS GameCommands (
    PlayerId UUID NOT NULL REFERENCES PlayerProfiles(UserId) ON DELETE CASCADE,
    CommandId VARCHAR(64) NOT NULL,
    Kind VARCHAR(40) NOT NULL,
    Fingerprint VARCHAR(64) NOT NULL,
    Result JSONB NOT NULL,
    CreatedAt TIMESTAMPTZ NOT NULL DEFAULT CURRENT_TIMESTAMP,
    PRIMARY KEY(PlayerId,CommandId)
);
CREATE TABLE IF NOT EXISTS TrainingSessions (
    AttemptId UUID PRIMARY KEY,
    Sequence BIGINT GENERATED ALWAYS AS IDENTITY,
    PlayerId UUID NOT NULL REFERENCES PlayerProfiles(UserId) ON DELETE CASCADE,
    LessonId INT NOT NULL REFERENCES Lessons(LessonId),
    DrillId INT NOT NULL REFERENCES Drills(DrillId),
    Data JSONB NOT NULL,
    CatalogVersion VARCHAR(64) NOT NULL DEFAULT '',
    ProgressEpoch BIGINT NOT NULL DEFAULT 0,
    Fingerprint VARCHAR(64) NOT NULL DEFAULT '',
    Completed BOOLEAN NOT NULL DEFAULT FALSE,
    IsCurrent BOOLEAN NOT NULL DEFAULT TRUE,
    CreatedAt TIMESTAMPTZ NOT NULL DEFAULT CURRENT_TIMESTAMP,
    UpdatedAt TIMESTAMPTZ NOT NULL DEFAULT CURRENT_TIMESTAMP,
    FOREIGN KEY(LessonId,DrillId) REFERENCES LessonDrills(LessonId,DrillId)
);
CREATE UNIQUE INDEX IF NOT EXISTS TrainingSessions_Current_Idx ON TrainingSessions(PlayerId) WHERE IsCurrent;
CREATE INDEX IF NOT EXISTS TrainingSessions_Player_Time_Idx ON TrainingSessions(PlayerId,CreatedAt DESC);
-- App activity session counters/coverage live in Redis; only the total is persisted in PlayerProfiles.

CREATE TABLE MatchScore (
    MatchId UUID NOT NULL REFERENCES GameMatches(MatchId) ON DELETE CASCADE,
    GameNumber SMALLINT NOT NULL CHECK (GameNumber BETWEEN 1 AND 3),
    TeamAScore INT NOT NULL CHECK (TeamAScore BETWEEN 0 AND 100000),
    TeamBScore INT NOT NULL CHECK (TeamBScore BETWEEN 0 AND 100000),
    Completed BOOLEAN NOT NULL DEFAULT FALSE,
    TeamAStartSide SMALLINT CHECK (TeamAStartSide IN (-1, 1)),
    PRIMARY KEY (MatchId, GameNumber)
);
CREATE TABLE IF NOT EXISTS GameMatchPlayers (
    MatchId UUID NOT NULL REFERENCES GameMatches(MatchId) ON DELETE CASCADE,
    PlayerId UUID NOT NULL REFERENCES PlayerProfiles(UserId) ON DELETE CASCADE,
    Team SMALLINT NOT NULL CHECK(Team IN (0,1)),
    EloBefore INT NOT NULL DEFAULT 100 CHECK (EloBefore >= 100),
    GroupId TEXT,
    RosterIndex SMALLINT NOT NULL DEFAULT 0 CHECK (RosterIndex BETWEEN 0 AND 3),
    IsReplayWriter BOOLEAN NOT NULL DEFAULT FALSE,
    ValidReturns INT NOT NULL DEFAULT 0 CHECK (ValidReturns BETWEEN 0 AND 1000000),
    ValidServes INT NOT NULL DEFAULT 0 CHECK (ValidServes BETWEEN 0 AND 1000000),
    EndReason VARCHAR(500) NOT NULL DEFAULT '',
    ReportedAt TIMESTAMPTZ,
    LastSeenAt TIMESTAMPTZ NOT NULL DEFAULT CURRENT_TIMESTAMP,
    Outcome VARCHAR(16) NULL CHECK (Outcome IN ('WIN','LOSE','INTERRUPTED')),
    LocalForfeit BOOLEAN NOT NULL DEFAULT FALSE,
    FinalizedAt TIMESTAMPTZ NULL,
    CONSTRAINT CHK_GameMatchPlayers_Finalized CHECK (
        (FinalizedAt IS NULL AND Outcome IS NULL) OR
        (FinalizedAt IS NOT NULL AND Outcome IS NOT NULL)),
    PRIMARY KEY(MatchId,PlayerId)
);
CREATE INDEX IF NOT EXISTS GameMatchPlayers_Player_Idx ON GameMatchPlayers(PlayerId,MatchId);
CREATE UNIQUE INDEX GameMatchPlayers_ReplayWriter_Idx ON GameMatchPlayers(MatchId) WHERE IsReplayWriter;
CREATE TABLE IF NOT EXISTS CurrencyTransactions (
    TransactionId BIGSERIAL PRIMARY KEY,
    PlayerId UUID NOT NULL REFERENCES PlayerProfiles(UserId) ON DELETE CASCADE,
    CurrencyId INT NOT NULL REFERENCES Currencies(CurrencyId),
    CommandId VARCHAR(64) NOT NULL,
    Delta BIGINT NOT NULL,
    BalanceAfter BIGINT NOT NULL CHECK(BalanceAfter >= 0),
    Reason VARCHAR(80) NOT NULL,
    CreatedAt TIMESTAMPTZ NOT NULL DEFAULT CURRENT_TIMESTAMP,
    UNIQUE(PlayerId,CurrencyId,CommandId)
);
CREATE INDEX IF NOT EXISTS PlayerProfiles_Leaderboard_Idx ON PlayerProfiles(Elo DESC,WinCount DESC);
CREATE INDEX GameMatches_History_Idx ON GameMatches(EndedAt DESC,Sequence DESC) WHERE Status='FINISHED';
CREATE INDEX GameMatchPlayers_History_Idx ON GameMatchPlayers(PlayerId,FinalizedAt DESC,MatchId) WHERE FinalizedAt IS NOT NULL;
CREATE INDEX IF NOT EXISTS PlayerTechniquesErrors_Player_Recent_Idx ON PlayerTechniquesErrors(PlayerId,CreatedAt DESC);
--#endregion

-- BEGIN INITIAL DATA
INSERT INTO Roles (RoleName, Description) VALUES
    ('Player', 'Nguoi choi PickleVerse'),
    ('Admin', 'Quan tri vien PickleVerse')
ON CONFLICT (RoleName) DO NOTHING;

-- Seed the fixed identities shared with Unity/API RankedBotAccounts before the Unity content seed.
INSERT INTO Users(UserId,Email,PasswordHash,RoleId)
SELECT id, 'rank-bot-'||slot||'@players.pickleverse.invalid', '!virtual-account-login-disabled', r.RoleId
FROM (VALUES
 (1,'3ec8bb2d-be02-444c-9e5d-e28f61a91a56'::uuid), (2,'144b9001-fa77-4116-b7e1-e73e7b28ac63'::uuid),
 (3,'a1851f31-a754-464b-a32d-498d5d6fb7ef'::uuid), (4,'8517f877-4476-4199-b8e0-8760de323acb'::uuid),
 (5,'87c71481-088d-4356-9b01-038316fc2863'::uuid), (6,'30b4f6ca-65f8-4a53-8521-fc38c5224560'::uuid),
 (7,'64a7c55b-33a6-434b-b191-e25067af69e1'::uuid), (8,'9034cf52-3f53-47e2-a043-265d3eed515b'::uuid),
 (9,'09da8e83-2ab6-4fe6-a55a-7d6dfcab469a'::uuid), (10,'ace8686c-10d5-4d63-a8d1-cd10a1980afa'::uuid)
) AS bots(slot,id) CROSS JOIN Roles r WHERE r.RoleName='Player'
ON CONFLICT(UserId) DO NOTHING;
INSERT INTO PlayerProfiles(UserId,PlayerName,IsMale)
SELECT UserId,'player'||substring(replace(UserId::text,'-',''),1,12), (row_number() OVER(ORDER BY UserId)%2=0)
FROM Users WHERE Email LIKE 'rank-bot-%@players.pickleverse.invalid' AND PasswordHash='!virtual-account-login-disabled'
ON CONFLICT(UserId) DO NOTHING;

-- Fail initialization if any required virtual account lacks its Player role or profile.
DO $$
BEGIN
    IF (
        SELECT count(*)
        FROM Users u
        JOIN Roles r ON r.RoleId=u.RoleId
        JOIN PlayerProfiles p ON p.UserId=u.UserId
        WHERE r.RoleName='Player'
          AND u.PasswordHash='!virtual-account-login-disabled'
          AND u.Email IN (
              SELECT 'rank-bot-'||slot||'@players.pickleverse.invalid'
              FROM generate_series(1,10) AS slots(slot)
          )
    ) <> 10 THEN
        RAISE EXCEPTION 'Database initialization requires all 10 virtual Player accounts and profiles.';
    END IF;
END;
$$;

-- BEGIN UNITY GAME CONTENT SEED
-- Exported from Unity Resources/Progression Config, Shop/Shop Catalog and TrainingCurriculum.
INSERT INTO Currencies(CurrencyName,Description) VALUES ('TOKENPAD','TOKENPAD') ON CONFLICT(CurrencyName) DO NOTHING;
INSERT INTO Currencies(CurrencyName,Description) VALUES ('ELITE TOKEN','ELITE TOKEN') ON CONFLICT(CurrencyName) DO NOTHING;
INSERT INTO Achievements(AchievementCode,AchievementName,Description,Type,Target,Reward) VALUES ('A.Win5','Thắng 5 trận','Thắng 5 trận','Wins',5,'{"coins":100,"gems":0,"xp":10}'::jsonb) ON CONFLICT(AchievementCode) DO UPDATE SET AchievementName=EXCLUDED.AchievementName,Description=EXCLUDED.Description,Type=EXCLUDED.Type,Target=EXCLUDED.Target,Reward=EXCLUDED.Reward;
INSERT INTO Achievements(AchievementCode,AchievementName,Description,Type,Target,Reward) VALUES ('A.Win25','Thắng 25 trận','Thắng 25 trận','Wins',25,'{"coins":300,"gems":0,"xp":25}'::jsonb) ON CONFLICT(AchievementCode) DO UPDATE SET AchievementName=EXCLUDED.AchievementName,Description=EXCLUDED.Description,Type=EXCLUDED.Type,Target=EXCLUDED.Target,Reward=EXCLUDED.Reward;
INSERT INTO Achievements(AchievementCode,AchievementName,Description,Type,Target,Reward) VALUES ('A.Win100','Thắng 100 trận','Thắng 100 trận','Wins',100,'{"coins":1000,"gems":0,"xp":50}'::jsonb) ON CONFLICT(AchievementCode) DO UPDATE SET AchievementName=EXCLUDED.AchievementName,Description=EXCLUDED.Description,Type=EXCLUDED.Type,Target=EXCLUDED.Target,Reward=EXCLUDED.Reward;
INSERT INTO Achievements(AchievementCode,AchievementName,Description,Type,Target,Reward) VALUES ('A.Play10','Hoàn tất 10 trận','Hoàn tất 10 trận','Matches',10,'{"coins":100,"gems":0,"xp":10}'::jsonb) ON CONFLICT(AchievementCode) DO UPDATE SET AchievementName=EXCLUDED.AchievementName,Description=EXCLUDED.Description,Type=EXCLUDED.Type,Target=EXCLUDED.Target,Reward=EXCLUDED.Reward;
INSERT INTO Achievements(AchievementCode,AchievementName,Description,Type,Target,Reward) VALUES ('A.Play50','Hoàn tất 50 trận','Hoàn tất 50 trận','Matches',50,'{"coins":400,"gems":0,"xp":25}'::jsonb) ON CONFLICT(AchievementCode) DO UPDATE SET AchievementName=EXCLUDED.AchievementName,Description=EXCLUDED.Description,Type=EXCLUDED.Type,Target=EXCLUDED.Target,Reward=EXCLUDED.Reward;
INSERT INTO Achievements(AchievementCode,AchievementName,Description,Type,Target,Reward) VALUES ('A.Play200','Hoàn tất 200 trận','Hoàn tất 200 trận','Matches',200,'{"coins":1500,"gems":0,"xp":75}'::jsonb) ON CONFLICT(AchievementCode) DO UPDATE SET AchievementName=EXCLUDED.AchievementName,Description=EXCLUDED.Description,Type=EXCLUDED.Type,Target=EXCLUDED.Target,Reward=EXCLUDED.Reward;
INSERT INTO Achievements(AchievementCode,AchievementName,Description,Type,Target,Reward) VALUES ('A.Point100','Ghi 100 điểm cho đội','Ghi 100 điểm cho đội','Points',100,'{"coins":200,"gems":0,"xp":15}'::jsonb) ON CONFLICT(AchievementCode) DO UPDATE SET AchievementName=EXCLUDED.AchievementName,Description=EXCLUDED.Description,Type=EXCLUDED.Type,Target=EXCLUDED.Target,Reward=EXCLUDED.Reward;
INSERT INTO Achievements(AchievementCode,AchievementName,Description,Type,Target,Reward) VALUES ('A.Point500','Ghi 500 điểm cho đội','Ghi 500 điểm cho đội','Points',500,'{"coins":600,"gems":0,"xp":35}'::jsonb) ON CONFLICT(AchievementCode) DO UPDATE SET AchievementName=EXCLUDED.AchievementName,Description=EXCLUDED.Description,Type=EXCLUDED.Type,Target=EXCLUDED.Target,Reward=EXCLUDED.Reward;
INSERT INTO Achievements(AchievementCode,AchievementName,Description,Type,Target,Reward) VALUES ('A.Streak5','Đạt chuỗi thắng 5 trận','Đạt chuỗi thắng 5 trận','BestStreak',5,'{"coins":500,"gems":0,"xp":30}'::jsonb) ON CONFLICT(AchievementCode) DO UPDATE SET AchievementName=EXCLUDED.AchievementName,Description=EXCLUDED.Description,Type=EXCLUDED.Type,Target=EXCLUDED.Target,Reward=EXCLUDED.Reward;
INSERT INTO Achievements(AchievementCode,AchievementName,Description,Type,Target,Reward) VALUES ('A.Higher5','Thắng 5 đối thủ xếp hạng Elo cao hơn','Thắng 5 đối thủ xếp hạng Elo cao hơn','HigherRatedWins',5,'{"coins":300,"gems":0,"xp":25}'::jsonb) ON CONFLICT(AchievementCode) DO UPDATE SET AchievementName=EXCLUDED.AchievementName,Description=EXCLUDED.Description,Type=EXCLUDED.Type,Target=EXCLUDED.Target,Reward=EXCLUDED.Reward;
INSERT INTO Missions(Code,MissionName,Description,Type,Target,Reward,Config) VALUES ('D.Play1','Hoàn tất 1 trận','Hoàn tất 1 trận','Daily',1,'{"coins":50,"gems":0,"xp":5}'::jsonb,'{"id":"D.Play1","title":"Hoàn tất 1 trận","scope":"Daily","metric":"Matches","target":1,"reward":{"coins":50,"gems":0,"xp":5}}'::jsonb) ON CONFLICT(Code) DO UPDATE SET MissionName=EXCLUDED.MissionName,Description=EXCLUDED.Description,Type=EXCLUDED.Type,Target=EXCLUDED.Target,Reward=EXCLUDED.Reward,Config=EXCLUDED.Config;
INSERT INTO Missions(Code,MissionName,Description,Type,Target,Reward,Config) VALUES ('D.Win1','Thắng 1 trận','Thắng 1 trận','Daily',1,'{"coins":75,"gems":0,"xp":5}'::jsonb,'{"id":"D.Win1","title":"Thắng 1 trận","scope":"Daily","metric":"Wins","target":1,"reward":{"coins":75,"gems":0,"xp":5}}'::jsonb) ON CONFLICT(Code) DO UPDATE SET MissionName=EXCLUDED.MissionName,Description=EXCLUDED.Description,Type=EXCLUDED.Type,Target=EXCLUDED.Target,Reward=EXCLUDED.Reward,Config=EXCLUDED.Config;
INSERT INTO Missions(Code,MissionName,Description,Type,Target,Reward,Config) VALUES ('D.Point20','Ghi 20 điểm cho đội','Ghi 20 điểm cho đội','Daily',20,'{"coins":75,"gems":0,"xp":5}'::jsonb,'{"id":"D.Point20","title":"Ghi 20 điểm cho đội","scope":"Daily","metric":"Points","target":20,"reward":{"coins":75,"gems":0,"xp":5}}'::jsonb) ON CONFLICT(Code) DO UPDATE SET MissionName=EXCLUDED.MissionName,Description=EXCLUDED.Description,Type=EXCLUDED.Type,Target=EXCLUDED.Target,Reward=EXCLUDED.Reward,Config=EXCLUDED.Config;
INSERT INTO Missions(Code,MissionName,Description,Type,Target,Reward,Config) VALUES ('D.Return30','Trả bóng hợp lệ 30 lần','Trả bóng hợp lệ 30 lần','Daily',30,'{"coins":75,"gems":0,"xp":5}'::jsonb,'{"id":"D.Return30","title":"Trả bóng hợp lệ 30 lần","scope":"Daily","metric":"Returns","target":30,"reward":{"coins":75,"gems":0,"xp":5}}'::jsonb) ON CONFLICT(Code) DO UPDATE SET MissionName=EXCLUDED.MissionName,Description=EXCLUDED.Description,Type=EXCLUDED.Type,Target=EXCLUDED.Target,Reward=EXCLUDED.Reward,Config=EXCLUDED.Config;
INSERT INTO Missions(Code,MissionName,Description,Type,Target,Reward,Config) VALUES ('D.Serve10','Giao bóng hợp lệ 10 lần','Giao bóng hợp lệ 10 lần','Daily',10,'{"coins":75,"gems":0,"xp":5}'::jsonb,'{"id":"D.Serve10","title":"Giao bóng hợp lệ 10 lần","scope":"Daily","metric":"Serves","target":10,"reward":{"coins":75,"gems":0,"xp":5}}'::jsonb) ON CONFLICT(Code) DO UPDATE SET MissionName=EXCLUDED.MissionName,Description=EXCLUDED.Description,Type=EXCLUDED.Type,Target=EXCLUDED.Target,Reward=EXCLUDED.Reward,Config=EXCLUDED.Config;
INSERT INTO Missions(Code,MissionName,Description,Type,Target,Reward,Config) VALUES ('D.Bot1','Hoàn tất 1 trận với máy','Hoàn tất 1 trận với máy','Daily',1,'{"coins":75,"gems":0,"xp":5}'::jsonb,'{"id":"D.Bot1","title":"Hoàn tất 1 trận với máy","scope":"Daily","metric":"BotMatches","target":1,"reward":{"coins":75,"gems":0,"xp":5}}'::jsonb) ON CONFLICT(Code) DO UPDATE SET MissionName=EXCLUDED.MissionName,Description=EXCLUDED.Description,Type=EXCLUDED.Type,Target=EXCLUDED.Target,Reward=EXCLUDED.Reward,Config=EXCLUDED.Config;
INSERT INTO Missions(Code,MissionName,Description,Type,Target,Reward,Config) VALUES ('D.HumanWin1','Thắng 1 trận tìm đối thủ người thật','Thắng 1 trận tìm đối thủ người thật','Daily',1,'{"coins":125,"gems":0,"xp":10}'::jsonb,'{"id":"D.HumanWin1","title":"Thắng 1 trận tìm đối thủ người thật","scope":"Daily","metric":"HumanWins","target":1,"reward":{"coins":125,"gems":0,"xp":10}}'::jsonb) ON CONFLICT(Code) DO UPDATE SET MissionName=EXCLUDED.MissionName,Description=EXCLUDED.Description,Type=EXCLUDED.Type,Target=EXCLUDED.Target,Reward=EXCLUDED.Reward,Config=EXCLUDED.Config;
INSERT INTO Missions(Code,MissionName,Description,Type,Target,Reward,Config) VALUES ('W.Play10','Hoàn tất 10 trận','Hoàn tất 10 trận','Weekly',10,'{"coins":300,"gems":0,"xp":20}'::jsonb,'{"id":"W.Play10","title":"Hoàn tất 10 trận","scope":"Weekly","metric":"Matches","target":10,"reward":{"coins":300,"gems":0,"xp":20}}'::jsonb) ON CONFLICT(Code) DO UPDATE SET MissionName=EXCLUDED.MissionName,Description=EXCLUDED.Description,Type=EXCLUDED.Type,Target=EXCLUDED.Target,Reward=EXCLUDED.Reward,Config=EXCLUDED.Config;
INSERT INTO Missions(Code,MissionName,Description,Type,Target,Reward,Config) VALUES ('W.Win5','Thắng 5 trận','Thắng 5 trận','Weekly',5,'{"coins":250,"gems":0,"xp":15}'::jsonb,'{"id":"W.Win5","title":"Thắng 5 trận","scope":"Weekly","metric":"Wins","target":5,"reward":{"coins":250,"gems":0,"xp":15}}'::jsonb) ON CONFLICT(Code) DO UPDATE SET MissionName=EXCLUDED.MissionName,Description=EXCLUDED.Description,Type=EXCLUDED.Type,Target=EXCLUDED.Target,Reward=EXCLUDED.Reward,Config=EXCLUDED.Config;
INSERT INTO Missions(Code,MissionName,Description,Type,Target,Reward,Config) VALUES ('W.Point100','Ghi 100 điểm cho đội','Ghi 100 điểm cho đội','Weekly',100,'{"coins":250,"gems":0,"xp":15}'::jsonb,'{"id":"W.Point100","title":"Ghi 100 điểm cho đội","scope":"Weekly","metric":"Points","target":100,"reward":{"coins":250,"gems":0,"xp":15}}'::jsonb) ON CONFLICT(Code) DO UPDATE SET MissionName=EXCLUDED.MissionName,Description=EXCLUDED.Description,Type=EXCLUDED.Type,Target=EXCLUDED.Target,Reward=EXCLUDED.Reward,Config=EXCLUDED.Config;
INSERT INTO Missions(Code,MissionName,Description,Type,Target,Reward,Config) VALUES ('W.Return200','Trả bóng hợp lệ 200 lần','Trả bóng hợp lệ 200 lần','Weekly',200,'{"coins":250,"gems":0,"xp":15}'::jsonb,'{"id":"W.Return200","title":"Trả bóng hợp lệ 200 lần","scope":"Weekly","metric":"Returns","target":200,"reward":{"coins":250,"gems":0,"xp":15}}'::jsonb) ON CONFLICT(Code) DO UPDATE SET MissionName=EXCLUDED.MissionName,Description=EXCLUDED.Description,Type=EXCLUDED.Type,Target=EXCLUDED.Target,Reward=EXCLUDED.Reward,Config=EXCLUDED.Config;
INSERT INTO Missions(Code,MissionName,Description,Type,Target,Reward,Config) VALUES ('W.Serve50','Giao bóng hợp lệ 50 lần','Giao bóng hợp lệ 50 lần','Weekly',50,'{"coins":250,"gems":0,"xp":15}'::jsonb,'{"id":"W.Serve50","title":"Giao bóng hợp lệ 50 lần","scope":"Weekly","metric":"Serves","target":50,"reward":{"coins":250,"gems":0,"xp":15}}'::jsonb) ON CONFLICT(Code) DO UPDATE SET MissionName=EXCLUDED.MissionName,Description=EXCLUDED.Description,Type=EXCLUDED.Type,Target=EXCLUDED.Target,Reward=EXCLUDED.Reward,Config=EXCLUDED.Config;
INSERT INTO Missions(Code,MissionName,Description,Type,Target,Reward,Config) VALUES ('W.Bot5','Hoàn tất 5 trận với máy','Hoàn tất 5 trận với máy','Weekly',5,'{"coins":250,"gems":0,"xp":15}'::jsonb,'{"id":"W.Bot5","title":"Hoàn tất 5 trận với máy","scope":"Weekly","metric":"BotMatches","target":5,"reward":{"coins":250,"gems":0,"xp":15}}'::jsonb) ON CONFLICT(Code) DO UPDATE SET MissionName=EXCLUDED.MissionName,Description=EXCLUDED.Description,Type=EXCLUDED.Type,Target=EXCLUDED.Target,Reward=EXCLUDED.Reward,Config=EXCLUDED.Config;
INSERT INTO Missions(Code,MissionName,Description,Type,Target,Reward,Config) VALUES ('W.Human5','Hoàn tất 5 trận tìm đối thủ người thật','Hoàn tất 5 trận tìm đối thủ người thật','Weekly',5,'{"coins":350,"gems":0,"xp":20}'::jsonb,'{"id":"W.Human5","title":"Hoàn tất 5 trận tìm đối thủ người thật","scope":"Weekly","metric":"HumanMatches","target":5,"reward":{"coins":350,"gems":0,"xp":20}}'::jsonb) ON CONFLICT(Code) DO UPDATE SET MissionName=EXCLUDED.MissionName,Description=EXCLUDED.Description,Type=EXCLUDED.Type,Target=EXCLUDED.Target,Reward=EXCLUDED.Reward,Config=EXCLUDED.Config;
INSERT INTO Missions(Code,MissionName,Description,Type,Target,Reward,Config) VALUES ('W.RankWin3','Thắng 3 trận xếp hạng 1v1','Thắng 3 trận xếp hạng 1v1','Weekly',3,'{"coins":350,"gems":0,"xp":20}'::jsonb,'{"id":"W.RankWin3","title":"Thắng 3 trận xếp hạng 1v1","scope":"Weekly","metric":"RankedWins","target":3,"reward":{"coins":350,"gems":0,"xp":20}}'::jsonb) ON CONFLICT(Code) DO UPDATE SET MissionName=EXCLUDED.MissionName,Description=EXCLUDED.Description,Type=EXCLUDED.Type,Target=EXCLUDED.Target,Reward=EXCLUDED.Reward,Config=EXCLUDED.Config;
INSERT INTO Missions(Code,MissionName,Description,Type,Target,Reward,Config) VALUES ('W.DoubleWin2','Thắng 2 trận tìm trận 2v2','Thắng 2 trận tìm trận 2v2','Weekly',2,'{"coins":400,"gems":0,"xp":20}'::jsonb,'{"id":"W.DoubleWin2","title":"Thắng 2 trận tìm trận 2v2","scope":"Weekly","metric":"DoublesWins","target":2,"reward":{"coins":400,"gems":0,"xp":20}}'::jsonb) ON CONFLICT(Code) DO UPDATE SET MissionName=EXCLUDED.MissionName,Description=EXCLUDED.Description,Type=EXCLUDED.Type,Target=EXCLUDED.Target,Reward=EXCLUDED.Reward,Config=EXCLUDED.Config;
INSERT INTO Missions(Code,MissionName,Description,Type,Target,Reward,Config) VALUES ('W.Streak3','Đạt chuỗi thắng 3 trận trong tuần','Đạt chuỗi thắng 3 trận trong tuần','Weekly',3,'{"coins":350,"gems":0,"xp":20}'::jsonb,'{"id":"W.Streak3","title":"Đạt chuỗi thắng 3 trận trong tuần","scope":"Weekly","metric":"BestStreak","target":3,"reward":{"coins":350,"gems":0,"xp":20}}'::jsonb) ON CONFLICT(Code) DO UPDATE SET MissionName=EXCLUDED.MissionName,Description=EXCLUDED.Description,Type=EXCLUDED.Type,Target=EXCLUDED.Target,Reward=EXCLUDED.Reward,Config=EXCLUDED.Config;
INSERT INTO Cosmetics(CurrencyId,ItemCode,CosmeticName,Description,Price,Type,Config) SELECT CurrencyId,'paddle.default','PICKLEVERSE','Vợt mặc định của PickleVerse. Thiết kế gọn gàng, luôn sẵn sàng cho những trận đấu đầu tiên.',0,'Paddle','{"id":"paddle.default","title":"PICKLEVERSE","description":"Vợt mặc định của PickleVerse. Thiết kế gọn gàng, luôn sẵn sàng cho những trận đấu đầu tiên.","collection":"BỘ SƯU TẬP NGUYÊN BẢN","tokenpadPrice":0,"elitePrice":0,"gemstone":false,"releaseOrder":0}'::jsonb FROM Currencies WHERE CurrencyName='TOKENPAD' ON CONFLICT(ItemCode) DO UPDATE SET CurrencyId=EXCLUDED.CurrencyId,CosmeticName=EXCLUDED.CosmeticName,Description=EXCLUDED.Description,Price=EXCLUDED.Price,Type=EXCLUDED.Type,Config=EXCLUDED.Config;
INSERT INTO CosmeticPrices(CosmeticId,CurrencyId,Price) SELECT c.CosmeticId,u.CurrencyId,0 FROM Cosmetics c CROSS JOIN Currencies u WHERE c.ItemCode='paddle.default' AND u.CurrencyName='TOKENPAD' ON CONFLICT(CosmeticId,CurrencyId) DO UPDATE SET Price=EXCLUDED.Price;
INSERT INTO Cosmetics(CurrencyId,ItemCode,CosmeticName,Description,Price,Type,Config) SELECT CurrencyId,'paddle.gemstone','GEMSTONE','Viền đá quý, sắc vàng và mặt carbon. Ánh lấp lánh tinh tế khi xoay dưới ánh sáng.',650,'Paddle','{"id":"paddle.gemstone","title":"GEMSTONE","description":"Viền đá quý, sắc vàng và mặt carbon. Ánh lấp lánh tinh tế khi xoay dưới ánh sáng.","collection":"BỘ SƯU TẬP TINH ANH","tokenpadPrice":0,"elitePrice":650,"gemstone":true,"releaseOrder":2}'::jsonb FROM Currencies WHERE CurrencyName='ELITE TOKEN' ON CONFLICT(ItemCode) DO UPDATE SET CurrencyId=EXCLUDED.CurrencyId,CosmeticName=EXCLUDED.CosmeticName,Description=EXCLUDED.Description,Price=EXCLUDED.Price,Type=EXCLUDED.Type,Config=EXCLUDED.Config;
INSERT INTO CosmeticPrices(CosmeticId,CurrencyId,Price) SELECT c.CosmeticId,u.CurrencyId,650 FROM Cosmetics c CROSS JOIN Currencies u WHERE c.ItemCode='paddle.gemstone' AND u.CurrencyName='ELITE TOKEN' ON CONFLICT(CosmeticId,CurrencyId) DO UPDATE SET Price=EXCLUDED.Price;
INSERT INTO Cosmetics(CurrencyId,ItemCode,CosmeticName,Description,Price,Type,Config) SELECT CurrencyId,'paddle.thot','THOT','Hoa văn nổi bật cho phong cách thi đấu riêng. Chọn Tokenpad hoặc Elite để sở hữu.',900,'Paddle','{"id":"paddle.thot","title":"THOT","description":"Hoa văn nổi bật cho phong cách thi đấu riêng. Chọn Tokenpad hoặc Elite để sở hữu.","collection":"BỘ SƯU TẬP DẤU ẤN","tokenpadPrice":900,"elitePrice":250,"gemstone":false,"releaseOrder":1}'::jsonb FROM Currencies WHERE CurrencyName='TOKENPAD' ON CONFLICT(ItemCode) DO UPDATE SET CurrencyId=EXCLUDED.CurrencyId,CosmeticName=EXCLUDED.CosmeticName,Description=EXCLUDED.Description,Price=EXCLUDED.Price,Type=EXCLUDED.Type,Config=EXCLUDED.Config;
INSERT INTO CosmeticPrices(CosmeticId,CurrencyId,Price) SELECT c.CosmeticId,u.CurrencyId,900 FROM Cosmetics c CROSS JOIN Currencies u WHERE c.ItemCode='paddle.thot' AND u.CurrencyName='TOKENPAD' ON CONFLICT(CosmeticId,CurrencyId) DO UPDATE SET Price=EXCLUDED.Price;
INSERT INTO CosmeticPrices(CosmeticId,CurrencyId,Price) SELECT c.CosmeticId,u.CurrencyId,250 FROM Cosmetics c CROSS JOIN Currencies u WHERE c.ItemCode='paddle.thot' AND u.CurrencyName='ELITE TOKEN' ON CONFLICT(CosmeticId,CurrencyId) DO UPDATE SET Price=EXCLUDED.Price;
INSERT INTO Cosmetics(CurrencyId,ItemCode,CosmeticName,Description,Price,Type,Config) SELECT CurrencyId,'paddle.dragonruby','DRAGON RUBY','Rồng phương Đông chạm nổi trên mặt sơn mài đen. Thân rồng hồng ngọc quấn quanh cán bọc da, đầu rồng sừng vàng ngự ở chuôi.',800,'Paddle','{"id":"paddle.dragonruby","title":"DRAGON RUBY","description":"Rồng phương Đông chạm nổi trên mặt sơn mài đen. Thân rồng hồng ngọc quấn quanh cán bọc da, đầu rồng sừng vàng ngự ở chuôi.","collection":"BỘ SƯU TẬP TINH ANH","tokenpadPrice":0,"elitePrice":800,"gemstone":true,"releaseOrder":3}'::jsonb FROM Currencies WHERE CurrencyName='ELITE TOKEN' ON CONFLICT(ItemCode) DO UPDATE SET CurrencyId=EXCLUDED.CurrencyId,CosmeticName=EXCLUDED.CosmeticName,Description=EXCLUDED.Description,Price=EXCLUDED.Price,Type=EXCLUDED.Type,Config=EXCLUDED.Config;
INSERT INTO CosmeticPrices(CosmeticId,CurrencyId,Price) SELECT c.CosmeticId,u.CurrencyId,800 FROM Cosmetics c CROSS JOIN Currencies u WHERE c.ItemCode='paddle.dragonruby' AND u.CurrencyName='ELITE TOKEN' ON CONFLICT(CosmeticId,CurrencyId) DO UPDATE SET Price=EXCLUDED.Price;
INSERT INTO Techniques(TechniqueName,Description) VALUES ('Serve','Giao bóng đúng ô') ON CONFLICT(TechniqueName) DO NOTHING;
INSERT INTO Lessons(Code,LessonName,Description,SortOrder,PublishStatus) VALUES ('serve','Giao bóng đúng ô','Giao dưới tay từ sau đường biên cuối sân. Bóng phải sang ô chéo và vượt cả vạch vùng cấm vô lê.',1,'PUBLISHED') ON CONFLICT(Code) DO UPDATE SET LessonName=EXCLUDED.LessonName,Description=EXCLUDED.Description,SortOrder=EXCLUDED.SortOrder,PublishStatus=EXCLUDED.PublishStatus;
INSERT INTO Drills(Code,TechniqueId,DrillName,Description,Config,DraftConfig) SELECT 'serve',TechniqueId,'Giao bóng đúng ô','Giao dưới tay từ sau đường biên cuối sân. Bóng phải sang ô chéo và vượt cả vạch vùng cấm vô lê.','{"id":"serve","title":"Giao bóng đúng ô","explanation":"Giao dưới tay từ sau đường biên cuối sân. Bóng phải sang ô chéo và vượt cả vạch vùng cấm vô lê.","coaching":"Đứng trong vùng sáng phía sau đường biên cuối sân. Giữ rồi thả Đánh bạt; không bước vào sân trước khi chạm bóng.","skill":"Serve","tier":0,"trials":8,"required":6,"reward":150,"xp":5,"masks":[1],"prerequisites":[]}'::jsonb,'{"id":"serve","title":"Giao bóng đúng ô","explanation":"Giao dưới tay từ sau đường biên cuối sân. Bóng phải sang ô chéo và vượt cả vạch vùng cấm vô lê.","coaching":"Đứng trong vùng sáng phía sau đường biên cuối sân. Giữ rồi thả Đánh bạt; không bước vào sân trước khi chạm bóng.","skill":"Serve","tier":0,"trials":8,"required":6,"reward":150,"xp":5,"masks":[1],"prerequisites":[]}'::jsonb FROM Techniques WHERE TechniqueName='Serve' ON CONFLICT(Code) DO UPDATE SET TechniqueId=EXCLUDED.TechniqueId,DrillName=EXCLUDED.DrillName,Description=EXCLUDED.Description,Config=EXCLUDED.Config,DraftConfig=EXCLUDED.DraftConfig;
INSERT INTO LessonDrills(LessonId,DrillId,Target,SortOrder) SELECT l.LessonId,d.DrillId,6,1 FROM Lessons l JOIN Drills d ON d.Code=l.Code WHERE l.Code='serve' ON CONFLICT(LessonId,DrillId) DO UPDATE SET Target=EXCLUDED.Target,SortOrder=EXCLUDED.SortOrder;
INSERT INTO Techniques(TechniqueName,Description) VALUES ('Drive','Đánh bạt về cuối sân') ON CONFLICT(TechniqueName) DO NOTHING;
INSERT INTO Lessons(Code,LessonName,Description,SortOrder,PublishStatus) VALUES ('drive','Đánh bạt về cuối sân','Đón bóng sau một lần nảy, đánh Đánh bạt vào vùng sâu đã đánh dấu.',2,'PUBLISHED') ON CONFLICT(Code) DO UPDATE SET LessonName=EXCLUDED.LessonName,Description=EXCLUDED.Description,SortOrder=EXCLUDED.SortOrder,PublishStatus=EXCLUDED.PublishStatus;
INSERT INTO Drills(Code,TechniqueId,DrillName,Description,Config,DraftConfig) SELECT 'drive',TechniqueId,'Đánh bạt về cuối sân','Đón bóng sau một lần nảy, đánh Đánh bạt vào vùng sâu đã đánh dấu.','{"id":"drive","title":"Đánh bạt về cuối sân","explanation":"Đón bóng sau một lần nảy, đánh Đánh bạt vào vùng sâu đã đánh dấu.","coaching":"Chuẩn bị vợt phía trước. Thả phím sớm hơn lúc bóng tới để hoạt ảnh đưa vợt đến điểm tiếp xúc.","skill":"Drive","tier":0,"trials":8,"required":6,"reward":150,"xp":5,"masks":[1],"prerequisites":[]}'::jsonb,'{"id":"drive","title":"Đánh bạt về cuối sân","explanation":"Đón bóng sau một lần nảy, đánh Đánh bạt vào vùng sâu đã đánh dấu.","coaching":"Chuẩn bị vợt phía trước. Thả phím sớm hơn lúc bóng tới để hoạt ảnh đưa vợt đến điểm tiếp xúc.","skill":"Drive","tier":0,"trials":8,"required":6,"reward":150,"xp":5,"masks":[1],"prerequisites":[]}'::jsonb FROM Techniques WHERE TechniqueName='Drive' ON CONFLICT(Code) DO UPDATE SET TechniqueId=EXCLUDED.TechniqueId,DrillName=EXCLUDED.DrillName,Description=EXCLUDED.Description,Config=EXCLUDED.Config,DraftConfig=EXCLUDED.DraftConfig;
INSERT INTO LessonDrills(LessonId,DrillId,Target,SortOrder) SELECT l.LessonId,d.DrillId,6,1 FROM Lessons l JOIN Drills d ON d.Code=l.Code WHERE l.Code='drive' ON CONFLICT(LessonId,DrillId) DO UPDATE SET Target=EXCLUDED.Target,SortOrder=EXCLUDED.SortOrder;
INSERT INTO Techniques(TechniqueName,Description) VALUES ('Dink','Bóng ngắn kiểm soát vùng cấm vô lê') ON CONFLICT(TechniqueName) DO NOTHING;
INSERT INTO Lessons(Code,LessonName,Description,SortOrder,PublishStatus) VALUES ('dink','Bóng ngắn kiểm soát vùng cấm vô lê','Đánh nhẹ sau nảy, đưa bóng vào vùng cấm vô lê đối phương. Được đứng trong vùng cấm vô lê khi đánh bóng đã nảy.',3,'PUBLISHED') ON CONFLICT(Code) DO UPDATE SET LessonName=EXCLUDED.LessonName,Description=EXCLUDED.Description,SortOrder=EXCLUDED.SortOrder,PublishStatus=EXCLUDED.PublishStatus;
INSERT INTO Drills(Code,TechniqueId,DrillName,Description,Config,DraftConfig) SELECT 'dink',TechniqueId,'Bóng ngắn kiểm soát vùng cấm vô lê','Đánh nhẹ sau nảy, đưa bóng vào vùng cấm vô lê đối phương. Được đứng trong vùng cấm vô lê khi đánh bóng đã nảy.','{"id":"dink","title":"Bóng ngắn kiểm soát vùng cấm vô lê","explanation":"Đánh nhẹ sau nảy, đưa bóng vào vùng cấm vô lê đối phương. Được đứng trong vùng cấm vô lê khi đánh bóng đã nảy.","coaching":"Đón bóng trước người. Không dùng lực mạnh; ưu tiên kiểm soát và cung bóng thấp.","skill":"Dink","tier":0,"trials":8,"required":6,"reward":150,"xp":5,"masks":[2],"prerequisites":[]}'::jsonb,'{"id":"dink","title":"Bóng ngắn kiểm soát vùng cấm vô lê","explanation":"Đánh nhẹ sau nảy, đưa bóng vào vùng cấm vô lê đối phương. Được đứng trong vùng cấm vô lê khi đánh bóng đã nảy.","coaching":"Đón bóng trước người. Không dùng lực mạnh; ưu tiên kiểm soát và cung bóng thấp.","skill":"Dink","tier":0,"trials":8,"required":6,"reward":150,"xp":5,"masks":[2],"prerequisites":[]}'::jsonb FROM Techniques WHERE TechniqueName='Dink' ON CONFLICT(Code) DO UPDATE SET TechniqueId=EXCLUDED.TechniqueId,DrillName=EXCLUDED.DrillName,Description=EXCLUDED.Description,Config=EXCLUDED.Config,DraftConfig=EXCLUDED.DraftConfig;
INSERT INTO LessonDrills(LessonId,DrillId,Target,SortOrder) SELECT l.LessonId,d.DrillId,6,1 FROM Lessons l JOIN Drills d ON d.Code=l.Code WHERE l.Code='dink' ON CONFLICT(LessonId,DrillId) DO UPDATE SET Target=EXCLUDED.Target,SortOrder=EXCLUDED.SortOrder;
INSERT INTO Techniques(TechniqueName,Description) VALUES ('Volley','Vô lê ngoài vùng cấm vô lê') ON CONFLICT(TechniqueName) DO NOTHING;
INSERT INTO Lessons(Code,LessonName,Description,SortOrder,PublishStatus) VALUES ('volley','Vô lê ngoài vùng cấm vô lê','Chặn bóng trước khi nảy. Cả hai chân và đà sau cú đánh phải ở ngoài vùng cấm vô lê.',4,'PUBLISHED') ON CONFLICT(Code) DO UPDATE SET LessonName=EXCLUDED.LessonName,Description=EXCLUDED.Description,SortOrder=EXCLUDED.SortOrder,PublishStatus=EXCLUDED.PublishStatus;
INSERT INTO Drills(Code,TechniqueId,DrillName,Description,Config,DraftConfig) SELECT 'volley',TechniqueId,'Vô lê ngoài vùng cấm vô lê','Chặn bóng trước khi nảy. Cả hai chân và đà sau cú đánh phải ở ngoài vùng cấm vô lê.','{"id":"volley","title":"Vô lê ngoài vùng cấm vô lê","explanation":"Chặn bóng trước khi nảy. Cả hai chân và đà sau cú đánh phải ở ngoài vùng cấm vô lê.","coaching":"Giữ vị trí sau vạch sáng. Chọn Vô lê khi bóng còn trên không; không lao vào vùng cấm vô lê sau cú đánh.","skill":"Volley","tier":0,"trials":8,"required":6,"reward":150,"xp":5,"masks":[4],"prerequisites":[]}'::jsonb,'{"id":"volley","title":"Vô lê ngoài vùng cấm vô lê","explanation":"Chặn bóng trước khi nảy. Cả hai chân và đà sau cú đánh phải ở ngoài vùng cấm vô lê.","coaching":"Giữ vị trí sau vạch sáng. Chọn Vô lê khi bóng còn trên không; không lao vào vùng cấm vô lê sau cú đánh.","skill":"Volley","tier":0,"trials":8,"required":6,"reward":150,"xp":5,"masks":[4],"prerequisites":[]}'::jsonb FROM Techniques WHERE TechniqueName='Volley' ON CONFLICT(Code) DO UPDATE SET TechniqueId=EXCLUDED.TechniqueId,DrillName=EXCLUDED.DrillName,Description=EXCLUDED.Description,Config=EXCLUDED.Config,DraftConfig=EXCLUDED.DraftConfig;
INSERT INTO LessonDrills(LessonId,DrillId,Target,SortOrder) SELECT l.LessonId,d.DrillId,6,1 FROM Lessons l JOIN Drills d ON d.Code=l.Code WHERE l.Code='volley' ON CONFLICT(LessonId,DrillId) DO UPDATE SET Target=EXCLUDED.Target,SortOrder=EXCLUDED.SortOrder;
INSERT INTO Techniques(TechniqueName,Description) VALUES ('Modifiers','Lực và hướng chéo') ON CONFLICT(TechniqueName) DO NOTHING;
INSERT INTO Lessons(Code,LessonName,Description,SortOrder,PublishStatus) VALUES ('modifiers','Lực và hướng chéo','Luân phiên Đánh bạt, Bóng ngắn, Vô lê với tăng lực hoặc đánh chéo theo chỉ dẫn từng bóng.',5,'PUBLISHED') ON CONFLICT(Code) DO UPDATE SET LessonName=EXCLUDED.LessonName,Description=EXCLUDED.Description,SortOrder=EXCLUDED.SortOrder,PublishStatus=EXCLUDED.PublishStatus;
INSERT INTO Drills(Code,TechniqueId,DrillName,Description,Config,DraftConfig) SELECT 'modifiers',TechniqueId,'Lực và hướng chéo','Luân phiên Đánh bạt, Bóng ngắn, Vô lê với tăng lực hoặc đánh chéo theo chỉ dẫn từng bóng.','{"id":"modifiers","title":"Lực và hướng chéo","explanation":"Luân phiên Đánh bạt, Bóng ngắn, Vô lê với tăng lực hoặc đánh chéo theo chỉ dẫn từng bóng.","coaching":"Giữ modifier cho đến khi thả nút đánh. Quan sát vùng đích đổi bên khi cần đánh chéo.","skill":"Modifiers","tier":1,"trials":10,"required":7,"reward":225,"xp":7,"masks":[9,17,10,18,12,20],"prerequisites":["drive","dink","volley"]}'::jsonb,'{"id":"modifiers","title":"Lực và hướng chéo","explanation":"Luân phiên Đánh bạt, Bóng ngắn, Vô lê với tăng lực hoặc đánh chéo theo chỉ dẫn từng bóng.","coaching":"Giữ modifier cho đến khi thả nút đánh. Quan sát vùng đích đổi bên khi cần đánh chéo.","skill":"Modifiers","tier":1,"trials":10,"required":7,"reward":225,"xp":7,"masks":[9,17,10,18,12,20],"prerequisites":["drive","dink","volley"]}'::jsonb FROM Techniques WHERE TechniqueName='Modifiers' ON CONFLICT(Code) DO UPDATE SET TechniqueId=EXCLUDED.TechniqueId,DrillName=EXCLUDED.DrillName,Description=EXCLUDED.Description,Config=EXCLUDED.Config,DraftConfig=EXCLUDED.DraftConfig;
INSERT INTO LessonDrills(LessonId,DrillId,Target,SortOrder) SELECT l.LessonId,d.DrillId,7,1 FROM Lessons l JOIN Drills d ON d.Code=l.Code WHERE l.Code='modifiers' ON CONFLICT(LessonId,DrillId) DO UPDATE SET Target=EXCLUDED.Target,SortOrder=EXCLUDED.SortOrder;
INSERT INTO Techniques(TechniqueName,Description) VALUES ('Drop','Third-shot bỏ nhỏ') ON CONFLICT(TechniqueName) DO NOTHING;
INSERT INTO Lessons(Code,LessonName,Description,SortOrder,PublishStatus) VALUES ('drop','Third-shot bỏ nhỏ','Sau giao và trả giao đã nảy, đánh cú thứ ba mềm vào vùng cấm vô lê để lấy thời gian lên lưới.',6,'PUBLISHED') ON CONFLICT(Code) DO UPDATE SET LessonName=EXCLUDED.LessonName,Description=EXCLUDED.Description,SortOrder=EXCLUDED.SortOrder,PublishStatus=EXCLUDED.PublishStatus;
INSERT INTO Drills(Code,TechniqueId,DrillName,Description,Config,DraftConfig) SELECT 'drop',TechniqueId,'Third-shot bỏ nhỏ','Sau giao và trả giao đã nảy, đánh cú thứ ba mềm vào vùng cấm vô lê để lấy thời gian lên lưới.','{"id":"drop","title":"Third-shot bỏ nhỏ","explanation":"Sau giao và trả giao đã nảy, đánh cú thứ ba mềm vào vùng cấm vô lê để lấy thời gian lên lưới.","coaching":"Ghép Đánh bạt + Bóng ngắn. Đây là cú đánh sau nảy; bóng phải rơi trong vùng sáng gần lưới.","skill":"Drop","tier":1,"trials":10,"required":7,"reward":225,"xp":7,"masks":[3],"prerequisites":["drive","dink"]}'::jsonb,'{"id":"drop","title":"Third-shot bỏ nhỏ","explanation":"Sau giao và trả giao đã nảy, đánh cú thứ ba mềm vào vùng cấm vô lê để lấy thời gian lên lưới.","coaching":"Ghép Đánh bạt + Bóng ngắn. Đây là cú đánh sau nảy; bóng phải rơi trong vùng sáng gần lưới.","skill":"Drop","tier":1,"trials":10,"required":7,"reward":225,"xp":7,"masks":[3],"prerequisites":["drive","dink"]}'::jsonb FROM Techniques WHERE TechniqueName='Drop' ON CONFLICT(Code) DO UPDATE SET TechniqueId=EXCLUDED.TechniqueId,DrillName=EXCLUDED.DrillName,Description=EXCLUDED.Description,Config=EXCLUDED.Config,DraftConfig=EXCLUDED.DraftConfig;
INSERT INTO LessonDrills(LessonId,DrillId,Target,SortOrder) SELECT l.LessonId,d.DrillId,7,1 FROM Lessons l JOIN Drills d ON d.Code=l.Code WHERE l.Code='drop' ON CONFLICT(LessonId,DrillId) DO UPDATE SET Target=EXCLUDED.Target,SortOrder=EXCLUDED.SortOrder;
INSERT INTO Techniques(TechniqueName,Description) VALUES ('Reset','Hãm bóng bóng nhanh') ON CONFLICT(TechniqueName) DO NOTHING;
INSERT INTO Lessons(Code,LessonName,Description,SortOrder,PublishStatus) VALUES ('reset','Hãm bóng bóng nhanh','Dùng Hãm bóng để giảm nhịp bóng nhanh, đưa bóng về vùng cấm vô lê thay vì cố đánh mạnh.',7,'PUBLISHED') ON CONFLICT(Code) DO UPDATE SET LessonName=EXCLUDED.LessonName,Description=EXCLUDED.Description,SortOrder=EXCLUDED.SortOrder,PublishStatus=EXCLUDED.PublishStatus;
INSERT INTO Drills(Code,TechniqueId,DrillName,Description,Config,DraftConfig) SELECT 'reset',TechniqueId,'Hãm bóng bóng nhanh','Dùng Hãm bóng để giảm nhịp bóng nhanh, đưa bóng về vùng cấm vô lê thay vì cố đánh mạnh.','{"id":"reset","title":"Hãm bóng bóng nhanh","explanation":"Dùng Hãm bóng để giảm nhịp bóng nhanh, đưa bóng về vùng cấm vô lê thay vì cố đánh mạnh.","coaching":"Ghép Bóng ngắn + Vô lê, tiếp bóng trên không và giữ cả hai chân ngoài vùng cấm vô lê.","skill":"Reset","tier":1,"trials":10,"required":7,"reward":225,"xp":7,"masks":[6],"prerequisites":["dink","volley"]}'::jsonb,'{"id":"reset","title":"Hãm bóng bóng nhanh","explanation":"Dùng Hãm bóng để giảm nhịp bóng nhanh, đưa bóng về vùng cấm vô lê thay vì cố đánh mạnh.","coaching":"Ghép Bóng ngắn + Vô lê, tiếp bóng trên không và giữ cả hai chân ngoài vùng cấm vô lê.","skill":"Reset","tier":1,"trials":10,"required":7,"reward":225,"xp":7,"masks":[6],"prerequisites":["dink","volley"]}'::jsonb FROM Techniques WHERE TechniqueName='Reset' ON CONFLICT(Code) DO UPDATE SET TechniqueId=EXCLUDED.TechniqueId,DrillName=EXCLUDED.DrillName,Description=EXCLUDED.Description,Config=EXCLUDED.Config,DraftConfig=EXCLUDED.DraftConfig;
INSERT INTO LessonDrills(LessonId,DrillId,Target,SortOrder) SELECT l.LessonId,d.DrillId,7,1 FROM Lessons l JOIN Drills d ON d.Code=l.Code WHERE l.Code='reset' ON CONFLICT(LessonId,DrillId) DO UPDATE SET Target=EXCLUDED.Target,SortOrder=EXCLUDED.SortOrder;
INSERT INTO Techniques(TechniqueName,Description) VALUES ('Smash','Đập bóng bóng bổng') ON CONFLICT(TechniqueName) DO NOTHING;
INSERT INTO Lessons(Code,LessonName,Description,SortOrder,PublishStatus) VALUES ('smash','Đập bóng bóng bổng','Đợi bóng bổng đủ cao rồi đánh Đập bóng vào vùng sâu. Không vô lê trong vùng cấm vô lê.',8,'PUBLISHED') ON CONFLICT(Code) DO UPDATE SET LessonName=EXCLUDED.LessonName,Description=EXCLUDED.Description,SortOrder=EXCLUDED.SortOrder,PublishStatus=EXCLUDED.PublishStatus;
INSERT INTO Drills(Code,TechniqueId,DrillName,Description,Config,DraftConfig) SELECT 'smash',TechniqueId,'Đập bóng bóng bổng','Đợi bóng bổng đủ cao rồi đánh Đập bóng vào vùng sâu. Không vô lê trong vùng cấm vô lê.','{"id":"smash","title":"Đập bóng bóng bổng","explanation":"Đợi bóng bổng đủ cao rồi đánh Đập bóng vào vùng sâu. Không vô lê trong vùng cấm vô lê.","coaching":"Ghép Đánh bạt + Vô lê. Quan sát vòng điểm tiếp bóng trên sân và thả khi chỉ báo thời điểm vào vùng xanh.","skill":"Smash","tier":2,"trials":12,"required":9,"reward":300,"xp":10,"masks":[5],"prerequisites":["volley","modifiers"]}'::jsonb,'{"id":"smash","title":"Đập bóng bóng bổng","explanation":"Đợi bóng bổng đủ cao rồi đánh Đập bóng vào vùng sâu. Không vô lê trong vùng cấm vô lê.","coaching":"Ghép Đánh bạt + Vô lê. Quan sát vòng điểm tiếp bóng trên sân và thả khi chỉ báo thời điểm vào vùng xanh.","skill":"Smash","tier":2,"trials":12,"required":9,"reward":300,"xp":10,"masks":[5],"prerequisites":["volley","modifiers"]}'::jsonb FROM Techniques WHERE TechniqueName='Smash' ON CONFLICT(Code) DO UPDATE SET TechniqueId=EXCLUDED.TechniqueId,DrillName=EXCLUDED.DrillName,Description=EXCLUDED.Description,Config=EXCLUDED.Config,DraftConfig=EXCLUDED.DraftConfig;
INSERT INTO LessonDrills(LessonId,DrillId,Target,SortOrder) SELECT l.LessonId,d.DrillId,9,1 FROM Lessons l JOIN Drills d ON d.Code=l.Code WHERE l.Code='smash' ON CONFLICT(LessonId,DrillId) DO UPDATE SET Target=EXCLUDED.Target,SortOrder=EXCLUDED.SortOrder;
INSERT INTO Techniques(TechniqueName,Description) VALUES ('Footwork','Di chuyển và hồi vị') ON CONFLICT(TechniqueName) DO NOTHING;
INSERT INTO Lessons(Code,LessonName,Description,SortOrder,PublishStatus) VALUES ('footwork','Di chuyển và hồi vị','Đón bóng luân phiên hai bên sân, đánh Đánh bạt rồi trở về vị trí hồi phục.',9,'PUBLISHED') ON CONFLICT(Code) DO UPDATE SET LessonName=EXCLUDED.LessonName,Description=EXCLUDED.Description,SortOrder=EXCLUDED.SortOrder,PublishStatus=EXCLUDED.PublishStatus;
INSERT INTO Drills(Code,TechniqueId,DrillName,Description,Config,DraftConfig) SELECT 'footwork',TechniqueId,'Di chuyển và hồi vị','Đón bóng luân phiên hai bên sân, đánh Đánh bạt rồi trở về vị trí hồi phục.','{"id":"footwork","title":"Di chuyển và hồi vị","explanation":"Đón bóng luân phiên hai bên sân, đánh Đánh bạt rồi trở về vị trí hồi phục.","coaching":"Di chuyển A/D hoặc cần điều khiển tới vùng đón bóng. Có thể dùng chạy; sau cú đánh quay về vòng hồi vị.","skill":"Footwork","tier":2,"trials":12,"required":9,"reward":300,"xp":10,"masks":[1,17],"prerequisites":["drive","modifiers"]}'::jsonb,'{"id":"footwork","title":"Di chuyển và hồi vị","explanation":"Đón bóng luân phiên hai bên sân, đánh Đánh bạt rồi trở về vị trí hồi phục.","coaching":"Di chuyển A/D hoặc cần điều khiển tới vùng đón bóng. Có thể dùng chạy; sau cú đánh quay về vòng hồi vị.","skill":"Footwork","tier":2,"trials":12,"required":9,"reward":300,"xp":10,"masks":[1,17],"prerequisites":["drive","modifiers"]}'::jsonb FROM Techniques WHERE TechniqueName='Footwork' ON CONFLICT(Code) DO UPDATE SET TechniqueId=EXCLUDED.TechniqueId,DrillName=EXCLUDED.DrillName,Description=EXCLUDED.Description,Config=EXCLUDED.Config,DraftConfig=EXCLUDED.DraftConfig;
INSERT INTO LessonDrills(LessonId,DrillId,Target,SortOrder) SELECT l.LessonId,d.DrillId,9,1 FROM Lessons l JOIN Drills d ON d.Code=l.Code WHERE l.Code='footwork' ON CONFLICT(LessonId,DrillId) DO UPDATE SET Target=EXCLUDED.Target,SortOrder=EXCLUDED.SortOrder;
INSERT INTO Techniques(TechniqueName,Description) VALUES ('Approach','Bỏ nhỏ rồi tiến lên') ON CONFLICT(TechniqueName) DO NOTHING;
INSERT INTO Lessons(Code,LessonName,Description,SortOrder,PublishStatus) VALUES ('approach','Bỏ nhỏ rồi tiến lên','Đánh bỏ nhỏ từ cuối sân, tiến lên vùng sẵn sàng trước vùng cấm vô lê. Dừng có kiểm soát trước lượt tiếp theo.',10,'PUBLISHED') ON CONFLICT(Code) DO UPDATE SET LessonName=EXCLUDED.LessonName,Description=EXCLUDED.Description,SortOrder=EXCLUDED.SortOrder,PublishStatus=EXCLUDED.PublishStatus;
INSERT INTO Drills(Code,TechniqueId,DrillName,Description,Config,DraftConfig) SELECT 'approach',TechniqueId,'Bỏ nhỏ rồi tiến lên','Đánh bỏ nhỏ từ cuối sân, tiến lên vùng sẵn sàng trước vùng cấm vô lê. Dừng có kiểm soát trước lượt tiếp theo.','{"id":"approach","title":"Bỏ nhỏ rồi tiến lên","explanation":"Đánh bỏ nhỏ từ cuối sân, tiến lên vùng sẵn sàng trước vùng cấm vô lê. Dừng có kiểm soát trước lượt tiếp theo.","coaching":"Ghép Đánh bạt + Bóng ngắn rồi di chuyển W lên vùng sáng. Đừng chạy qua vạch vùng cấm vô lê để đón vô lê.","skill":"Approach","tier":2,"trials":12,"required":9,"reward":300,"xp":10,"masks":[3],"prerequisites":["drop","footwork"]}'::jsonb,'{"id":"approach","title":"Bỏ nhỏ rồi tiến lên","explanation":"Đánh bỏ nhỏ từ cuối sân, tiến lên vùng sẵn sàng trước vùng cấm vô lê. Dừng có kiểm soát trước lượt tiếp theo.","coaching":"Ghép Đánh bạt + Bóng ngắn rồi di chuyển W lên vùng sáng. Đừng chạy qua vạch vùng cấm vô lê để đón vô lê.","skill":"Approach","tier":2,"trials":12,"required":9,"reward":300,"xp":10,"masks":[3],"prerequisites":["drop","footwork"]}'::jsonb FROM Techniques WHERE TechniqueName='Approach' ON CONFLICT(Code) DO UPDATE SET TechniqueId=EXCLUDED.TechniqueId,DrillName=EXCLUDED.DrillName,Description=EXCLUDED.Description,Config=EXCLUDED.Config,DraftConfig=EXCLUDED.DraftConfig;
INSERT INTO LessonDrills(LessonId,DrillId,Target,SortOrder) SELECT l.LessonId,d.DrillId,9,1 FROM Lessons l JOIN Drills d ON d.Code=l.Code WHERE l.Code='approach' ON CONFLICT(LessonId,DrillId) DO UPDATE SET Target=EXCLUDED.Target,SortOrder=EXCLUDED.SortOrder;
INSERT INTO Techniques(TechniqueName,Description) VALUES ('DoublesCover','Đánh đôi: giữ khoảng cách') ON CONFLICT(TechniqueName) DO NOTHING;
INSERT INTO Lessons(Code,LessonName,Description,SortOrder,PublishStatus) VALUES ('doubles-cover','Đánh đôi: giữ khoảng cách','Hai người giữ hàng ngang, dịch chuyển cùng phía bóng. Đánh bóng phần sân của bạn và giữ khe giữa đội nhỏ.',11,'PUBLISHED') ON CONFLICT(Code) DO UPDATE SET LessonName=EXCLUDED.LessonName,Description=EXCLUDED.Description,SortOrder=EXCLUDED.SortOrder,PublishStatus=EXCLUDED.PublishStatus;
INSERT INTO Drills(Code,TechniqueId,DrillName,Description,Config,DraftConfig) SELECT 'doubles-cover',TechniqueId,'Đánh đôi: giữ khoảng cách','Hai người giữ hàng ngang, dịch chuyển cùng phía bóng. Đánh bóng phần sân của bạn và giữ khe giữa đội nhỏ.','{"id":"doubles-cover","title":"Đánh đôi: giữ khoảng cách","explanation":"Hai người giữ hàng ngang, dịch chuyển cùng phía bóng. Đánh bóng phần sân của bạn và giữ khe giữa đội nhỏ.","coaching":"Đồng đội AI đi cùng bạn. Dịch chuyển ngang, đánh Vô lê theo chỉ dẫn, rồi hồi vị để cả đội giữ hàng ngang.","skill":"DoublesCover","tier":3,"trials":12,"required":9,"reward":450,"xp":15,"masks":[4,20],"prerequisites":["volley","footwork"]}'::jsonb,'{"id":"doubles-cover","title":"Đánh đôi: giữ khoảng cách","explanation":"Hai người giữ hàng ngang, dịch chuyển cùng phía bóng. Đánh bóng phần sân của bạn và giữ khe giữa đội nhỏ.","coaching":"Đồng đội AI đi cùng bạn. Dịch chuyển ngang, đánh Vô lê theo chỉ dẫn, rồi hồi vị để cả đội giữ hàng ngang.","skill":"DoublesCover","tier":3,"trials":12,"required":9,"reward":450,"xp":15,"masks":[4,20],"prerequisites":["volley","footwork"]}'::jsonb FROM Techniques WHERE TechniqueName='DoublesCover' ON CONFLICT(Code) DO UPDATE SET TechniqueId=EXCLUDED.TechniqueId,DrillName=EXCLUDED.DrillName,Description=EXCLUDED.Description,Config=EXCLUDED.Config,DraftConfig=EXCLUDED.DraftConfig;
INSERT INTO LessonDrills(LessonId,DrillId,Target,SortOrder) SELECT l.LessonId,d.DrillId,9,1 FROM Lessons l JOIN Drills d ON d.Code=l.Code WHERE l.Code='doubles-cover' ON CONFLICT(LessonId,DrillId) DO UPDATE SET Target=EXCLUDED.Target,SortOrder=EXCLUDED.SortOrder;
INSERT INTO Techniques(TechniqueName,Description) VALUES ('DoublesTransition','Đánh đôi: bỏ nhỏ và phối hợp') ON CONFLICT(TechniqueName) DO NOTHING;
INSERT INTO Lessons(Code,LessonName,Description,SortOrder,PublishStatus) VALUES ('doubles-transition','Đánh đôi: bỏ nhỏ và phối hợp','Đội giao chờ trả giao nảy, dùng bỏ nhỏ tiến lên cùng nhau rồi chuyển sang bóng ngắn và vô lê. Có lượt bóng của đồng đội AI.',12,'PUBLISHED') ON CONFLICT(Code) DO UPDATE SET LessonName=EXCLUDED.LessonName,Description=EXCLUDED.Description,SortOrder=EXCLUDED.SortOrder,PublishStatus=EXCLUDED.PublishStatus;
INSERT INTO Drills(Code,TechniqueId,DrillName,Description,Config,DraftConfig) SELECT 'doubles-transition',TechniqueId,'Đánh đôi: bỏ nhỏ và phối hợp','Đội giao chờ trả giao nảy, dùng bỏ nhỏ tiến lên cùng nhau rồi chuyển sang bóng ngắn và vô lê. Có lượt bóng của đồng đội AI.','{"id":"doubles-transition","title":"Đánh đôi: bỏ nhỏ và phối hợp","explanation":"Đội giao chờ trả giao nảy, dùng bỏ nhỏ tiến lên cùng nhau rồi chuyển sang bóng ngắn và vô lê. Có lượt bóng của đồng đội AI.","coaching":"Theo dấu vị trí của bạn. Sau bỏ nhỏ tiến lên cùng đồng đội; khi hiện ‘Bóng của đồng đội’, giữ hàng ngang và để AI xử lý.","skill":"DoublesTransition","tier":3,"trials":12,"required":9,"reward":450,"xp":15,"masks":[3,2,4],"prerequisites":["approach","doubles-cover","reset"]}'::jsonb,'{"id":"doubles-transition","title":"Đánh đôi: bỏ nhỏ và phối hợp","explanation":"Đội giao chờ trả giao nảy, dùng bỏ nhỏ tiến lên cùng nhau rồi chuyển sang bóng ngắn và vô lê. Có lượt bóng của đồng đội AI.","coaching":"Theo dấu vị trí của bạn. Sau bỏ nhỏ tiến lên cùng đồng đội; khi hiện ‘Bóng của đồng đội’, giữ hàng ngang và để AI xử lý.","skill":"DoublesTransition","tier":3,"trials":12,"required":9,"reward":450,"xp":15,"masks":[3,2,4],"prerequisites":["approach","doubles-cover","reset"]}'::jsonb FROM Techniques WHERE TechniqueName='DoublesTransition' ON CONFLICT(Code) DO UPDATE SET TechniqueId=EXCLUDED.TechniqueId,DrillName=EXCLUDED.DrillName,Description=EXCLUDED.Description,Config=EXCLUDED.Config,DraftConfig=EXCLUDED.DraftConfig;
INSERT INTO LessonDrills(LessonId,DrillId,Target,SortOrder) SELECT l.LessonId,d.DrillId,9,1 FROM Lessons l JOIN Drills d ON d.Code=l.Code WHERE l.Code='doubles-transition' ON CONFLICT(LessonId,DrillId) DO UPDATE SET Target=EXCLUDED.Target,SortOrder=EXCLUDED.SortOrder;
INSERT INTO PlayerCosmetics(PlayerId,CosmeticId,Equipped) SELECT p.UserId,c.CosmeticId,NOT EXISTS(SELECT 1 FROM PlayerCosmetics pc WHERE pc.PlayerId=p.UserId AND pc.Equipped) FROM PlayerProfiles p CROSS JOIN Cosmetics c WHERE c.ItemCode='paddle.default' ON CONFLICT(PlayerId,CosmeticId) DO NOTHING;
INSERT INTO Lessons(Code,LessonName,Description,SortOrder,PublishStatus) VALUES ('serve-alternating','Giao bóng luân phiên hai ô','Luân phiên giao từ hai bên đường cuối sân. Đưa bóng vào đúng ô chéo và ngoài Kitchen.',13,'PUBLISHED') ON CONFLICT(Code) DO UPDATE SET LessonName=EXCLUDED.LessonName,Description=EXCLUDED.Description,SortOrder=EXCLUDED.SortOrder,PublishStatus=EXCLUDED.PublishStatus;
INSERT INTO Drills(Code,TechniqueId,DrillName,Description,Config,DraftConfig) SELECT 'serve-alternating',TechniqueId,'Giao bóng luân phiên hai ô','Luân phiên giao từ hai bên đường cuối sân. Đưa bóng vào đúng ô chéo và ngoài Kitchen.','{"id":"serve-alternating","title":"Giao bóng luân phiên hai ô","skill":"Serve","tier":1,"masks":[1],"explanation":"Luân phiên giao từ hai bên đường cuối sân. Đưa bóng vào đúng ô chéo và ngoài Kitchen.","coaching":"Quan sát vị trí bắt đầu đổi bên. Giữ chân sau đường cuối sân và giao vào vùng đích.","prerequisites":["serve"],"alternateTargets":true,"trials":10,"required":7,"reward":225,"xp":7,"requiredLevel":1,"targetRadius":0.9,"targetDepth":0,"requireRecovery":false}'::jsonb,'{"id":"serve-alternating","title":"Giao bóng luân phiên hai ô","skill":"Serve","tier":1,"masks":[1],"explanation":"Luân phiên giao từ hai bên đường cuối sân. Đưa bóng vào đúng ô chéo và ngoài Kitchen.","coaching":"Quan sát vị trí bắt đầu đổi bên. Giữ chân sau đường cuối sân và giao vào vùng đích.","prerequisites":["serve"],"alternateTargets":true,"trials":10,"required":7,"reward":225,"xp":7,"requiredLevel":1,"targetRadius":0.9,"targetDepth":0,"requireRecovery":false}'::jsonb FROM Techniques WHERE TechniqueName='Serve' ON CONFLICT(Code) DO UPDATE SET TechniqueId=EXCLUDED.TechniqueId,DrillName=EXCLUDED.DrillName,Description=EXCLUDED.Description,Config=EXCLUDED.Config,DraftConfig=EXCLUDED.DraftConfig;
INSERT INTO LessonDrills(LessonId,DrillId,Target,SortOrder) SELECT l.LessonId,d.DrillId,7,1 FROM Lessons l JOIN Drills d ON d.Code=l.Code WHERE l.Code='serve-alternating' ON CONFLICT(LessonId,DrillId) DO UPDATE SET Target=EXCLUDED.Target,SortOrder=EXCLUDED.SortOrder;
INSERT INTO Lessons(Code,LessonName,Description,SortOrder,PublishStatus) VALUES ('dink-cross','Dink chéo sân','Đánh Dink chéo sân sau một lần nảy, đưa bóng vào vùng Kitchen đã đánh dấu.',14,'PUBLISHED') ON CONFLICT(Code) DO UPDATE SET LessonName=EXCLUDED.LessonName,Description=EXCLUDED.Description,SortOrder=EXCLUDED.SortOrder,PublishStatus=EXCLUDED.PublishStatus;
INSERT INTO Drills(Code,TechniqueId,DrillName,Description,Config,DraftConfig) SELECT 'dink-cross',TechniqueId,'Dink chéo sân','Đánh Dink chéo sân sau một lần nảy, đưa bóng vào vùng Kitchen đã đánh dấu.','{"id":"dink-cross","title":"Dink chéo sân","skill":"Dink","tier":1,"masks":[18],"explanation":"Đánh Dink chéo sân sau một lần nảy, đưa bóng vào vùng Kitchen đã đánh dấu.","coaching":"Giữ hướng chéo đến khi thả nút. Ưu tiên kiểm soát bóng ngắn và đứng cân bằng.","prerequisites":["dink","modifiers"],"trials":10,"required":7,"reward":225,"xp":7,"requiredLevel":1,"targetRadius":0.9,"targetDepth":0,"alternateTargets":false,"requireRecovery":false}'::jsonb,'{"id":"dink-cross","title":"Dink chéo sân","skill":"Dink","tier":1,"masks":[18],"explanation":"Đánh Dink chéo sân sau một lần nảy, đưa bóng vào vùng Kitchen đã đánh dấu.","coaching":"Giữ hướng chéo đến khi thả nút. Ưu tiên kiểm soát bóng ngắn và đứng cân bằng.","prerequisites":["dink","modifiers"],"trials":10,"required":7,"reward":225,"xp":7,"requiredLevel":1,"targetRadius":0.9,"targetDepth":0,"alternateTargets":false,"requireRecovery":false}'::jsonb FROM Techniques WHERE TechniqueName='Dink' ON CONFLICT(Code) DO UPDATE SET TechniqueId=EXCLUDED.TechniqueId,DrillName=EXCLUDED.DrillName,Description=EXCLUDED.Description,Config=EXCLUDED.Config,DraftConfig=EXCLUDED.DraftConfig;
INSERT INTO LessonDrills(LessonId,DrillId,Target,SortOrder) SELECT l.LessonId,d.DrillId,7,1 FROM Lessons l JOIN Drills d ON d.Code=l.Code WHERE l.Code='dink-cross' ON CONFLICT(LessonId,DrillId) DO UPDATE SET Target=EXCLUDED.Target,SortOrder=EXCLUDED.SortOrder;
INSERT INTO Lessons(Code,LessonName,Description,SortOrder,PublishStatus) VALUES ('volley-recovery','Volley rồi hồi vị','Đón Volley ngoài Kitchen rồi trở về vòng hồi vị trước lượt tiếp theo.',15,'PUBLISHED') ON CONFLICT(Code) DO UPDATE SET LessonName=EXCLUDED.LessonName,Description=EXCLUDED.Description,SortOrder=EXCLUDED.SortOrder,PublishStatus=EXCLUDED.PublishStatus;
INSERT INTO Drills(Code,TechniqueId,DrillName,Description,Config,DraftConfig) SELECT 'volley-recovery',TechniqueId,'Volley rồi hồi vị','Đón Volley ngoài Kitchen rồi trở về vòng hồi vị trước lượt tiếp theo.','{"id":"volley-recovery","title":"Volley rồi hồi vị","skill":"Volley","tier":2,"masks":[4,20],"explanation":"Đón Volley ngoài Kitchen rồi trở về vòng hồi vị trước lượt tiếp theo.","coaching":"Dừng đà sau cú đánh, giữ chân ngoài Kitchen và quay về vòng hồi vị.","prerequisites":["volley","footwork"],"requireRecovery":true,"trials":12,"required":9,"reward":300,"xp":10,"requiredLevel":1,"targetRadius":0.7,"targetDepth":0,"alternateTargets":false}'::jsonb,'{"id":"volley-recovery","title":"Volley rồi hồi vị","skill":"Volley","tier":2,"masks":[4,20],"explanation":"Đón Volley ngoài Kitchen rồi trở về vòng hồi vị trước lượt tiếp theo.","coaching":"Dừng đà sau cú đánh, giữ chân ngoài Kitchen và quay về vòng hồi vị.","prerequisites":["volley","footwork"],"requireRecovery":true,"trials":12,"required":9,"reward":300,"xp":10,"requiredLevel":1,"targetRadius":0.7,"targetDepth":0,"alternateTargets":false}'::jsonb FROM Techniques WHERE TechniqueName='Volley' ON CONFLICT(Code) DO UPDATE SET TechniqueId=EXCLUDED.TechniqueId,DrillName=EXCLUDED.DrillName,Description=EXCLUDED.Description,Config=EXCLUDED.Config,DraftConfig=EXCLUDED.DraftConfig;
INSERT INTO LessonDrills(LessonId,DrillId,Target,SortOrder) SELECT l.LessonId,d.DrillId,9,1 FROM Lessons l JOIN Drills d ON d.Code=l.Code WHERE l.Code='volley-recovery' ON CONFLICT(LessonId,DrillId) DO UPDATE SET Target=EXCLUDED.Target,SortOrder=EXCLUDED.SortOrder;
-- END UNITY GAME CONTENT SEED
-- END INITIAL DATA

-- Hybrid AI durable queue and rating ledger.
CREATE TABLE IF NOT EXISTS ratingledger (
    playerid UUID NOT NULL REFERENCES playerprofiles(userid) ON DELETE CASCADE,
    matchid UUID NOT NULL REFERENCES GameMatches(matchid) ON DELETE CASCADE,
    beforeelo INT NOT NULL, afterelo INT NOT NULL, opponentelo INT NOT NULL,
    delta INT NOT NULL, policyversion TEXT NOT NULL, createdat TIMESTAMPTZ NOT NULL DEFAULT now(),
    PRIMARY KEY(playerid,matchid), CHECK(afterelo >= 100), CHECK(afterelo-beforeelo=delta)
);
CREATE TABLE IF NOT EXISTS aitelemetrysessions (
    batchid UUID PRIMARY KEY, playerid UUID NOT NULL REFERENCES playerprofiles(userid) ON DELETE CASCADE,
    sessionid UUID NOT NULL, sessiontype TEXT NOT NULL CHECK(sessiontype IN ('match','training')),
    partcount INT NOT NULL CHECK(partcount BETWEEN 1 AND 100), metadata JSONB NOT NULL,
    createdat TIMESTAMPTZ NOT NULL DEFAULT now(),
    UNIQUE(playerid,sessionid,sessiontype)
);
CREATE TABLE IF NOT EXISTS aitelemetryparts (
    batchid UUID NOT NULL REFERENCES aitelemetrysessions(batchid) ON DELETE CASCADE,
    partindex INT NOT NULL CHECK(partindex>=0), fingerprint TEXT NOT NULL, shots JSONB NOT NULL,
    PRIMARY KEY(batchid,partindex)
);
CREATE TABLE IF NOT EXISTS aianalysisjobs (
    batchid UUID PRIMARY KEY REFERENCES aitelemetrysessions(batchid) ON DELETE CASCADE,
    state TEXT NOT NULL DEFAULT 'pending' CHECK(state IN ('pending','processing','completed','failed')),
    attempts INT NOT NULL DEFAULT 0, availableat TIMESTAMPTZ NOT NULL DEFAULT now(),
    leasetoken UUID, leaseuntil TIMESTAMPTZ, request JSONB,
    ruleversion TEXT NOT NULL DEFAULT 'rules-v1', lasterror TEXT,
    updatedat TIMESTAMPTZ NOT NULL DEFAULT now()
);
CREATE INDEX IF NOT EXISTS ai_jobs_pending_idx ON aianalysisjobs(availableat) WHERE state IN ('pending','processing');
CREATE TABLE IF NOT EXISTS aicoachingsessions (
    batchid UUID PRIMARY KEY, playerid UUID NOT NULL REFERENCES playerprofiles(userid) ON DELETE CASCADE,
    sessionid UUID NOT NULL, sessiontype TEXT NOT NULL, result JSONB NOT NULL,
    createdat TIMESTAMPTZ NOT NULL DEFAULT now(), UNIQUE(playerid,sessionid,sessiontype)
);
CREATE INDEX IF NOT EXISTS ai_coaching_recent_idx ON aicoachingsessions(playerid,createdat DESC);
CREATE TABLE IF NOT EXISTS aicoachingprofiles (
    playerid UUID PRIMARY KEY REFERENCES playerprofiles(userid) ON DELETE CASCADE,
    batchid UUID NOT NULL, result JSONB NOT NULL, updatedat TIMESTAMPTZ NOT NULL DEFAULT now()
);

CREATE TABLE ContentCatalogs (
    Version VARCHAR(64) PRIMARY KEY,
    Data JSONB NOT NULL,
    CreatedAt TIMESTAMPTZ NOT NULL
);
CREATE TABLE ProgressRewardGrants (
    PlayerId UUID NOT NULL REFERENCES PlayerProfiles(UserId) ON DELETE CASCADE,
    RewardKey VARCHAR(100) NOT NULL,
    Details JSONB NOT NULL,
    CreatedAt TIMESTAMPTZ NOT NULL,
    PRIMARY KEY(PlayerId,RewardKey)
);
CREATE TABLE DedicatedOperations (
    OperationId UUID PRIMARY KEY,
    MatchId UUID NOT NULL UNIQUE REFERENCES GameMatches(MatchId),
    LeaseId VARCHAR(64) NOT NULL,
    ActorId UUID NOT NULL,
    Reason VARCHAR(1000) NOT NULL,
    CreatedAt TIMESTAMPTZ NOT NULL,
    AcknowledgedAt TIMESTAMPTZ
);

CREATE TABLE AdminAudits (
    AuditId UUID PRIMARY KEY,
    ActorId UUID NOT NULL,
    TargetId UUID,
    Action VARCHAR(80) NOT NULL,
    Details JSONB NOT NULL,
    CreatedAt TIMESTAMPTZ NOT NULL
);
CREATE INDEX AdminAudits_Target_Time_Idx ON AdminAudits(TargetId,CreatedAt DESC);

COMMIT;

-- Version 1 preserves the existing Unity gameplay tolerances. These are not expert-calibrated AI thresholds.
INSERT INTO TechniqueReferences(ReferenceId,TechniqueId,Version,Data,CreatedAt)
SELECT md5('pickleverse.reference.' || TechniqueName)::uuid,TechniqueId,1,
    '{"contactWindowSeconds":0.17,"earlyBufferSeconds":0.23,"recoveryRadius":0.6,"recoveryTimeoutSeconds":4}'::jsonb,CURRENT_TIMESTAMP
FROM Techniques;
UPDATE Drills d SET Config=d.Config || jsonb_build_object('referenceId',r.ReferenceId::text,'reference',r.Data),
    DraftConfig=d.Config || jsonb_build_object('referenceId',r.ReferenceId::text,'reference',r.Data)
FROM TechniqueReferences r JOIN Techniques t ON t.TechniqueId=r.TechniqueId
WHERE d.Config->>'skill'=t.TechniqueName AND r.Version=1;


BEGIN;

INSERT INTO Users (UserId, Email, IsVerified, PasswordHash, AuthVersion, RoleId, Status, CreatedAt)
SELECT account.UserId, account.Email, TRUE, account.PasswordHash, account.AuthVersion, role.RoleId, 'ACTIVE', account.CreatedAt
FROM (VALUES
    ('6814d19b-b2b7-46d8-ae52-8b240165f4cf'::uuid, 'pickleverse.admin@gmail.com',
     '$2a$11$ljkpNVEOO0BaNB7lO1uIjOa2sVYOGwmaM7XnLN1tZ5XTJtwyi3uGG', 17, 'Admin', TIMESTAMPTZ '2026-12-09 14:17:19.498626+00'),
    ('df482828-e5c5-4753-bd2a-c521729b5fec'::uuid, '1.pickleverse@gnail.com',
     '$2a$11$FgpNLjsSxeuIZv4KP8P2Je/tL8s1gS13WnOVu5xAuYhn7Qc6U.inK', 1, 'Player', TIMESTAMPTZ '2026-12-14 11:49:43.52741+00')
) AS account(UserId, Email, PasswordHash, AuthVersion, RoleName, CreatedAt)
JOIN Roles AS role ON role.RoleName = account.RoleName
ON CONFLICT (UserId) DO NOTHING;

INSERT INTO PlayerProfiles (UserId, PlayerName, DayStreak) VALUES
    ('6814d19b-b2b7-46d8-ae52-8b240165f4cf', 'player6814d19bb2b7', 1),
    ('df482828-e5c5-4753-bd2a-c521729b5fec', 'playerf89f0c1dbe84', 1)
ON CONFLICT (UserId) DO NOTHING;

INSERT INTO AdminProfiles (UserId, FullName, DateOfBirth, Gender, Address, PhoneNumber) VALUES
    ('6814d19b-b2b7-46d8-ae52-8b240165f4cf', 'Nguyễn Văn Thành Đạt', DATE '2000-01-01', 'MALE', 'Việt Nam', '0783512344')
ON CONFLICT (UserId) DO NOTHING;

COMMIT;
