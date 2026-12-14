# Galaxy Tips Hub — Liquid Glass Samsung Guide & Gemini AI Copilot

Ứng dụng web PWA tối ưu cho thiết bị **Samsung Galaxy (tầm trung đến cao cấp)**, giao diện **Liquid Glass Trắng–Xanh**, hiệu ứng giọt nước chạm bất kỳ đâu, vuốt giữ thanh điều hướng chuyển tab, hỗ trợ **chế độ Máy Yếu (không giật lag / không crash)**, liên kết trực tiếp **Good Lock / Settings + Fallback Galaxy Store / CH Play / APK**, hệ thống **Auth + OTP + Liên kết 4 tài khoản trên thiết bị**, và tích hợp **Gemini Interactions API v1**.

## Tính năng chính

1. **Mẹo Samsung & Chống hao pin thu thập dữ liệu (Google & Samsung)**:
   - Tắt *Samsung Customization Service*, *Gửi dữ liệu chẩn đoán*, *Thông tin tiếp thị*.
   - Tắt *Google Usage & Diagnostics*, *Xóa ID quảng cáo*, *Quét Wi-Fi / Bluetooth nền* & *Quét thiết bị lân cận*.
   - Thiết lập *Deep Sleeping Apps*, *Modes & Routines* tự động, *RAM Plus* & *Animation 0.5x* cho máy yếu.
2. **Good Lock Full Tutorial & Bảng máy hỗ trợ**:
   - Đầy đủ hướng dẫn *Home Up, QuickStar, NavStar, Theme Park, One Hand Operation+, Sound Assistant, Battery/Thermal Guardian*.
   - Phân loại thiết bị hỗ trợ Good Lock đầy đủ vs một phần / **Fine Lock + OHO+** cho dòng One UI Core / máy RAM 4GB.
3. **Nút "Mở ngay" liên kết trực tiếp thiết bị**:
   - Gọi Android `intent://` / `samsungapps://` mở thẳng app trên máy.
   - Nếu máy chưa cài (hoặc chạy trên PC), tự mở **Liquid Glass Fallback Sheet** dẫn sang **Galaxy Store**, **CH Play**, **APKMirror chính chủ** và đường dẫn Cài đặt thủ công.
4. **Hiệu ứng Liquid Glass & Tối ưu máy yếu**:
   - Chạm bất kỳ đâu để tạo hiệu ứng giọt nước kính lỏng (DOM pool giới hạn, không rò bộ nhớ).
   - **Chạm giữ & kéo ngang** trên thanh điều hướng đáy để lướt qua lại giữa 5 tab.
   - Tự động phát hiện RAM/CPU hoặc bật thủ công chế độ **Máy Yếu (Lite)** tắt blur nặng để chống crash.
5. **Tài khoản Bảo mật & Liên kết 4 danh tính trên thiết bị**:
   - Đăng ký/đăng nhập bằng **Google Account, Samsung Account, Email, Số điện thoại**.
   - Băm mật khẩu **PBKDF2-SHA256**, tạo **OTP 6 số** (CSPRNG) cho đăng nhập lần đầu & quên mật khẩu.
   - Gắn kết cả 4 danh tính (**Samsung + Google + Email + SĐT**) với chữ ký thiết bị cục bộ.
6. **Gemini API Integration (`v1/interactions`)**:
   - **Galaxy AI Copilot (`gemini-4-hydrogen`, Streaming SSE)**: Tư vấn trực tiếp theo đúng dòng máy đang chọn và gắn nút **Mở ngay**.
   - **Chẩn đoán Ảnh Pin / Cài đặt (`gemini-4-hydrogen`, Multimodal + Structured Output JSON)**: Nén ảnh an toàn trên client, phân tích dịch vụ gây hao pin và xuất checklist kèm nút Mở ngay.
   - **Tùy biến mẹo theo máy (`gemini-3.5-flash-lite`)**: Điều chỉnh mẹo nhanh theo RAM/One UI của máy.

## Chạy ứng dụng

```powershell
# (Tùy chọn) Gắn Gemini API Key để bật Live Gemini 4 Hydrogen
$env:GEMINI_API_KEY="YOUR_GEMINI_API_KEY"

dotnet run --urls "http://localhost:5188"
```

Mở trình duyệt tại `http://localhost:5188`.

### Biến môi trường tùy chọn (Production)
- `GEMINI_API_KEY`: Kích hoạt gọi trực tiếp `https://generativelanguage.googleapis.com/v1/interactions`. Khi chưa cấu hình, ứng dụng tự động dùng chế độ gợi ý nội bộ (`local_fallback`) và ghi chú rõ ràng.
- `GOOGLE_CLIENT_ID`: Bật xác thực Google ID Token qua `oauth2.googleapis.com/tokeninfo`.
- `SMTP_HOST`, `SMTP_PORT`, `SMTP_USER`, `SMTP_PASS`: Gửi OTP qua Email thật.
- `SMS_WEBHOOK_URL`: Gửi OTP qua cổng SMS webhook thật.
- `SESSION_SECRET`: Khóa ký HMAC-SHA256 cho session token.
