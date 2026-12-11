// Mục đích tệp: thành phần tài khoản dịch vụ.
// Nhóm chức năng: giao tiếp API, tài khoản và các dịch vụ hỗ trợ game. Các chú thích tại từng khai báo bên dưới mô tả thêm điều kiện và cách xử lý cụ thể.
using System;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;
using PickleVerse.Services.Api;

namespace PickleVerse.Services
{
    /// <summary>Owns online credentials in memory. Never persists passwords or tokens.</summary>
    public sealed class AccountService
    {
        public const string PasswordRequirements = "Dùng 6–72 ký tự trên bàn phím tiếng Anh, trừ khoảng trắng. Cần ít nhất 1 chữ và 1 số.";
        const string PasswordPattern = @"\A(?=[\x21-\x7E]{0,71}[A-Za-z])(?=[\x21-\x7E]{0,71}[0-9])[\x21-\x7E]{6,72}\z";

        public static bool IsValidPassword(string password) => password != null && Regex.IsMatch(password, PasswordPattern);

        readonly ApiClient api;
        string accessToken, refreshToken;
        int generation;
        Task refreshTask;
        public BackendPlayerProfile Profile { get; private set; }
        public int OtpLifetimeMinutes { get; private set; }
        public int OtpResendCooldownSeconds { get; private set; }
        public bool IsSignedIn => !string.IsNullOrEmpty(accessToken) && Profile != null;
        public SessionAccessScope AccessScope { get; private set; } = SessionAccessScope.Game;
        public bool IsRestricted => IsSignedIn && AccessScope == SessionAccessScope.Appeals;
        public int SessionVersion => generation;
        public string SessionNotice { get; private set; }
        public event Action Changed;
        public Func<Task> BeforeSessionEnd { get; set; }
        /// <summary>Create the account service from the supplied API.</summary>
        public AccountService(ApiClient api)
        {
            this.api = api;
        }

        /// <summary>Register the request.</summary>
        public async Task RegisterAsync(RegisterRequest request, CancellationToken cancellation = default)
        {
            RequireValidPassword(request.Password);
            var result = await api.SendAsync<AuthResponse>("POST", "api/Auth/register", request, cancellation: cancellation);
            if (!result.Success)
                throw new ApiException(400, result.Message, result.Code);
            ApplyOtpPolicy(result.OtpLifetimeMinutes, result.OtpResendCooldownSeconds);
        }
        /// <summary>Verify the email.</summary>
        public Task<ApiMessage> VerifyEmailAsync(string email, string code, CancellationToken cancellation = default) =>
            api.SendAsync<ApiMessage>("POST", "api/Auth/verify-email", new VerifyEmailRequest { Email = email, Token = code }, cancellation: cancellation);
        /// <summary>Resend the OTP.</summary>
        public async Task<ResendOtpResponse> ResendOtpAsync(string email, CancellationToken cancellation = default)
        {
            var result = await api.SendAsync<ResendOtpResponse>("POST", "api/Auth/resend-otp", new EmailRequest { Email = email }, cancellation: cancellation);
            if (result.Code != "email_already_verified")
                ApplyOtpPolicy(result.OtpLifetimeMinutes, result.OtpResendCooldownSeconds);
            return result;
        }
        /// <summary>Apply the OTP policy.</summary>
        void ApplyOtpPolicy(int minutes, int cooldown)
        {
            if (minutes <= 0 || cooldown <= 0)
                throw new ApiException(502, "Máy chủ chưa trả đủ cấu hình xác thực email.", "invalid_response");
            OtpLifetimeMinutes = minutes;
            OtpResendCooldownSeconds = cooldown;
        }
        /// <summary>Request a password reset code for the supplied email address.</summary>
        public async Task<ResendOtpResponse> ForgotPasswordAsync(string email, CancellationToken cancellation = default)
        {
            var result = await api.SendAsync<ResendOtpResponse>("POST", "api/Auth/forgot-password", new EmailRequest { Email = email }, cancellation: cancellation);
            ApplyOtpPolicy(result.OtpLifetimeMinutes, result.OtpResendCooldownSeconds);
            return result;
        }
        /// <summary>Reset the password.</summary>
        public async Task<ApiMessage> ResetPasswordAsync(ResetPasswordRequest request, CancellationToken cancellation = default)
        {
            RequireValidPassword(request.Password);
            return await api.SendAsync<ApiMessage>("POST", "api/Auth/reset-password", request, cancellation: cancellation);
        }

        static void RequireValidPassword(string password)
        {
            if (!IsValidPassword(password))
                throw new ArgumentException(PasswordRequirements, nameof(password));
        }

        /// <summary>Sign in to the email.</summary>
        public async Task LoginAsync(string email, string password, CancellationToken cancellation = default)
        {
            RequireValidPassword(password);
            if (IsSignedIn && BeforeSessionEnd != null)
                await BeforeSessionEnd();
            Clear();
            int attempt = generation;
            var request = new LoginRequest { Email = email, Password = password, Client = "game" };
            var result = await api.SendAsync<AuthResponse>("POST", "api/Auth/login", request, cancellation: cancellation);
            ValidateTokens(result);
            var profile = result.AccessScope == SessionAccessScope.Appeals ? result.Profile :
                await api.SendAsync<BackendPlayerProfile>("GET", "api/Profiles/me", token: result.AccessToken, cancellation: cancellation);
            CheckGeneration(attempt);
            ValidateProfile(profile);
            accessToken = result.AccessToken;
            refreshToken = result.RefreshToken;
            AccessScope = result.AccessScope;
            Profile = profile;
            Changed?.Invoke();
        }
        /// <summary>Reload the profile.</summary>
        public async Task<BackendPlayerProfile> ReloadProfileAsync(CancellationToken cancellation = default)
        {
            int version = generation;
            var profile = await AuthorizedAsync<BackendPlayerProfile>("GET", "api/Profiles/me", null, cancellation);
            CheckGeneration(version);
            ValidateProfile(profile);
            Profile = profile;
            Changed?.Invoke();
            return profile;
        }
        /// <summary>Update the profile.</summary>
        public async Task UpdateProfileAsync(UpdateProfileRequest request, CancellationToken cancellation = default)
        {
            int version = generation;
            await AuthorizedAsync<ApiMessage>("PUT", "api/Profiles/me", request, cancellation);
            CheckGeneration(version);
            await ReloadProfileAsync(cancellation);
        }
        /// <summary>Sign out of the cancellation.</summary>
        public async Task LogoutAsync(CancellationToken cancellation = default)
        {
            int version = generation;
            try
            {
                if (IsSignedIn && BeforeSessionEnd != null)
                    await BeforeSessionEnd();
                if (IsSignedIn)
                    await AuthorizedAsync<ApiMessage>("POST", "api/Auth/logout", new RefreshTokenRequest { RefreshToken = refreshToken }, cancellation);
            }
            finally
            {
                if (version == generation)
                    Clear();
            }
        }
        /// <summary>Clear the account service state.</summary>
        public void Clear(string notice = null)
        {
            generation++;
            SessionNotice = notice;
            accessToken = refreshToken = null;
            Profile = null;
            AccessScope = SessionAccessScope.Game;
            refreshTask = null;
            Changed?.Invoke();
        }
        /// <summary>Check the session.</summary>
        public Task<ApiMessage> CheckSessionAsync(CancellationToken cancellation = default) =>
            SendAuthorizedAsync<ApiMessage>("GET", "api/Auth/session", cancellation: cancellation);

        /// <summary>End the invalid session.</summary>
        void EndInvalidSession() => Clear("Phiên đăng nhập đã hết hiệu lực hoặc tài khoản đã đăng nhập trên thiết bị khác. Vui lòng đăng nhập lại.");
        /// <summary>Send the authorized.</summary>
        public async Task<T> SendAuthorizedAsync<T>(string method, string path, object body = null, CancellationToken cancellation = default)
        {
            int version = generation;
            var result = await AuthorizedAsync<T>(method, path, body, cancellation);
            CheckGeneration(version);
            return result;
        }
        /// <summary>Obtain the with access token through send.</summary>
        internal async Task<T> WithAccessTokenAsync<T>(Func<string, Task<T>> send, CancellationToken cancellation)
        {
            if (!IsSignedIn) throw new ApiException(401, "Vui lòng đăng nhập để tiếp tục.");
            int version = generation;
            string token = accessToken;
            try
            {
                var result = await send(token);
                CheckGeneration(version);
                return result;
            }
            catch (ApiException error) when (error.StatusCode == 401)
            {
                CheckGeneration(version);
                if (token == accessToken)
                {
                    if (refreshTask == null || refreshTask.IsCompleted)
                        refreshTask = RefreshCoreAsync(version);
                    await refreshTask;
                }
                CheckGeneration(version);
                cancellation.ThrowIfCancellationRequested();
                var result = await send(accessToken);
                CheckGeneration(version);
                return result;
            }
        }
        /// <summary>Obtain the authorized through send.</summary>
        async Task<T> AuthorizedAsync<T>(string method, string path, object body, CancellationToken cancellation)
        {
            if (!IsSignedIn)
                throw new ApiException(401, "Vui lòng đăng nhập để tiếp tục.");
            int version = generation;
            string sentToken = accessToken;
            try
            {
                return await api.SendAsync<T>(method, path, body, sentToken, cancellation);
            }
            catch (ApiException error) when (error.StatusCode == 401)
            {
                CheckGeneration(version);
                if (sentToken == accessToken)
                {
                    if (refreshTask == null || refreshTask.IsCompleted)
                        refreshTask = RefreshCoreAsync(version);
                    await refreshTask;
                }
                CheckGeneration(version);
                cancellation.ThrowIfCancellationRequested();
                // Refresh rotates the server refresh token. Logout must revoke the new one.
                if (path == "api/Auth/logout")
                    body = new RefreshTokenRequest { RefreshToken = refreshToken };
                try
                {
                    return await api.SendAsync<T>(method, path, body, accessToken, cancellation);
                }
                catch (ApiException retryError) when (retryError.StatusCode == 401)
                {
                    CheckGeneration(version);
                    EndInvalidSession();
                    throw;
                }
            }
        }
        /// <summary>Refresh the core.</summary>
        async Task RefreshCoreAsync(int version)
        {
            try
            {
                var result = await api.SendAsync<AuthResponse>("POST", "api/Auth/refresh-token", new RefreshTokenRequest { RefreshToken = refreshToken });
                CheckGeneration(version);
                ValidateTokens(result);
                accessToken = result.AccessToken;
                refreshToken = result.RefreshToken;
                bool changed = AccessScope != result.AccessScope;
                AccessScope = result.AccessScope;
                if (changed) Changed?.Invoke();
            }
            catch (ApiException error) when (error.StatusCode == 401 || error.StatusCode == 403)
            {
                if (version == generation)
                    EndInvalidSession();
                throw;
            }
        }
        /// <summary>Check the generation.</summary>
        void CheckGeneration(int version)
        {
            if (version != generation)
                throw new OperationCanceledException("Phiên tài khoản đã thay đổi.");
        }
        /// <summary>Validate the tokens.</summary>
        static void ValidateTokens(AuthResponse result)
        {
            if (!result.Success || string.IsNullOrEmpty(result.AccessToken) || string.IsNullOrEmpty(result.RefreshToken))
                throw new ApiException(401, result.Message ?? "Phiên đăng nhập không hợp lệ.", result.Code);
        }
        /// <summary>Validate the profile.</summary>
        static void ValidateProfile(BackendPlayerProfile profile)
        {
            if (profile.UserId == Guid.Empty || string.IsNullOrWhiteSpace(profile.PlayerName) || profile.Level < 1)
                throw new ApiException(200, "Hồ sơ máy chủ không hợp lệ.", "invalid_profile");
        }
    }
}
