using System.Net;
using System.Net.Mail;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
using GalaxyTipsHub.Models;

namespace GalaxyTipsHub.Services;

public sealed class AuthSecurityService
{
    private readonly string _dataDir;
    private readonly string _storePath;
    private readonly string _secretPath;
    private readonly byte[] _hmacKey;
    private readonly SemaphoreSlim _lock = new(1, 1);
    private readonly ILogger<AuthSecurityService> _logger;
    private readonly IHttpClientFactory _httpClientFactory;
    private readonly IHostEnvironment _env;

    private PersistedAuthStore _store;

    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        WriteIndented = true,
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase
    };

    public AuthSecurityService(
        IHostEnvironment env,
        IHttpClientFactory httpClientFactory,
        ILogger<AuthSecurityService> logger)
    {
        _env = env;
        _httpClientFactory = httpClientFactory;
        _logger = logger;
        _dataDir = Path.Combine(env.ContentRootPath, "App_Data");
        Directory.CreateDirectory(_dataDir);

        _storePath = Path.Combine(_dataDir, "auth_store.json");
        _secretPath = Path.Combine(_dataDir, ".hmac.key");
        _hmacKey = LoadOrCreateHmacKey();
        _store = LoadStore();
    }

    public object GetProviderCapabilities()
    {
        var googleClientId = Environment.GetEnvironmentVariable("GOOGLE_CLIENT_ID");
        var samsungClientId = Environment.GetEnvironmentVariable("SAMSUNG_CLIENT_ID");
        var smtpHost = Environment.GetEnvironmentVariable("SMTP_HOST");
        var smsWebhook = Environment.GetEnvironmentVariable("SMS_WEBHOOK_URL");

        return new
        {
            googleOAuthConfigured = !string.IsNullOrWhiteSpace(googleClientId),
            googleClientId = string.IsNullOrWhiteSpace(googleClientId) ? null : googleClientId,
            samsungOAuthConfigured = !string.IsNullOrWhiteSpace(samsungClientId),
            smtpOtpConfigured = !string.IsNullOrWhiteSpace(smtpHost),
            smsOtpConfigured = !string.IsNullOrWhiteSpace(smsWebhook),
            localSandboxOtpSupported = _env.IsDevelopment() || (string.IsNullOrWhiteSpace(smtpHost) && string.IsNullOrWhiteSpace(smsWebhook))
        };
    }

    public async Task<(bool Ok, string Message, object? Payload)> RegisterAsync(RegisterRequest req)
    {
        var email = NormalizeEmail(req.Email);
        var phone = NormalizePhone(req.PhoneNumber);
        var samsung = NormalizeEmail(req.SamsungAccount);
        var google = NormalizeEmail(req.GoogleAccount);

        if (string.IsNullOrWhiteSpace(email) && string.IsNullOrWhiteSpace(phone))
            return (false, "Vui lòng nhập ít nhất Email hoặc Số điện thoại để đăng ký.", null);

        if (!string.IsNullOrWhiteSpace(email) && !IsValidEmail(email))
            return (false, "Địa chỉ Email không hợp lệ.", null);

        if (!string.IsNullOrWhiteSpace(phone) && !IsValidPhone(phone))
            return (false, "Số điện thoại không hợp lệ (cần 9–15 chữ số).", null);

        if (string.IsNullOrWhiteSpace(req.Password) || req.Password.Length < 8)
            return (false, "Mật khẩu phải có ít nhất 8 ký tự để đảm bảo an toàn.", null);

        await _lock.WaitAsync();
        try
        {
            var existing = FindUserLocked(email) ?? FindUserLocked(phone) ?? FindUserLocked(samsung) ?? FindUserLocked(google);
            if (existing is not null)
                return (false, "Email, SĐT hoặc tài khoản này đã được đăng ký trước đó.", null);

            var (hash, salt) = HashPassword(req.Password);
            var user = new UserAccount
            {
                DisplayName = string.IsNullOrWhiteSpace(req.DisplayName) ? "Galaxy Member" : req.DisplayName.Trim()[..Math.Min(48, req.DisplayName.Trim().Length)],
                PasswordHash = hash,
                PasswordSalt = salt,
                FirstLoginOtpPending = true,
                PreferredDeviceId = string.IsNullOrWhiteSpace(req.DeviceId) ? "galaxy-a55" : req.DeviceId,
                Identities = new LinkedIdentities(
                    SamsungAccount: samsung,
                    SamsungVerified: !string.IsNullOrWhiteSpace(samsung),
                    GoogleAccount: google,
                    GoogleVerified: !string.IsNullOrWhiteSpace(google),
                    Email: email,
                    EmailVerified: false,
                    PhoneNumber: phone,
                    PhoneVerified: false,
                    BoundDeviceId: req.DeviceFingerprint,
                    BoundDeviceModel: req.DeviceId,
                    LinkedAtUtc: DateTimeOffset.UtcNow
                )
            };

            _store.Users.Add(user);
            await SaveStoreLockedAsync();

            var otpTarget = email ?? phone!;
            var otpChannel = email is not null ? "email" : "phone";
            var otpOutcome = await IssueOtpInternalLockedAsync(otpTarget, otpChannel, "first_login");

            return (true, "Đăng ký thành công! Vui lòng xác thực mã OTP đăng nhập lần đầu.", new
            {
                requiresFirstLoginOtp = true,
                challengeId = otpOutcome.ChallengeId,
                otpTarget = MaskTarget(otpTarget),
                rawTarget = otpTarget,
                channel = otpChannel,
                deliveryMode = otpOutcome.DeliveryMode,
                devOtpPreview = otpOutcome.DevOtpPreview,
                user = SanitizeUser(user)
            });
        }
        finally
        {
            _lock.Release();
        }
    }

    public async Task<(bool Ok, string Message, object? Payload)> LoginWithPasswordAsync(LoginPasswordRequest req)
    {
        var identifier = NormalizeIdentifier(req.Identifier);
        if (string.IsNullOrWhiteSpace(identifier) || string.IsNullOrEmpty(req.Password))
            return (false, "Vui lòng nhập Email/SĐT và mật khẩu.", null);

        await _lock.WaitAsync();
        try
        {
            var user = FindUserLocked(identifier);
            if (user is null || string.IsNullOrEmpty(user.PasswordHash) || string.IsNullOrEmpty(user.PasswordSalt))
                return (false, "Thông tin đăng nhập không chính xác hoặc tài khoản dùng đăng nhập Google/Samsung.", null);

            if (!VerifyPassword(req.Password, user.PasswordHash, user.PasswordSalt))
                return (false, "Mật khẩu không chính xác.", null);

            if (user.FirstLoginOtpPending)
            {
                var otpTarget = user.Identities.Email ?? user.Identities.PhoneNumber ?? identifier;
                var otpChannel = IsValidEmail(otpTarget) ? "email" : "phone";
                var otpOutcome = await IssueOtpInternalLockedAsync(otpTarget, otpChannel, "first_login");
                return (true, "Đây là lần đăng nhập đầu tiên — cần xác nhận mã OTP bảo mật.", new
                {
                    requiresFirstLoginOtp = true,
                    challengeId = otpOutcome.ChallengeId,
                    otpTarget = MaskTarget(otpTarget),
                    rawTarget = otpTarget,
                    channel = otpChannel,
                    deliveryMode = otpOutcome.DeliveryMode,
                    devOtpPreview = otpOutcome.DevOtpPreview
                });
            }

            user.LastLoginUtc = DateTimeOffset.UtcNow;
            if (!string.IsNullOrWhiteSpace(req.DeviceFingerprint) && string.IsNullOrWhiteSpace(user.Identities.BoundDeviceId))
            {
                user.Identities = user.Identities with { BoundDeviceId = req.DeviceFingerprint, LinkedAtUtc = DateTimeOffset.UtcNow };
            }
            await SaveStoreLockedAsync();

            var token = IssueSessionToken(user, req.DeviceFingerprint);
            return (true, "Đăng nhập thành công!", new
            {
                requiresFirstLoginOtp = false,
                token,
                user = SanitizeUser(user)
            });
        }
        finally
        {
            _lock.Release();
        }
    }

    public async Task<(bool Ok, string Message, object? Payload)> OAuthSignInAsync(OAuthSignInRequest req)
    {
        var provider = req.Provider?.Trim().ToLowerInvariant();
        if (provider is not ("google" or "samsung"))
            return (false, "Nhà cung cấp không được hỗ trợ (chỉ Google hoặc Samsung Account).", null);

        var accountId = NormalizeEmail(req.AccountIdentifier);
        var authMode = "local_device_link";

        // If user passes a real Google ID Token and GOOGLE_CLIENT_ID is set, verify with Google tokeninfo API.
        var googleClientId = Environment.GetEnvironmentVariable("GOOGLE_CLIENT_ID");
        if (provider == "google" && !string.IsNullOrWhiteSpace(req.IdToken) && !string.IsNullOrWhiteSpace(googleClientId))
        {
            var verifiedEmail = await VerifyGoogleIdTokenAsync(req.IdToken, googleClientId);
            if (verifiedEmail is null)
                return (false, "Xác thực Google ID Token thất bại hoặc không khớp Client ID.", null);
            accountId = verifiedEmail;
            authMode = "live_google_oauth";
        }

        if (string.IsNullOrWhiteSpace(accountId) || !IsValidEmail(accountId))
            return (false, $"Vui lòng nhập địa chỉ {(provider == "google" ? "Google (Gmail)" : "Samsung Account")} hợp lệ.", null);

        await _lock.WaitAsync();
        try
        {
            var user = FindUserLocked(accountId);
            var isNew = user is null;

            if (user is null)
            {
                user = new UserAccount
                {
                    DisplayName = string.IsNullOrWhiteSpace(req.DisplayName) ? accountId.Split('@')[0] : req.DisplayName.Trim(),
                    FirstLoginOtpPending = false,
                    PreferredDeviceId = string.IsNullOrWhiteSpace(req.DeviceId) ? "galaxy-a55" : req.DeviceId,
                    Identities = provider == "google"
                        ? new LinkedIdentities(null, false, accountId, true, accountId, true, null, false, req.DeviceFingerprint, req.DeviceId, DateTimeOffset.UtcNow)
                        : new LinkedIdentities(accountId, true, null, false, accountId, true, null, false, req.DeviceFingerprint, req.DeviceId, DateTimeOffset.UtcNow)
                };
                _store.Users.Add(user);
            }
            else
            {
                user.LastLoginUtc = DateTimeOffset.UtcNow;
                user.FirstLoginOtpPending = false;
                user.Identities = provider == "google"
                    ? user.Identities with { GoogleAccount = accountId, GoogleVerified = true, BoundDeviceId = req.DeviceFingerprint ?? user.Identities.BoundDeviceId, LinkedAtUtc = DateTimeOffset.UtcNow }
                    : user.Identities with { SamsungAccount = accountId, SamsungVerified = true, BoundDeviceId = req.DeviceFingerprint ?? user.Identities.BoundDeviceId, LinkedAtUtc = DateTimeOffset.UtcNow };
            }

            await SaveStoreLockedAsync();
            var token = IssueSessionToken(user, req.DeviceFingerprint);
            return (true, isNew
                ? $"Đã tạo & liên kết {(provider == "google" ? "Google" : "Samsung Account")} ngay trên thiết bị!"
                : $"Đăng nhập {(provider == "google" ? "Google" : "Samsung Account")} thành công!",
                new
                {
                    token,
                    authMode,
                    user = SanitizeUser(user)
                });
        }
        finally
        {
            _lock.Release();
        }
    }

    public async Task<(bool Ok, string Message, object? Payload)> SendOtpAsync(SendOtpRequest req)
    {
        var channel = req.Channel?.Trim().ToLowerInvariant() == "phone" ? "phone" : "email";
        var purpose = req.Purpose?.Trim().ToLowerInvariant() switch
        {
            "reset_password" => "reset_password",
            "verify_link" => "verify_link",
            _ => "first_login"
        };

        var target = channel == "email" ? NormalizeEmail(req.Target) : NormalizePhone(req.Target);
        if (string.IsNullOrWhiteSpace(target))
            return (false, "Vui lòng nhập Email hoặc Số điện thoại nhận OTP.", null);

        if (channel == "email" && !IsValidEmail(target))
            return (false, "Email nhận mã OTP không đúng định dạng.", null);

        if (channel == "phone" && !IsValidPhone(target))
            return (false, "Số điện thoại nhận mã OTP không đúng định dạng.", null);

        await _lock.WaitAsync();
        try
        {
            if (purpose == "reset_password" && FindUserLocked(target) is null)
                return (false, "Không tìm thấy tài khoản nào khớp với Email/SĐT này.", null);

            // Rate limit: 30s cooldown between active unconsumed OTPs for same target & purpose
            var recent = _store.Otps.LastOrDefault(o =>
                !o.Consumed &&
                o.Target == target &&
                o.Purpose == purpose &&
                o.ExpiresAtUtc > DateTimeOffset.UtcNow.AddMinutes(4).AddSeconds(30));

            if (recent is not null)
                return (false, "Mã OTP vừa được gửi. Vui lòng chờ 30 giây trước khi yêu cầu lại.", null);

            var outcome = await IssueOtpInternalLockedAsync(target, channel, purpose);
            return (true, $"Đã tạo mã OTP 6 số gửi tới {MaskTarget(target)}.", new
            {
                challengeId = outcome.ChallengeId,
                otpTarget = MaskTarget(target),
                channel,
                purpose,
                expiresInSeconds = 300,
                deliveryMode = outcome.DeliveryMode,
                devOtpPreview = outcome.DevOtpPreview
            });
        }
        finally
        {
            _lock.Release();
        }
    }

    public async Task<(bool Ok, string Message, object? Payload)> VerifyOtpLoginAsync(VerifyOtpLoginRequest req)
    {
        var target = NormalizeIdentifier(req.Target);
        if (string.IsNullOrWhiteSpace(req.ChallengeId) || string.IsNullOrWhiteSpace(target) || string.IsNullOrWhiteSpace(req.Code))
            return (false, "Thiếu thông tin xác thực OTP.", null);

        await _lock.WaitAsync();
        try
        {
            var verify = VerifyOtpLocked(req.ChallengeId, target, req.Code.Trim(), "first_login");
            if (!verify.Ok)
                return (false, verify.Message, null);

            var user = FindUserLocked(target);
            if (user is null)
            {
                // Passwordless first-time Phone/Email OTP signup!
                var isEmail = IsValidEmail(target);
                user = new UserAccount
                {
                    DisplayName = isEmail ? target.Split('@')[0] : $"Galaxy {target[^Math.Min(4, target.Length)..]}",
                    FirstLoginOtpPending = false,
                    Identities = new LinkedIdentities(
                        null, false, null, false,
                        isEmail ? target : null, isEmail,
                        !isEmail ? target : null, !isEmail,
                        req.DeviceFingerprint, null, DateTimeOffset.UtcNow)
                };
                _store.Users.Add(user);
            }
            else
            {
                user.FirstLoginOtpPending = false;
                user.LastLoginUtc = DateTimeOffset.UtcNow;
                if (IsValidEmail(target))
                    user.Identities = user.Identities with { EmailVerified = true };
                else
                    user.Identities = user.Identities with { PhoneVerified = true };
            }

            await SaveStoreLockedAsync();
            var token = IssueSessionToken(user, req.DeviceFingerprint);
            return (true, "Xác thực OTP thành công! Tài khoản đã sẵn sàng.", new
            {
                token,
                user = SanitizeUser(user)
            });
        }
        finally
        {
            _lock.Release();
        }
    }

    public async Task<(bool Ok, string Message)> ResetPasswordWithOtpAsync(ResetPasswordOtpRequest req)
    {
        var target = NormalizeIdentifier(req.Target);
        if (string.IsNullOrWhiteSpace(target) || string.IsNullOrWhiteSpace(req.Code) || string.IsNullOrWhiteSpace(req.NewPassword))
            return (false, "Vui lòng điền đủ thông tin khôi phục mật khẩu.");

        if (req.NewPassword.Length < 8)
            return (false, "Mật khẩu mới cần ít nhất 8 ký tự.");

        await _lock.WaitAsync();
        try
        {
            var verify = VerifyOtpLocked(req.ChallengeId, target, req.Code.Trim(), "reset_password");
            if (!verify.Ok)
                return (false, verify.Message);

            var user = FindUserLocked(target);
            if (user is null)
                return (false, "Tài khoản không tồn tại.");

            var (hash, salt) = HashPassword(req.NewPassword);
            user.PasswordHash = hash;
            user.PasswordSalt = salt;
            user.FirstLoginOtpPending = false;
            await SaveStoreLockedAsync();

            return (true, "Đổi mật khẩu thành công bằng OTP! Bạn có thể đăng nhập ngay.");
        }
        finally
        {
            _lock.Release();
        }
    }

    public async Task<(bool Ok, string Message, object? Payload)> LinkIdentitiesOnDeviceAsync(string? bearerToken, LinkIdentitiesRequest req)
    {
        var session = ValidateSessionToken(bearerToken);
        if (session is null)
            return (false, "Phiên đăng nhập không hợp lệ hoặc đã hết hạn. Vui lòng đăng nhập trước.", null);

        var samsung = NormalizeEmail(req.SamsungAccount);
        var google = NormalizeEmail(req.GoogleAccount);
        var email = NormalizeEmail(req.Email);
        var phone = NormalizePhone(req.PhoneNumber);

        if (!string.IsNullOrWhiteSpace(samsung) && !IsValidEmail(samsung))
            return (false, "Samsung Account phải là địa chỉ email hợp lệ.", null);
        if (!string.IsNullOrWhiteSpace(google) && !IsValidEmail(google))
            return (false, "Google Account phải là địa chỉ email hợp lệ.", null);
        if (!string.IsNullOrWhiteSpace(email) && !IsValidEmail(email))
            return (false, "Email liên kết không hợp lệ.", null);
        if (!string.IsNullOrWhiteSpace(phone) && !IsValidPhone(phone))
            return (false, "Số điện thoại liên kết không hợp lệ.", null);

        await _lock.WaitAsync();
        try
        {
            var user = _store.Users.FirstOrDefault(u => u.Id == session.UserId);
            if (user is null)
                return (false, "Không tìm thấy hồ sơ người dùng.", null);

            user.Identities = new LinkedIdentities(
                SamsungAccount: samsung ?? user.Identities.SamsungAccount,
                SamsungVerified: !string.IsNullOrWhiteSpace(samsung ?? user.Identities.SamsungAccount),
                GoogleAccount: google ?? user.Identities.GoogleAccount,
                GoogleVerified: !string.IsNullOrWhiteSpace(google ?? user.Identities.GoogleAccount),
                Email: email ?? user.Identities.Email,
                EmailVerified: !string.IsNullOrWhiteSpace(email) ? true : user.Identities.EmailVerified,
                PhoneNumber: phone ?? user.Identities.PhoneNumber,
                PhoneVerified: !string.IsNullOrWhiteSpace(phone) ? true : user.Identities.PhoneVerified,
                BoundDeviceId: req.DeviceFingerprint ?? user.Identities.BoundDeviceId,
                BoundDeviceModel: req.DeviceModel ?? user.Identities.BoundDeviceModel,
                LinkedAtUtc: DateTimeOffset.UtcNow
            );

            if (!string.IsNullOrWhiteSpace(req.DeviceId))
                user.PreferredDeviceId = req.DeviceId;
            if (!string.IsNullOrWhiteSpace(req.PreferredPerfMode))
                user.PreferredPerfMode = req.PreferredPerfMode;

            await SaveStoreLockedAsync();

            // Issue refreshed device-bound proof token
            var deviceLinkCert = CreateDeviceBindingSignature(user.Id, user.Identities);

            return (true, "Đã liên kết & đồng bộ danh tính trên thiết bị thành công!", new
            {
                user = SanitizeUser(user),
                deviceLinkCert
            });
        }
        finally
        {
            _lock.Release();
        }
    }

    public async Task<object?> GetProfileAsync(string? bearerToken)
    {
        var session = ValidateSessionToken(bearerToken);
        if (session is null) return null;

        await _lock.WaitAsync();
        try
        {
            var user = _store.Users.FirstOrDefault(u => u.Id == session.UserId);
            return user is null ? null : SanitizeUser(user);
        }
        finally
        {
            _lock.Release();
        }
    }

    public SessionClaims? ValidateSessionToken(string? bearerToken)
    {
        if (string.IsNullOrWhiteSpace(bearerToken)) return null;
        var token = bearerToken.StartsWith("Bearer ", StringComparison.OrdinalIgnoreCase)
            ? bearerToken["Bearer ".Length..].Trim()
            : bearerToken.Trim();

        var parts = token.Split('.');
        if (parts.Length != 2) return null;

        try
        {
            var payloadBytes = Base64UrlDecode(parts[0]);
            var sigBytes = Base64UrlDecode(parts[1]);
            var expectedSig = HMACSHA256.HashData(_hmacKey, payloadBytes);

            if (!CryptographicOperations.FixedTimeEquals(sigBytes, expectedSig))
                return null;

            var claims = JsonSerializer.Deserialize<SessionClaims>(payloadBytes, JsonOptions);
            if (claims is null || claims.ExpUnix <= DateTimeOffset.UtcNow.ToUnixTimeSeconds())
                return null;

            return claims;
        }
        catch
        {
            return null;
        }
    }

    private async Task<(string ChallengeId, string DeliveryMode, string? DevOtpPreview)> IssueOtpInternalLockedAsync(
        string target, string channel, string purpose)
    {
        // Prune expired OTPs
        _store.Otps.RemoveAll(o => o.ExpiresAtUtc < DateTimeOffset.UtcNow.AddMinutes(-10) || o.Consumed);

        var code = RandomNumberGenerator.GetInt32(100000, 1000000).ToString();
        var record = new OtpRecord
        {
            Target = target,
            Channel = channel,
            Purpose = purpose,
            CodeHash = HashOtp(target, purpose, code),
            ExpiresAtUtc = DateTimeOffset.UtcNow.AddMinutes(5)
        };
        _store.Otps.Add(record);
        await SaveStoreLockedAsync();

        var deliveryMode = "local_dev_preview";
        string? devPreview = null;

        if (channel == "email" && await TrySendSmtpOtpAsync(target, code, purpose))
        {
            deliveryMode = "smtp_live";
        }
        else if (channel == "phone" && await TrySendSmsWebhookOtpAsync(target, code, purpose))
        {
            deliveryMode = "sms_webhook_live";
        }
        else
        {
            // Only surface preview locally when no external SMTP/SMS gateway is configured
            devPreview = code;
            _logger.LogInformation("[LOCAL OTP PREVIEW] Purpose={Purpose} Target={Target} Code={Code}", purpose, MaskTarget(target), code);
        }

        return (record.ChallengeId, deliveryMode, devPreview);
    }

    private (bool Ok, string Message) VerifyOtpLocked(string challengeId, string target, string code, string purpose)
    {
        var record = _store.Otps.FirstOrDefault(o =>
            o.ChallengeId == challengeId &&
            o.Target == target &&
            o.Purpose == purpose);

        if (record is null)
            return (false, "Mã OTP không tồn tại hoặc không khớp tài khoản.");
        if (record.Consumed)
            return (false, "Mã OTP này đã được sử dụng. Vui lòng yêu cầu mã mới.");
        if (record.ExpiresAtUtc < DateTimeOffset.UtcNow)
            return (false, "Mã OTP đã hết hạn (quá 5 phút). Vui lòng gửi lại mã mới.");
        if (record.FailedAttempts >= 5)
            return (false, "Bạn đã nhập sai quá 5 lần. Vui lòng yêu cầu mã OTP mới.");

        var candidateHash = HashOtp(target, purpose, code);
        if (!CryptographicOperations.FixedTimeEquals(
                Encoding.UTF8.GetBytes(candidateHash),
                Encoding.UTF8.GetBytes(record.CodeHash)))
        {
            record.FailedAttempts++;
            _ = SaveStoreLockedAsync();
            return (false, $"Mã OTP không đúng (còn {5 - record.FailedAttempts} lần thử).");
        }

        record.Consumed = true;
        return (true, "OK");
    }

    private async Task<bool> TrySendSmtpOtpAsync(string email, string code, string purpose)
    {
        var host = Environment.GetEnvironmentVariable("SMTP_HOST");
        var user = Environment.GetEnvironmentVariable("SMTP_USER");
        var pass = Environment.GetEnvironmentVariable("SMTP_PASS");
        if (string.IsNullOrWhiteSpace(host) || string.IsNullOrWhiteSpace(user) || string.IsNullOrWhiteSpace(pass))
            return false;

        try
        {
            var port = int.TryParse(Environment.GetEnvironmentVariable("SMTP_PORT"), out var p) ? p : 587;
            using var client = new SmtpClient(host, port)
            {
                EnableSsl = true,
                Credentials = new NetworkCredential(user, pass),
                Timeout = 8000
            };
            var subject = purpose == "reset_password"
                ? "[Galaxy Tips Hub] Mã OTP đặt lại mật khẩu"
                : "[Galaxy Tips Hub] Mã OTP xác thực đăng nhập";
            var body = $"Mã OTP xác thực của bạn là: {code}\nMã có hiệu lực trong 5 phút. Không chia sẻ mã này cho bất kỳ ai.";
            await client.SendMailAsync(new MailMessage(user, email, subject, body));
            return true;
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "SMTP OTP dispatch failed; falling back to local preview.");
            return false;
        }
    }

    private async Task<bool> TrySendSmsWebhookOtpAsync(string phone, string code, string purpose)
    {
        var webhook = Environment.GetEnvironmentVariable("SMS_WEBHOOK_URL");
        if (string.IsNullOrWhiteSpace(webhook))
            return false;

        try
        {
            var client = _httpClientFactory.CreateClient();
            client.Timeout = TimeSpan.FromSeconds(8);
            var res = await client.PostAsJsonAsync(webhook, new { phone, code, purpose, app = "Galaxy Tips Hub" });
            return res.IsSuccessStatusCode;
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "SMS webhook OTP dispatch failed; falling back to local preview.");
            return false;
        }
    }

    private async Task<string?> VerifyGoogleIdTokenAsync(string idToken, string expectedClientId)
    {
        try
        {
            var client = _httpClientFactory.CreateClient();
            client.Timeout = TimeSpan.FromSeconds(8);
            var url = $"https://oauth2.googleapis.com/tokeninfo?id_token={Uri.EscapeDataString(idToken)}";
            using var resp = await client.GetAsync(url);
            if (!resp.IsSuccessStatusCode) return null;

            using var doc = await JsonDocument.ParseAsync(await resp.Content.ReadAsStreamAsync());
            var root = doc.RootElement;
            var aud = root.TryGetProperty("aud", out var audEl) ? audEl.GetString() : null;
            var email = root.TryGetProperty("email", out var emEl) ? emEl.GetString() : null;
            var verified = root.TryGetProperty("email_verified", out var verEl) &&
                           (verEl.ValueKind == JsonValueKind.True || verEl.GetString() == "true");

            if (aud != expectedClientId || !verified || string.IsNullOrWhiteSpace(email))
                return null;

            return NormalizeEmail(email);
        }
        catch
        {
            return null;
        }
    }

    private UserAccount? FindUserLocked(string? normalizedIdentifier)
    {
        if (string.IsNullOrWhiteSpace(normalizedIdentifier)) return null;
        return _store.Users.FirstOrDefault(u =>
            string.Equals(u.Identities.Email, normalizedIdentifier, StringComparison.OrdinalIgnoreCase) ||
            string.Equals(u.Identities.PhoneNumber, normalizedIdentifier, StringComparison.OrdinalIgnoreCase) ||
            string.Equals(u.Identities.GoogleAccount, normalizedIdentifier, StringComparison.OrdinalIgnoreCase) ||
            string.Equals(u.Identities.SamsungAccount, normalizedIdentifier, StringComparison.OrdinalIgnoreCase));
    }

    private string IssueSessionToken(UserAccount user, string? deviceFingerprint)
    {
        var claims = new SessionClaims(
            user.Id,
            user.DisplayName,
            deviceFingerprint ?? user.Identities.BoundDeviceId,
            DateTimeOffset.UtcNow.AddDays(7).ToUnixTimeSeconds());
        var payloadBytes = JsonSerializer.SerializeToUtf8Bytes(claims, JsonOptions);
        var sigBytes = HMACSHA256.HashData(_hmacKey, payloadBytes);
        return $"{Base64UrlEncode(payloadBytes)}.{Base64UrlEncode(sigBytes)}";
    }

    private string CreateDeviceBindingSignature(string userId, LinkedIdentities id)
    {
        var raw = $"{userId}|{id.SamsungAccount}|{id.GoogleAccount}|{id.Email}|{id.PhoneNumber}|{id.BoundDeviceId}|{id.LinkedAtUtc?.ToUnixTimeSeconds()}";
        var mac = HMACSHA256.HashData(_hmacKey, Encoding.UTF8.GetBytes(raw));
        return Convert.ToHexString(mac)[..24].ToLowerInvariant();
    }

    private static object SanitizeUser(UserAccount user)
    {
        var id = user.Identities;
        var linkedCount = new[]
        {
            !string.IsNullOrWhiteSpace(id.SamsungAccount),
            !string.IsNullOrWhiteSpace(id.GoogleAccount),
            !string.IsNullOrWhiteSpace(id.Email),
            !string.IsNullOrWhiteSpace(id.PhoneNumber)
        }.Count(x => x);

        return new
        {
            user.Id,
            user.DisplayName,
            user.PreferredDeviceId,
            user.PreferredPerfMode,
            identities = id,
            linkedCount,
            allFourLinked = linkedCount == 4,
            user.CreatedAtUtc,
            user.LastLoginUtc
        };
    }

    private static (string Hash, string Salt) HashPassword(string password)
    {
        var saltBytes = RandomNumberGenerator.GetBytes(16);
        var hashBytes = Rfc2898DeriveBytes.Pbkdf2(
            Encoding.UTF8.GetBytes(password),
            saltBytes,
            100_000,
            HashAlgorithmName.SHA256,
            32);
        return (Convert.ToBase64String(hashBytes), Convert.ToBase64String(saltBytes));
    }

    private static bool VerifyPassword(string password, string storedHash, string storedSalt)
    {
        var saltBytes = Convert.FromBase64String(storedSalt);
        var expectedBytes = Convert.FromBase64String(storedHash);
        var actualBytes = Rfc2898DeriveBytes.Pbkdf2(
            Encoding.UTF8.GetBytes(password),
            saltBytes,
            100_000,
            HashAlgorithmName.SHA256,
            32);
        return CryptographicOperations.FixedTimeEquals(actualBytes, expectedBytes);
    }

    private string HashOtp(string target, string purpose, string code)
    {
        var data = Encoding.UTF8.GetBytes($"{target}|{purpose}|{code}");
        return Convert.ToHexString(HMACSHA256.HashData(_hmacKey, data));
    }

    private byte[] LoadOrCreateHmacKey()
    {
        var envSecret = Environment.GetEnvironmentVariable("SESSION_SECRET");
        if (!string.IsNullOrWhiteSpace(envSecret))
            return SHA256.HashData(Encoding.UTF8.GetBytes(envSecret));

        if (File.Exists(_secretPath))
        {
            try
            {
                var existing = Convert.FromBase64String(File.ReadAllText(_secretPath).Trim());
                if (existing.Length >= 32) return existing;
            }
            catch { /* rotate if corrupted */ }
        }

        var key = RandomNumberGenerator.GetBytes(32);
        File.WriteAllText(_secretPath, Convert.ToBase64String(key));
        return key;
    }

    private PersistedAuthStore LoadStore()
    {
        if (!File.Exists(_storePath))
            return new PersistedAuthStore();
        try
        {
            var json = File.ReadAllText(_storePath);
            return JsonSerializer.Deserialize<PersistedAuthStore>(json, JsonOptions) ?? new PersistedAuthStore();
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Could not parse auth_store.json; resetting clean store.");
            return new PersistedAuthStore();
        }
    }

    private async Task SaveStoreLockedAsync()
    {
        var tmp = _storePath + ".tmp";
        var json = JsonSerializer.Serialize(_store, JsonOptions);
        await File.WriteAllTextAsync(tmp, json);
        File.Move(tmp, _storePath, overwrite: true);
    }

    private static string? NormalizeEmail(string? raw)
    {
        if (string.IsNullOrWhiteSpace(raw)) return null;
        return raw.Trim().ToLowerInvariant();
    }

    private static string? NormalizePhone(string? raw)
    {
        if (string.IsNullOrWhiteSpace(raw)) return null;
        var cleaned = Regex.Replace(raw.Trim(), @"[\s\-\.\(\)]", "");
        if (cleaned.StartsWith("+84")) cleaned = "0" + cleaned[3..];
        return cleaned;
    }

    private static string NormalizeIdentifier(string? raw)
    {
        if (string.IsNullOrWhiteSpace(raw)) return "";
        var trimmed = raw.Trim();
        return trimmed.Contains('@') ? trimmed.ToLowerInvariant() : (NormalizePhone(trimmed) ?? trimmed);
    }

    private static bool IsValidEmail(string email) =>
        Regex.IsMatch(email, @"^[^@\s]+@[^@\s]+\.[^@\s]+$");

    private static bool IsValidPhone(string phone) =>
        Regex.IsMatch(phone, @"^\+?\d{9,15}$");

    private static string MaskTarget(string target)
    {
        if (target.Contains('@'))
        {
            var parts = target.Split('@');
            var name = parts[0];
            var shown = name.Length <= 2 ? name[..1] : name[..2];
            return $"{shown}***@{parts[1]}";
        }
        return target.Length <= 4 ? "****" : $"***{target[^4..]}";
    }

    private static string Base64UrlEncode(byte[] bytes) =>
        Convert.ToBase64String(bytes).TrimEnd('=').Replace('+', '-').Replace('/', '_');

    private static byte[] Base64UrlDecode(string input)
    {
        var padded = input.Replace('-', '+').Replace('_', '/');
        switch (padded.Length % 4)
        {
            case 2: padded += "=="; break;
            case 3: padded += "="; break;
        }
        return Convert.FromBase64String(padded);
    }

    private sealed class PersistedAuthStore
    {
        public List<UserAccount> Users { get; set; } = [];
        public List<OtpRecord> Otps { get; set; } = [];
    }

    public sealed record SessionClaims(string UserId, string DisplayName, string? DeviceFingerprint, long ExpUnix);
}
