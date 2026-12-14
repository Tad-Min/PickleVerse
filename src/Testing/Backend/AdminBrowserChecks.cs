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
