using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using API.Configuration;
using Entities.Models;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using PickleVerse.Multiplayer;
using Repositories.Context;
using Services;
using StackExchange.Redis;

/// <summary>API exception and permission tests of the committed features F01–F18 (Report 5 v2.0).
/// Every request goes over HTTP through the request pipeline of the Web API as composed in API/Program.cs:
/// JWT authentication with the active-session check, role authorization, model validation, the central exception
/// handler and the response envelope. Each check name starts with the test case ID it implements.</summary>
static class FeatureHttpChecks
{
    const string ServiceKey = "feature-http-check-key-not-used-by-any-real-server-1234567";

    public static async Task Run(DbContextOptions<PickleVerseContext> options, string connection, Action<bool, string> check,
        string? adminBrowserRoot = null)
    {
        var fixture = new FunctionalFixture(options);
        Guid player = await fixture.Player(), outsider = await fixture.Player(), other = await fixture.Player(), admin = await fixture.Player("Admin");
        Guid match = Guid.NewGuid();
        var now = DateTime.UtcNow;
        var clock = new TestClock { Now = now };
        using (var db = new PickleVerseContext(options))
        {
            db.Gamematches.Add(new Gamematch { Matchid = match, Kind = "Custom", Status = MatchStatus.Finished, Authoritymode = MatchAuthorityMode.Dedicated,
                Createdat = now, Updatedat = now, Endedat = now, Sequence = now.Ticks });
            db.Gamematchplayers.AddRange(
                new Gamematchplayer { Matchid = match, Playerid = player, Team = 0, Lastseenat = now, Finalizedat = now, Outcome = "WIN" },
                new Gamematchplayer { Matchid = match, Playerid = other, Team = 1, Lastseenat = now, Finalizedat = now, Outcome = "LOSE" });
            await db.SaveChangesAsync();
        }

        var builder = WebApplication.CreateBuilder();
        builder.Logging.ClearProviders();
        builder.WebHost.UseUrls("http://127.0.0.1:0");
        builder.Configuration.AddConfiguration(TestSettings.Configuration());
        builder.Configuration.AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["ConnectionStrings:DefaultConnection"] = connection,
            ["Redis:ConnectionString"] = TestRedis.Settings.ConnectionString,
            ["Redis:KeyPrefix"] = TestRedis.Prefix,
            // The checks never reach object storage; the API only requires the keys to be configured.
            ["Storage:AccessKey"] = "feature-http-check", ["Storage:SecretKey"] = "feature-http-check",
            ["DedicatedServer:Enabled"] = "true", ["DedicatedServer:ServiceKey"] = ServiceKey,
        });
        var configuration = builder.Configuration;
        builder.Services.AddSingleton(TestRedis.Settings);
        builder.Services.AddSingleton<IConnectionMultiplexer>(TestRedis.Connection);
        builder.Services.AddPickleVerseServices(configuration);
        builder.Services.Replace(ServiceDescriptor.Singleton<TimeProvider>(clock));
        builder.Services.AddSingleton<ISocialEvents, API.Hubs.SocialEvents>();
        builder.Services.AddSignalR();
        builder.Services.RemoveAll<IHostedService>();
        builder.Services.Replace(ServiceDescriptor.Singleton<IStorageService>(TestReplayStorage.Shared));
        builder.Services.Replace(ServiceDescriptor.Scoped<IEmailSender>(_ => new CapturedMail()));
        ApiHosting.RegisterHttpServices(builder.Services);
        // The entry assembly here is IntegrationChecks, so MVC would not discover the controllers of the API on its own.
        builder.Services.AddControllers().AddApplicationPart(typeof(ApiHosting).Assembly);
        ApiHosting.RegisterSecurity(builder.Services, configuration, configuration["Jwt:Key"]!);
        ApiHosting.RegisterApiResponses(builder.Services);
        await using var app = builder.Build();
        ApiHosting.ConfigureRequestPipeline(app);
        app.MapControllers();
        await app.StartAsync();
        try
        {
            if (adminBrowserRoot != null)
            {
                await AdminBrowserChecks.Run(adminBrowserRoot, app.Urls.Single(), options, admin, player, await fixture.Player("Admin"), check);
                return;
            }

            using var http = new HttpClient { BaseAddress = new Uri(app.Urls.Single()) };
            async Task<string> Login(Guid id)
            {
                using var response = await http.PostAsJsonAsync("api/Auth/login", new { Email = id.ToString("N") + "@example.invalid", Password = "TestPass!234" });
                string body = await response.Content.ReadAsStringAsync();
                using var json = JsonDocument.Parse(body);
                if (json.RootElement.TryGetProperty("data", out var data) && data.ValueKind == JsonValueKind.Object
                    && data.TryGetProperty("accessToken", out var token) && token.GetString() is { Length: > 0 } value)
                    return value;
                // No token was issued, so the body holds only the error envelope.
                throw new InvalidOperationException($"Test sign-in failed: HTTP {(int)response.StatusCode} {body[..Math.Min(400, body.Length)]}");
            }
            async Task<HttpStatusCode> Send(HttpMethod method, string url, object? body = null, string? token = null)
            {
                using var request = new HttpRequestMessage(method, url);
                if (body != null) request.Content = JsonContent.Create(body);
                if (token != null) request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
                using var response = await http.SendAsync(request);
                return response.StatusCode;
            }
            async Task Expect(HttpStatusCode expected, string name, HttpMethod method, string url, object? body = null, string? token = null)
            {
                var actual = await Send(method, url, body, token);
                check(actual == expected, $"{name} → HTTP {(int)expected}" + (actual == expected ? "" : $" (got {(int)actual})"));
            }
            var post = HttpMethod.Post; var get = HttpMethod.Get;
            string playerToken = await Login(player), outsiderToken = await Login(outsider), adminToken = await Login(admin);
            string shortId = "short";
            var fifty = Enumerable.Range(0, 51).Select(_ => new { id = Guid.NewGuid().ToString("N") }).ToArray();

            // F01 Account and onboarding
            await Expect(HttpStatusCode.BadRequest, "API-F01a registration with a confirmation that differs from the password is rejected",
                post, "api/Auth/register", new { Email = "feature-http@example.invalid", Password = "FeaturePass!23", ConfirmPassword = "FeaturePass!24", IsMale = true });
            await Expect(HttpStatusCode.BadRequest, "API-F01b an e-mail code that is not six digits is rejected",
                post, "api/Auth/verify-email", new { Email = "feature-http@example.invalid", Token = "12ab" });
            // F02 Rules and controls (tutorial)
            await Expect(HttpStatusCode.BadRequest, "API-F02a a tutorial update with a malformed request ID is rejected",
                post, "api/Game/tutorial", new { RequestId = shortId }, playerToken);
            await Expect(HttpStatusCode.Unauthorized, "API-F02b the tutorial update needs a signed-in player",
                post, "api/Game/tutorial", new { RequestId = Guid.NewGuid().ToString("N") });
            // F03 Guided drills
            await Expect(HttpStatusCode.BadRequest, "API-F03a starting a lesson that does not exist is rejected",
                post, "api/Game/training/start", new { RequestId = Guid.NewGuid().ToString("N"), LessonCode = "no-such-lesson" }, playerToken);
            await Expect(HttpStatusCode.Unauthorized, "API-F03b starting a lesson needs a signed-in player",
                post, "api/Game/training/start", new { RequestId = Guid.NewGuid().ToString("N"), LessonCode = "serve" });
            // F04 Levels and items
            await Expect(HttpStatusCode.BadRequest, "API-F04a a purchase with a malformed request ID is rejected",
                post, "api/Game/purchase", new { RequestId = shortId, Code = "paddle.thot" }, playerToken);
            await Expect(HttpStatusCode.Forbidden, "API-F04b a player cannot create a shop item in the CMS",
                post, "api/Admin/cms/cosmetics", new { }, playerToken);
            // F05 Adaptive bot
            await Expect(HttpStatusCode.BadRequest, "API-F05a a bot match start with a malformed request ID is rejected",
                post, "api/Game/match/bot/start", new { RequestId = shortId }, playerToken);
            await Expect(HttpStatusCode.Unauthorized, "API-F05b a bot match start needs a signed-in player",
                post, "api/Game/match/bot/start", new { RequestId = Guid.NewGuid().ToString("N") });
            // F06 Coaching and tier
            await Expect(HttpStatusCode.Unauthorized, "API-F06a uploading telemetry needs a signed-in player",
                post, "api/AiCoaching/telemetry", new { });
            await Expect(HttpStatusCode.Unauthorized, "API-F06b reading the coaching summary needs a signed-in player",
                get, "api/AiCoaching/summary?sessionId=" + Guid.NewGuid().ToString("N"));
            // F07 Quick match
            await Expect(HttpStatusCode.Unauthorized, "API-F07a a ranked search needs a signed-in player",
                post, "api/Game/ranked/search", new { });
            await Expect(HttpStatusCode.Unauthorized, "API-F07b cancelling a ranked search needs a signed-in player",
                post, "api/Game/ranked/cancel", new { });
            // F08 Private rooms
            await Expect(HttpStatusCode.Forbidden, "API-F08a a player without membership cannot open a private room code",
                get, "api/Game/lobby/rooms/ABCDEF", null, playerToken);
            await Expect(HttpStatusCode.Unauthorized, "API-F08b sending a room invitation needs a signed-in player",
                post, "api/Game/lobby/invitations", new { });
            // F09 Dedicated play
            await Expect(HttpStatusCode.BadRequest, "API-F09a a dedicated-server ticket for a malformed match ID is rejected",
                post, "api/Game/dedicated/ticket", new { MatchId = "not-a-match-id" }, playerToken);
            await Expect(HttpStatusCode.Unauthorized, "API-F09b the worker API refuses a request without the service key",
                post, "api/Server/poll", new { });
            // F10 Result and Elo
            await Expect(HttpStatusCode.Unauthorized, "API-F10a reporting an online result needs a signed-in player",
                post, "api/Game/match/online/report", new { });
            await Expect(HttpStatusCode.Unauthorized, "API-F10b finishing a match needs a signed-in player",
                post, "api/Matches/finish", new { });
            // F11 Progress and replay (TC-F11-03)
            await Expect(HttpStatusCode.NotFound, "API-F11a a player outside a finished match cannot read its replay",
                get, "api/Game/replays/" + match, null, outsiderToken);
            await Expect(HttpStatusCode.Unauthorized, "API-F11b the match history needs a signed-in player",
                get, "api/Matches/my-history");
            // F12 Friends and ranks
            await Expect(HttpStatusCode.Unauthorized, "API-F12a the friend list needs a signed-in player",
                get, "api/Friends");
            await Expect(HttpStatusCode.Unauthorized, "API-F12b blocking a player needs a signed-in player",
                post, "api/Friends/block/" + other);
            // F13 Daily and streak rewards
            await Expect(HttpStatusCode.Unauthorized, "API-F13a the mission list needs a signed-in player",
                get, "api/Missions");
            await Expect(HttpStatusCode.Unauthorized, "API-F13b claiming a mission reward needs a signed-in player",
                post, "api/Missions/1/claim");
            // F14 Offline practice
            await Expect(HttpStatusCode.BadRequest, "API-F14a an offline sync batch without attempts is rejected",
                post, "api/Game/training/sync", new { Attempts = Array.Empty<object>() }, playerToken);
            await Expect(HttpStatusCode.BadRequest, "API-F14b an offline sync batch of 51 attempts is rejected (limit 50)",
                post, "api/Game/training/sync", new { Attempts = fifty }, playerToken);
            // F15 Admin and accounts (TC-F15-02)
            await Expect(HttpStatusCode.Forbidden, "API-F15a a player token cannot read the admin user list",
                get, "api/Admin/users", null, playerToken);
            await Expect(HttpStatusCode.BadRequest, "API-F15b an unban without a reason of at least 3 characters is rejected",
                post, $"api/Admin/users/{player}/unban", new { Reason = "x" }, adminToken);
            Guid rankedBotId = Guid.Parse(RankedBotAccounts.Ids[1]);
            async Task<JsonElement> ReadRankedPlayer()
            {
                using var request = new HttpRequestMessage(get, "api/Admin/users?search=rank-bot-2@players.pickleverse.invalid");
                request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", adminToken);
                using var response = await http.SendAsync(request);
                response.EnsureSuccessStatusCode();
                using var json = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
                return json.RootElement.GetProperty("data").EnumerateArray().Single().Clone();
            }
            var rankedPlayer = await ReadRankedPlayer();
            check(rankedPlayer.GetProperty("userId").GetGuid() == rankedBotId && rankedPlayer.GetProperty("roleName").GetString() == "Player"
                && !rankedPlayer.GetProperty("emailVerified").GetBoolean(), "API-F15c the seeded Ranked account is listed as an unverified Player");
            string verifyRankedAccount = $"api/Admin/users/{rankedBotId}/verify-email";
            await Expect(HttpStatusCode.Forbidden, "API-F15d a player cannot manually verify another account",
                post, verifyRankedAccount, null, playerToken);
            await Expect(HttpStatusCode.OK, "API-F15e an administrator can manually verify a seeded account without an OTP",
                post, verifyRankedAccount, null, adminToken);
            check((await ReadRankedPlayer()).GetProperty("emailVerified").GetBoolean(),
                "API-F15f admin user list reflects the saved verification status");
            // F16 Lesson publishing
            await Expect(HttpStatusCode.Forbidden, "API-F16a a player cannot publish a lesson",
                post, "api/Admin/cms/lessons/1/publish", new { ExpectedVersion = 1 }, playerToken);
            await Expect(HttpStatusCode.BadRequest, "API-F16b a lesson without a code and a name is rejected",
                post, "api/Admin/cms/lessons", new { Code = "", Name = "" }, adminToken);
            // F17 Match care and reports
            await Expect(HttpStatusCode.BadRequest, "API-F17a a report reason shorter than 3 characters is rejected",
                post, "api/Matches/report", new { ReportedPlayerId = other, MatchId = match, Reason = "ab" }, playerToken);
            await Expect(HttpStatusCode.Forbidden, "API-F17b a player cannot read the report queue of the admin web",
                get, "api/Admin/reports", null, playerToken);
            // F18 Admin charts
            await Expect(HttpStatusCode.Forbidden, "API-F18a a player cannot read the analytics summary",
                get, "api/Admin/analytics/summary", null, playerToken);
            await Expect(HttpStatusCode.Unauthorized, "API-F18b the error heatmap needs a signed-in administrator",
                get, "api/Admin/analytics/error-heatmap");

            await new LifecycleHttpChecks(options, http, clock, ServiceKey, Login, check).Run(player, playerToken, outsider, outsiderToken);
        }
        finally
        {
            await app.StopAsync();
        }
    }
}
