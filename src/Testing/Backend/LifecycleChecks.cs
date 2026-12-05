using System.Net;
using Entities.DTOs;
using Entities.Exceptions;
using Entities.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using PickleVerse.Progression;
using Repositories.Context;
using Services.Configuration;
using Services.Implementations;

/// <summary>State transitions of the lifecycles in Report 3 §4.4 that the other groups do not assert: the e-mail code,
/// the training attempt, the player report and the sanction appeal. Each check names the transition it covers.</summary>
static class LifecycleChecks
{
    public static async Task Run(DbContextOptions<PickleVerseContext> options, Action<bool, string> check)
    {
        var clock = new TestClock();
        var config = TestSettings.Configuration();
        var settings = new ServerSettings(config);
        var mail = new CapturedMail();
        var fixture = new FunctionalFixture(options);
        static string NewId() => Guid.NewGuid().ToString("N");

        async Task<T> Auth<T>(Func<AuthService, Task<T>> action)
        {
            using var db = new PickleVerseContext(options); using var unit = new UnitOfWork(db);
            return await action(new AuthService(unit, new ProfileService(unit, NullLogger<ProfileService>.Instance, settings, clock), config, mail, clock, settings));
        }
        async Task<T> Moderation<T>(Func<ModerationService, Task<T>> action)
        {
            using var db = new PickleVerseContext(options); using var unit = new UnitOfWork(db);
            return await action(new ModerationService(unit, clock));
        }
        async Task Reject(Func<Task> action, HttpStatusCode expected, string name)
        {
            bool rejected = false;
            try { await action(); } catch (AppException error) { rejected = error.StatusCode == expected; }
            check(rejected, name);
        }

        // ------------------------------------------------------------ SM-02 e-mail code
        async Task<string> Register(string email)
        {
            var result = await Auth(s => s.RegisterAsync(new RegisterRequest { Email = email, Password = "LifecyclePass!23", ConfirmPassword = "LifecyclePass!23", IsMale = true }));
            check(result.Success && mail.Codes.ContainsKey(email), "registration leaves a pending e-mail code: " + email);
            return mail.Codes[email];
        }
        Task<bool> Verify(string email, string code) => Auth(s => s.VerifyEmailAsync(new VerifyEmailRequest { Email = email, Token = code }));
        async Task<bool> Verified(string email)
        {
            using var db = new PickleVerseContext(options);
            return await db.Verificationemails.AnyAsync(v => v.Email == email && v.Isverified);
        }
        string Wrong(string code) => code == "000000" ? "111111" : "000000";

        const string verifiedEmail = "lifecycle-verified@example.invalid";
        string code = await Register(verifiedEmail);
        check(!await Verified(verifiedEmail), "SM-02 a new e-mail code starts Pending (not verified)");
        check(await Verify(verifiedEmail, code) && await Verified(verifiedEmail), "SM-02 Pending → Verified with the correct code (TC-S02-01)");

        const string expiredEmail = "lifecycle-expired@example.invalid";
        string expiredCode = await Register(expiredEmail);
        clock.Now = clock.Now.AddMinutes(11);
        check(!await Verify(expiredEmail, expiredCode) && !await Verified(expiredEmail), "SM-02 Pending → Expired: the code is refused after 10 minutes (TC-S02-02)");

        const string lockedEmail = "lifecycle-locked@example.invalid";
        string lockedCode = await Register(lockedEmail);
        bool allRefused = true;
        for (int i = 0; i < settings.Otp.MaxAttempts; i++) allRefused &= !await Verify(lockedEmail, Wrong(lockedCode));
        check(allRefused && settings.Otp.MaxAttempts == 5, "SM-02 five wrong codes are refused");
        check(!await Verify(lockedEmail, lockedCode) && !await Verified(lockedEmail), "SM-02 Pending → Locked: the correct code is refused after 5 wrong codes (TC-S02-03)");

        // ------------------------------------------------------------ training attempt (TR-01, TR-02, TR-03)
        Guid trainee = await fixture.Player();
        async Task<TrainingSessionRecord> Row(string attempt)
        {
            using var db = new PickleVerseContext(options);
            return await db.TrainingSessionRecords.AsNoTracking().SingleAsync(r => r.PlayerId == trainee && r.AttemptId == Guid.Parse(attempt));
        }
        var started = await fixture.Game(g => g.StartTraining(trainee, new StartTrainingRequest { RequestId = NewId(), LessonCode = "serve" }));
        var first = started.player.training.active;
        var firstRow = await Row(first.id);
        check(first is { lessonId: "serve", completed: false } && firstRow.IsCurrent && !firstRow.Completed,
            "TR-01 (start) → Active: an unlocked published lesson starts one current attempt");

        var progress = GameJson.Read<TrainingAttempt>(GameJson.Write(first));
        progress.trials = 1; progress.contacts = 1; progress.successes = 1; progress.timingTotal = .1; progress.seconds = .5;
        var checkpoint = await fixture.Game(g => g.UpdateTraining(trainee, new TrainingUpdateRequest { RequestId = NewId(), Attempt = progress }, false));
        firstRow = await Row(first.id);
        check(checkpoint.player.training.active is { completed: false, trials: 1 } active && active.id == first.id && firstRow.IsCurrent && !firstRow.Completed,
            "TR-02 Active → Active: a checkpoint after a trial keeps the attempt active with its measurements");

        var restarted = await fixture.Game(g => g.StartTraining(trainee, new StartTrainingRequest { RequestId = NewId(), LessonCode = "drive" }));
        firstRow = await Row(first.id);
        check(restarted.player.training.active.id != first.id && restarted.player.training.active.lessonId == "drive" && !firstRow.IsCurrent && !firstRow.Completed,
            "TR-03 Active → Abandoned: starting another lesson leaves the first attempt unfinished and no longer current");
        var late = GameJson.Read<TrainingAttempt>(GameJson.Write(progress));
        late.trials = 2; late.contacts = 2; late.successes = 2; late.timingTotal = .2; late.seconds = 1;
        await Reject(() => fixture.Game(g => g.UpdateTraining(trainee, new TrainingUpdateRequest { RequestId = NewId(), Attempt = late }, false)),
            HttpStatusCode.Conflict, "TR-03 an abandoned attempt cannot be continued (409)");

        // ------------------------------------------------------------ player report (TR-13, TR-15, TR-17)
        Guid reporter = await fixture.Player(), reported = await fixture.Player(), stranger = await fixture.Player(), actor = await fixture.Player("Admin");
        Guid match = Guid.NewGuid();
        var now = DateTime.UtcNow;
        using (var db = new PickleVerseContext(options))
        {
            db.Gamematches.Add(new Gamematch { Matchid = match, Kind = "Custom", Status = MatchStatus.Finished, Authoritymode = MatchAuthorityMode.Dedicated,
                Createdat = now, Updatedat = now, Endedat = now, Sequence = now.Ticks });
            db.Gamematchplayers.AddRange(
                new Gamematchplayer { Matchid = match, Playerid = reporter, Team = 0, Lastseenat = now, Finalizedat = now, Outcome = "WIN" },
                new Gamematchplayer { Matchid = match, Playerid = reported, Team = 1, Lastseenat = now, Finalizedat = now, Outcome = "LOSE" });
            await db.SaveChangesAsync();
        }
        async Task<bool> Report(Guid by, Guid target, string reason)
        {
            using var db = new PickleVerseContext(options); using var unit = new UnitOfWork(db);
            return await new MatchService(unit).ReportPlayerAsync(by, new ReportPlayerRequest { ReportedPlayerId = target, MatchId = match, Reason = reason });
        }
        async Task<Reportplayerinmatch?> Stored(Guid by, Guid target)
        {
            using var db = new PickleVerseContext(options);
            return await db.Reportplayerinmatches.AsNoTracking().SingleOrDefaultAsync(r => r.Matchid == match && r.Reporterid == by && r.Reportedplayerid == target);
        }
        Task Review(Guid by, Guid target, ReportStatus status, string reason) => Moderation(async s =>
        {
            await s.ReviewReport(actor, new ReviewReportRequest { ReporterId = by, ReportedPlayerId = target, MatchId = match, Status = status, DecisionReason = reason });
            return true;
        });

        check(await Report(reporter, reported, "Ngôn ngữ thiếu tôn trọng trong trận") && (await Stored(reporter, reported))?.Status == ReportStatus.Pending,
            "TR-13 (start) → PENDING: a participant reports another player of an own finished match");
        check(!await Report(stranger, reported, "Tố cáo từ người ngoài trận") && await Stored(stranger, reported) == null,
            "TR-13 a player outside the match cannot open a report");
        await Review(reporter, reported, ReportStatus.Declined, "Không đủ bằng chứng trong replay");
        var declined = await Stored(reporter, reported);
        check(declined is { Status: ReportStatus.Declined } && declined.ReviewerId == actor && declined.DecisionReason == "Không đủ bằng chứng trong replay",
            "TR-15 PENDING → DECLINED: the report is decided directly with a recorded reason and reviewer");

        check(await Report(reported, reporter, "Cố ý kéo dài thời gian giao bóng"), "TR-17 a second report starts PENDING");
        await Review(reported, reporter, ReportStatus.Checking, "Đang xem replay");
        check((await Stored(reported, reporter))?.Status == ReportStatus.Checking, "TR-14 PENDING → CHECKING: the review is started");
        await Review(reported, reporter, ReportStatus.Declined, "Thời gian giao bóng nằm trong giới hạn");
        check((await Stored(reported, reporter)) is { Status: ReportStatus.Declined } checkedReport && checkedReport.ReviewerId == actor,
            "TR-17 CHECKING → DECLINED: the report is declined with a reason (TC-S11-03)");
        await Reject(() => Review(reported, reporter, ReportStatus.Accepted, "Đổi kết luận"), HttpStatusCode.Conflict,
            "TR-17 a declined report is final (409)");

        // ------------------------------------------------------------ dedicated lease expiry (SM-09)
        // This process has its own Redis key prefix, so the pool holds only this worker and this match.
        var leases = new DedicatedLeaseRepository(TestRedis.Connection, TestRedis.Settings);
        string worker = NewId(), leaseMatch = NewId();
        await leases.Poll(worker, 30);
        // Redis cjson writes an empty list as an object, so the roster carries its two seats as in a real match.
        var roster = new PickleVerse.Multiplayer.MatchRoster { matchId = leaseMatch, region = "asia" };
        roster.members.Add(new() { id = NewId(), team = 0, name = "LeaseA", elo = 400 });
        roster.members.Add(new() { id = NewId(), team = 1, name = "LeaseB", elo = 400 });
        var job = new DedicatedAllocation { MatchId = leaseMatch, LeaseId = NewId(), Session = "ds-lifecycle-" + leaseMatch, Region = "asia",
            Roster = roster, Protocol = settings.Dedicated.Protocol };
        var reserved = await leases.Reserve(job, 4, 30);
        check(reserved?.State == DedicatedAllocationStatus.Reserved && reserved.WorkerId == worker, "SM-09 an idle worker is reserved for the match");
        await leases.Activate(leaseMatch, 30);
        var assigned = await leases.Poll(worker, 30);
        check(assigned?.State == DedicatedAllocationStatus.Starting && assigned.LeaseId == job.LeaseId, "SM-09 the worker takes the assignment (starting)");
        check(await leases.Renew(job.LeaseId, worker, DedicatedAllocationStatus.Ready, 1) && (await leases.ReadMatch(leaseMatch))?.State == DedicatedAllocationStatus.Ready,
            "SM-09 the worker reports ready with a one-second lease");
        await Task.Delay(2500);
        check(await leases.ReadMatch(leaseMatch) == null && !await leases.Renew(job.LeaseId, worker, null, 30),
            "SM-09 ready → released when heartbeats stop: the expired lease is gone and a late heartbeat cannot revive it (TC-S09-03)");

        // ------------------------------------------------------------ sanction appeal (SM-12)
        var sanction = await Moderation(s => s.Apply(actor, new() { UserId = reported, Restriction = UserStatus.Suspended,
            Reason = "Tạm ngưng để kiểm tra khiếu nại", ExpiresAt = clock.Now.UtcDateTime.AddHours(1) }));
        var appeal = await Moderation(s => s.SubmitAppeal(reported, new AppealRequest { SanctionId = sanction.SanctionId, Statement = "Tôi đề nghị xem lại quyết định tạm ngưng này." }));
        check(appeal.Status == AppealStatus.Pending, "SM-12 a new appeal starts PENDING");
        await Moderation(async s => { await s.ReviewAppeal(actor, appeal.AppealId, new() { Status = AppealStatus.Declined, Reason = "Replay xác nhận vi phạm" }); return true; });
        using (var db = new PickleVerseContext(options))
        {
            var stored = await db.SanctionAppeals.AsNoTracking().SingleAsync(a => a.AppealId == appeal.AppealId);
            var kept = await db.UserSanctions.AsNoTracking().SingleAsync(s => s.SanctionId == sanction.SanctionId);
            var user = await db.Users.AsNoTracking().SingleAsync(u => u.Userid == reported);
            check(stored.Status == AppealStatus.Declined && stored.ReviewerId == actor && kept.RevokedAt == null && user.Status == UserStatus.Suspended,
                "SM-12 PENDING → DECLINED: the appeal is declined and the sanction stays (TC-S12-02)");
        }
    }
}
