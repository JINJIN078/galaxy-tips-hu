using GalaxyTipsHub.Models;

namespace GalaxyTipsHub.Services;

public sealed class CatalogService
{
    public IReadOnlyList<DeviceProfile> Devices { get; }
    public IReadOnlyList<ActionTarget> Actions { get; }
    public IReadOnlyList<GoodLockModule> GoodLockModules { get; }
    public IReadOnlyList<TipItem> Tips { get; }

    public CatalogService()
    {
        Devices = BuildDevices();
        Actions = BuildActions();
        GoodLockModules = BuildGoodLockModules();
        Tips = BuildTips();
    }

    public DeviceProfile GetDeviceOrDefault(string? deviceId) =>
        Devices.FirstOrDefault(d => string.Equals(d.Id, deviceId, StringComparison.OrdinalIgnoreCase))
        ?? Devices.First(d => d.Id == "galaxy-a55");

    public ActionTarget? GetAction(string actionId) =>
        Actions.FirstOrDefault(a => string.Equals(a.Id, actionId, StringComparison.OrdinalIgnoreCase));

    private static IReadOnlyList<DeviceProfile> BuildDevices() =>
    [
        new("galaxy-s25-ultra", "Galaxy S25 Ultra", "Galaxy S", "flagship",
            "Snapdragon 8 Elite for Galaxy", "12GB – 16GB RAM", "One UI 7 / 8", "full",
            "Hỗ trợ đầy đủ 100% Good Lock & Camera Assistant từ Galaxy Store.",
            "liquid", ["home-up", "quickstar", "navstar", "theme-park", "oho-plus", "sound-assistant", "camera-assistant", "battery-guardian"]),

        new("galaxy-s25-plus", "Galaxy S25 / S25+", "Galaxy S", "flagship",
            "Snapdragon 8 Elite for Galaxy", "12GB RAM", "One UI 7 / 8", "full",
            "Hỗ trợ đầy đủ 100% Good Lock, Good Guardians & hiệu ứng kính lỏng mượt 120Hz.",
            "liquid", ["home-up", "quickstar", "navstar", "theme-park", "oho-plus", "sound-assistant", "camera-assistant", "battery-guardian"]),

        new("galaxy-s24-ultra", "Galaxy S24 Ultra", "Galaxy S", "flagship",
            "Snapdragon 8 Gen 3 for Galaxy", "12GB RAM", "One UI 6.1 – 7", "full",
            "Hỗ trợ đầy đủ Good Lock chính chủ + Galaxy AI + Camera Assistant.",
            "liquid", ["home-up", "quickstar", "navstar", "theme-park", "oho-plus", "sound-assistant", "camera-assistant", "battery-guardian"]),

        new("galaxy-s24", "Galaxy S24 / S24+", "Galaxy S", "flagship",
            "Exynos 2400 / Snapdragon 8 Gen 3", "8GB – 12GB RAM", "One UI 6.1 – 7", "full",
            "Hỗ trợ đầy đủ Good Lock; nên bật Thermal Guardian nếu dùng 5G ngoài trời.",
            "liquid", ["home-up", "quickstar", "navstar", "theme-park", "oho-plus", "sound-assistant", "camera-assistant", "battery-guardian"]),

        new("galaxy-s23-ultra", "Galaxy S23 / S23 Ultra", "Galaxy S", "flagship",
            "Snapdragon 8 Gen 2 for Galaxy", "8GB – 12GB RAM", "One UI 6.1 – 7", "full",
            "Hỗ trợ đầy đủ Good Lock & Good Guardians rất ổn định và mát máy.",
            "liquid", ["home-up", "quickstar", "navstar", "theme-park", "oho-plus", "sound-assistant", "camera-assistant", "battery-guardian"]),

        new("galaxy-z-fold6", "Galaxy Z Fold6 / Z Fold5", "Galaxy Z Fold", "flagship",
            "Snapdragon 8 Gen 3 / Gen 2", "12GB RAM", "One UI 6.1.1 – 7", "full",
            "Hỗ trợ đầy đủ Good Lock + MultiStar tối ưu màn hình gập & Taskbar.",
            "liquid", ["home-up", "quickstar", "navstar", "theme-park", "oho-plus", "sound-assistant", "camera-assistant", "battery-guardian"]),

        new("galaxy-z-flip6", "Galaxy Z Flip6 / Z Flip5", "Galaxy Z Flip", "flagship",
            "Snapdragon 8 Gen 3 / Gen 2", "8GB – 12GB RAM", "One UI 6.1.1 – 7", "full",
            "Hỗ trợ đầy đủ Good Lock + MultiStar (mở mọi app trên màn hình phụ Cover Screen).",
            "liquid", ["home-up", "quickstar", "navstar", "theme-park", "oho-plus", "sound-assistant", "battery-guardian"]),

        new("galaxy-tab-s10", "Galaxy Tab S10 / Tab S9 Series", "Galaxy Tab S", "flagship",
            "Dimensity 9300+ / Snapdragon 8 Gen 2", "8GB – 16GB RAM", "One UI 6.1 – 7", "full",
            "Hỗ trợ Good Lock đầy đủ cho giao diện DeX, MultiStar & Home Up.",
            "liquid", ["home-up", "quickstar", "navstar", "theme-park", "oho-plus", "sound-assistant", "battery-guardian"]),

        new("galaxy-s24-fe", "Galaxy S24 FE / S23 FE", "Galaxy S FE", "upper-mid",
            "Exynos 2400e / Exynos 2200", "8GB RAM", "One UI 6.1 – 7", "full",
            "Cận cao cấp hỗ trợ đầy đủ Good Lock; tối ưu tắt dịch vụ ngầm giúp pin trâu hơn rõ rệt.",
            "liquid", ["home-up", "quickstar", "navstar", "theme-park", "oho-plus", "sound-assistant", "camera-assistant", "battery-guardian"]),

        new("galaxy-a55", "Galaxy A55 5G", "Galaxy A", "upper-mid",
            "Exynos 1480 (AMD Xclipse GPU)", "8GB – 12GB RAM", "One UI 6.1 – 7", "full",
            "Tầm trung cao cấp hỗ trợ Good Lock đầy đủ (trừ một số tính năng Camera Pro).",
            "balanced", ["home-up", "quickstar", "navstar", "theme-park", "oho-plus", "sound-assistant", "camera-assistant", "battery-guardian"]),

        new("galaxy-a54", "Galaxy A54 5G / A53 5G", "Galaxy A", "upper-mid",
            "Exynos 1380 / Exynos 1280", "6GB – 8GB RAM", "One UI 6.1", "full",
            "Hỗ trợ Good Lock; khuyến nghị chế độ Balanced hoặc tắt blur thừa để 120Hz siêu mượt.",
            "balanced", ["home-up", "quickstar", "navstar", "theme-park", "oho-plus", "sound-assistant", "battery-guardian"]),

        new("galaxy-a35", "Galaxy A35 5G / A34 5G", "Galaxy A", "mid-range",
            "Exynos 1380 / Dimensity 1080", "6GB – 8GB RAM", "One UI 6.1", "partial",
            "Hỗ trợ Good Lock chính chủ từ One UI 6+, một số module chuyên sâu như Camera Assistant không hiện (dùng Fine Lock nếu thiếu).",
            "balanced", ["home-up", "quickstar", "navstar", "theme-park", "oho-plus", "sound-assistant"]),

        new("galaxy-a25", "Galaxy A25 5G / A24", "Galaxy A", "mid-range",
            "Exynos 1280 / Helio G99", "6GB – 8GB RAM", "One UI 6.0 – 6.1", "partial",
            "Một số vùng chỉ hiện vài module Good Lock; khuyến nghị cài Fine Lock + tải APK module chuẩn chữ ký Samsung.",
            "lite", ["quickstar", "navstar", "theme-park", "oho-plus", "sound-assistant"]),

        new("galaxy-a15", "Galaxy A15 / A14 / A05s (Máy yếu / Giá rẻ)", "Galaxy A", "mid-range",
            "Helio G99 / Dimensity 6100+ / Snapdragon 680", "4GB – 6GB RAM", "One UI 6 / Core", "finelock",
            "Máy One UI Core hoặc RAM 4GB thường không có Good Lock trên Galaxy Store — hãy dùng Fine Lock trên CH Play + One Hand Operation+ bản chính chủ!",
            "lite", ["oho-plus", "sound-assistant"]),

        new("galaxy-m35", "Galaxy M55 / M35 / M34 5G", "Galaxy M", "mid-range",
            "Snapdragon 7 Gen 1 / Exynos 1380", "6GB – 8GB RAM", "One UI 6.1", "partial",
            "Pin 6000mAh cực trâu; kết hợp Fine Lock / Good Lock + chặn telemetry Google & Samsung cho thời lượng chờ vượt trội.",
            "balanced", ["home-up", "quickstar", "navstar", "theme-park", "oho-plus", "sound-assistant"])
    ];

    private static IReadOnlyList<ActionTarget> BuildActions() =>
    [
        new("good-lock", "Mở Good Lock", "Good Lock", "com.samsung.android.goodlock",
            "intent:#Intent;package=com.samsung.android.goodlock;scheme=android-app;end",
            "samsungapps://ProductDetail/com.samsung.android.goodlock",
            "https://galaxystore.samsung.com/detail/com.samsung.android.goodlock",
            "https://play.google.com/store/apps/details?id=com.samsung.android.goodlock",
            "https://www.apkmirror.com/apk/samsung-electronics-co-ltd/good-lock-2018/",
            "Galaxy Store → Tìm 'Good Lock' (hoặc dùng Fine Lock trên CH Play nếu máy One UI Core)",
            "Nếu máy là Galaxy A15 / One UI Core không hỗ trợ Good Lock gốc, hãy chọn CH Play bên dưới để tải Fine Lock."),

        new("fine-lock", "Mở Fine Lock", "Fine Lock (Launcher cho máy không có Good Lock)", "yuh.yuh.finelock",
            "intent:#Intent;package=yuh.yuh.finelock;scheme=android-app;end",
            "https://galaxystore.samsung.com/detail/com.samsung.android.goodlock",
            "https://galaxystore.samsung.com/detail/com.samsung.android.goodlock",
            "https://play.google.com/store/apps/details?id=yuh.yuh.finelock",
            "https://www.apkmirror.com/?post_type=app_release&searchtype=apk&s=Samsung+Good+Lock",
            "CH Play → Tìm 'Fine Lock (only for Samsung)' → Tải các module APK an toàn từ APKMirror",
            "Fine Lock hoàn toàn an toàn, chỉ làm trình khởi chạy các module Good Lock chính chủ Samsung trên máy bị giới hạn vùng hoặc dòng A/M."),

        new("home-up", "Mở Home Up", "Good Lock: Home Up", "com.samsung.android.app.homestar",
            "intent:#Intent;package=com.samsung.android.app.homestar;scheme=android-app;end",
            "samsungapps://ProductDetail/com.samsung.android.app.homestar",
            "https://galaxystore.samsung.com/detail/com.samsung.android.app.homestar",
            "https://play.google.com/store/apps/details?id=com.samsung.android.goodlock",
            "https://www.apkmirror.com/apk/samsung-electronics-co-ltd/home-up/",
            "Good Lock → Tab Make up → Home Up → Home Screen / Task Changer",
            "Module giúp bật đa nhiệm Stack/Vertical List, chỉnh lưới màn hình và Share Manager."),

        new("quickstar", "Mở QuickStar", "Good Lock: QuickStar", "com.samsung.android.qstuner",
            "intent:#Intent;package=com.samsung.android.qstuner;scheme=android-app;end",
            "samsungapps://ProductDetail/com.samsung.android.qstuner",
            "https://galaxystore.samsung.com/detail/com.samsung.android.qstuner",
            "https://play.google.com/store/apps/details?id=com.samsung.android.goodlock",
            "https://www.apkmirror.com/apk/samsung-electronics-co-ltd/quickstar/",
            "Good Lock → Make up → QuickStar → Style your own Quick Panel",
            "Tùy biến bảng điều khiển nhanh kính lỏng trắng-xanh và ẩn bớt icon pin/VPN/NFC gây rối."),

        new("navstar", "Mở NavStar", "Good Lock: NavStar", "com.samsung.systemui.navillera",
            "intent:#Intent;package=com.samsung.systemui.navillera;scheme=android-app;end",
            "samsungapps://ProductDetail/com.samsung.systemui.navillera",
            "https://galaxystore.samsung.com/detail/com.samsung.systemui.navillera",
            "https://play.google.com/store/apps/details?id=com.samsung.android.goodlock",
            "https://www.apkmirror.com/apk/samsung-electronics-co-ltd/samsung-navstar/",
            "Good Lock → Make up → NavStar → Swipe gestures",
            "Mở khóa thanh cử chỉ siêu mỏng, vuốt chuyển tab mượt và bật lại tùy chỉnh độ nhạy vuốt cạnh."),

        new("theme-park", "Mở Theme Park", "Good Lock: Theme Park", "com.samsung.android.themedesigner",
            "intent:#Intent;package=com.samsung.android.themedesigner;scheme=android-app;end",
            "samsungapps://ProductDetail/com.samsung.android.themedesigner",
            "https://galaxystore.samsung.com/detail/com.samsung.android.themedesigner",
            "https://play.google.com/store/apps/details?id=com.samsung.android.goodlock",
            "https://www.apkmirror.com/apk/samsung-electronics-co-ltd/samsung-theme-park/",
            "Good Lock → Make up → Theme Park → Quick Panel / Icon",
            "Tạo giao diện kính trắng-xanh đồng bộ từ Icon Pack, Quick Panel đến Bàn phím Samsung."),

        new("oho-plus", "Mở One Hand Operation+", "One Hand Operation +", "com.samsung.android.sidegesturepad",
            "intent:#Intent;package=com.samsung.android.sidegesturepad;scheme=android-app;end",
            "samsungapps://ProductDetail/com.samsung.android.sidegesturepad",
            "https://galaxystore.samsung.com/detail/com.samsung.android.sidegesturepad",
            "https://play.google.com/store/apps/details?id=com.samsung.android.sidegesturepad",
            "https://www.apkmirror.com/apk/samsung-electronics-co-ltd/one-hand-operation/",
            "Galaxy Store hoặc CH Play → Tìm 'One Hand Operation +' → Bật Thanh xử lý trái/phải",
            "Có mặt chính thức trên CẢ CH Play lẫn Galaxy Store, chạy cực nhẹ trên mọi máy Samsung tầm trung đến cao cấp!"),

        new("sound-assistant", "Mở Sound Assistant", "Good Lock: Sound Assistant", "com.samsung.android.soundassistant",
            "intent:#Intent;package=com.samsung.android.soundassistant;scheme=android-app;end",
            "samsungapps://ProductDetail/com.samsung.android.soundassistant",
            "https://galaxystore.samsung.com/detail/com.samsung.android.soundassistant",
            "https://play.google.com/store/apps/details?id=com.samsung.android.soundassistant",
            "https://www.apkmirror.com/apk/samsung-electronics-co-ltd/soundassistant/",
            "Good Lock → Life up → Sound Assistant → Individual app volumes & Multi sound",
            "Chỉnh âm lượng riêng từng ứng dụng (ví dụ giảm âm game, tăng âm YouTube/Spotify)."),

        new("battery-guardian", "Mở Good Guardians", "Samsung Good Guardians / Battery Guardian", "com.android.samsung.utilityapp",
            "intent:#Intent;package=com.android.samsung.utilityapp;scheme=android-app;end",
            "samsungapps://ProductDetail/com.android.samsung.utilityapp",
            "https://galaxystore.samsung.com/detail/com.android.samsung.utilityapp",
            "https://play.google.com/store/apps/details?id=com.android.samsung.utilityapp",
            "https://www.apkmirror.com/apk/samsung-electronics-co-ltd/galaxy-labs/",
            "Galaxy Store → Tìm 'Good Guardians' → Cài Battery Guardian & Thermal Guardian",
            "Nếu Galaxy Store chưa mở theo vùng, tải APK chính chủ chữ ký Samsung trên APKMirror."),

        new("device-care", "Mở Chăm sóc thiết bị", "Device Care (Chăm sóc thiết bị)", "com.samsung.android.lool",
            "intent:#Intent;package=com.samsung.android.lool;scheme=android-app;end",
            "samsungapps://ProductDetail/com.samsung.android.lool",
            "https://galaxystore.samsung.com/detail/com.samsung.android.lool",
            "https://play.google.com/store/apps/details?id=com.samsung.android.lool",
            "https://www.apkmirror.com/apk/samsung-electronics-co-ltd/device-maintenance/",
            "Cài đặt (Settings) → Pin & Chăm sóc thiết bị → Pin → Giới hạn sử dụng nền",
            "Ứng dụng hệ thống có sẵn trên mọi máy One UI để đưa app ngầm vào Deep Sleeping."),

        new("samsung-privacy", "Mở Quyền riêng tư Samsung", "Cài đặt Quyền riêng tư & Samsung Account", "com.osp.app.signin",
            "intent:#Intent;action=android.settings.PRIVACY_SETTINGS;end",
            "samsungapps://ProductDetail/com.osp.app.signin",
            "https://account.samsung.com/",
            "https://play.google.com/store/apps/details?id=com.osp.app.signin",
            "https://www.apkmirror.com/apk/samsung-electronics-co-ltd/samsung-account/",
            "Cài đặt → Bảo mật & Quyền riêng tư → Cài đặt quyền riêng tư khác → Tắt Dịch vụ tùy chỉnh & Gửi dữ liệu chẩn đoán",
            "Lưu ý: Chrome/Android chặn web mở thẳng màn hình Settings hệ thống vì lý do bảo mật, hãy làm theo đường dẫn hiển thị ngay bên cạnh."),

        new("google-privacy", "Mở Cài đặt Google & Chẩn đoán", "Google Services & Diagnostics", "com.google.android.gms",
            "intent:#Intent;action=com.google.android.gms.settings.ADM_SETTINGS;end",
            "https://play.google.com/store/apps/details?id=com.google.android.gms",
            "https://myactivity.google.com/",
            "https://play.google.com/store/apps/details?id=com.google.android.gms",
            "https://myactivity.google.com/activitycontrols",
            "Cài đặt → Google → Dấu 3 chấm (góc phải) → Sử dụng & Chẩn đoán (Tắt) + Quảng cáo → Xóa ID quảng cáo",
            "Bạn cũng có thể bấm Mở Trang Quản Lý Hoạt Động Google để tắt thu thập dữ liệu trực tiếp qua tài khoản Google."),

        new("location-scanning", "Mở Cài đặt Vị trí & Quét nền", "Location & Scanning Settings", "com.android.settings",
            "intent:#Intent;action=android.settings.LOCATION_SOURCE_SETTINGS;end",
            "https://galaxystore.samsung.com/",
            "https://galaxystore.samsung.com/",
            "https://play.google.com/store/apps/details?id=com.samsung.android.app.routines",
            "https://www.apkmirror.com/apk/samsung-electronics-co-ltd/samsung-bixby-routines/",
            "Cài đặt → Vị trí → Dịch vụ định vị → Tắt 'Quét Wi-Fi' & 'Quét Bluetooth'; Cài đặt → Kết nối → Cài đặt kết nối khác → Tắt 'Quét thiết bị lân cận'",
            "Tắt quét nền giúp giảm rõ rệt tiến trình Google Play Services & Samsung Nearby gây hao pin khi máy ngủ."),

        new("modes-routines", "Mở Modes & Routines", "Chế độ & Lịch trình Samsung", "com.samsung.android.app.routines",
            "intent:#Intent;package=com.samsung.android.app.routines;scheme=android-app;end",
            "samsungapps://ProductDetail/com.samsung.android.app.routines",
            "https://galaxystore.samsung.com/detail/com.samsung.android.app.routines",
            "https://play.google.com/store/apps/details?id=com.samsung.android.app.routines",
            "https://www.apkmirror.com/apk/samsung-electronics-co-ltd/samsung-bixby-routines/",
            "Cài đặt → Chế độ & Lịch trình (Modes and Routines) → Tab Lịch trình → Tạo mới (+)",
            "Có sẵn trên mọi máy One UI 5/6/7; tự động bật tiết kiệm pin khi pin < 25% hoặc vào ban đêm."),

        new("secure-folder", "Mở Thư mục Bảo mật", "Samsung Knox Secure Folder", "com.samsung.knox.securefolder",
            "intent:#Intent;package=com.samsung.knox.securefolder;scheme=android-app;end",
            "samsungapps://ProductDetail/com.samsung.knox.securefolder",
            "https://galaxystore.samsung.com/detail/com.samsung.knox.securefolder",
            "https://play.google.com/store/apps/details?id=com.samsung.knox.securefolder",
            "https://www.apkmirror.com/apk/samsung-electronics-co-ltd/secure-folder/",
            "Cài đặt → Bảo mật & Quyền riêng tư → Cài đặt bảo mật khác → Thư mục bảo mật (Secure Folder)",
            "Sử dụng chip bảo mật Samsung Knox tách biệt dữ liệu ngân hàng, ảnh nhạy cảm & OTP khỏi app thường."),

        new("dev-options", "Mở Tùy chọn nhà phát triển", "Developer Options & Animation Scale", "com.android.settings",
            "intent:#Intent;action=android.settings.APPLICATION_DEVELOPMENT_SETTINGS;end",
            "https://galaxystore.samsung.com/",
            "https://galaxystore.samsung.com/",
            "https://play.google.com/store/apps/details?id=com.samsung.android.goodlock",
            "https://www.apkmirror.com/apk/samsung-electronics-co-ltd/",
            "Cài đặt → Thông tin điện thoại → Thông tin phần mềm → Chạm 7 lần 'Số hiệu bản tạo' → Quay lại Tùy chọn nhà phát triển → Tỷ lệ hình động 0.5x",
            "Chỉnh 3 mục Tỷ lệ hình động cửa sổ / chuyển đổi / thời lượng về 0.5x giúp máy tầm trung phản hồi tức thì.")
    ];

    private static IReadOnlyList<GoodLockModule> BuildGoodLockModules() =>
    [
        new("home-up", "Home Up", "Đa nhiệm Stack/Grid & Tùy biến Home", "Make up",
            "com.samsung.android.app.homestar", "One UI 5.1+", "all-goodlock", "illus-homeup",
            "Biến trình đa nhiệm One UI thành dạng thẻ xếp lớp (Stack) cực mượt như kính lỏng, tùy chỉnh lưới màn hình chính 5x6 và dọn dẹp menu Chia sẻ (Share Manager).",
            ["Task Changer → Stack hoặc List (tùy RAM máy)", "Bật Mini mode giúp vuốt một tay dễ hơn", "Home Screen Grid → 5x6 hoặc 5x5 thoáng mắt", "Folder → Popup folder trong suốt nền mờ"],
            "home-up"),

        new("quickstar", "QuickStar", "Quick Panel Kính Lỏng & Ẩn Icon Thừa", "Make up",
            "com.samsung.android.qstuner", "One UI 5.0+", "all-goodlock", "illus-quickstar",
            "Tạo bảng Quick Panel trong suốt trắng-xanh thanh lịch, hiển thị giây ở đồng hồ thanh trạng thái và tắt bớt các icon thừa như NFC, Tiết kiệm pin, Báo thức.",
            ["Visibility of Indicator Icons → Ẩn NFC / VoLTE / Alarm nếu không cần", "Clock Settings → Show Date & Position Left/Right", "Open Quick Panel Directly → Vuốt góc phải mở thẳng Quick Settings"],
            "quickstar"),

        new("navstar", "NavStar", "Thanh Điều Hướng Siêu Mỏng & Cử Chỉ Mượt", "Make up",
            "com.samsung.systemui.navillera", "One UI 5.0+", "all-goodlock", "illus-navstar",
            "Mở khóa tùy chọn ẩn dải gợi ý cử chỉ dưới đáy màn hình (hình viên thuốc trong suốt), giúp tối ưu diện tích hiển thị và tăng độ nhạy vuốt cạnh.",
            ["Swipe gestures → Bật Enable extra gesture settings", "Bật Transparent hint để thanh ngang hòa vào nền", "Chỉnh Back Gesture Sensitivity phù hợp ốp lưng dày"],
            "navstar"),

        new("theme-park", "Theme Park", "Tự Design Theme Trắng-Xanh Liquid Glass", "Make up",
            "com.samsung.android.themedesigner", "One UI 5.0+", "all-goodlock", "illus-themepark",
            "Không cần tải theme nặng máy! Tự phối màu Quick Panel trắng-xanh, bo góc icon đồng bộ và bàn phím Samsung có hiệu ứng nhấn giọt nước cực nhẹ.",
            ["Quick Panel → Tạo mới với Blur nhẹ + Nền trắng ngọc + Nút xanh Samsung", "Keyboard → Chọn phím bo tròn, độ tương phản cao", "Icon → Chỉnh Shape Squircle đồng đều toàn bộ app"],
            "theme-park"),

        new("oho-plus", "One Hand Operation+", "Vuốt Cạnh Trái/Phải Không Cần Với Tay", "Life up",
            "com.samsung.android.sidegesturepad", "One UI 4.0+ (Mọi máy)", "all-goodlock", "illus-oho",
            "Module nhẹ nhất và hữu ích nhất — hỗ trợ CẢ máy tầm trung / One UI Core! Gán thao tác vuốt chéo lên/xuống để chụp màn hình, mở bảng nhanh, chuyển app trước.",
            ["Vuốt ngang → Quay lại (Back)", "Vuốt chéo lên → Mở Quick Panel / Tìm kiếm nhanh", "Vuốt chéo xuống → Giảm độ sáng hoặc Kéo màn hình 1 tay", "Giữ vuốt ngang → Chuyển qua lại app vừa dùng (Previous App)"],
            "oho-plus"),

        new("sound-assistant", "Sound Assistant", "Âm Lượng Riêng Từng App & Multi Sound", "Life up",
            "com.samsung.android.soundassistant", "One UI 5.0+", "all-goodlock", "illus-sound",
            "Cho phép vừa nghe nhạc Spotify vừa mở video TikTok/YouTube mà không bị ngắt, hoặc chỉnh âm lượng game nhỏ hơn âm thoại Discord.",
            ["Individual app volumes → Thêm app hay dùng", "Multi sound → Bật cho Spotify / YouTube Music", "Make step volume → Chỉnh bước âm lượng xuống 5 thay vì 10 cho êm tai"],
            "sound-assistant"),

        new("battery-guardian", "Battery & Thermal Guardian", "Giữ Mát Máy & Kéo Dài Pin (Good Guardians)", "Good Guardians",
            "com.android.samsung.utilityapp", "One UI 5.0+ (S/Z/A5x)", "good-guardians", "illus-battery-guardian",
            "Bộ công cụ chính chủ Samsung giúp phát hiện app làm nóng CPU, tự giảm nhẹ xung nhịp tối đa -2°C khi xem phim/5G và kéo dài thời gian On-Screen.",
            ["Thermal Guardian → Hạ ngưỡng nhiệt độ xuống -2°C nếu hay ấm máy", "Battery Guardian → Bật Power Saving during Bedtime", "App Booster → Chạy 1 lần sau mỗi bản cập nhật One UI hàng tháng"],
            "battery-guardian")
    ];

    private static IReadOnlyList<TipItem> BuildTips() =>
    [
        new("tip-samsung-customization-off", "privacy-battery",
            "Tắt Dịch vụ tùy chỉnh Samsung Account (Giảm thu thập dữ liệu & wakelock)",
            "Ngăn Samsung theo dõi vị trí, thói quen ứng dụng & đồng bộ quảng cáo ngầm gây hao pin qua đêm.",
            "Tiết kiệm ~8-12% pin chờ", "all", "illus-ss-privacy",
            "Customization Service liên tục đọc vị trí, lịch sử duyệt web Samsung Internet, Bluetooth và thói quen dùng app để gợi ý cá nhân hóa. Tắt mục này giúp giảm wakelock nền đáng kể mà không ảnh hưởng tính năng cốt lõi của máy.",
            ["battery-guardian"],
            [
                new(1, "Vào Quyền riêng tư Samsung", "Mở Cài đặt (Settings) → Bảo mật & Quyền riêng tư (Security & privacy) → Cài đặt quyền riêng tư khác.", "Cài đặt quyền riêng tư khác"),
                new(2, "Tắt Dịch vụ tùy chỉnh", "Chọn Dịch vụ tùy chỉnh (Customization Service) → Tắt công tắc 'Tùy chỉnh điện thoại này' và thu thập dữ liệu di động.", "Dịch vụ tùy chỉnh: TẮT"),
                new(3, "Tắt Thông tin tiếp thị", "Vào Cài đặt → Samsung Account → Quyền riêng tư → Tắt 'Nhận thông tin tiếp thị' và 'Dịch vụ cá nhân hóa'.", "Thông tin tiếp thị: TẮT")
            ],
            "samsung-privacy", "Giảm 8-12% hao pin qua đêm"),

        new("tip-google-telemetry-drain", "privacy-battery",
            "Chặn Google Play Services lấy dữ liệu chẩn đoán & cá nhân hóa nền",
            "Xử lý nguyên nhân hàng đầu khiến mục 'Dịch vụ của Google Play' luôn đứng top tốn pin trên Samsung.",
            "Tiết kiệm ~10-15% pin/ngày", "all", "illus-google-privacy",
            "Google Play Services (`com.google.android.gms`) gửi báo cáo Usage & Diagnostics, cập nhật hồ sơ quảng cáo và đồng bộ hoạt động nền liên tục. Tắt chẩn đoán & xóa ID quảng cáo giúp máy mát và giữ pin cực tốt.",
            ["battery-guardian"],
            [
                new(1, "Tắt Sử dụng & Chẩn đoán Google", "Vào Cài đặt → Google → Bấm biểu tượng dấu 3 chấm (⋮) hoặc 'Tất cả dịch vụ' → Quyền riêng tư & bảo mật → Sử dụng & chẩn đoán → Gạt TẮT.", "Sử dụng & Chẩn đoán: TẮT"),
                new(2, "Tắt Cá nhân hóa Quảng cáo", "Trong mục Google → Quảng cáo (Ads) → Chọn 'Xóa ID quảng cáo' (Delete advertising ID) và tắt quyền riêng tư quảng cáo.", "Xóa ID quảng cáo"),
                new(3, "Hạn chế đồng bộ không cần thiết", "Vào Cài đặt → Tài khoản và sao lưu → Quản lý tài khoản → Chọn tài khoản Google → Tắt đồng bộ Google Fit / Play Games / Tin tức nếu không dùng.", "Đồng bộ chọn lọc")
            ],
            "google-privacy", "Giảm 10-15% tiêu thụ Google Play Services"),

        new("tip-background-scanning-kill", "privacy-battery",
            "Tắt Quét Wi-Fi, Bluetooth & Thiết bị lân cận chạy ngầm 24/7",
            "Ngay cả khi bạn đã tắt Wi-Fi và Bluetooth trên thanh nhanh, Google & Samsung vẫn âm thầm quét xung quanh.",
            "Giảm nóng máy & hao pin 5-8%", "all", "illus-scanning",
            "Mặc định One UI bật tính năng cho phép Google Location Accuracy và Samsung Nearby Device Scanning quét tìm beacon Bluetooth/Wi-Fi liên tục để xác định vị trí quảng cáo & kết nối tai nghe. Hãy tắt nếu không dùng định vị trong nhà.",
            ["modes-routines"],
            [
                new(1, "Tắt Quét Wi-Fi & Bluetooth", "Vào Cài đặt → Vị trí (Location) → Dịch vụ định vị (Location services) → Tắt 'Quét Wi-Fi' và 'Quét Bluetooth'.", "Quét Wi-Fi / Bluetooth: TẮT"),
                new(2, "Tắt Quét thiết bị lân cận Samsung", "Vào Cài đặt → Kết nối (Connections) → Cài đặt kết nối khác → Tắt 'Quét thiết bị lân cận' (Nearby device scanning).", "Nearby device scanning: TẮT"),
                new(3, "Tắt Gửi dữ liệu chẩn đoán Samsung", "Vào Cài đặt → Bảo mật & Quyền riêng tư → Cài đặt quyền riêng tư khác → Tắt 'Gửi dữ liệu chẩn đoán'.", "Gửi dữ liệu chẩn đoán: TẮT")
            ],
            "location-scanning", "Giảm 5-8% pin & hạn chế wake-up CPU"),

        new("tip-deep-sleep-device-care", "privacy-battery",
            "Đưa app mạng xã hội/mua sắm ít dùng vào Chế độ Ngủ Sâu (Deep Sleep)",
            "Ngăn Shopee, Lazada, Facebook hoặc app ít mở tự thức dậy lấy dữ liệu nền và ngốn RAM trên máy tầm trung.",
            "Tăng thêm 1.5 – 2 giờ On-Screen", "all", "illus-device-care",
            "Trên One UI, tính năng Deep Sleeping Apps chặn hoàn toàn ứng dụng chạy nền cho đến khi bạn tự tay bấm mở lại — cực kỳ hiệu quả cho cả Galaxy A15/A35 lẫn dòng S24/S25.",
            ["battery-guardian"],
            [
                new(1, "Mở Chăm sóc thiết bị", "Vào Cài đặt → Pin (hoặc Chăm sóc thiết bị → Pin) → Giới hạn sử dụng nền (Background usage limits).", "Background usage limits"),
                new(2, "Thêm vào Ứng dụng ngủ sâu", "Chọn 'Ứng dụng ngủ sâu' (Deep sleeping apps) → Bấm dấu (+) và chọn các app TMĐT, đặt xe, ngân hàng phụ không cần thông báo tức thì.", "Deep sleeping apps (+)"),
                new(3, "Bật Pin thích ứng (Adaptive Battery)", "Quay lại Pin → Cài đặt pin khác → Bật 'Pin thích ứng' và chuyển 'Hồ sơ hiệu suất' sang 'Nhẹ' (Light) nếu máy thuộc dòng S/Z.", "Performance profile: Light")
            ],
            "device-care", "Tăng 1.5 – 2 giờ sáng màn hình"),

        new("tip-goodlock-stack-multitask", "good-lock",
            "Cài Good Lock + Home Up: Đa nhiệm Kính Lỏng & Chuyển App Siêu Mượt",
            "Hướng dẫn chi tiết cài Good Lock chính chủ hoặc Fine Lock cho máy tầm trung, bật kiểu đa nhiệm Stack cực mượt.",
            "Giao diện chuẩn Flagship", "all", "illus-homeup",
            "Nếu máy hỗ trợ Good Lock (S/Z/Tab/A5x/A3x), tải trực tiếp từ Galaxy Store. Nếu máy dòng thấp/One UI Core (A15/A14), bấm Mở ngay để tải Fine Lock và cài APK module Home Up/OHO+ đúng chữ ký Samsung.",
            ["home-up", "navstar"],
            [
                new(1, "Kiểm tra & Cài đặt Good Lock", "Bấm 'Mở ngay' bên cạnh để vào Good Lock có sẵn trên máy. Nếu chưa có, chọn Galaxy Store (hoặc CH Play → Fine Lock cho máy không hỗ trợ).", "Cài Good Lock / Fine Lock"),
                new(2, "Kích hoạt Home Up → Task Changer", "Mở Good Lock → Tab Make up → Home Up → Bật 'Task Changer' → Chọn kiểu hiển thị 'Stack' (máy mạnh) hoặc 'List' (máy yếu 4GB RAM).", "Layout Type: Stack / List"),
                new(3, "Bật Mini Mode & Center Running App", "Bật 'Center the currently running app' để khi vuốt đa nhiệm sẽ chuyển sang app kế tiếp ngay lập tức.", "Center running app: BẬT")
            ],
            "home-up", "Tăng tốc thao tác đa nhiệm 40%"),

        new("tip-goodlock-liquid-theme", "good-lock",
            "Phối giao diện Liquid Glass Trắng-Xanh với QuickStar & Theme Park",
            "Biến bảng điều khiển nhanh (Quick Panel) và icon One UI đồng bộ kính mờ trắng-xanh thanh thoát mà không hao pin.",
            "Đồng bộ Kính Lỏng One UI", "mid-range", "illus-quickstar",
            "Theme từ Galaxy Store đôi khi chèn quảng cáo hoặc đổi font nặng. Dùng Theme Park + QuickStar chính chủ Samsung giúp đổi màu Quick Panel theo thời gian thực ngay trong nhân SystemUI.",
            ["quickstar", "theme-park", "navstar"],
            [
                new(1, "Mở Theme Park → Quick Panel", "Vào Good Lock → Theme Park → Chọn tab 'Quick Panel' → Bấm Create New.", "Theme Park → Quick Panel"),
                new(2, "Phối tone Trắng - Xanh Samsung", "Chọn nền Panel màu trắng pha xanh nhạt (#F0F7FF, độ mờ 82%), màu nút bật là Xanh Dương (#0B6EFF), chữ màu đen/xanh đậm.", "Màu trắng-xanh + Blur 82%"),
                new(3, "Dọn thanh trạng thái bằng QuickStar", "Mở QuickStar → Visibility of Indicator Icons → Tắt biểu tượng NFC, Tiết kiệm dữ liệu, Báo thức để status bar gọn gàng.", "QuickStar → Ẩn icon thừa")
            ],
            "quickstar", "Nhẹ hơn 100% so với Launcher ngoài"),

        new("tip-weak-device-no-crash", "performance",
            "Tối ưu Máy Yếu / Tầm Trung (4GB-6GB RAM): Không Văng App, Không Giật Lag",
            "Combo 3 bước giúp Galaxy A15, A25, A34, A53 lướt mượt 90Hz/120Hz và giữ game/app ngân hàng không bị reload.",
            "Chống văng & Giảm 50% độ trễ", "all", "illus-weak-opt",
            "Trên máy RAM 4GB–6GB, hiệu ứng làm mờ (Gaussian Blur) thời gian thực và RAM Plus đặt quá cao gây nghẽn băng thông bộ nhớ ảo eMMC/UFS. Tối ưu đúng cách giúp UI phản hồi tức thì.",
            ["oho-plus", "navstar"],
            [
                new(1, "Giảm độ trong suốt & làm mờ hệ thống", "Vào Cài đặt → Hỗ trợ (Accessibility) → Cải thiện hiển thị (Vision enhancements) → Bật 'Giảm độ trong suốt và làm mờ' (Reduce transparency and blur) nếu máy hay khựng.", "Reduce blur: BẬT (Máy yếu)"),
                new(2, "Chỉnh Animation Scale về 0.5x", "Bật Tùy chọn nhà phát triển → Chỉnh cả 3 mục 'Tỷ lệ hình động cửa sổ / chuyển đổi / thời lượng' từ 1x xuống 0.5x.", "Animation Scale: 0.5x"),
                new(3, "Điều chỉnh RAM Plus hợp lý", "Vào Chăm sóc thiết bị → Bộ nhớ (Memory) → RAM Plus: Máy 4GB nên để 4GB; máy 8GB–12GB nên để 2GB hoặc Tắt để tránh ghi bộ nhớ flash gây lag.", "RAM Plus tối ưu")
            ],
            "dev-options", "Giảm lag UI & hạn chế văng app nền"),

        new("tip-modes-routines-auto-battery", "performance",
            "Tự động hóa Modes & Routines: Ngủ đêm & Khi Wi-Fi bật tự tiết kiệm pin",
            "Thiết lập 1 lần chạy mãi mãi: tự tắt 5G khi có Wi-Fi, tự bật Tiết kiệm pin khi pin dưới 25% hoặc từ 0h-6h sáng.",
            "Tiết kiệm ~12-18% pin/ngày", "all", "illus-routines",
            "Sóng 5G trong nhà yếu khiến modem đốt pin liên tục ngay cả khi bạn đang kết nối Wi-Fi. Routine tự chuyển sang 4G/LTE khi kết nối Wi-Fi nhà là mẹo hiệu quả nhất trên Galaxy A55, S24, S25.",
            ["battery-guardian"],
            [
                new(1, "Tạo Routine khi kết nối Wi-Fi", "Mở Modes & Routines → Tab Lịch trình → (+) → NẾU: Mạng Wi-Fi (Đã kết nối Wi-Fi nhà) → THÌ: Chế độ mạng = 4G/3G/2G (chỉ dùng cho máy hỗ trợ tùy chọn mạng trong Routine).", "IF Wi-Fi Connected → THEN 4G"),
                new(2, "Tạo Routine Pin yếu thông minh", "Tạo Routine mới → NẾU: Mức pin dưới 25% → THÌ: Bật Tiết kiệm pin + Tắt Always On Display + Giảm tần số quét xuống Chuẩn 60Hz.", "IF Battery < 25% → Tiết kiệm pin"),
                new(3, "Routine Ngủ đêm chống hao pin chờ", "NẾU: Thời gian 00:00 – 06:00 & Không sạc → THÌ: Bật Tiết kiệm pin + Tắt Đồng bộ tự động (Auto Sync).", "Sleep Saver 0h-6h")
            ],
            "modes-routines", "Tiết kiệm 12-18% pin mỗi ngày"),

        new("tip-knox-security-otp", "security",
            "Bảo mật Samsung Knox, Auto Blocker & Liên kết tài khoản chống mất máy",
            "Bật Trình chặn tự động (Auto Blocker) chống file APK độc hại, đồng bộ Samsung Account + Google + Email + SĐT an toàn.",
            "Bảo mật chuẩn Knox", "all", "illus-knox",
            "Auto Blocker trên One UI 6+ chặn cài đặt app lạ từ tin nhắn lừa đảo, khóa lệnh USB độc hại và kiểm tra bảo mật bằng App Protection. Kết hợp liên kết đủ 4 danh tính trên thiết bị để khôi phục OTP tức thì khi đổi máy.",
            ["oho-plus"],
            [
                new(1, "Bật Trình chặn tự động (Auto Blocker)", "Vào Cài đặt → Bảo mật & Quyền riêng tư → Trình chặn tự động (Auto Blocker) → Gạt BẬT (chỉ tắt tạm khi tự tay cài module Good Lock từ APKMirror uy tín).", "Auto Blocker: BẬT"),
                new(2, "Thiết lập Thư mục bảo mật (Secure Folder)", "Vào Bảo mật & Quyền riêng tư → Cài đặt bảo mật khác → Thư mục bảo mật → Đưa app ngân hàng, OTP & ảnh riêng tư vào.", "Secure Folder + Mã PIN riêng"),
                new(3, "Bật Tìm di động ngoại tuyến (Offline Finding)", "Vào Cài đặt → Samsung Account → Tìm di động (Find My Mobile) → Bật 'Tìm ngoại tuyến' và 'Gửi vị trí cuối cùng'.", "Offline Finding: BẬT")
            ],
            "secure-folder", "Bảo vệ lớp phần cứng Knox Vault")
    ];
}
