using System.Diagnostics;
using Entities.DTOs;
using Entities.Models;
using Microsoft.EntityFrameworkCore;
using PickleVerse.Progression;
using Repositories.Context;

static class AdminBrowserChecks
{
    public static async Task Run(string root, string apiUrl, DbContextOptions<PickleVerseContext> options,
        Guid admin, Guid player, Guid secondAdmin, Action<bool, string> check)
    {
        var fixture = new FunctionalFixture(options);
        var historyPlayer = await fixture.Player();
        var pagingPlayer = await fixture.Player();
        var historyReplayMatch = Guid.NewGuid();
        using (var db = new PickleVerseContext(options))
        {
            db.Set<AdminProfile>().Add(new AdminProfile { UserId = admin, FullName = "Quản trị viên thử nghiệm" });
            var adminPlayer = await db.Playerprofiles.SingleAsync(p => p.Userid == admin);
            adminPlayer.Playername = "Court Captain";
            adminPlayer.Elo = 1350;
            adminPlayer.Timeplayedseconds = 720;
            await db.Playerprofiles.Where(p => p.Userid == secondAdmin).ExecuteDeleteAsync();
            var profile = await db.Playerprofiles.SingleAsync(p => p.Userid == player);
            profile.Level = 7;
            profile.Exp = 412;
            profile.RankWinStreak = 3;
            var now = DateTime.UtcNow;
            var historyProfile = await db.Playerprofiles.SingleAsync(p => p.Userid == historyPlayer);
            historyProfile.Playername = "Người chơi lịch sử";
            (await db.Users.SingleAsync(u => u.Userid == historyPlayer)).Status = UserStatus.Banned;
            db.Gamematches.Add(new Gamematch { Matchid = historyReplayMatch, Kind = "Custom", Status = MatchStatus.Finished,
                Createdat = now.AddMinutes(-10), Updatedat = now, Endedat = now, Sequence = now.Ticks });
            db.Gamematchplayers.AddRange(
                new Gamematchplayer { Matchid = historyReplayMatch, Playerid = historyPlayer, Team = 0, Lastseenat = now, Finalizedat = now, Outcome = "LOSE" },
                new Gamematchplayer { Matchid = historyReplayMatch, Playerid = player, Team = 1, Lastseenat = now, Finalizedat = now, Outcome = "WIN" });
            await db.SaveChangesAsync();
            var active = new UserSanction { SanctionId = Guid.NewGuid(), UserId = historyPlayer, ActorId = admin,
                Restriction = UserStatus.Banned, Reason = "Vi phạm fixture", CreatedAt = now,
                ReportMatchId = historyReplayMatch, ReporterId = player };
            var expired = new UserSanction { SanctionId = Guid.NewGuid(), UserId = historyPlayer, ActorId = secondAdmin,
                Restriction = UserStatus.Suspended, Reason = "Hết hạn fixture", CreatedAt = now.AddDays(-2), ExpiresAt = now.AddDays(-1) };
            var revoked = new UserSanction { SanctionId = Guid.NewGuid(), UserId = secondAdmin, ActorId = admin,
                Restriction = UserStatus.Banned, Reason = "Thu hồi fixture", CreatedAt = now.AddDays(-3), RevokedAt = now.AddDays(-2),
                RevokedBy = admin, RevocationReason = "Xác minh lại fixture" };
            var pagingSanctions = Enumerable.Range(1, 10).Select(index => new UserSanction
            {
                SanctionId = Guid.NewGuid(), UserId = pagingPlayer, ActorId = admin, Restriction = UserStatus.Banned,
                Reason = $"Quyết định phân trang {index:D2}", CreatedAt = now.AddDays(-10).AddMinutes(-index),
                RevokedAt = now.AddDays(-9), RevokedBy = admin, RevocationReason = "Đã thu hồi phân trang",
            }).ToArray();
            db.UserSanctions.AddRange(active, expired, revoked);
            db.UserSanctions.AddRange(pagingSanctions);
            db.SanctionAppeals.AddRange(
                new SanctionAppeal { AppealId = Guid.NewGuid(), UserId = active.UserId, SanctionId = active.SanctionId,
                    Statement = "Yêu cầu kiểm tra replay fixture", CreatedAt = now, UpdatedAt = now },
                new SanctionAppeal { AppealId = Guid.NewGuid(), UserId = expired.UserId, SanctionId = expired.SanctionId,
                    Statement = "Đề nghị xem lại đình chỉ fixture", Status = AppealStatus.Declined,
                    CreatedAt = now.AddDays(-2).AddHours(1), UpdatedAt = now.AddDays(-1), ReviewerId = secondAdmin,
                    DecisionReason = "Đã xác minh vi phạm" },
                new SanctionAppeal { AppealId = Guid.NewGuid(), UserId = revoked.UserId, SanctionId = revoked.SanctionId,
                    Statement = "Đề nghị thu hồi fixture", Status = AppealStatus.Accepted,
                    CreatedAt = now.AddDays(-3).AddHours(1), UpdatedAt = now.AddDays(-2), ReviewerId = admin,
                    DecisionReason = "Xác minh lại fixture" });
            db.SanctionAppeals.AddRange(pagingSanctions.Select((sanction, index) => new SanctionAppeal
            {
                AppealId = Guid.NewGuid(), UserId = sanction.UserId, SanctionId = sanction.SanctionId,
                Statement = $"Khiếu nại phân trang {index + 1:D2}", Status = AppealStatus.Accepted,
                CreatedAt = sanction.CreatedAt.AddMinutes(1), UpdatedAt = now.AddDays(-9), ReviewerId = admin,
                DecisionReason = "Đã xem xét phân trang",
            }));
            db.MembershipOrders.Add(new MembershipOrder
            {
                OrderCode = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds(),
                PlayerId = player, PaymentLinkId = player.ToString("N"), CheckoutUrl = "https://example.invalid/fixture",
                AmountVnd = 1, Status = MembershipOrder.Paid, CreatedAt = now, PaidAt = now, ExpiresAt = now.AddHours(1),
            });
            await db.SaveChangesAsync();
        }

        var start = new ProcessStartInfo("node")
        {
            WorkingDirectory = Path.Combine(root, "src", "Frontend"),
            UseShellExecute = false,
        };
        start.ArgumentList.Add(Path.Combine(root, "src", "Testing", "Frontend", "admin-browser-check.mjs"));
        start.ArgumentList.Add(apiUrl);
        start.ArgumentList.Add(admin.ToString("N") + "@example.invalid");
        start.ArgumentList.Add(player.ToString("N") + "@example.invalid");
        start.ArgumentList.Add(secondAdmin.ToString("N") + "@example.invalid");
        start.ArgumentList.Add(historyReplayMatch.ToString());
        using var process = Process.Start(start) ?? throw new InvalidOperationException("Could not start the admin browser checks.");
        using var timeout = new CancellationTokenSource(TimeSpan.FromMinutes(3));
        try
        {
            await process.WaitForExitAsync(timeout.Token);
        }
        catch (OperationCanceledException)
        {
            if (!process.HasExited)
                process.Kill(entireProcessTree: true);
            await process.WaitForExitAsync();
            throw new TimeoutException("The admin browser checks exceeded three minutes.");
        }
        if (process.ExitCode != 0)
            throw new InvalidOperationException($"The admin browser checks exited with code {process.ExitCode}.");

        using var result = new PickleVerseContext(options);
        var audit = await result.AdminAudits.SingleOrDefaultAsync(a =>
            a.ActorId == admin && a.TargetId == player && a.Action == "progress-reset");
        var saved = await result.Playerprofiles.SingleAsync(p => p.Userid == player);
        check(audit != null && GameJson.Read<ProgressResetReceipt>(audit.Details).Groups.SequenceEqual([ProgressResetGroup.Ranking])
            && saved.Elo == EloPolicy.Minimum && saved.RankWinStreak == 0 && saved.Level == 7 && saved.Exp == 412,
            "TC-F15-03: the confirmed reset is audited once and preserves progress outside the selected ranking group");
    }
}
