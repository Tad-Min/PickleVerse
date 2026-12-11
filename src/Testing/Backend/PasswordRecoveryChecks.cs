using Entities.DTOs;
using Entities.Exceptions;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using Repositories.Context;
using Repositories.UnitOfWork;
using Services.Implementations;
using Services.Interfaces;

static class PasswordRecoveryChecks
{
    public static async Task Run(DbContextOptions<PickleVerseContext> options, Action<bool, string> check)
    {
        var config = TestSettings.Configuration(); var clock = new TestClock(); var mail = new RecoveryMail();
        async Task<T> Call<T>(Func<AuthService, Task<T>> action)
        {
            using var db = new PickleVerseContext(options); using var unit = new UnitOfWork(db);
            return await action(new AuthService(unit, new ProfileService(unit, NullLogger<ProfileService>.Instance, new(config), clock), config, mail, clock, new(config)));
        }
        const string email = "recovery@pickleverse.invalid", original = "Original!23", replacement = "Replacement23.,/?-!";
        await Call(a => a.RegisterAsync(new() { Email = email, Password = original, ConfirmPassword = original }));
        check(await Call(a => a.VerifyEmailAsync(new() { Email = email, Token = mail.Verification })), "verify fixture account");
        await using (var history = new PickleVerseContext(options))
        {
            var userId = await history.Users.Where(u => u.Email == email).Select(u => u.Userid).SingleAsync();
            await history.EmailChallenges.Where(challenge =>
                challenge.UserId == userId && challenge.Purpose == EmailChallengePurpose.VerifyEmail).ExecuteDeleteAsync();
        }
        var signedIn = await Call(a => a.LoginAsync(new() { Email = email, Password = original }));
        int signedInVersion = int.Parse(new System.IdentityModel.Tokens.Jwt.JwtSecurityTokenHandler().ReadJwtToken(signedIn.AccessToken)
            .Claims.Single(c => c.Type == "auth_version").Value);
        var user = signedIn.Profile!.UserId;
        var unknown = await Call(a => a.ForgotPasswordAsync(new() { Email = "unknown@pickleverse.invalid" }));
        check(mail.ResetCount == 0, "unknown email never sends recovery mail");
        var sent = await Call(a => a.ForgotPasswordAsync(new() { Email = email }));
        check(sent.Message == unknown.Message && sent.Code == unknown.Code && sent.OtpLifetimeMinutes == unknown.OtpLifetimeMinutes, "uniform recovery response");
        check(mail.ResetCount == 1 && mail.Reset.Length == 6, "recovery sends six-digit code");
        await Call(a => a.ForgotPasswordAsync(new() { Email = email }));
        check(mail.ResetCount == 1, "per-account resend cooldown");
        async Task<bool> Reset(string code, string accountEmail = email, string password = replacement)
        {
            try { return await Call(async a => { await a.ResetPasswordAsync(new() { Email = accountEmail, Token = code, Password = password, ConfirmPassword = password }); return true; }); }
            catch (AppException) { return false; }
        }
        string wrong = mail.Reset == "000000" ? "999999" : "000000";
        for (int i = 0; i < 5; i++) check(!await Reset(wrong), "invalid recovery attempt " + i);
        check(!await Reset(mail.Reset), "attempt limit also rejects the correct code");
        clock.Now = clock.Now.AddMinutes(1.1);
        await Call(a => a.ForgotPasswordAsync(new() { Email = email }));
        clock.Now = clock.Now.AddMinutes(11);
        check(!await Reset(mail.Reset), "expired recovery code rejected");
        await Call(a => a.ForgotPasswordAsync(new() { Email = email }));
        string current = mail.Reset;
        check(!await Reset(current, password: "Replacement!23 "), "a noncompliant new password is rejected before consuming the recovery code");
        var race = await Task.WhenAll(Reset(current), Reset(current));
        check(race.Count(ok => ok) == 1, "concurrent resets consume the challenge once");
        check(!await Reset(current), "consumed recovery code cannot be replayed");
        check(!await Call(a => a.ValidateSessionAsync(user, signedInVersion)) && await Call(a => a.ValidateSessionAsync(user, signedInVersion + 1)), "old access-token version revoked");
        check(!(await Call(a => a.RefreshTokenAsync(new() { RefreshToken = signedIn.RefreshToken! }))).Success, "all old refresh tokens revoked");
        check(!(await Call(a => a.LoginAsync(new() { Email = email, Password = original }))).Success, "old password rejected");
        check((await Call(a => a.LoginAsync(new() { Email = email, Password = replacement }))).Success, "new password signs in");
        using var final = new PickleVerseContext(options);
        check(await final.Users.AnyAsync(u => u.Userid == user && u.IsVerified), "recovery preserves verified email state without OTP history");

        const string pendingEmail = "pending-recovery@pickleverse.invalid";
        await Call(a => a.RegisterAsync(new() { Email = pendingEmail, Password = original, ConfirmPassword = original }));
        clock.Now = clock.Now.AddMinutes(1.1);
        await Call(a => a.ResendOtpAsync(new() { Email = pendingEmail }));
        string verificationCode = mail.Verification;
        int previousResetCount = mail.ResetCount;
        var pendingReceipt = await Call(a => a.ForgotPasswordAsync(new() { Email = pendingEmail }));
        check(mail.ResetCount == previousResetCount + 1 && pendingReceipt.Message == unknown.Message,
            "unverified account receives recovery code with the same public receipt");
        string pendingCode = mail.Reset;
        string wrongForBoth = pendingCode == "000000" ? "999999" : "000000";
        string invalidVerificationCode = verificationCode == pendingCode ? wrongForBoth : pendingCode;
        string invalidResetCode = verificationCode == pendingCode ? wrongForBoth : verificationCode;
        check(!await Call(a => a.VerifyEmailAsync(new() { Email = pendingEmail, Token = invalidVerificationCode })),
            "the email verification endpoint checks only the VERIFY_EMAIL challenge");
        var pendingUserId = await final.Users.Where(u => u.Email == pendingEmail).Select(u => u.Userid).SingleAsync();
        var challenges = await final.EmailChallenges.AsNoTracking().Where(challenge => challenge.UserId == pendingUserId).ToListAsync();
        check(challenges.Count == 2 && challenges.Single(challenge => challenge.Purpose == EmailChallengePurpose.VerifyEmail).FailedAttempts == 1
            && challenges.Single(challenge => challenge.Purpose == EmailChallengePurpose.ResetPassword).FailedAttempts == 0,
            "the account has one row per purpose, with independent failed attempt counts after a resend");
        check(!await Reset(invalidResetCode, pendingEmail), "the password reset endpoint checks only the RESET_PASSWORD challenge");
        var beforeReset = await Call(a => a.LoginAsync(new() { Email = pendingEmail, Password = original }));
        check(beforeReset.Code == "email_not_verified", "request and failed reset leave email unverified");
        check(await Reset(pendingCode, pendingEmail), "valid recovery code resets unverified account");
        check(!await Call(a => a.VerifyEmailAsync(new() { Email = pendingEmail, Token = verificationCode })),
            "old verification code is closed after recovery");
        var recovered = await Call(a => a.LoginAsync(new() { Email = pendingEmail, Password = replacement }));
        check(recovered.Success, "recovered account signs in without extra email verification");
        check(await final.Users.AnyAsync(u => u.Email == pendingEmail && u.IsVerified), "recovery stores verification on the account");

        var legacyAdmin = await new FunctionalFixture(options).Player("Admin");
        string legacyEmail = legacyAdmin.ToString("N") + "@example.invalid";
        const string legacyPassword = "Old Admin!123";
        string legacyHash = BCrypt.Net.BCrypt.HashPassword(legacyPassword, 4);
        await final.Users.Where(u => u.Userid == legacyAdmin).ExecuteUpdateAsync(set => set.SetProperty(u => u.Passwordhash, legacyHash));
        check((await Call(a => a.LoginAsync(new() { Email = legacyEmail, Password = legacyPassword }))).Code == "invalid_password_format",
            "a matching legacy password that contains whitespace cannot sign in");
        await Call(a => a.ForgotPasswordAsync(new() { Email = legacyEmail }));
        check(await Reset(mail.Reset, legacyEmail) && (await Call(a => a.LoginAsync(new() { Email = legacyEmail, Password = replacement }))).Success,
            "an existing admin can reset a legacy password and sign in with the new policy");
    }
    sealed class RecoveryMail : IEmailSender
    {
        public string Verification = "", Reset = ""; public int ResetCount;
        public void EnsureConfigured() { }
        public Task SendVerificationCodeAsync(string email, string code) { Verification = code; return Task.CompletedTask; }
        public Task SendPasswordResetCodeAsync(string email, string code) { Reset = code; ResetCount++; return Task.CompletedTask; }
    }
}
