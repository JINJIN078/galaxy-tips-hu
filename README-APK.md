# Đóng gói Galaxy Tips Hub thành file APK

Thư mục `android-app/` là dự án Android Studio / Gradle thuần (không phụ thuộc thư viện nặng ngoài Android SDK), tích hợp:
- Giao diện Liquid Glass trắng–xanh và kho dữ liệu offline (`assets/www/data/catalog.json`) chạy **100% không cần mạng** cho toàn bộ mẹo Samsung, ảnh minh họa SVG, tutorial Good Lock và bảng máy hỗ trợ.
- Cầu nối native `GalaxyNativeBridge` trong [MainActivity.java](app/src/main/java/com/galaxytipshub/app/MainActivity.java) giúp nút **Mở ngay** gọi thẳng **Good Lock**, **Fine Lock**, **One Hand Operation+**, **Cài đặt Quyền riêng tư / Vị trí / Nhà phát triển**, hoặc mở trực tiếp **Galaxy Store / CH Play / APKMirror** nếu máy chưa cài.
- Tùy chọn nhập địa chỉ Backend API (`http://<IP>:5188` hoặc link `https://...`) trong tab **Tài Khoản** để dùng **Gemini 4 Hydrogen** và **OTP Server** trên điện thoại.

## Vì sao chưa có file `.apk` biên dịch sẵn ngay tại chỗ?
Máy Windows hiện tại có sẵn **Java JDK 27** và **.NET 10 (ASP.NET/Desktop)**, nhưng chưa cài **Android SDK** (`android.jar`, `aapt2`, `d8`, `apksigner`), **Gradle** hoặc **.NET Android workload**. Để tạo ra file `.apk` cài được lên điện thoại Samsung, dùng một trong hai cách sau:

### Cách 1: Xuất file `.apk` tự động trên GitHub (không cần cài Android Studio)
1. Đưa thư mục dự án `galaxy-tips-hub` lên một repository GitHub.
2. GitHub Actions ([build-apk.yml](../.github/workflows/build-apk.yml)) sẽ tự chạy `gradle assembleDebug assembleRelease` trên Ubuntu runner.
3. Vào tab **Actions** → chọn lần chạy mới nhất → tải gói artifact **`GalaxyTipsHub-APK`** để lấy file `.apk` cài trực tiếp vào Samsung.

### Cách 2: Tự build `.apk` ngay trên Windows (qua Android Studio)
1. Cài **Android Studio** (có sẵn Android SDK Platform 35 + Build-Tools 35 + Gradle).
2. Nếu có chỉnh sửa giao diện web trong `wwwroot/`, chạy lại:
   ```powershell
   .\sync-android-assets.ps1
   ```
3. Mở thư mục `android-app` bằng **Android Studio** → bấm **Build → Build Bundle(s) / APK(s) → Build APK(s)**.
4. Lấy file `.apk` tại `android-app/app/build/outputs/apk/debug/app-debug.apk` (hoặc `release/`).
