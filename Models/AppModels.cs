using System.Text.Json.Serialization;

namespace GalaxyTipsHub.Models;

public sealed record DeviceProfile(
    string Id,
    string Name,
    string Series,
    string Tier, // "flagship" | "upper-mid" | "mid-range"
    string Chipset,
    string RamRange,
    string OneUiVersion,
    string GoodLockSupport, // "full" | "partial" | "finelock"
    string GoodLockNote,
    string RecommendedPerfMode, // "liquid" | "balanced" | "lite"
    string[] SupportedModules
);

public sealed record ActionTarget(
    string Id,
    string Label,
    string AppName,
    string PackageName,
    string AndroidIntentUri,
    string GalaxyStoreUri,
    string GalaxyStoreWebUrl,
    string PlayStoreUrl,
    string ApkUrl,
    string SettingsPath,
    string Note
);

public sealed record GuideStep(
    int StepNumber,
    string Title,
    string Detail,
    string HighlightControl
);

public sealed record TipItem(
    string Id,
    string Category, // "privacy-battery" | "good-lock" | "performance" | "security"
    string Title,
    string Subtitle,
    string ImpactBadge,
    string MinTier, // "all" | "mid-range" | "flagship"
    string IllustrationId,
    string Summary,
    string[] CompatibleGoodLockModules,
    GuideStep[] Steps,
    string ActionId,
    string BatterySavingEstimate
);

public sealed record GoodLockModule(
    string Id,
    string Name,
    string Tagline,
    string Category,
    string PackageName,
    string MinOneUi,
    string SupportScope, // "all-goodlock" | "flagship-s-z-a5x" | "good-guardians"
    string IllustrationId,
    string Description,
    string[] BestSettings,
    string ActionId
);

public sealed record LinkedIdentities(
    string? SamsungAccount,
    bool SamsungVerified,
    string? GoogleAccount,
    bool GoogleVerified,
    string? Email,
    bool EmailVerified,
    string? PhoneNumber,
    bool PhoneVerified,
    string? BoundDeviceId,
    string? BoundDeviceModel,
    DateTimeOffset? LinkedAtUtc
);

public sealed class UserAccount
{
    public string Id { get; set; } = Guid.NewGuid().ToString("N");
    public string DisplayName { get; set; } = "Galaxy User";
    public string? PasswordHash { get; set; }
    public string? PasswordSalt { get; set; }
    public bool FirstLoginOtpPending { get; set; }
    public string PreferredDeviceId { get; set; } = "galaxy-a55";
    public string PreferredPerfMode { get; set; } = "auto";
    public LinkedIdentities Identities { get; set; } = new(
        null, false, null, false, null, false, null, false, null, null, null);
    public DateTimeOffset CreatedAtUtc { get; set; } = DateTimeOffset.UtcNow;
    public DateTimeOffset LastLoginUtc { get; set; } = DateTimeOffset.UtcNow;
}

public sealed class OtpRecord
{
    public string ChallengeId { get; set; } = Guid.NewGuid().ToString("N");
    public string Target { get; set; } = ""; // normalized email or phone
    public string Channel { get; set; } = "email"; // "email" | "phone"
    public string Purpose { get; set; } = "first_login"; // "first_login" | "reset_password" | "verify_link"
    public string CodeHash { get; set; } = "";
    public DateTimeOffset ExpiresAtUtc { get; set; }
    public int FailedAttempts { get; set; }
    public bool Consumed { get; set; }
}

public sealed record RegisterRequest(
    string DisplayName,
    string? Email,
    string? PhoneNumber,
    string Password,
    string? SamsungAccount,
    string? GoogleAccount,
    string? DeviceId,
    string? DeviceFingerprint
);

public sealed record LoginPasswordRequest(
    string Identifier, // email, phone, google email, or samsung account
    string Password,
    string? DeviceFingerprint
);

public sealed record OAuthSignInRequest(
    string Provider, // "google" | "samsung"
    string AccountIdentifier,
    string? DisplayName,
    string? IdToken, // Optional real OAuth JWT when configured
    string? DeviceId,
    string? DeviceFingerprint
);

public sealed record SendOtpRequest(
    string Target,
    string Channel, // "email" | "phone"
    string Purpose  // "first_login" | "reset_password" | "verify_link"
);

public sealed record VerifyOtpLoginRequest(
    string ChallengeId,
    string Target,
    string Code,
    string? DeviceFingerprint
);

public sealed record ResetPasswordOtpRequest(
    string ChallengeId,
    string Target,
    string Code,
    string NewPassword
);

public sealed record LinkIdentitiesRequest(
    string? SamsungAccount,
    string? GoogleAccount,
    string? Email,
    string? PhoneNumber,
    string? DeviceId,
    string? DeviceModel,
    string? DeviceFingerprint,
    string? PreferredPerfMode
);

public sealed record GeminiChatRequest(
    string Message,
    string? DeviceId,
    string? PreviousInteractionId,
    bool WeakDeviceMode = false
);

public sealed record GeminiDiagnoseRequest(
    string Symptom,
    string? DeviceId,
    string? ImageBase64,
    string? ImageMimeType
);

public sealed record GeminiPersonalizeTipRequest(
    string TipId,
    string? DeviceId,
    bool WeakDeviceMode = false
);

public sealed record GeminiDiagnosisResult(
    string Summary,
    string[] SuspectedBatteryDrainers,
    string[] RecommendedSteps,
    string GoodLockAdvice,
    string[] RecommendedActionIds,
    string Mode,
    bool GeminiConfigured,
    string? ModelUsed,
    string? InteractionId
);
