using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using GalaxyTipsHub.Models;

namespace GalaxyTipsHub.Services;

public sealed class GeminiAssistantService
{
    private const string InteractionsV1Endpoint = "https://generativelanguage.googleapis.com/v1/interactions";
    private const string PrimaryModel = "gemini-4-hydrogen";
    private const string FastModel = "gemini-3.5-flash-lite";

    private readonly IHttpClientFactory _httpClientFactory;
    private readonly CatalogService _catalog;
    private readonly ILogger<GeminiAssistantService> _logger;

    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNameCaseInsensitive = true
    };

    public GeminiAssistantService(
        IHttpClientFactory httpClientFactory,
        CatalogService catalog,
        ILogger<GeminiAssistantService> logger)
    {
        _httpClientFactory = httpClientFactory;
        _catalog = catalog;
        _logger = logger;
    }

    public object GetStatus()
    {
        var configured = !string.IsNullOrWhiteSpace(GetApiKey());
        return new
        {
            geminiConfigured = configured,
            primaryModel = PrimaryModel,
            fastModel = FastModel,
            apiEndpoint = InteractionsV1Endpoint,
            features = new[]
            {
                "Galaxy AI Copilot (Streaming SSE via Interactions API v1)",
                "Multimodal Battery & Settings Screenshot Troubleshooter (Structured JSON Output)",
                "Low-End / Mid-Range Tip Personalizer (gemini-3.5-flash-lite)"
            }
        };
    }

    public async Task StreamChatAsync(
        GeminiChatRequest req,
        HttpResponse response,
        CancellationToken ct)
    {
        response.Headers.ContentType = "text/event-stream; charset=utf-8";
        response.Headers.CacheControl = "no-cache, no-transform";
        response.Headers["X-Accel-Buffering"] = "no";

        var device = _catalog.GetDeviceOrDefault(req.DeviceId);
        var apiKey = GetApiKey();

        if (string.IsNullOrWhiteSpace(apiKey))
        {
            await StreamLocalFallbackAsync(req, device, response, ct);
            return;
        }

        var systemPrompt = BuildSystemInstruction(device, req.WeakDeviceMode);
        var payload = new Dictionary<string, object?>
        {
            ["model"] = PrimaryModel,
            ["system_instruction"] = systemPrompt,
            ["input"] = req.Message.Trim(),
            ["stream"] = true
        };
        if (!string.IsNullOrWhiteSpace(req.PreviousInteractionId))
        {
            payload["previous_interaction_id"] = req.PreviousInteractionId;
        }

        var http = _httpClientFactory.CreateClient("gemini");
        using var httpReq = new HttpRequestMessage(HttpMethod.Post, InteractionsV1Endpoint);
        httpReq.Headers.Add("x-goog-api-key", apiKey);
        httpReq.Headers.Accept.Add(new MediaTypeWithQualityHeaderValue("text/event-stream"));
        httpReq.Content = new StringContent(JsonSerializer.Serialize(payload), Encoding.UTF8, "application/json");

        try
        {
            using var httpResp = await http.SendAsync(httpReq, HttpCompletionOption.ResponseHeadersRead, ct);
            if (!httpResp.IsSuccessStatusCode)
            {
                var errBody = await httpResp.Content.ReadAsStringAsync(ct);
                _logger.LogWarning("Gemini Interactions stream failed {Status}: {Body}", httpResp.StatusCode, errBody);
                await WriteSseAsync(response, "meta", new { mode = "error_fallback", geminiConfigured = true, statusCode = (int)httpResp.StatusCode }, ct);
                await StreamLocalFallbackAsync(req, device, response, ct, reason: $"Gemini API trả về mã {(int)httpResp.StatusCode}. Đã chuyển sang gợi ý nội bộ an toàn.");
                return;
            }

            await WriteSseAsync(response, "meta", new { mode = "live_gemini_api", geminiConfigured = true, model = PrimaryModel, device = device.Name }, ct);

            await using var stream = await httpResp.Content.ReadAsStreamAsync(ct);
            using var reader = new StreamReader(stream);

            var fullText = new StringBuilder();
            string? interactionId = null;

            string? line;
            while (!ct.IsCancellationRequested && (line = await reader.ReadLineAsync(ct)) is not null)
            {
                if (!line.StartsWith("data:", StringComparison.Ordinal)) continue;

                var jsonStr = line["data:".Length..].Trim();
                if (string.IsNullOrEmpty(jsonStr) || jsonStr == "[DONE]") continue;

                try
                {
                    using var doc = JsonDocument.Parse(jsonStr);
                    var root = doc.RootElement;
                    var eventType = root.TryGetProperty("event_type", out var et) ? et.GetString() : null;

                    if (eventType == "step.delta" &&
                        root.TryGetProperty("delta", out var delta) &&
                        delta.TryGetProperty("type", out var dType) &&
                        dType.GetString() == "text" &&
                        delta.TryGetProperty("text", out var dText))
                    {
                        var chunk = dText.GetString();
                        if (!string.IsNullOrEmpty(chunk))
                        {
                            fullText.Append(chunk);
                            await WriteSseAsync(response, "delta", new { text = chunk }, ct);
                        }
                    }
                    else if (eventType == "interaction.completed" &&
                             root.TryGetProperty("interaction", out var inter))
                    {
                        interactionId = inter.TryGetProperty("id", out var idEl) ? idEl.GetString() : null;
                    }
                    else if (eventType == "error" &&
                             root.TryGetProperty("error", out var errEl))
                    {
                        var msg = errEl.TryGetProperty("message", out var mEl) ? mEl.GetString() : "Lỗi stream Gemini";
                        await WriteSseAsync(response, "warning", new { message = msg }, ct);
                    }
                }
                catch
                {
                    // Ignore malformed SSE heartbeats safely
                }
            }

            var matchedActions = DetectRelevantActions(req.Message + " " + fullText.ToString());
            await WriteSseAsync(response, "done", new
            {
                interactionId,
                mode = "live_gemini_api",
                model = PrimaryModel,
                recommendedActionIds = matchedActions
            }, ct);
        }
        catch (OperationCanceledException)
        {
            // Client disconnected cleanly
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Gemini streaming error");
            await StreamLocalFallbackAsync(req, device, response, ct, reason: "Mạng không ổn định khi gọi Gemini API — dùng hướng dẫn nội bộ để không gián đoạn.");
        }
    }

    public async Task<GeminiDiagnosisResult> DiagnoseAsync(GeminiDiagnoseRequest req, CancellationToken ct)
    {
        var device = _catalog.GetDeviceOrDefault(req.DeviceId);
        var apiKey = GetApiKey();

        if (string.IsNullOrWhiteSpace(apiKey))
            return BuildLocalDiagnosis(req, device, geminiConfigured: false);

        var actionIds = _catalog.Actions.Select(a => a.Id).ToArray();
        var schema = new
        {
            type = "object",
            properties = new
            {
                summary = new { type = "string", description = "Tóm tắt chẩn đoán ngắn gọn bằng tiếng Việt theo đúng máy Samsung của người dùng." },
                suspected_battery_drainers = new
                {
                    type = "array",
                    items = new { type = "string" },
                    description = "Danh sách dịch vụ Google/Samsung hoặc nguyên nhân gây hao pin/nóng máy."
                },
                recommended_steps = new
                {
                    type = "array",
                    items = new { type = "string" },
                    description = "3-5 bước thực hiện cụ thể trên One UI Settings / Good Lock."
                },
                good_lock_advice = new { type = "string", description = "Lời khuyên Good Lock hoặc Fine Lock phù hợp với dòng máy." },
                recommended_action_ids = new
                {
                    type = "array",
                    items = new { type = "string", @enum = actionIds },
                    description = "Chọn 1-3 action ID phù hợp nhất từ danh sách để hiện nút Mở ngay."
                }
            },
            required = new[] { "summary", "suspected_battery_drainers", "recommended_steps", "good_lock_advice", "recommended_action_ids" }
        };

        var inputParts = new List<object>
        {
            new
            {
                type = "text",
                text = $"Thiết bị: {device.Name} ({device.Chipset}, {device.RamRange}, {device.OneUiVersion}, Good Lock: {device.GoodLockSupport}).\n" +
                       $"Vấn đề người dùng mô tả: {req.Symptom}\n" +
                       $"Hãy phân tích nguyên nhân hao pin (đặc biệt lưu ý telemetry/thu thập dữ liệu Google & Samsung), tối ưu hiệu năng cho máy tầm trung/yếu nếu cần, và gợi ý action ID để mở thẳng app/cài đặt."
            }
        };

        if (!string.IsNullOrWhiteSpace(req.ImageBase64))
        {
            var mime = req.ImageMimeType is "image/png" or "image/webp" ? req.ImageMimeType : "image/jpeg";
            var cleanB64 = req.ImageBase64.Contains(',') ? req.ImageBase64[(req.ImageBase64.IndexOf(',') + 1)..] : req.ImageBase64;
            inputParts.Add(new
            {
                type = "image",
                data = cleanB64,
                mime_type = mime
            });
        }

        var payload = new
        {
            model = PrimaryModel,
            system_instruction = BuildSystemInstruction(device, device.RecommendedPerfMode == "lite"),
            input = inputParts,
            response_format = new
            {
                type = "text",
                mime_type = "application/json",
                schema
            }
        };

        try
        {
            var http = _httpClientFactory.CreateClient("gemini");
            using var httpReq = new HttpRequestMessage(HttpMethod.Post, InteractionsV1Endpoint);
            httpReq.Headers.Add("x-goog-api-key", apiKey);
            httpReq.Content = new StringContent(JsonSerializer.Serialize(payload), Encoding.UTF8, "application/json");

            using var httpResp = await http.SendAsync(httpReq, ct);
            var body = await httpResp.Content.ReadAsStringAsync(ct);

            if (!httpResp.IsSuccessStatusCode)
            {
                _logger.LogWarning("Gemini diagnose API error {Status}: {Body}", httpResp.StatusCode, body);
                return BuildLocalDiagnosis(req, device, geminiConfigured: true);
            }

            var (interactionId, outputText) = ExtractInteractionText(body);
            if (string.IsNullOrWhiteSpace(outputText))
                return BuildLocalDiagnosis(req, device, geminiConfigured: true);

            using var parsed = JsonDocument.Parse(outputText);
            var root = parsed.RootElement;

            return new GeminiDiagnosisResult(
                Summary: root.GetProperty("summary").GetString() ?? "",
                SuspectedBatteryDrainers: ReadStringArray(root, "suspected_battery_drainers"),
                RecommendedSteps: ReadStringArray(root, "recommended_steps"),
                GoodLockAdvice: root.GetProperty("good_lock_advice").GetString() ?? device.GoodLockNote,
                RecommendedActionIds: ReadStringArray(root, "recommended_action_ids").Where(id => _catalog.GetAction(id) is not null).ToArray(),
                Mode: "live_gemini_api",
                GeminiConfigured: true,
                ModelUsed: PrimaryModel,
                InteractionId: interactionId
            );
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Gemini diagnose parse/network exception; using safe fallback.");
            return BuildLocalDiagnosis(req, device, geminiConfigured: true);
        }
    }

    public async Task<object> PersonalizeTipAsync(GeminiPersonalizeTipRequest req, CancellationToken ct)
    {
        var tip = _catalog.Tips.FirstOrDefault(t => t.Id == req.TipId) ?? _catalog.Tips[0];
        var device = _catalog.GetDeviceOrDefault(req.DeviceId);
        var apiKey = GetApiKey();

        if (string.IsNullOrWhiteSpace(apiKey))
        {
            var fallbackNote = device.GoodLockSupport == "finelock"
                ? $"Trên {device.Name} ({device.RamRange}), hãy ưu tiên bật Chế độ Máy Yếu (Lite) và dùng Fine Lock / One Hand Operation+ thay vì Good Lock nặng nền."
                : $"Trên {device.Name} ({device.OneUiVersion}), mẹo '{tip.Title}' tương thích hoàn toàn. Nếu bạn cần tiết kiệm pin tối đa, hãy kết hợp Deep Sleeping Apps.";

            return new
            {
                tipId = tip.Id,
                deviceName = device.Name,
                mode = "local_fallback",
                geminiConfigured = false,
                modelUsed = (string?)null,
                personalizedAdvice = fallbackNote,
                extraChecklist = tip.Steps.Select(s => s.Title).ToArray()
            };
        }

        var schema = new
        {
            type = "object",
            properties = new
            {
                personalized_advice = new { type = "string" },
                extra_checklist = new { type = "array", items = new { type = "string" } }
            },
            required = new[] { "personalized_advice", "extra_checklist" }
        };

        var payload = new
        {
            model = FastModel,
            system_instruction = "Bạn là chuyên gia tối ưu Samsung One UI & Good Lock. Trả lời tiếng Việt ngắn gọn, thực tế, không bịa đặt menu không có trên thiết bị.",
            input = $"Hãy điều chỉnh mẹo '{tip.Title}' ({tip.Summary}) riêng cho thiết bị {device.Name} ({device.Chipset}, {device.RamRange}, {device.OneUiVersion}, Good Lock: {device.GoodLockSupport}, Chế độ máy yếu: {req.WeakDeviceMode}).",
            response_format = new
            {
                type = "text",
                mime_type = "application/json",
                schema
            }
        };

        try
        {
            var http = _httpClientFactory.CreateClient("gemini");
            using var httpReq = new HttpRequestMessage(HttpMethod.Post, InteractionsV1Endpoint);
            httpReq.Headers.Add("x-goog-api-key", apiKey);
            httpReq.Content = new StringContent(JsonSerializer.Serialize(payload), Encoding.UTF8, "application/json");

            using var httpResp = await http.SendAsync(httpReq, ct);
            var body = await httpResp.Content.ReadAsStringAsync(ct);
            if (!httpResp.IsSuccessStatusCode)
                throw new InvalidOperationException($"Status {(int)httpResp.StatusCode}");

            var (_, outputText) = ExtractInteractionText(body);
            using var doc = JsonDocument.Parse(outputText ?? "{}");
            return new
            {
                tipId = tip.Id,
                deviceName = device.Name,
                mode = "live_gemini_api",
                geminiConfigured = true,
                modelUsed = FastModel,
                personalizedAdvice = doc.RootElement.TryGetProperty("personalized_advice", out var adv) ? adv.GetString() : tip.Summary,
                extraChecklist = ReadStringArray(doc.RootElement, "extra_checklist")
            };
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "PersonalizeTipAsync failed; returning local guidance.");
            return new
            {
                tipId = tip.Id,
                deviceName = device.Name,
                mode = "local_fallback",
                geminiConfigured = true,
                modelUsed = FastModel,
                personalizedAdvice = $"{device.Name}: {device.GoodLockNote} Thực hiện đủ {tip.Steps.Length} bước trong hướng dẫn để đạt mức tiết kiệm {tip.BatterySavingEstimate}.",
                extraChecklist = tip.Steps.Select(s => s.Title).ToArray()
            };
        }
    }

    private async Task StreamLocalFallbackAsync(
        GeminiChatRequest req,
        DeviceProfile device,
        HttpResponse response,
        CancellationToken ct,
        string? reason = null)
    {
        await WriteSseAsync(response, "meta", new
        {
            mode = "local_fallback",
            geminiConfigured = !string.IsNullOrWhiteSpace(GetApiKey()),
            device = device.Name
        }, ct);

        var q = req.Message.ToLowerInvariant();
        var sb = new StringBuilder();
        if (!string.IsNullOrWhiteSpace(reason))
            sb.AppendLine($"ℹ️ {reason}\n");
        else
            sb.AppendLine("ℹ️ Chế độ Trợ lý Nội bộ (hãy thiết lập biến môi trường `GEMINI_API_KEY` trên server để mở khóa Gemini 4 Hydrogen trực tiếp):\n");

        sb.AppendLine($"📱 **Thiết bị đang chọn:** {device.Name} ({device.OneUiVersion} • {device.RamRange})");
        sb.AppendLine($"🧩 **Hỗ trợ Good Lock:** {device.GoodLockNote}\n");

        if (q.Contains("pin") || q.Contains("google") || q.Contains("dữ liệu") || q.Contains("nóng"))
        {
            sb.AppendLine("**Gợi ý chống hao pin do Google & Samsung thu thập dữ liệu:**");
            sb.AppendLine("1. Tắt **Dịch vụ tùy chỉnh (Customization Service)** & **Gửi dữ liệu chẩn đoán** trong Cài đặt → Bảo mật & Quyền riêng tư.");
            sb.AppendLine("2. Tắt **Google Sử dụng & Chẩn đoán** và **Xóa ID Quảng cáo** trong Cài đặt → Google.");
            sb.AppendLine("3. Tắt **Quét Wi-Fi / Quét Bluetooth** & **Quét thiết bị lân cận** để giảm wakelock nền.");
            sb.AppendLine("4. Đưa app ít dùng vào **Ứng dụng ngủ sâu (Deep Sleep)**.");
        }
        else if (q.Contains("good lock") || q.Contains("home up") || q.Contains("theme") || q.Contains("mượt"))
        {
            sb.AppendLine("**Gợi ý Good Lock & Mượt hóa One UI:**");
            sb.AppendLine($"• Module đề xuất cho {device.Name}: {string.Join(", ", device.SupportedModules)}.");
            sb.AppendLine("• Nếu Galaxy Store không hiện Good Lock, dùng nút **Mở ngay → CH Play (Fine Lock)** bên dưới.");
            sb.AppendLine("• Với máy RAM 4GB–6GB, chỉnh Animation Scale `0.5x` và dùng Home Up kiểu `List` thay cho `Stack`.");
        }
        else
        {
            sb.AppendLine("**Đề xuất nhanh cho máy của bạn:**");
            sb.AppendLine("• Dùng tab **Chống Hao Pin** để tắt thu thập dữ liệu ngầm của Google & Samsung.");
            sb.AppendLine("• Dùng tab **Good Lock** để tùy biến thanh điều hướng & Quick Panel kính trắng-xanh.");
            sb.AppendLine("• Dùng tab **Tài Khoản** để liên kết Samsung Account + Google + Email + SĐT ngay trên thiết bị.");
        }

        var text = sb.ToString();
        for (var i = 0; i < text.Length; i += 24)
        {
            var chunk = text.Substring(i, Math.Min(24, text.Length - i));
            await WriteSseAsync(response, "delta", new { text = chunk }, ct);
            await Task.Delay(12, ct);
        }

        await WriteSseAsync(response, "done", new
        {
            interactionId = (string?)null,
            mode = "local_fallback",
            recommendedActionIds = DetectRelevantActions(req.Message + " " + device.GoodLockSupport)
        }, ct);
    }

    private GeminiDiagnosisResult BuildLocalDiagnosis(GeminiDiagnoseRequest req, DeviceProfile device, bool geminiConfigured)
    {
        var actions = DetectRelevantActions(req.Symptom + " " + device.GoodLockSupport);
        return new GeminiDiagnosisResult(
            Summary: $"Chẩn đoán nội bộ cho {device.Name} ({device.OneUiVersion}): phát hiện nguy cơ hao pin từ dịch vụ đồng bộ/quét nền và hiệu ứng đồ họa chưa tối ưu.",
            SuspectedBatteryDrainers:
            [
                "Google Play Services (Sử dụng & Chẩn đoán + Quét vị trí Wi-Fi/Bluetooth)",
                "Samsung Customization Service & Gửi dữ liệu chẩn đoán nền",
                "Ứng dụng mạng xã hội/TMĐT chưa đưa vào Ngủ sâu (Deep Sleep)"
            ],
            RecommendedSteps:
            [
                "Mở Quyền riêng tư Samsung → Tắt Dịch vụ tùy chỉnh & Thông tin tiếp thị.",
                "Mở Cài đặt Google → Tắt Sử dụng & Chẩn đoán và Xóa ID quảng cáo.",
                "Mở Chăm sóc thiết bị → Giới hạn sử dụng nền → Đưa app ít dùng vào Deep Sleep.",
                device.GoodLockSupport == "finelock"
                    ? "Máy thuộc nhóm tối ưu RAM: bật chế độ Lite trên web và cài Fine Lock + One Hand Operation+."
                    : "Cài Battery Guardian & Thermal Guardian trong Good Guardians để hạ ngưỡng nhiệt -2°C."
            ],
            GoodLockAdvice: device.GoodLockNote,
            RecommendedActionIds: actions,
            Mode: "local_fallback",
            GeminiConfigured: geminiConfigured,
            ModelUsed: null,
            InteractionId: null
        );
    }

    private string BuildSystemInstruction(DeviceProfile device, bool weakDeviceMode)
    {
        var validActions = string.Join(", ", _catalog.Actions.Select(a => $"{a.Id} ({a.AppName})"));
        return $"""
            Bạn là trợ lý chuyên gia Samsung Galaxy One UI & Good Lock của ứng dụng Galaxy Tips Hub.
            Thiết bị hiện tại của người dùng: {device.Name} | Chip: {device.Chipset} | RAM: {device.RamRange} | {device.OneUiVersion}.
            Hỗ trợ Good Lock: {device.GoodLockSupport} ({device.GoodLockNote}).
            Chế độ máy yếu (Lite): {(weakDeviceMode ? "Đang BẬT" : "Không")}.
            Các actionId có sẵn để tạo nút Mở Ngay: {validActions}.
            Quy tắc trả lời:
            - Trả lời bằng tiếng Việt rõ ràng, thân thiện, đúng đường dẫn thực tế trên Samsung One UI.
            - Khi người dùng hỏi về hao pin / Google & Samsung thu thập dữ liệu: chỉ rõ cách tắt Samsung Customization Service, Diagnostic Data, Marketing Info, Google Usage & Diagnostics, Ads ID, Wi-Fi/Bluetooth scanning, Nearby Device Scanning và Deep Sleeping Apps.
            - Khi hỏi về Good Lock: luôn kiểm tra khả năng tương thích của {device.Name}; nếu là dòng A15/Core thì gợi ý Fine Lock + One Hand Operation+.
            - Không bao giờ bịa đặt tên menu không tồn tại trên Samsung.
            """;
    }

    private string[] DetectRelevantActions(string text)
    {
        var lower = text.ToLowerInvariant();
        var ids = new List<string>();
        if (lower.Contains("good lock") || lower.Contains("finelock") || lower.Contains("tùy biến"))
            ids.Add(lower.Contains("finelock") ? "fine-lock" : "good-lock");
        if (lower.Contains("google") || lower.Contains("quảng cáo") || lower.Contains("chẩn đoán"))
            ids.Add("google-privacy");
        if (lower.Contains("samsung") || lower.Contains("tùy chỉnh") || lower.Contains("quyền riêng tư"))
            ids.Add("samsung-privacy");
        if (lower.Contains("quét") || lower.Contains("wi-fi") || lower.Contains("bluetooth") || lower.Contains("vị trí"))
            ids.Add("location-scanning");
        if (lower.Contains("pin") || lower.Contains("ngủ sâu") || lower.Contains("ram"))
            ids.Add("device-care");
        if (lower.Contains("home up") || lower.Contains("đa nhiệm"))
            ids.Add("home-up");
        if (lower.Contains("quickstar") || lower.Contains("quick panel"))
            ids.Add("quickstar");

        if (ids.Count == 0)
            ids.AddRange(["samsung-privacy", "google-privacy", "good-lock"]);

        return ids.Distinct().Take(3).ToArray();
    }

    private static (string? InteractionId, string? OutputText) ExtractInteractionText(string json)
    {
        using var doc = JsonDocument.Parse(json);
        var root = doc.RootElement;
        var interactionId = root.TryGetProperty("id", out var idEl) ? idEl.GetString() : null;
        if (!root.TryGetProperty("steps", out var steps) || steps.ValueKind != JsonValueKind.Array)
            return (interactionId, null);

        var sb = new StringBuilder();
        foreach (var step in steps.EnumerateArray())
        {
            if (step.TryGetProperty("type", out var t) && t.GetString() == "model_output" &&
                step.TryGetProperty("content", out var content) && content.ValueKind == JsonValueKind.Array)
            {
                foreach (var item in content.EnumerateArray())
                {
                    if (item.TryGetProperty("type", out var ct) && ct.GetString() == "text" &&
                        item.TryGetProperty("text", out var txt))
                    {
                        sb.Append(txt.GetString());
                    }
                }
            }
        }
        return (interactionId, sb.ToString());
    }

    private static string[] ReadStringArray(JsonElement root, string prop)
    {
        if (!root.TryGetProperty(prop, out var arr) || arr.ValueKind != JsonValueKind.Array)
            return [];
        return arr.EnumerateArray()
            .Select(x => x.GetString())
            .Where(s => !string.IsNullOrWhiteSpace(s))
            .Cast<string>()
            .ToArray();
    }

    private static async Task WriteSseAsync(HttpResponse response, string eventName, object payload, CancellationToken ct)
    {
        var json = JsonSerializer.Serialize(payload);
        var formatted = $"event: {eventName}\ndata: {json}\n\n";
        await response.WriteAsync(formatted, ct);
        await response.Body.FlushAsync(ct);
    }

    private static string? GetApiKey() =>
        Environment.GetEnvironmentVariable("GEMINI_API_KEY")
        ?? Environment.GetEnvironmentVariable("GOOGLE_API_KEY");
}
