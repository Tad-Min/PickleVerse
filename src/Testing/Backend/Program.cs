using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging.Abstractions;
using Npgsql;
using Repositories.Context;
using Repositories.UnitOfWork;
using Entities.DTOs;
using Services.Implementations;
using Services.Interfaces;
using Services.Security;
using Entities.Exceptions;

if (args.Contains("--cleanup-acceptance-bucket"))
{
    await AcceptanceCleanup.RemoveBucket();
    return;
}

// Uses an isolated temporary database on the dev PostgreSQL server. No real email is sent.
if (args.Contains("--check-client-security"))
{
    ClientSecurityChecks.Run();
    return;
}
if (args.Contains("--check-api-contract"))
{
    await ApiContractChecks.Run();
    return;
}
var connection = Environment.GetEnvironmentVariable("PKV_TEST_POSTGRES")
    ?? throw new InvalidOperationException("Set PKV_TEST_POSTGRES to a dev PostgreSQL connection string.");
var root = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "../../../../../../"));
if (args.Length == 3 && args[0] == "--provision-photon-fixtures")
{
    await UnityFixture.ProvisionPhotonAsync(connection, root, args[1], int.Parse(args[2]));
    return;
}
if (args.Contains("--provision-local-coaching-pilot"))
{
    await UnityFixture.ProvisionCoachingPilotAsync(connection, root);
    return;
}
if (args.Contains("--check-docker-smtp"))
{
    await UnityFixture.CheckDockerSmtpAsync(connection, root);
    return;
}
if (args.Contains("--check-admin-authorization"))
{
    await UnityFixture.CheckAdminAuthorizationAsync(connection, root);
    return;
}
var photonFixtureArg = args.FirstOrDefault(a => a.StartsWith("--photon-fixture", StringComparison.Ordinal));
if (args.Contains("--unity-fixture") || args.Contains("--cleanup-unity-fixture") || photonFixtureArg != null)
{
    string suffix = photonFixtureArg?["--photon-fixture".Length..] ?? "";
    if (suffix != "" && suffix != "-2" && suffix != "-3" && suffix != "-4")
        throw new InvalidOperationException("Invalid fixture suffix.");
    await UnityFixture.RunAsync(connection, root, args.Contains("--cleanup-unity-fixture"), photonFixtureArg != null, suffix);
    return;
}
var database = "pkv_auth_checks_" + Guid.NewGuid().ToString("N");
var adminBuilder = new NpgsqlConnectionStringBuilder(connection) { Database = "postgres", Pooling = false };
await using var admin = new NpgsqlConnection(adminBuilder.ConnectionString);
await admin.OpenAsync();
await using (var create = new NpgsqlCommand($"CREATE DATABASE \"{database}\"", admin))
    await create.ExecuteNonQueryAsync();
var testBuilder = new NpgsqlConnectionStringBuilder(connection) { Database = database, Pooling = true, MaxPoolSize = 40 };
var options = new DbContextOptionsBuilder<PickleVerseContext>().UseNpgsql(testBuilder.ConnectionString).Options;
var mail = new CapturedMail();
var time = new TestClock();
var config = TestSettings.Configuration();
int checks = 0;
void Check(bool passed, string name)
{
    if (!passed)
    {
        // A workflow annotation shows the failed check on the run page and in the public check-run API.
        if (Environment.GetEnvironmentVariable("GITHUB_ACTIONS") == "true")
            Console.WriteLine("::error title=IntegrationChecks::FAILED: " + name);
        throw new Exception("FAILED: " + name);
    }
    checks++;
    Console.WriteLine("PASS: " + name);
}
async Task Annotated(string group, Func<Task> run)
{
    try { await run(); }
    catch (Exception error) when (!error.Message.StartsWith("FAILED: ", StringComparison.Ordinal) && Environment.GetEnvironmentVariable("GITHUB_ACTIONS") == "true")
    {
        Console.WriteLine($"::error title=IntegrationChecks {group}::{error.GetType().Name}: {error.Message.ReplaceLineEndings(" ")}");
        throw;
    }
}
async Task<T> Call<T>(Func<AuthService, Task<T>> action)
{
    using var context = new PickleVerseContext(options);
    using var uow = new UnitOfWork(context);
    return await action(new AuthService(uow, new ProfileService(uow, NullLogger<ProfileService>.Instance, new(config), time), config, mail, time, new Services.Configuration.ServerSettings(config)));
}
var generatedNames = new HashSet<string>(StringComparer.Ordinal);
async Task<string> Register(string email, string label, bool isMale = true)
{
    var result = await Call(s => s.RegisterAsync(new RegisterRequest { Email = email, Password = "IntegrationPass!23", ConfirmPassword = "IntegrationPass!23", IsMale = isMale }));
    Check(result.Success && result.AccessToken == null, "register requires verification: " + label);
    using var context = new PickleVerseContext(options);
    var profile = await context.Playerprofiles.Include(p => p.User).SingleAsync(p => p.User.Email == email);
    Check(System.Text.RegularExpressions.Regex.IsMatch(profile.Playername, "^player[0-9a-f]{12}$") && generatedNames.Add(profile.Playername), "server generates a distinct default player name: " + label);
    Check(profile.Ismale == isMale, "registration preserves selected gender: " + label);
    return profile.Playername;
}
Task<bool> Verify(string email, string code) => Call(s => s.VerifyEmailAsync(new VerifyEmailRequest { Email = email, Token = code }));
Task<AuthResponse> Login(string email) => Call(s => s.LoginAsync(new LoginRequest { Email = email, Password = "IntegrationPass!23" }));
Task<AuthResponse> Refresh(string token) => Call(s => s.RefreshTokenAsync(new RefreshTokenRequest { RefreshToken = token }));
Task<ResendOtpResponse> Resend(string email) => Call(s => s.ResendOtpAsync(new ResendOtpRequest { Email = email }));
try
{
    await using (var setup = new NpgsqlConnection(testBuilder.ConnectionString))
    {
        await setup.OpenAsync();
        if (args.Contains("--check-expert-review"))
        {
            await using var demo = new NpgsqlCommand("SET pickleverse.seed_coaching_demo = 'on'", setup);
            await demo.ExecuteNonQueryAsync();
        }
        await using var command = new NpgsqlCommand(await File.ReadAllTextAsync(Path.Combine(root, "src", "Database.sql")), setup);
        await command.ExecuteNonQueryAsync();
    }
    if (args.Contains("--check-expert-review"))
    {
        await ExpertReviewChecks.Run(options, Check);
        Console.WriteLine($"SUCCESS: {checks} expert review and dataset contract checks; disposable database removed.");
        return;
    }
    if (args.Contains("--check-analytics"))
    {
        await AnalyticsChecks.Run(options, Check);
        Console.WriteLine($"SUCCESS: {checks} analytics/queue/daily-activity checks; disposable database removed.");
        return;
    }
    if (args.Contains("--check-feature-http"))
    {
        await Annotated("feature-http", () => FeatureHttpChecks.Run(options, testBuilder.ConnectionString, Check));
        Console.WriteLine($"SUCCESS: {checks} feature API exception and permission checks over HTTP; disposable database removed.");
        return;
    }
    if (args.Contains("--check-lifecycles"))
    {
        await Annotated("lifecycles", () => LifecycleChecks.Run(options, Check));
        Console.WriteLine($"SUCCESS: {checks} lifecycle transition checks; disposable database removed.");
        return;
    }
    if (args.Contains("--check-moderation"))
    {
        await ModerationChecks.Run(options, Check);
        await ReplayLaunchChecks.Run(options, Check);
        Console.WriteLine($"SUCCESS: {checks} moderation/auth/appeal checks; disposable database removed.");
        return;
    }
    if (args.Contains("--check-replay-launch"))
    {
        await ReplayLaunchChecks.Run(options, Check);
        Console.WriteLine($"SUCCESS: {checks} Admin replay launch checks; disposable database and Redis keys removed.");
        return;
    }
    if (args.Contains("--check-membership"))
    {
        await MembershipChecks.Run(options, Check);
        Console.WriteLine($"SUCCESS: {checks} membership, PayOS and mode permission checks; disposable database and Redis keys removed.");
        return;
    }
    if (args.Contains("--check-single-session"))
    {
        await SingleSessionChecks.Run(options, Check);
        Console.WriteLine($"SUCCESS: {checks} single-session checks; disposable database removed.");
        return;
    }
    if (args.Contains("--check-progress-reset"))
    {
        await ProgressResetChecks.Run(options, Check);
        Console.WriteLine($"SUCCESS: {checks} admin-reset checks; disposable database removed.");
        return;
    }
    if (args.Contains("--check-training-sync"))
    {
        await TrainingSyncChecks.Run(options, Check);
        Console.WriteLine($"SUCCESS: {checks} offline-sync/onboarding checks; disposable database removed.");
        return;
    }
    if (args.Contains("--check-content"))
    {
        await ContentChecks.Run(options, Check);
        await ShopItemChecks.Run(options, Check);
        Console.WriteLine($"SUCCESS: {checks} CMS/version/reward/shop checks; disposable database removed.");
        return;
    }
    if (args.Contains("--check-status-enums"))
    {
        await StatusEnumChecks.Run(options, Check);
        Console.WriteLine($"SUCCESS: {checks} enum SQL/JSON checks; disposable database removed.");
        return;
    }
    if (args.Contains("--check-schema"))
    {
        await SchemaMappingChecks.Run(options, Check);
        Console.WriteLine($"SUCCESS: {checks} EF/schema mapping checks; disposable database removed.");
        return;
    }
    if (args.Contains("--check-password-recovery"))
    {
        await PasswordRecoveryChecks.Run(options, Check);
        Console.WriteLine($"SUCCESS: {checks} password recovery checks; disposable database removed.");
        return;
    }
    if (args.Contains("--check-dedicated"))
    {
        await DedicatedChecks.Run(options, Check);
        Console.WriteLine($"SUCCESS: {checks} dedicated backend/lease checks; disposable database removed.");
        return;
    }
    if (args.Contains("--check-ranked-doubles"))
    {
        await RankedDoublesChecks.Run(options, time, Check);
        Console.WriteLine($"SUCCESS: {checks} ranked doubles checks; disposable database removed.");
        return;
    }
    if (args.Contains("--check-social-content"))
    {
        await SocialContentChecks.Run(options, Check);
        Console.WriteLine($"Passed {checks} social content checks.");
        return;
    }
    if (args.Contains("--check-normalized-participants"))
    {
        await NormalizedParticipantChecks.Run(options,time,Check);
        Console.WriteLine($"SUCCESS: {checks} normalized participant checks; disposable database and Redis keys removed.");
        return;
    }
    if (args.Contains("--check-match-columns"))
    {
        await RelationalMatchColumnChecks.Run(options,time,Check);
        Console.WriteLine($"SUCCESS: {checks} relational match column checks; disposable database and Redis keys removed.");
        return;
    }
    if (args.Contains("--check-unified-matches"))
    {
        await UnifiedMatchChecks.Run(options,time,Check);
        Console.WriteLine($"SUCCESS: {checks} unified match and composite FK checks; disposable database removed.");
        return;
    }
    if (args.Contains("--check-activity-redis"))
    {
        await ActivityRedisChecks.Run(options, time, Check);
        Console.WriteLine($"SUCCESS: {checks} Redis app activity checks; disposable SQL database and isolated Redis keys removed.");
        return;
    }
    if (args.Contains("--check-match-score"))
    {
        await MatchScoreChecks.Run(options,time,Check);
        Console.WriteLine($"SUCCESS: {checks} MatchScore checks; disposable database removed.");
        return;
    }
    if (args.Contains("--check-relational-progress"))
    {
        await RelationalProgressChecks.Run(options, time, Check);
        Console.WriteLine($"SUCCESS: {checks} relational progress checks; disposable database removed.");
        return;
    }
    if (args.Contains("--check-shared-replays-s3"))
    {
        await SharedReplayS3Checks.Run(options, Check);
        Console.WriteLine($"SUCCESS: {checks} shared replay HTTP/S3 checks; disposable database and test objects removed.");
        return;
    }
    if (args.Contains("--check-shared-replays"))
    {
        await SharedReplayChecks.Run(options, time, Check);
        Console.WriteLine($"SUCCESS: {checks} shared replay checks; disposable database removed.");
        return;
    }
    if (args.Contains("--check-hybrid-http"))
    {
        await HybridHttpChecks.Run(options, Check);
        Console.WriteLine($"SUCCESS: {checks} Hybrid HTTP/load checks; disposable database removed.");
        return;
    }
    if (args.Contains("--check-hybrid"))
    {
        await HybridChecks.Run(options, time, Check);
        Console.WriteLine($"SUCCESS: {checks} hybrid checks; disposable database removed.");
        return;
    }
    if (args.Contains("--check-catalog-text"))
    {
        int scriptIndex = Array.IndexOf(args, "--check-catalog-text") + 1;
        if (scriptIndex >= args.Length)
            throw new ArgumentException("Pass the generated UTF-8 repair SQL path after --check-catalog-text.");
        await CatalogTextChecks.Run(options, args[scriptIndex], Check);
        Console.WriteLine($"SUCCESS: {checks} catalog text checks; disposable PostgreSQL database removed.");
        return;
    }
    if (args.Contains("--check-room-invitations"))
    {
        await RoomInvitationChecks.Run(options, time, Check);
        Console.WriteLine($"SUCCESS: {checks} room invitation checks; disposable PostgreSQL database and isolated Redis keys removed.");
        return;
    }
    if (args.Contains("--check-redis"))
    {
        await RedisChecks.Run(options, time, Check);
        Console.WriteLine($"SUCCESS: {checks} Redis checks; disposable SQL database and Redis keys removed.");
        return;
    }
    if (args.Contains("--check-configuration"))
    {
        await ConfigurationChecks.Run(options, time, Check);
        Console.WriteLine($"SUCCESS: {checks} configuration checks; disposable PostgreSQL database removed.");
        return;
    }
    if (args.Contains("--check-online-game") || args.Contains("--check-online-multiplayer") || args.Contains("--check-online-social") || args.Contains("--check-app-ranked"))
    {
        await using var fixture = new NpgsqlConnection(testBuilder.ConnectionString);
        await fixture.OpenAsync();
        await using var command = new NpgsqlCommand("""
            WITH inserted AS (INSERT INTO users(email,passwordhash,roleid)
                SELECT 'race-check@example.invalid','test-account-cannot-login',roleid FROM roles WHERE rolename='Player' RETURNING userid)
            INSERT INTO playerprofiles(userid,playername) SELECT userid,'GameCheck' FROM inserted;
            """, fixture);
        await command.ExecuteNonQueryAsync();
        if (args.Contains("--check-app-ranked"))
        {
            await using var testContext = new PickleVerseContext(options);
            var id = await testContext.Users.Where(u => u.Email == "race-check@example.invalid").Select(u => u.Userid).SingleAsync();
            await ActivityRankedChecks.Run(options, time, Check, id);
        }
        else if (args.Contains("--check-online-social"))
            await SocialChecks.Run(options, Check);
        else if (args.Contains("--check-online-multiplayer"))
        {
            await using var testContext = new PickleVerseContext(options);
            var id = await testContext.Users.Where(u => u.Email == "race-check@example.invalid").Select(u => u.Userid).SingleAsync();
            await OnlineMatchChecks.Run(options, time, Check, id);
            await SocialChecks.Run(options, Check);
        }
        else await GameChecks.RunAsync(options, time, Check, root);
        Console.WriteLine($"SUCCESS: {checks} online game checks; disposable PostgreSQL database removed.");
        return;
    }
    bool ValidRegistration(RegisterRequest request) => System.ComponentModel.DataAnnotations.Validator.TryValidateObject(
        request, new System.ComponentModel.DataAnnotations.ValidationContext(request), new List<System.ComponentModel.DataAnnotations.ValidationResult>(), validateAllProperties: true);
    Check(ValidRegistration(new RegisterRequest { Email = "validation@example.invalid", Password = "IntegrationPass!23", ConfirmPassword = "IntegrationPass!23", IsMale = false }), "registration accepts the four-field contract without a player name");
    Check(!ValidRegistration(new RegisterRequest { Email = "validation@example.invalid", Password = "IntegrationPass!23", ConfirmPassword = "DifferentPass!23" }), "registration validation rejects mismatched confirmation");
    Check(!ValidRegistration(new RegisterRequest { Email = "validation@example.invalid", Password = "IntegrationPass!23" }), "registration validation requires confirmation");
    var invalidRegistration = await Call(s => s.RegisterAsync(new RegisterRequest { Email = "invalid@example.invalid", Password = "IntegrationPass!23", ConfirmPassword = "DifferentPass!23" }));
    Check(!invalidRegistration.Success && invalidRegistration.Code == "password_confirmation_mismatch", "service rejects mismatched confirmation");
    using (var context = new PickleVerseContext(options))
        Check(await context.Users.CountAsync() == 10 && mail.Codes.Count == 0, "invalid confirmation creates no account or OTP beyond the ten virtual accounts");
    Check(!(await Login("rank-bot-1@players.pickleverse.invalid")).Success, "virtual ranked accounts cannot sign in");
    const string email = "online-check@example.invalid";
    string defaultName = await Register(email, "AuthCheck", isMale: false);
    string code = mail.Codes[email];
    Check((await Login(email)).Code == "email_not_verified", "unverified login rejected");
    Check(!await Verify("other@example.invalid", code), "OTP bound to email");
    Check(!await Verify(email, "not-six-digits"), "malformed OTP rejected");
    Check(await Verify(email, code), "valid OTP accepted");
    Check(!await Verify(email, code), "OTP replay rejected");
    int sentBeforeVerifiedResend = mail.SendCount;
    var verifiedResend = await Resend(email);
    Check(verifiedResend.Code == "email_already_verified" && verifiedResend.Message.Contains("đăng nhập"),
        "verified resend returns a clear sign-in response");
    using (var context = new PickleVerseContext(options))
        Check(mail.SendCount == sentBeforeVerifiedResend && await context.Verificationemails.CountAsync() == 1
            && (await context.Verificationemails.SingleAsync()).Isverified,
            "verified resend sends no email and preserves existing verification");
    var unknownResend = await Resend("unknown-check@example.invalid");
    Check(unknownResend.Code == "verification_requested" && mail.SendCount == sentBeforeVerifiedResend,
        "unknown resend keeps the generic response and sends no email");
    var login = await Login(email);
    Check(login.Success && login.Profile?.PlayerName == defaultName && !login.Profile.IsMale, "login returns generated name and selected gender from server profile");
    using (var context = new PickleVerseContext(options))
    {
        Check(context.Database.GetDbConnection().Database == database, "DbContext preserves injected Docker/test connection");
        var otp = await context.Verificationemails.SingleAsync();
        Check(otp.Token.Length == 64 && otp.Token != code, "OTP is stored as keyed hash");
        Check((await context.Refreshtokens.SingleAsync()).Tokenhash != login.RefreshToken, "refresh token is stored as hash");
    }
    var refreshed = await Refresh(login.RefreshToken!);
    Check(refreshed.Success && refreshed.RefreshToken != login.RefreshToken, "refresh rotates token");
    Check(!(await Refresh(login.RefreshToken!)).Success, "rotated token cannot be reused");
    await Call(s => s.LogoutAsync(login.Profile!.UserId, refreshed.RefreshToken!));
    Check(!(await Refresh(refreshed.RefreshToken!)).Success, "logout revokes refresh token");

    var beforeBan = await Login(email);
    using (var context = new PickleVerseContext(options))
    {
        var user = await context.Users.SingleAsync(u => u.Email == email);
        user.Status = UserStatus.Suspended;
        await context.SaveChangesAsync();
    }
    var restrictedLogin = await Login(email);
    Check(restrictedLogin.AccessScope == SessionScope.Appeals, "suspended login receives only appeal access");
    Check(!(await Refresh(beforeBan.RefreshToken!)).Success, "new restricted login revokes the old game refresh token");
    Check((await Refresh(restrictedLogin.RefreshToken!)).AccessScope == SessionScope.Appeals, "manually suspended fixture cannot refresh into game access");

    // Force one real unique-key collision; PostgreSQL sequence increments survive a rollback.
    using (var context = new PickleVerseContext(options))
        await context.Database.ExecuteSqlRawAsync("""
            CREATE SEQUENCE registration_name_collision;
            CREATE FUNCTION collide_default_name_once() RETURNS trigger LANGUAGE plpgsql AS $$
            BEGIN
                IF nextval('registration_name_collision') = 1 THEN
                    SELECT playername INTO NEW.playername FROM playerprofiles LIMIT 1;
                END IF;
                RETURN NEW;
            END;
            $$;
            CREATE TRIGGER registration_name_collision BEFORE INSERT ON playerprofiles
                FOR EACH ROW EXECUTE FUNCTION collide_default_name_once();
            """);
    const string lockedEmail = "locked-check@example.invalid";
    await Register(lockedEmail, "LockCheck");
    var lockedCode = mail.Codes[lockedEmail];
    await using (var collision = new NpgsqlConnection(testBuilder.ConnectionString))
    {
        await collision.OpenAsync();
        await using var attempts = new NpgsqlCommand("SELECT last_value FROM registration_name_collision", collision);
        Check((long)(await attempts.ExecuteScalarAsync())! == 2L, "default-name collision rolls back and retries with a new name");
        await using var cleanup = new NpgsqlCommand("DROP TRIGGER registration_name_collision ON playerprofiles; DROP FUNCTION collide_default_name_once(); DROP SEQUENCE registration_name_collision;", collision);
        await cleanup.ExecuteNonQueryAsync();
    }
    for (int i = 0; i < new Services.Configuration.ServerSettings(config).Otp.MaxAttempts; i++) Check(!await Verify(lockedEmail, lockedCode == "000000" ? "111111" : "000000"), "incorrect OTP attempt " + (i + 1));
    Check(!await Verify(lockedEmail, lockedCode), "five failures lock the OTP");
    bool cooldown = false;
    try
    {
        await Resend(lockedEmail);
    }
    catch (AppException ex)
    {
        cooldown = ex.StatusCode == System.Net.HttpStatusCode.TooManyRequests;
    }
    Check(cooldown, "resend cooldown enforced");
    time.Now = time.Now.AddSeconds(61);
    var unverifiedResend = await Resend(lockedEmail);
    Check(unverifiedResend.Code == "verification_requested", "unverified resend retains the verification flow");
    Check(await Verify(lockedEmail, mail.Codes[lockedEmail]), "resend issues a usable OTP after lockout");

    const string expiredEmail = "expired-check@example.invalid";
    await Register(expiredEmail, "ExpiryCheck");
    time.Now = time.Now.AddMinutes(11);
    Check(!await Verify(expiredEmail, mail.Codes[expiredEmail]), "expired OTP rejected");

    const string raceEmail = "race-check@example.invalid";
    await Register(raceEmail, "RaceCheck");
    var racing = await Task.WhenAll(Verify(raceEmail, mail.Codes[raceEmail]), Verify(raceEmail, mail.Codes[raceEmail]));
    Check(racing.Count(x => x) == 1, "concurrent verification consumes OTP once");
    var raceLogin = await Login(raceEmail);
    var refreshRace = await Task.WhenAll(Refresh(raceLogin.RefreshToken!), Refresh(raceLogin.RefreshToken!));
    Check(refreshRace.Count(x => x.Success) == 1, "concurrent refresh consumes token once");
    if (Environment.GetEnvironmentVariable("PKV_RUN_SMTP_TEST") == "1")
    {
        var smtp = File.ReadAllLines(Path.Combine(root, ".env")).Where(l => l.Contains('=') && !l.StartsWith('#'))
            .Select(l => l.Split('=', 2)).ToDictionary(p => p[0].Trim(), p => p[1].Trim());
        foreach (var entry in new[] { ("SMTP_USERNAME", "Smtp:Username"), ("SMTP_APP_PASSWORD", "Smtp:Password"), ("SMTP_FROM_EMAIL", "Smtp:FromEmail") })
            config[entry.Item2] = smtp.GetValueOrDefault(entry.Item1);
        mail.LiveSender = new SmtpEmailSender(new Services.Configuration.ServerSettings(config), NullLogger<SmtpEmailSender>.Instance);
        mail.Recipient = config["Smtp:Username"]!;
        await Register(mail.Recipient, "GmailCheck");
        Check(await Verify(mail.Recipient, mail.Codes[mail.Recipient]), "real Gmail SMTP accepted OTP; verification succeeds");
        Check((await Login(mail.Recipient)).Success, "real-email flow permits login after OTP");
    }
    await GameChecks.RunAsync(options, time, Check, root);
    Console.WriteLine($"SUCCESS: {checks} checks; real PostgreSQL; captured email adapter; temporary database removed.");
}
finally
{
    await TestRedis.Cleanup();
    using var testPool = new NpgsqlConnection(testBuilder.ConnectionString);
    NpgsqlConnection.ClearPool(testPool);
    await using var drop = new NpgsqlCommand($"DROP DATABASE \"{database}\" WITH (FORCE)", admin);
    await drop.ExecuteNonQueryAsync();
}

sealed class CapturedMail : IEmailSender
{
    public Dictionary<string, string> Codes { get; } = new();
    public int SendCount { get; private set; }
    public IEmailSender? LiveSender { get; set; }
    public string? Recipient { get; set; }
    public void EnsureConfigured() { }
    public async Task SendVerificationCodeAsync(string email, string code)
    {
        if (email == Recipient && LiveSender != null)
            await LiveSender.SendVerificationCodeAsync(email, code);
        Codes[email] = code;
        SendCount++;
    }
}
sealed class TestClock : TimeProvider
{
    public DateTimeOffset Now { get; set; } = DateTimeOffset.UtcNow;
    public override DateTimeOffset GetUtcNow() => Now;
}

static class UnityFixture
{
    public static async Task ProvisionPhotonAsync(string connection, string root, string name, int count)
    {
        var target = new NpgsqlConnectionStringBuilder(connection);
        if (target.Host is not ("localhost" or "127.0.0.1") || target.Database != "pickleverse")
            throw new InvalidOperationException("Photon fixtures require the local PickleVerse development database.");
        if (string.IsNullOrEmpty(name) || name.Any(character => !char.IsAsciiLetterOrDigit(character) && character != '-')
            || count < 1)
            throw new ArgumentException("Provide a fixture directory name and a positive player count.");
        string directory = Path.Combine(root, "artifacts", name);
        Directory.CreateDirectory(directory);
        var options = new DbContextOptionsBuilder<PickleVerseContext>().UseNpgsql(connection).Options;
        for (int index = 0; index < count; index++)
        {
            string path = Path.Combine(directory, $"player-{index}.json");
            await using var output = new FileStream(path, FileMode.CreateNew, FileAccess.Write);
            await using var context = new PickleVerseContext(options);
            string email = $"unity-smoke-{Guid.NewGuid():N}@example.invalid";
            var (user, password) = await RegisterVerifiedAsync(context, email);
            // These accounts exercise paid modes on the local development instance without charging PayOS.
            await using var membershipContext = new PickleVerseContext(options);
            var now = DateTime.UtcNow;
            membershipContext.MembershipOrders.Add(new Entities.Models.MembershipOrder
            {
                OrderCode = Random.Shared.NextInt64(1, 9007199254740991),
                PlayerId = user.Userid,
                PaymentLinkId = "photon-fixture-" + user.Userid.ToString("N"),
                CheckoutUrl = "https://example.invalid/photon-fixture",
                AmountVnd = MembershipService.PriceVnd,
                CreatedAt = now,
                ExpiresAt = now.AddMinutes(15),
                Status = Entities.Models.MembershipOrder.Paid,
                PaidAt = now
            });
            await membershipContext.SaveChangesAsync();
            await System.Text.Json.JsonSerializer.SerializeAsync(output, new
            {
                email, password, userId = user.Userid, playerName = user.Playerprofile!.Playername
            });
        }
        Console.WriteLine($"Provisioned {count} disposable Photon players in ignored artifacts/{name}.");
    }

    public static async Task CheckDockerSmtpAsync(string connection, string root)
    {
        var settings = File.ReadAllLines(Path.Combine(root, ".env")).Where(l => l.Contains('=') && !l.StartsWith('#'))
            .Select(l => l.Split('=', 2)).ToDictionary(p => p[0].Trim(), p => p[1].Trim());
        string email = settings["SMTP_USERNAME"].ToLowerInvariant();
        var options = new DbContextOptionsBuilder<PickleVerseContext>().UseNpgsql(connection).Options;
        using var context = new PickleVerseContext(options);
        if (await context.Users.AnyAsync(u => u.Email == email))
            throw new InvalidOperationException("The SMTP recipient already has an account; refusing to modify it.");
        var createdAfter = DateTime.UtcNow.AddSeconds(-2);
        var password = Convert.ToBase64String(System.Security.Cryptography.RandomNumberGenerator.GetBytes(24));
        try
        {
            using var http = new HttpClient { BaseAddress = new Uri("http://localhost:8080"), Timeout = TimeSpan.FromSeconds(35) };
            using var body = new StringContent(System.Text.Json.JsonSerializer.Serialize(new
            {
                email,
                password,
                confirmPassword = password,
                isMale = true
            }), System.Text.Encoding.UTF8, "application/json");
            using var response = await http.PostAsync("/api/Auth/register", body);
            response.EnsureSuccessStatusCode();
            using var json = System.Text.Json.JsonDocument.Parse(await response.Content.ReadAsStringAsync());
            if (!json.RootElement.GetProperty("success").GetBoolean())
                throw new Exception("Docker OTP registration failed.");
            Console.WriteLine("PASS: Docker API registration returned 200 after Gmail SMTP accepted the real OTP.");
        }
        finally
        {
            var created = await context.Users.Include(u => u.Playerprofile).SingleOrDefaultAsync(u => u.Email == email && u.Createdat >= createdAfter && u.Playerprofile != null && u.Playerprofile.Playername.StartsWith("player"));
            if (created != null)
            {
                context.Users.Remove(created);
                await context.SaveChangesAsync();
            }
            Console.WriteLine("Temporary Docker SMTP test account removed; no existing account was modified.");
        }
    }

    public static async Task CheckAdminAuthorizationAsync(string connection, string root)
    {
        var fixture = System.Text.Json.JsonSerializer.Deserialize<Dictionary<string, string>>(await File.ReadAllTextAsync(Path.Combine(root, "artifacts", "unity-account-fixture.json")))!;
        using var http = new HttpClient { BaseAddress = new Uri("http://localhost:8080"), Timeout = TimeSpan.FromSeconds(15) };
        using var anonymous = await http.GetAsync("/api/Admin/users");
        if ((int)anonymous.StatusCode != 401)
            throw new Exception("Anonymous admin access must return 401.");
        async Task<int> AuthenticatedStatus()
        {
            using var body = new StringContent(System.Text.Json.JsonSerializer.Serialize(new { email = fixture["email"], password = fixture["password"] }), System.Text.Encoding.UTF8, "application/json");
            using var login = await http.PostAsync("/api/Auth/login", body);
            login.EnsureSuccessStatusCode();
            using var json = System.Text.Json.JsonDocument.Parse(await login.Content.ReadAsStringAsync());
            http.DefaultRequestHeaders.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", json.RootElement.GetProperty("accessToken").GetString());
            using var response = await http.GetAsync("/api/Admin/users");
            return (int)response.StatusCode;
        }
        if (await AuthenticatedStatus() != 403)
            throw new Exception("Player admin access must return 403.");
        var options = new DbContextOptionsBuilder<PickleVerseContext>().UseNpgsql(connection).Options;
        using var context = new PickleVerseContext(options);
        var id = Guid.Parse(fixture["userId"]);
        var user = await context.Users.SingleAsync(u => u.Userid == id);
        int originalRole = user.Roleid;
        try
        {
            user.Roleid = (await context.Roles.SingleAsync(r => r.Rolename == "Admin")).Roleid;
            await context.SaveChangesAsync();
            if (await AuthenticatedStatus() != 200)
                throw new Exception("Admin access must return 200.");
        }
        finally
        {
            user.Roleid = originalRole;
            await context.SaveChangesAsync();
        }
        Console.WriteLine("PASS: Admin authorization HTTP 401 (anonymous), 403 (Player), 200 (Admin); fixture role restored.");
    }

    public static async Task RunAsync(string connection, string root, bool cleanup, bool photon = false, string fixtureSuffix = "")
    {
        var path = Path.Combine(root, "artifacts", photon ? $"photon-account-fixture{fixtureSuffix}.json" : "unity-account-fixture.json");
        var options = new DbContextOptionsBuilder<PickleVerseContext>().UseNpgsql(connection).Options;
        using var context = new PickleVerseContext(options);
        if (cleanup)
        {
            if (!File.Exists(path))
                return;
            var fixture = System.Text.Json.JsonSerializer.Deserialize<Dictionary<string, string>>(await File.ReadAllTextAsync(path))!;
            var id = Guid.Parse(fixture["userId"]);
            if (!fixture["email"].StartsWith("unity-smoke-", StringComparison.Ordinal) || !fixture["email"].EndsWith("@example.invalid", StringComparison.Ordinal))
                throw new InvalidOperationException("Refusing to clean up a non-fixture account.");
            var sql = new Repositories.Data.PostgresCommands(context);
            if (!await context.Users.AnyAsync(u => u.Userid == id && u.Email == fixture["email"]))
                throw new InvalidOperationException("Fixture identity does not match the database.");
            var storage = new StorageService(TestSettings.StorageConfiguration(), NullLogger<StorageService>.Instance);
            await using var cleanupTx = await context.Database.BeginTransactionAsync();
            var matches = await sql.Query("SELECT matchid FROM gamematchplayers WHERE playerid=@id", r => r.GetGuid(0), Repositories.Data.PostgresCommands.P("id", id));
            await context.Database.ExecuteSqlInterpolatedAsync($"DELETE FROM users WHERE userid = {id} AND email = {fixture["email"]}");
            // Preserve a match if any other participant/history remains, including real players.
            foreach (var match in matches)
            {
                var empty = await sql.One("SELECT NOT EXISTS(SELECT 1 FROM gamematchplayers WHERE matchid=@match)", r => r.GetBoolean(0), Repositories.Data.PostgresCommands.P("match", match));
                if (!empty) continue;
                var manifestKey = Services.Implementations.MatchReplayService.ManifestKey(match);
                await using (var stream = await storage.GetFileAsync(manifestKey))
                {
                    if (stream != null)
                    {
                        using var reader = new StreamReader(stream);
                        var replay = Entities.Game.GameJson.Read<PickleVerse.Replays.ReplayMetadata>(await reader.ReadToEndAsync());
                        if (replay.matchId != match.ToString("N")) throw new InvalidOperationException("Unexpected fixture replay.");
                        foreach (var part in replay.chunks)
                        {
                            if (string.IsNullOrEmpty(part.file) || part.file.Contains('/') || part.file.Contains('\\')) throw new InvalidOperationException("Unexpected fixture chunk key.");
                            if (!await storage.DeleteFileAsync($"replays/{match:N}/{part.file}")) throw new InvalidOperationException("Fixture chunk deletion failed.");
                        }
                    }
                }
                if (!await storage.DeleteFileAsync(manifestKey)) throw new InvalidOperationException("Fixture manifest deletion failed.");
                await sql.Run("DELETE FROM gamematches WHERE matchid=@match AND NOT EXISTS(SELECT 1 FROM gamematchplayers WHERE matchid=@match)", Repositories.Data.PostgresCommands.P("match", match));
            }
            await cleanupTx.CommitAsync();
            File.Delete(path);
            Console.WriteLine("Unity smoke-test account removed.");
            return;
        }
        if (File.Exists(path))
            throw new InvalidOperationException("Clean up the previous Unity fixture first.");
        var suffix = Guid.NewGuid().ToString("N");
        var email = "unity-smoke-" + suffix + "@example.invalid";
        var (user, password) = await RegisterVerifiedAsync(context, email);
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        await File.WriteAllTextAsync(path, System.Text.Json.JsonSerializer.Serialize(new Dictionary<string, string>
        { ["email"] = email, ["password"] = password, ["userId"] = user.Userid.ToString(), ["playerName"] = user.Playerprofile!.Playername }));
        Console.WriteLine("Temporary Unity smoke-test account created; credentials stored only in ignored artifacts file.");
    }

    public static async Task ProvisionCoachingPilotAsync(string connection, string root)
    {
        var target = new NpgsqlConnectionStringBuilder(connection);
        if (target.Host != "127.0.0.1" || target.Port != 15432 || target.Database != "pickleverse" || target.Username != "sa")
            throw new InvalidOperationException("Coaching pilot requires the PickleVerse local development instance.");
        var path = Path.Combine(root, "artifacts", "functional-completion-20261106", "coaching-pilot.json");
        if (File.Exists(path)) throw new InvalidOperationException("Pilot credentials already exist. Reuse the prepared accounts.");
        var options = new DbContextOptionsBuilder<PickleVerseContext>().UseNpgsql(connection).Options;
        var suffix = Guid.NewGuid().ToString("N");
        async Task<object> Account(string purpose, bool admin)
        {
            using var context = new PickleVerseContext(options);
            var email = $"coaching-{purpose}-{suffix}@example.test";
            var (user, password) = await RegisterVerifiedAsync(context, email, admin);
            return new { email, password, userId = user.Userid, playerName = user.Playerprofile!.Playername };
        }

        var accounts = new { player = await Account("player", false), reviewer = await Account("reviewer", true) };
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        await using var output = new FileStream(path, FileMode.CreateNew, FileAccess.Write);
        await System.Text.Json.JsonSerializer.SerializeAsync(output, accounts, new System.Text.Json.JsonSerializerOptions { WriteIndented = true });
        Console.WriteLine("Local pilot accounts prepared. Credentials are in ignored artifacts/functional-completion-20261106/coaching-pilot.json.");
    }

    static async Task<(Entities.Models.User User, string Password)> RegisterVerifiedAsync(PickleVerseContext context, string email, bool admin = false)
    {
        using var uow = new UnitOfWork(context);
        var config = TestSettings.Configuration();
        var mail = new CapturedMail();
        var auth = new AuthService(uow, new ProfileService(uow, NullLogger<ProfileService>.Instance, new(config), TimeProvider.System), config, mail, TimeProvider.System, new Services.Configuration.ServerSettings(config));
        var password = Convert.ToBase64String(System.Security.Cryptography.RandomNumberGenerator.GetBytes(24));
        var result = await auth.RegisterAsync(new RegisterRequest { Email = email, Password = password, ConfirmPassword = password, IsMale = false });
        if (!result.Success || !await auth.VerifyEmailAsync(new VerifyEmailRequest { Email = email, Token = mail.Codes[email] }))
            throw new Exception("Fixture registration failed.");
        var user = await context.Users.Include(u => u.Playerprofile).SingleAsync(u => u.Email == email);
        if (admin)
        {
            user.Roleid = await context.Roles.Where(r => r.Rolename == "Admin").Select(r => r.Roleid).SingleAsync();
            await context.SaveChangesAsync();
        }
        return (user, password);
    }
}
