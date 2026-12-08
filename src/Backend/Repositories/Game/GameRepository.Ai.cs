using System.Text.Json;
using Entities.Models;
using Microsoft.EntityFrameworkCore;
using PickleVerse.Progression;

namespace Repositories.Game;

public sealed partial class GameRepository
{
    /// <summary>Contains the mode and end time of a completed session used to validate telemetry.</summary>
    public sealed record CompletedSession(string mode, DateTime ended);
    /// <summary>Find the owner of a completed practice session.</summary>
    public Task<CompletedSession?> CompletedSessionOwner(Guid player, Guid session, string type) => type == "match"
        ? db.Gamematches.Where(m => m.Matchid == session && m.Status == MatchStatus.Finished && m.Gamematchplayers.Any(p => p.Playerid == player && p.Finalizedat != null)
            && db.Playerprofiles.Any(p => p.Userid == player && (p.LearningResetAt == null || m.Endedat > p.LearningResetAt)))
            .Select(m => new CompletedSession(m.Kind, m.Endedat!.Value)).SingleOrDefaultAsync()
        : db.TrainingSessionRecords.Where(s => s.AttemptId == session && s.PlayerId == player && s.Completed
            && db.Playerprofiles.Any(p => p.Userid == player && p.LearningEpoch == s.ProgressEpoch))
            .Select(s => new CompletedSession("training", s.UpdatedAt)).SingleOrDefaultAsync();

    public Task<Guid?> LatestCompletedCoachingMatch(Guid player) => db.Gamematches.AsNoTracking()
        .Where(match => match.Status == MatchStatus.Finished && match.Endedat != null
            && match.Gamematchplayers.Any(seat => seat.Playerid == player && seat.Finalizedat != null)
            && db.Playerprofiles.Any(profile => profile.Userid == player
                && (profile.LearningResetAt == null || match.Endedat > profile.LearningResetAt)))
        .OrderByDescending(match => match.Endedat).ThenByDescending(match => match.Sequence)
        .Select(match => (Guid?)match.Matchid).FirstOrDefaultAsync();
    /// <summary>Find the telemetry session with the requested identity.</summary>
    public Task<AiTelemetrySession?> TelemetrySession(Guid player, Guid session, string type) => db.AiTelemetrySessions.AsNoTracking()
        .SingleOrDefaultAsync(s => s.PlayerId == player && s.SessionId == session && s.SessionType == type);
    /// <summary>Find the telemetry batch associated with the supplied identifying data.</summary>
    public Task<AiTelemetrySession?> TelemetryBatch(Guid batch) => db.AiTelemetrySessions.AsNoTracking().SingleOrDefaultAsync(s => s.BatchId == batch);
    /// <summary>Read the stored coaching analysis for the requested session.</summary>
    public Task<AiCoachingSession?> SessionCoaching(Guid player, Guid session, string type) => db.AiCoachingSessions.AsNoTracking()
        .SingleOrDefaultAsync(s => s.PlayerId == player && s.SessionId == session && s.SessionType == type);
    /// <summary>Contains the player's saved analysis or pending job state for a match.</summary>
    public sealed record MatchAnalysis(Guid PlayerId, string? Result, string? State);
    /// <summary>Read technique analyses indexed for the specified match.</summary>
    public Task<List<MatchAnalysis>> MatchAnalyses(Guid match) =>
        (from session in db.AiTelemetrySessions.AsNoTracking()
         where session.SessionId == match && session.SessionType == "match"
         join job in db.AiAnalysisJobs on session.BatchId equals job.BatchId into jobs
         from job in jobs.DefaultIfEmpty()
         join report in db.AiCoachingSessions on session.BatchId equals report.BatchId into reports
         from report in reports.DefaultIfEmpty()
         select new MatchAnalysis(session.PlayerId, report == null ? null : report.Result, job == null ? null : job.State)).ToListAsync();
    /// <summary>Check whether the player owns the requested coaching session.</summary>
    public Task<bool> OwnsCoachingSession(Guid player, Guid session, string type) => type == "match"
        ? db.Gamematchplayers.AnyAsync(p => p.Playerid == player && p.Matchid == session)
        : db.TrainingSessionRecords.AnyAsync(s => s.PlayerId == player && s.AttemptId == session);
    /// <summary>Read the current analysis job state for the session.</summary>
    public Task<string?> SessionAnalysisState(Guid player, Guid session, string type) =>
        (from telemetry in db.AiTelemetrySessions join job in db.AiAnalysisJobs on telemetry.BatchId equals job.BatchId
         where telemetry.PlayerId == player && telemetry.SessionId == session && telemetry.SessionType == type select job.State).SingleOrDefaultAsync();
    /// <summary>Create the parent record for incoming telemetry parts.</summary>
    public async Task CreateTelemetry(AiTelemetrySession session)
    { db.AiTelemetrySessions.Add(session); await db.SaveChangesAsync(); }
    /// <summary>Read the stored payload fingerprint used to check retried telemetry.</summary>
    public Task<string?> TelemetryFingerprint(Guid batch, int part) => db.AiTelemetryParts.Where(p => p.BatchId == batch && p.PartIndex == part)
        .Select(p => p.Fingerprint).SingleOrDefaultAsync();
    /// <summary>Track the received telemetry part for persistence.</summary>
    public Task AddTelemetryPart(Guid batch, int part, string fingerprint, string shots) => db.Database.ExecuteSqlInterpolatedAsync($"""
        INSERT INTO aitelemetryparts(batchid,partindex,fingerprint,shots) VALUES({batch},{part},{fingerprint},{shots}::jsonb) ON CONFLICT DO NOTHING
        """);
    /// <summary>Count the telemetry parts already stored for the batch.</summary>
    public Task<int> TelemetryPartCount(Guid batch) => db.AiTelemetryParts.CountAsync(p => p.BatchId == batch);
    /// <summary>Read the shot telemetry from stored parts.</summary>
    public Task<List<string>> TelemetryShots(Guid batch) => db.AiTelemetryParts.Where(p => p.BatchId == batch).OrderBy(p => p.PartIndex).Select(p => p.Shots).ToListAsync();
    /// <summary>Create a pending analysis job for eligible telemetry.</summary>
    public Task QueueAnalysis(Guid batch) => db.Database.ExecuteSqlInterpolatedAsync($"INSERT INTO aianalysisjobs(batchid) VALUES({batch}) ON CONFLICT DO NOTHING");

    public Task<string?> PracticeTierProfile(Guid player, DateTime cutoff) => db.AiCoachingProfiles.AsNoTracking()
        .Where(profile => profile.PlayerId == player && profile.UpdatedAt >= cutoff)
        .Select(profile => profile.Result).SingleOrDefaultAsync();
    /// <summary>Read shot evidence captured during introductory practice.</summary>
    public Task<List<string>> OnboardingShots(Guid player, string mode, DateTime cutoff)
    {
        if (mode != "training") return Task.FromResult(new List<string>());
        var first = (from session in db.AiTelemetrySessions
                     join attempt in db.TrainingSessionRecords on session.SessionId equals attempt.AttemptId
                     where session.PlayerId == player && session.SessionType == "training" && attempt.Completed
                         && attempt.PlayerId == player && db.Playerprofiles.Any(p => p.Userid == player && p.LearningEpoch == attempt.ProgressEpoch)
                         && !EF.Functions.JsonContains(session.Metadata, "{\"partial\":true}")
                         && db.AiAnalysisJobs.Any(j => j.BatchId == session.BatchId)
                     orderby session.CreatedAt, session.BatchId
                     select session.BatchId).Take(3);
        return (from part in db.AiTelemetryParts
                join session in db.AiTelemetrySessions on part.BatchId equals session.BatchId
                where first.Contains(part.BatchId) && session.CreatedAt >= cutoff
                orderby session.CreatedAt, session.BatchId, part.PartIndex
                select part.Shots).ToListAsync();
    }
    /// <summary>Read the player's previous coaching analyses for use as context.</summary>
    public async Task<List<List<TechniqueMetric>>> CoachingHistory(Guid player, DateTime cutoff) =>
        (await db.AiCoachingSessions.Where(s => s.PlayerId == player && s.CreatedAt >= cutoff).OrderByDescending(s => s.CreatedAt)
            .Take(9).Select(s => s.Result).ToListAsync()).Select(s => GameJson.Read<CoachingAnalysis>(s).metrics).ToList();

    /// <summary>Remove telemetry records that are eligible for retention cleanup.</summary>
    public async Task CleanupTelemetry(DateTime cutoff)
    {
        var expired = db.AiTelemetrySessions.Where(s => s.CreatedAt < cutoff).Select(s => s.BatchId);
        await db.AiTelemetryParts.Where(p => expired.Contains(p.BatchId)).ExecuteDeleteAsync();
        await db.AiAnalysisJobs.Where(j => expired.Contains(j.BatchId)).ExecuteUpdateAsync(s => s.SetProperty(j => j.Request, (string?)null)
            .SetProperty(j => j.State, j => j.State == "completed" ? j.State : "failed")
            .SetProperty(j => j.LastError, j => j.State == "completed" ? j.LastError : "Telemetry retention expired"));
        var sessions = await db.AiCoachingSessions.Where(s => s.CreatedAt < cutoff).ToListAsync();
        foreach (var session in sessions)
        { var analysis = GameJson.Read<CoachingAnalysis>(session.Result); analysis.findings = []; session.Result = HybridJson.Write(analysis); }
        var profiles = await db.AiCoachingProfiles.Where(s => s.UpdatedAt < cutoff).ToListAsync();
        foreach (var profile in profiles)
        { var analysis = GameJson.Read<CoachingAnalysis>(profile.Result); analysis.findings = []; profile.Result = HybridJson.Write(analysis); }
        await db.SaveChangesAsync();
    }
    /// <summary>Contains a claimed analysis job ID, its saved HTTP payload, and its attempt count.</summary>
    public sealed record AnalysisLease(Guid id, string? request, int attempts, string sessionType);
    /// <summary>Claim an eligible analysis job for a worker to process.</summary>
    public async Task<AnalysisLease?> ClaimAnalysis(Guid token)
    {
        var now = DateTime.UtcNow;
        await db.AiAnalysisJobs.Where(j => j.State == "processing" && j.Attempts >= 10 && j.LeaseUntil < now)
            .ExecuteUpdateAsync(s => s.SetProperty(j => j.State, "failed").SetProperty(j => j.LastError, "Lease expired after final attempt")
                .SetProperty(j => j.LeaseToken, (Guid?)null).SetProperty(j => j.LeaseUntil, (DateTime?)null));
        // Sau 60 giây, worker khác có thể nhận lại job còn dang dở. SKIP LOCKED bỏ qua dòng đang bị khóa.
        return await new PostgresCommands(db).One("""
            UPDATE aianalysisjobs SET state='processing',attempts=attempts+1,leasetoken=@token,
                leaseuntil=now()+interval '60 seconds',updatedat=now()
            WHERE batchid=(SELECT batchid FROM aianalysisjobs
                WHERE attempts<10 AND ((state='pending' AND availableat<=now()) OR (state='processing' AND leaseuntil<now()))
                ORDER BY availableat FOR UPDATE SKIP LOCKED LIMIT 1)
            RETURNING batchid,request::text,attempts,
                (SELECT sessiontype FROM aitelemetrysessions WHERE batchid=aianalysisjobs.batchid)
            """, r => new AnalysisLease(r.GetGuid(0), r.IsDBNull(1) ? null : r.GetString(1), r.GetInt32(2), r.GetString(3)), PostgresCommands.P("token", token));
    }
    /// <summary>Persist the AI request so retries can reuse the same payload.</summary>
    public Task SaveAnalysisRequest(Guid batch, Guid token, string request, string ruleVersion) =>
        db.AiAnalysisJobs.Where(j => j.BatchId == batch && j.LeaseToken == token)
            .ExecuteUpdateAsync(s => s.SetProperty(j => j.Request, request).SetProperty(j => j.RuleVersion, ruleVersion));
    /// <summary>Reschedule or terminate an analysis job after a failed attempt.</summary>
    public Task RetryAnalysis(Guid batch, Guid token, int attempts, string diagnostic)
    {
        var available = DateTime.UtcNow.AddSeconds(Math.Min(300, 1 << attempts));
        return db.AiAnalysisJobs.Where(j => j.BatchId == batch && j.LeaseToken == token).ExecuteUpdateAsync(s =>
            s.SetProperty(j => j.State, attempts >= 10 ? "failed" : "pending").SetProperty(j => j.LastError, diagnostic)
                .SetProperty(j => j.AvailableAt, available).SetProperty(j => j.LeaseUntil, (DateTime?)null)
                .SetProperty(j => j.LeaseToken, (Guid?)null).SetProperty(j => j.UpdatedAt, DateTime.UtcNow));
    }
    /// <summary>Persist the completed analysis and update the associated job and coaching records.</summary>
    public async Task<bool> CompleteAnalysis(Guid batch, Guid token, CoachingAnalysis result, CancellationToken cancellationToken)
    {
        await using var tx = await BeginTransactionAsync(cancellationToken: cancellationToken);
        var session = await db.AiTelemetrySessions.AsNoTracking().SingleAsync(s => s.BatchId == batch, cancellationToken);
        await Lock("ai-profile:" + session.PlayerId);
        var job = await db.AiAnalysisJobs.FromSqlInterpolated($"SELECT * FROM aianalysisjobs WHERE batchid={batch} FOR UPDATE").SingleOrDefaultAsync(cancellationToken);
        // Nếu job đã được nhận lại bằng token mới, phản hồi của worker cũ không được ghi vào hồ sơ.
        if (job == null || job.LeaseToken != token) return false;
        var resetAt = await db.Playerprofiles.Where(p => p.Userid == session.PlayerId).Select(p => p.LearningResetAt).SingleAsync(cancellationToken);
        if (resetAt.HasValue && session.CreatedAt <= resetAt.Value)
        {
            job.State = "failed"; job.LeaseToken = null; job.LeaseUntil = null; job.LastError = "Progress reset"; job.UpdatedAt = DateTime.UtcNow;
            await db.SaveChangesAsync(cancellationToken); await tx.CommitAsync(cancellationToken); return false;
        }
        int inserted = await db.Database.ExecuteSqlInterpolatedAsync($"""
            INSERT INTO aicoachingsessions(batchid,playerid,sessionid,sessiontype,result,createdat)
            VALUES({batch},{session.PlayerId},{session.SessionId},{session.SessionType},{GameJson.Write(result)}::jsonb,{session.CreatedAt}) ON CONFLICT DO NOTHING
            """, cancellationToken);
        if (inserted == 1)
        {
            var techniques = await db.Techniques.AsNoTracking().ToDictionaryAsync(t => t.Techniquename, t => t.Techniqueid, cancellationToken);
            int? lesson = session.SessionType == "training" ? await db.TrainingSessionRecords.Where(t => t.AttemptId == session.SessionId)
                .Select(t => (int?)t.LessonId).SingleOrDefaultAsync(cancellationToken) : null;
            foreach (var finding in result.findings)
                if (techniques.TryGetValue(finding.technique, out int technique))
                    db.Playertechniqueserrors.Add(new Playertechniqueserror { Playerid = session.PlayerId, Techniqueid = technique,
                        Matchid = session.SessionType == "match" ? session.SessionId : null, Lessonid = lesson, Errortype = finding.code, Coachingtip = finding.tip });
        }
        var tier = result.tier;
        if (tier is { status: "insufficient_data", modelVersion: not null })
        {
            var previous = await db.AiCoachingProfiles.Where(p => p.PlayerId == session.PlayerId).Select(p => p.Result).SingleOrDefaultAsync(cancellationToken);
            var accepted = previous == null ? null : GameJson.Read<CoachingAnalysis>(previous).tier;
            if (accepted is { status: "ready", confidence: >= .65, opportunities: >= 20 } && accepted.modelVersion == tier.modelVersion)
                tier = accepted;
        }
        // Keep the compact profile for practice difficulty calibration.
        var compact = new CoachingAnalysis { sessionId = result.sessionId, ruleVersion = result.ruleVersion, metrics = result.metrics,
            recommendations = result.recommendations, tier = tier, findings = result.findings.DistinctBy(f => (f.technique, f.code)).Take(20).ToList() };
        await db.Database.ExecuteSqlInterpolatedAsync($"""
            INSERT INTO aicoachingprofiles(playerid,batchid,result,updatedat) VALUES({session.PlayerId},{batch},{HybridJson.Write(compact)}::jsonb,{session.CreatedAt})
            ON CONFLICT(playerid) DO UPDATE SET batchid=EXCLUDED.batchid,result=EXCLUDED.result,updatedat=EXCLUDED.updatedat
            WHERE aicoachingprofiles.updatedat<=EXCLUDED.updatedat
            """, cancellationToken);
        job.State = "completed"; job.LeaseUntil = null; job.LeaseToken = null; job.LastError = null; job.UpdatedAt = DateTime.UtcNow;
        await db.SaveChangesAsync(cancellationToken);
        await tx.CommitAsync(cancellationToken);
        return true;
    }
}
