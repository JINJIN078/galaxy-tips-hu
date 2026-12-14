using System.Text.Json;
using GalaxyTipsHub.Models;
using GalaxyTipsHub.Services;

var builder = WebApplication.CreateBuilder(args);

builder.WebHost.ConfigureKestrel(opts =>
{
    opts.Limits.MaxRequestBodySize = 8 * 1024 * 1024; // 8 MB max (safe for screenshot diagnosis)
});

builder.Services.ConfigureHttpJsonOptions(opts =>
{
    opts.SerializerOptions.PropertyNamingPolicy = JsonNamingPolicy.CamelCase;
});

builder.Services.AddHttpClient("gemini", client =>
{
    client.Timeout = TimeSpan.FromSeconds(60);
});
builder.Services.AddHttpClient();

builder.Services.AddSingleton<CatalogService>();
builder.Services.AddSingleton<AuthSecurityService>();
builder.Services.AddSingleton<GeminiAssistantService>();

var app = builder.Build();

// Global crash-proof exception boundary & security headers
app.Use(async (ctx, next) =>
{
    ctx.Response.Headers["X-Content-Type-Options"] = "nosniff";
    ctx.Response.Headers["X-Frame-Options"] = "DENY";
    ctx.Response.Headers["Referrer-Policy"] = "strict-origin-when-cross-origin";
    ctx.Response.Headers["Permissions-Policy"] = "camera=(), microphone=(), geolocation=()";
    ctx.Response.Headers["Content-Security-Policy"] =
        "default-src 'self'; " +
        "script-src 'self'; " +
        "style-src 'self' 'unsafe-inline'; " +
        "img-src 'self' data: blob:; " +
        "connect-src 'self'; " +
        "font-src 'self' data:; " +
        "object-src 'none'; " +
        "base-uri 'self'; " +
        "frame-ancestors 'none'";

    try
    {
        await next();
    }
    catch (BadHttpRequestException ex)
    {
        if (!ctx.Response.HasStarted)
        {
            ctx.Response.StatusCode = 400;
            await ctx.Response.WriteAsJsonAsync(new { ok = false, message = $"Yêu cầu không hợp lệ: {ex.Message}" });
        }
    }
    catch (Exception ex)
    {
        app.Logger.LogError(ex, "Unhandled exception on {Path}", ctx.Request.Path);
        if (!ctx.Response.HasStarted)
        {
            ctx.Response.StatusCode = 500;
            await ctx.Response.WriteAsJsonAsync(new { ok = false, message = "Hệ thống gặp sự cố tạm thời nhưng đã được bảo vệ an toàn. Vui lòng thử lại." });
        }
    }
});

app.UseDefaultFiles();
app.UseStaticFiles(new StaticFileOptions
{
    OnPrepareResponse = ctx =>
    {
        if (ctx.File.Name == "sw.js")
        {
            ctx.Context.Response.Headers.CacheControl = "no-cache";
        }
        else if (ctx.File.Name.EndsWith(".html", StringComparison.OrdinalIgnoreCase))
        {
            ctx.Context.Response.Headers.CacheControl = "no-cache";
        }
        else
        {
            ctx.Context.Response.Headers.CacheControl = "public,max-age=3600";
        }
    }
});

app.MapGet("/health", () => Results.Ok(new
{
    status = "ok",
    app = "Galaxy Tips Hub",
    timestampUtc = DateTimeOffset.UtcNow
}));

// ---- Catalog (Samsung Devices, Tips, Good Lock Modules, Real Action Links) ----
app.MapGet("/api/catalog", (CatalogService catalog) => Results.Ok(new
{
    devices = catalog.Devices,
    tips = catalog.Tips,
    goodLockModules = catalog.GoodLockModules,
    actions = catalog.Actions
}));

// ---- Auth, OTP & On-Device 4-Way Identity Linking ----
app.MapGet("/api/auth/providers", (AuthSecurityService auth) =>
    Results.Ok(auth.GetProviderCapabilities()));

app.MapPost("/api/auth/register", async (RegisterRequest req, AuthSecurityService auth) =>
{
    var (ok, msg, payload) = await auth.RegisterAsync(req);
    return ok ? Results.Ok(new { ok = true, message = msg, data = payload })
              : Results.BadRequest(new { ok = false, message = msg });
});

app.MapPost("/api/auth/login", async (LoginPasswordRequest req, AuthSecurityService auth) =>
{
    var (ok, msg, payload) = await auth.LoginWithPasswordAsync(req);
    return ok ? Results.Ok(new { ok = true, message = msg, data = payload })
              : Results.BadRequest(new { ok = false, message = msg });
});

app.MapPost("/api/auth/oauth", async (OAuthSignInRequest req, AuthSecurityService auth) =>
{
    var (ok, msg, payload) = await auth.OAuthSignInAsync(req);
    return ok ? Results.Ok(new { ok = true, message = msg, data = payload })
              : Results.BadRequest(new { ok = false, message = msg });
});

app.MapPost("/api/auth/otp/send", async (SendOtpRequest req, AuthSecurityService auth) =>
{
    var (ok, msg, payload) = await auth.SendOtpAsync(req);
    return ok ? Results.Ok(new { ok = true, message = msg, data = payload })
              : Results.BadRequest(new { ok = false, message = msg });
});

app.MapPost("/api/auth/otp/verify-login", async (VerifyOtpLoginRequest req, AuthSecurityService auth) =>
{
    var (ok, msg, payload) = await auth.VerifyOtpLoginAsync(req);
    return ok ? Results.Ok(new { ok = true, message = msg, data = payload })
              : Results.BadRequest(new { ok = false, message = msg });
});

app.MapPost("/api/auth/otp/reset-password", async (ResetPasswordOtpRequest req, AuthSecurityService auth) =>
{
    var (ok, msg) = await auth.ResetPasswordWithOtpAsync(req);
    return ok ? Results.Ok(new { ok = true, message = msg })
              : Results.BadRequest(new { ok = false, message = msg });
});

app.MapGet("/api/auth/me", async (HttpRequest httpReq, AuthSecurityService auth) =>
{
    var profile = await auth.GetProfileAsync(httpReq.Headers.Authorization.ToString());
    return profile is not null
        ? Results.Ok(new { ok = true, user = profile })
        : Results.Unauthorized();
});

app.MapPost("/api/auth/link-identities", async (HttpRequest httpReq, LinkIdentitiesRequest req, AuthSecurityService auth) =>
{
    var (ok, msg, payload) = await auth.LinkIdentitiesOnDeviceAsync(httpReq.Headers.Authorization.ToString(), req);
    return ok ? Results.Ok(new { ok = true, message = msg, data = payload })
              : Results.BadRequest(new { ok = false, message = msg });
});

// ---- Gemini API Features (Interactions API v1) ----
app.MapGet("/api/gemini/status", (GeminiAssistantService gemini) =>
    Results.Ok(gemini.GetStatus()));

app.MapPost("/api/gemini/chat/stream", async (GeminiChatRequest req, HttpResponse resp, GeminiAssistantService gemini, CancellationToken ct) =>
{
    if (string.IsNullOrWhiteSpace(req.Message))
    {
        resp.StatusCode = 400;
        await resp.WriteAsJsonAsync(new { ok = false, message = "Vui lòng nhập câu hỏi cho Galaxy AI." }, ct);
        return;
    }
    await gemini.StreamChatAsync(req, resp, ct);
});

app.MapPost("/api/gemini/diagnose", async (GeminiDiagnoseRequest req, GeminiAssistantService gemini, CancellationToken ct) =>
{
    if (string.IsNullOrWhiteSpace(req.Symptom) && string.IsNullOrWhiteSpace(req.ImageBase64))
        return Results.BadRequest(new { ok = false, message = "Vui lòng nhập mô tả lỗi pin/máy hoặc đính kèm ảnh chụp màn hình." });

    if (!string.IsNullOrWhiteSpace(req.ImageBase64) && req.ImageBase64.Length > 7_500_000)
        return Results.BadRequest(new { ok = false, message = "Ảnh tải lên quá lớn (tối đa ~5MB). Hãy nén nhẹ ảnh trước khi gửi." });

    var result = await gemini.DiagnoseAsync(req, ct);
    return Results.Ok(new { ok = true, diagnosis = result });
});

app.MapPost("/api/gemini/personalize-tip", async (GeminiPersonalizeTipRequest req, GeminiAssistantService gemini, CancellationToken ct) =>
{
    var result = await gemini.PersonalizeTipAsync(req, ct);
    return Results.Ok(new { ok = true, result });
});

app.Run();
