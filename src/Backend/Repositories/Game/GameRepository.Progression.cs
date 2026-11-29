using System.Data;
using Entities.Models;
using Microsoft.EntityFrameworkCore;
using PickleVerse.Progression;

namespace Repositories.Game;

public sealed partial class GameRepository
{
    /// <summary>Read the player's stored command receipt to recognize and replay an earlier request.</summary>
    public Task<GameCommandRecord?> Command(Guid player, string command) => db.GameCommandRecords.AsNoTracking()
        .SingleOrDefaultAsync(c => c.PlayerId == player && c.CommandId == command);
    /// <summary>Track an idempotency receipt for a game command and its result.</summary>
    public void AddCommand(Guid player, string command, string kind, string fingerprint, string result) =>
        db.GameCommandRecords.Add(new GameCommandRecord { PlayerId = player, CommandId = command, Kind = kind, Fingerprint = fingerprint, Result = result });
    /// <summary>Read the recorded claim receipts for periodic bonus commands.</summary>
    public Task<List<string>> BonusCommands(Guid player) => db.GameCommandRecords.Where(c => c.PlayerId == player && c.Kind == "period-bonus")
        .Select(c => c.CommandId).ToListAsync();
    /// <summary>Read the codes of achievements already claimed by the player.</summary>
    public Task<List<string>> AchievementClaims(Guid player) => db.Playerachievements.Where(p => p.Playerid == player && p.Isclaimed)
        .Select(p => p.Achievement.Achievementcode).ToListAsync();
    /// <summary>Upsert achievement progress while retaining the original claim timestamp.</summary>
    public Task SaveAchievement(Guid player, string code, int progress, bool claimed) => db.Database.ExecuteSqlInterpolatedAsync($"""
        INSERT INTO playerachievements(playerid,achievementid,progress,isclaimed,claimedat)
        SELECT {player},achievementid,{progress},{claimed},CASE WHEN {claimed} THEN CURRENT_TIMESTAMP ELSE NULL END
        FROM achievements WHERE achievementcode={code}
        ON CONFLICT(playerid,achievementid) DO UPDATE SET progress=EXCLUDED.progress,isclaimed=EXCLUDED.isclaimed,
            claimedat=COALESCE(playerachievements.claimedat,EXCLUDED.claimedat)
        """);

    /// <summary>Contains a player's progress, claim state, and streak for a particular mission period.</summary>
    public sealed record MissionProgress(string code, string period, int progress, bool claimed, int streak);
    /// <summary>Read the player's mission progress by period.</summary>
    public Task<List<MissionProgress>> MissionPeriods(Guid player) => db.Playermissions.AsNoTracking()
        .Where(p => p.Playerid == player && p.Periodkey != "").OrderBy(p => p.Periodkey)
        .Select(p => new MissionProgress(p.Mission.Code!, p.Periodkey, p.Progress, p.Isclaimed, p.CurrentStreak)).ToListAsync();
    /// <summary>Upsert progress for one mission period while retaining the original claim timestamp.</summary>
    public Task SaveMission(Guid player, string code, string period, int progress, bool claimed, int streak) =>
        db.Database.ExecuteSqlInterpolatedAsync($"""
        INSERT INTO playermissions(playerid,missionid,periodkey,progress,isclaimed,claimedat,currentstreak)
        SELECT {player},missionid,{period},{progress},{claimed},CASE WHEN {claimed} THEN CURRENT_TIMESTAMP ELSE NULL END,{streak}
        FROM missions WHERE code={code}
        ON CONFLICT(playerid,missionid,periodkey) DO UPDATE SET progress=EXCLUDED.progress,isclaimed=EXCLUDED.isclaimed,
            claimedat=COALESCE(playermissions.claimedat,EXCLUDED.claimedat),currentstreak=EXCLUDED.currentstreak
        """);

    /// <summary>Read progression definitions, published drills, and configured paddle offers for the game catalog.</summary>
    public async Task<GameCatalog> Catalog()
    {
        if (db.Database.GetDbConnection().State != ConnectionState.Open)
            await db.Database.OpenConnectionAsync();
        var achievements = await db.Achievements.AsNoTracking().OrderBy(a => a.Achievementid).ToListAsync();
        var missions = await db.Missions.AsNoTracking().Where(m => m.Code != null).OrderBy(m => m.Missionid).Select(m => m.Config).ToListAsync();
        // The game catalog flattens published drills in lesson order, then in drill order.
        var lessons = await db.Lessondrills.AsNoTracking()
            .Where(ld => ld.Lesson.Code != null && ld.Lesson.PublishStatus == ContentPublishStatus.Published && ld.Drill.Code != null && ld.Drill.Config != null)
            .OrderBy(ld => ld.Lesson.SortOrder).ThenBy(ld => ld.Lessonid).ThenBy(ld => ld.SortOrder).ThenBy(ld => ld.Drillid)
            .Select(ld => ld.Drill.Config!).ToListAsync();
        var cosmetics = await db.Cosmetics.AsNoTracking().Where(c => c.Itemcode.StartsWith("paddle.")).OrderBy(c => c.Cosmeticid).Select(c => c.Config).ToListAsync();
        return new GameCatalog {
            definitions = achievements.Select(a => new ProgressDefinition(a.Achievementcode, a.Achievementname, ProgressScope.Achievement,
                Enum.Parse<ProgressMetric>(a.Type), a.Target, GameJson.Read<RewardBundle>(a.Reward)))
                .Concat(missions.Select(GameJson.Read<ProgressDefinition>)).ToList(),
            lessons = lessons.Select(GameJson.Read<TrainingDrill>).ToArray(),
            // An item added in the CMS has no game configuration (and no model in any build) yet; clients released so
            // far fail to load the profile when they receive it.
            cosmetics = cosmetics.Select(GameJson.Read<CosmeticOffer>).Where(c => !string.IsNullOrEmpty(c.id)).ToArray()
        };
    }
    /// <summary>Resolve the public code for a numeric mission or achievement identifier.</summary>
    public Task<string?> DefinitionCode(int id, bool achievement) => achievement
        ? db.Achievements.Where(a => a.Achievementid == id).Select(a => a.Achievementcode).SingleOrDefaultAsync()
        : db.Missions.Where(m => m.Missionid == id).Select(m => m.Code).SingleOrDefaultAsync();
}
