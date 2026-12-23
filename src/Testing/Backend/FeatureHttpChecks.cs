using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using API.Configuration;
using Entities.DTOs;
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
using Repositories.Data;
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
            var authJson = new JsonSerializerOptions(JsonSerializerDefaults.Web) { Converters = { new Entities.Enums.GameplayEnumConverter() } };
            async Task<AuthResponse> LoginSession(Guid id, string? client = null)
            {
                using var response = await http.PostAsJsonAsync("api/Auth/login", new { Email = id.ToString("N") + "@example.invalid", Password = "TestPass!234", Client = client });
                string body = await response.Content.ReadAsStringAsync();
                using var json = JsonDocument.Parse(body);
                if (json.RootElement.TryGetProperty("data", out var data) && data.ValueKind == JsonValueKind.Object
                    && data.TryGetProperty("accessToken", out var token) && token.GetString() is { Length: > 0 })
                {
                    if (client == LoginRequest.GameClient)
                        check(data.GetProperty("profile").GetProperty("userId").GetGuid() == id && !data.TryGetProperty("adminProfile", out _),
                            "game login returns only the player's profile");
                    if (client == LoginRequest.AdminWebClient)
                        check(data.GetProperty("profile").ValueKind == JsonValueKind.Null && data.GetProperty("adminProfile").ValueKind == JsonValueKind.Object,
                            "web login returns only the admin profile, including for an admin who has not saved one");
                    return data.Deserialize<AuthResponse>(authJson)!;
                }
                // No token was issued, so the body holds only the error envelope.
                throw new InvalidOperationException($"Test sign-in failed: HTTP {(int)response.StatusCode} {body[..Math.Min(400, body.Length)]}");
            }
            async Task<string> Login(Guid id, string? client = null) => (await LoginSession(id, client)).AccessToken!;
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
            string playerToken = await Login(player, LoginRequest.GameClient), outsiderToken = await Login(outsider), adminToken = await Login(admin, LoginRequest.AdminWebClient);
            const string adminProfileUrl = "api/Admin/profile/me";
            var put = HttpMethod.Put;
            var secondAdmin = await fixture.Player("Admin");
            using (var db = new PickleVerseContext(options))
                await db.Playerprofiles.Where(profile => profile.Userid == secondAdmin).ExecuteDeleteAsync();
            string secondAdminToken = await Login(secondAdmin, LoginRequest.AdminWebClient);

            var adminGameLogin = new { Email = secondAdmin.ToString("N") + "@example.invalid", Password = "TestPass!234", Client = LoginRequest.GameClient };
            await Expect(HttpStatusCode.Unauthorized, "incorrect credentials do not disclose that the account belongs to an admin",
                post, "api/Auth/login", adminGameLogin with { Password = "WrongPassword23" });
            await Expect(HttpStatusCode.Forbidden, "Admin Web login rejects a player before issuing a session",
                post, "api/Auth/login", adminGameLogin with { Email = player.ToString("N") + "@example.invalid", Client = LoginRequest.AdminWebClient });
            await Expect(HttpStatusCode.OK, "a rejected Admin Web login does not invalidate the active game session",
                get, "api/Auth/session", token: playerToken);

            async Task<AdminProfileResponse> ReadAdminProfile(string token)
            {
                using var request = new HttpRequestMessage(get, adminProfileUrl);
                request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
                using var response = await http.SendAsync(request);
                response.EnsureSuccessStatusCode();
                using var json = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
                return json.RootElement.GetProperty("data").Deserialize<AdminProfileResponse>(new JsonSerializerOptions(JsonSerializerDefaults.Web))!;
            }

            var details = new { FullName = "  Nguyễn Văn An  ", DateOfBirth = "1995-09-18", Gender = "OTHER",
                Address = "  Hà Nội  ", PhoneNumber = "  0912345678  ", UserId = secondAdmin };
            await Expect(HttpStatusCode.Unauthorized, "admin profile requires authentication", get, adminProfileUrl);
            await Expect(HttpStatusCode.Forbidden, "players cannot view an admin profile", get, adminProfileUrl, token: playerToken);
            await Expect(HttpStatusCode.Forbidden, "players cannot save an admin profile", put, adminProfileUrl, details, playerToken);
            check(await ReadAdminProfile(adminToken) == new AdminProfileResponse("", null, null, null, null),
                "an existing admin starts with an empty admin profile even with historical player data");
            await Expect(HttpStatusCode.OK, "admin can save their profile", put, adminProfileUrl, details, adminToken);
            check(await ReadAdminProfile(adminToken) == new AdminProfileResponse("Nguyễn Văn An", new DateOnly(1995, 9, 18), "OTHER", "Hà Nội", "0912345678"),
                "admin profile round-trips the five fields, including a phone number starting with zero");
            await Expect(HttpStatusCode.BadRequest, "a phone number containing letters is rejected", put, adminProfileUrl,
                new { FullName = "Nguyễn Văn An", PhoneNumber = "0912345678sss" }, adminToken);
            await Expect(HttpStatusCode.BadRequest, "a phone number containing punctuation is rejected", put, adminProfileUrl,
                new { FullName = "Nguyễn Văn An", PhoneNumber = "091-234-5678" }, adminToken);
            check(await ReadAdminProfile(adminToken) == new AdminProfileResponse("Nguyễn Văn An", new DateOnly(1995, 9, 18), "OTHER", "Hà Nội", "0912345678"),
                "rejecting invalid phone numbers preserves the saved profile");
            check(await ReadAdminProfile(secondAdminToken) == new AdminProfileResponse("", null, null, null, null),
                "admin access works without a player profile and is unaffected by another admin editing their own profile");
            await Expect(HttpStatusCode.NotFound, "Admin Web login does not create a gameplay profile",
                get, "api/Profiles/me", token: secondAdminToken);
            var adminPlaying = await LoginSession(secondAdmin, LoginRequest.GameClient);
            check(adminPlaying.Profile is { Elo: 100, Level: 1 }, "the admin's first game login creates a standard player profile");
            await Expect(HttpStatusCode.OK, "the admin can load their player profile while playing",
                get, "api/Profiles/me", token: adminPlaying.AccessToken);
            await Expect(HttpStatusCode.OK, "the admin can load the game state needed to enter the lobby",
                get, "api/Game/state", token: adminPlaying.AccessToken);
            await Expect(HttpStatusCode.OK, "the admin can update their in-game display name",
                put, "api/Profiles/me", new { PlayerName = "Court Player" }, adminPlaying.AccessToken);
            await Expect(HttpStatusCode.Forbidden, "the game session cannot access the admin profile",
                get, adminProfileUrl, token: adminPlaying.AccessToken);
            using (var refreshed = await http.PostAsJsonAsync("api/Auth/refresh-token", new { adminPlaying.RefreshToken }))
            using (var response = JsonDocument.Parse(await refreshed.Content.ReadAsStringAsync()))
            {
                check(refreshed.IsSuccessStatusCode, "an admin's game token can be refreshed");
                var session = response.RootElement.GetProperty("data").Deserialize<AuthResponse>(authJson)!;
                check(session.Profile?.PlayerName == "Court Player" && session.AdminProfile == null, "refresh reloads the gameplay profile");
                await Expect(HttpStatusCode.Forbidden, "refresh preserves the game's player permissions",
                    get, adminProfileUrl, token: session.AccessToken);
            }
            var returningAdmin = await LoginSession(secondAdmin, LoginRequest.GameClient);
            check(returningAdmin.Profile?.PlayerName == "Court Player", "a returning admin reuses their existing gameplay profile");
            check(await ReadAdminProfile(await Login(secondAdmin, LoginRequest.AdminWebClient)) == new AdminProfileResponse("", null, null, null, null),
                "the gameplay name does not overwrite the admin profile");
            await Expect(HttpStatusCode.BadRequest, "invalid gender is rejected", put, adminProfileUrl, new { details.FullName, Gender = "INVALID" }, adminToken);
            await Expect(HttpStatusCode.BadRequest, "a future date of birth is rejected", put, adminProfileUrl, new { details.FullName, DateOfBirth = "9999-12-31" }, adminToken);
            await Expect(HttpStatusCode.BadRequest, "a blank full name is rejected", put, adminProfileUrl, new { FullName = " " }, adminToken);
            await Expect(HttpStatusCode.OK, "admin can clear optional fields", put, adminProfileUrl, new { FullName = "Nguyễn An" }, adminToken);
            check(await ReadAdminProfile(adminToken) == new AdminProfileResponse("Nguyễn An", null, null, null, null),
                "updating a profile keeps the full name and clears optional fields");
            using (var db = new PickleVerseContext(options))
            {
                check(await db.Playerprofiles.AnyAsync(profile => profile.Userid == admin), "saving an admin profile preserves historical player data");
                check(await db.Playerprofiles.CountAsync(profile => profile.Userid == secondAdmin) == 1
                    && await new Repositories.Game.GameRepository(db).ActiveVerified(secondAdmin)
                    && await db.Users.AnyAsync(user => user.Userid == secondAdmin && user.Role.Rolename == "Admin"),
                    "an admin can participate in game social features with one player profile and retains the Admin account role");
            }

            string shortId = "short";
            var fifty = Enumerable.Range(0, 51).Select(_ => new { id = Guid.NewGuid().ToString("N") }).ToArray();

            // F01 Account and onboarding
            await Expect(HttpStatusCode.BadRequest, "login rejects a password containing trailing whitespace",
                post, "api/Auth/login", new { Email = admin.ToString("N") + "@example.invalid", Password = "TestPass!234 " });
            await Expect(HttpStatusCode.BadRequest, "registration rejects an all-digit password",
                post, "api/Auth/register", new { Email = "feature-http@example.invalid", Password = "123456", ConfirmPassword = "123456" });
            using (var reset = await http.PostAsJsonAsync("api/Auth/reset-password", new
            {
                Email = "feature-http@example.invalid", Token = "123456",
                Password = "Game123日本語", ConfirmPassword = "Game123日本語",
            }))
            using (var error = JsonDocument.Parse(await reset.Content.ReadAsStringAsync()))
                check(reset.StatusCode == HttpStatusCode.BadRequest
                    && error.RootElement.GetProperty("code").GetString() == "validation_failed"
                    && error.RootElement.GetProperty("message").GetString() == PasswordPolicy.Message,
                    "password reset rejects Japanese characters and returns the password requirements");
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
            Dictionary<string, int> categoryIds;
            http.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", playerToken);
            using (var catalog = JsonDocument.Parse(await http.GetStringAsync("api/Matches/report-categories")))
            {
                check(catalog.RootElement.GetProperty("data").EnumerateArray().Select(category => category.GetProperty("code").GetString())
                    .SequenceEqual(["afk", "team-sabotage", "cheating", "rank-manipulation", "inappropriate-name", "other"]),
                    "report catalog returns every category in display order");
                categoryIds = catalog.RootElement.GetProperty("data").EnumerateArray()
                    .ToDictionary(category => category.GetProperty("code").GetString()!, category => category.GetProperty("id").GetInt32());
                check(categoryIds.Values.All(id => id > 0) && categoryIds.Values.Distinct().Count() == 6,
                    "report catalog contains distinct numeric IDs");
            }
            http.DefaultRequestHeaders.Authorization = null;
            int afk = categoryIds["afk"], cheating = categoryIds["cheating"];
            object Report(params int[] ids) => new { ReportedPlayerId = other, MatchId = match, Reason = "Bằng chứng fixture", CategoryIds = ids };
            await Expect(HttpStatusCode.BadRequest, "report rejects an empty category list", post, "api/Matches/report", Report(), playerToken);
            await Expect(HttpStatusCode.BadRequest, "report rejects an unknown category", post, "api/Matches/report", Report(int.MaxValue), playerToken);
            await Expect(HttpStatusCode.OK, "report accepts multiple category IDs", post, "api/Matches/report", Report(cheating, afk), playerToken);
            await Expect(HttpStatusCode.OK, "report retry ignores category order", post, "api/Matches/report", Report(afk, cheating), playerToken);
            await Expect(HttpStatusCode.Conflict, "report retry cannot replace the selected categories", post, "api/Matches/report", Report(categoryIds["other"]), playerToken);

            int revisedAfk;
            const string updatedName = "Không tham gia trận";
            using (var db = new PickleVerseContext(options))
            {
                var sql = new PostgresCommands(db);
                revisedAfk = await sql.One("SELECT revise_report_category(@id, @name, 'Mô tả mới', 1)",
                    reader => reader.GetInt32(0), PostgresCommands.P("id", afk), PostgresCommands.P("name", updatedName));
                var versions = await db.Set<ReportCategory>().Where(category => category.Code == "afk").OrderBy(category => category.Id).ToListAsync();
                check(revisedAfk > afk && versions.Count == 2 && versions[0].IsDelete && versions[0].Name == "Rời trận/AFK"
                    && !versions[1].IsDelete && versions[1].Name == updatedName, "editing a category archives the old version and creates a new ID");
                async Task<bool> RejectCategoryMutation(string command)
                {
                    try { await sql.Run(command, PostgresCommands.P("id", afk)); return false; }
                    catch (Npgsql.PostgresException error) when (error.SqlState == "P0001") { return true; }
                }
                check(await RejectCategoryMutation("UPDATE reportcategories SET name = 'Overwrite' WHERE id = @id")
                    && await RejectCategoryMutation("DELETE FROM reportcategories WHERE id = @id"),
                    "the database prevents overwriting or deleting a historical category version");
                await sql.Run("UPDATE reportcategories SET isdelete = TRUE WHERE id = @id",
                    PostgresCommands.P("id", categoryIds["other"]));
            }
            http.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", playerToken);
            using (var updated = JsonDocument.Parse(await http.GetStringAsync("api/Matches/report-categories")))
            {
                var activeAfk = updated.RootElement.GetProperty("data").EnumerateArray()
                    .Single(category => category.GetProperty("code").GetString() == "afk");
                check(activeAfk.GetProperty("id").GetInt32() == revisedAfk && activeAfk.GetProperty("name").GetString() == updatedName,
                    "the player catalog only returns the active category version");
                check(!updated.RootElement.GetProperty("data").EnumerateArray().Any(category => category.GetProperty("code").GetString() == "other"),
                    "soft-deleting a category removes it from the player catalog");
            }
            http.DefaultRequestHeaders.Authorization = null;
            await Expect(HttpStatusCode.OK, "an exact retry still resolves to the archived category ID", post, "api/Matches/report", Report(afk, cheating), playerToken);
            await Expect(HttpStatusCode.Conflict, "an existing report cannot switch to the revised category ID", post, "api/Matches/report", Report(revisedAfk, cheating), playerToken);
            string otherToken = await Login(other);
            await Expect(HttpStatusCode.BadRequest, "a new report cannot select an archived category ID", post, "api/Matches/report",
                new { ReportedPlayerId = player, MatchId = match, Reason = "Đơn thử với loại đã lưu trữ", CategoryIds = new[] { afk } }, otherToken);
            await Expect(HttpStatusCode.OK, "legacy report accepts a missing category list", post, "api/Matches/report",
                new { ReportedPlayerId = player, MatchId = match, Reason = "Đơn từ client cũ" }, otherToken);
            await Expect(HttpStatusCode.OK, "legacy code retries still match the archived original category", post, "api/Matches/report",
                new { ReportedPlayerId = other, MatchId = match, Reason = "Bằng chứng fixture", CategoryCodes = new[] { "afk", "cheating" } }, playerToken);
            http.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", adminToken);
            using (var reports = JsonDocument.Parse(await http.GetStringAsync("api/Admin/reports")))
            {
                var rows = reports.RootElement.GetProperty("data").EnumerateArray()
                    .Where(row => row.GetProperty("matchId").GetGuid() == match).ToDictionary(row => row.GetProperty("reporterId").GetGuid());
                var reportCategories = rows[player].GetProperty("categories").EnumerateArray().ToArray();
                check(rows.Count == 2 && reportCategories.Select(category => category.GetProperty("name").GetString()).SequenceEqual(["Rời trận/AFK", "Gian lận"])
                    && reportCategories.Select(category => category.GetProperty("id").GetInt32()).SequenceEqual([afk, cheating])
                    && rows[other].GetProperty("categories").GetArrayLength() == 0,
                    "admin queue retains the original category version and includes legacy reports");
            }
            http.DefaultRequestHeaders.Authorization = null;
            // F18 Admin charts
            await Expect(HttpStatusCode.Forbidden, "API-F18a a player cannot read the analytics summary",
                get, "api/Admin/analytics/summary", null, playerToken);
            await Expect(HttpStatusCode.Unauthorized, "API-F18b the error heatmap needs a signed-in administrator",
                get, "api/Admin/analytics/error-heatmap");

            await new LifecycleHttpChecks(options, http, clock, ServiceKey, id => Login(id), check).Run(player, playerToken, outsider, outsiderToken);
        }
        finally
        {
            await app.StopAsync();
        }
    }
}
