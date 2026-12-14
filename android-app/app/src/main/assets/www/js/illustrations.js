// Crisp One UI / Good Lock SVG visual mockups for tips & tutorials (instant load, zero broken external links)
(function (global) {
  "use strict";

  const PRESETS = {
    "illus-ss-privacy": {
      title: "Samsung Quyền riêng tư",
      badge: "Tắt thu thập nền",
      rows: [
        { label: "Dịch vụ tùy chỉnh", state: "OFF", highlight: true },
        { label: "Gửi dữ liệu chẩn đoán", state: "OFF", highlight: true },
        { label: "Thông tin tiếp thị", state: "OFF", highlight: false }
      ],
      accent: "#0B6EFF"
    },
    "illus-google-privacy": {
      title: "Google Dịch vụ & Chẩn đoán",
      badge: "Chặn GMS Drain",
      rows: [
        { label: "Sử dụng & Chẩn đoán", state: "OFF", highlight: true },
        { label: "Xóa ID quảng cáo Google", state: "DONE", highlight: true },
        { label: "Đồng bộ Play Games / Fit", state: "OFF", highlight: false }
      ],
      accent: "#1D4ED8"
    },
    "illus-scanning": {
      title: "Vị trí & Quét nền 24/7",
      badge: "Giảm Wakelock",
      rows: [
        { label: "Quét Wi-Fi (Wi-Fi scanning)", state: "OFF", highlight: true },
        { label: "Quét Bluetooth nền", state: "OFF", highlight: true },
        { label: "Quét thiết bị lân cận", state: "OFF", highlight: true }
      ],
      accent: "#0284C7"
    },
    "illus-device-care": {
      title: "Pin & Chăm sóc thiết bị",
      badge: "Deep Sleep Apps",
      rows: [
        { label: "Ứng dụng ngủ sâu", state: "+14 APP", highlight: true },
        { label: "Pin thích ứng (Adaptive)", state: "ON", highlight: false },
        { label: "Hồ sơ hiệu suất: Nhẹ", state: "LIGHT", highlight: true }
      ],
      accent: "#059669"
    },
    "illus-homeup": {
      title: "Good Lock • Home Up",
      badge: "Stack / List",
      rows: [
        { label: "Task Changer: Stack / List", state: "ON", highlight: true },
        { label: "Center running app", state: "ON", highlight: true },
        { label: "Home Grid 5x6 thoáng", state: "ON", highlight: false }
      ],
      accent: "#0B6EFF"
    },
    "illus-quickstar": {
      title: "Good Lock • QuickStar",
      badge: "Liquid Quick Panel",
      rows: [
        { label: "Panel kính trắng-xanh 82%", state: "ON", highlight: true },
        { label: "Ẩn icon NFC / Báo thức", state: "HIDE", highlight: true },
        { label: "Vuốt góc phải mở nhanh", state: "ON", highlight: false }
      ],
      accent: "#0EA5E9"
    },
    "illus-navstar": {
      title: "Good Lock • NavStar",
      badge: "Cử chỉ mượt",
      rows: [
        { label: "Extra gesture settings", state: "ON", highlight: true },
        { label: "Transparent gesture hint", state: "ON", highlight: true },
        { label: "Độ nhạy vuốt cạnh", state: "HIGH", highlight: false }
      ],
      accent: "#2563EB"
    },
    "illus-themepark": {
      title: "Good Lock • Theme Park",
      badge: "White-Blue Glass",
      rows: [
        { label: "Quick Panel Blur + Trắng Xanh", state: "APPLY", highlight: true },
        { label: "Icon Squircle đồng bộ", state: "ON", highlight: false },
        { label: "Bàn phím giọt nước nhẹ", state: "ON", highlight: true }
      ],
      accent: "#0284C7"
    },
    "illus-oho": {
      title: "One Hand Operation+",
      badge: "Siêu nhẹ mọi máy",
      rows: [
        { label: "Vuốt ngang → Quay lại", state: "BACK", highlight: true },
        { label: "Vuốt chéo lên → Quick Panel", state: "PANEL", highlight: true },
        { label: "Giữ cạnh → App trước đó", state: "SWAP", highlight: false }
      ],
      accent: "#0B6EFF"
    },
    "illus-sound": {
      title: "Good Lock • Sound Assistant",
      badge: "Multi Sound",
      rows: [
        { label: "Âm lượng riêng từng app", state: "ON", highlight: true },
        { label: "Phát song song 2 app (Multi)", state: "ON", highlight: true },
        { label: "Bước chỉnh âm lượng mịn", state: "5%", highlight: false }
      ],
      accent: "#0284C7"
    },
    "illus-battery-guardian": {
      title: "Good Guardians • Thermal",
      badge: "Giữ mát -2°C",
      rows: [
        { label: "Ngưỡng nhiệt CPU (-2°C)", state: "COOL", highlight: true },
        { label: "Bedtime Power Saving", state: "ON", highlight: true },
        { label: "Galaxy App Booster", state: "READY", highlight: false }
      ],
      accent: "#059669"
    },
    "illus-weak-opt": {
      title: "Tối ưu Máy Yếu 4GB–6GB",
      badge: "Không giật / văng",
      rows: [
        { label: "Animation Scale (3 mục)", state: "0.5x", highlight: true },
        { label: "Giảm độ mờ trong suốt", state: "ON", highlight: true },
        { label: "RAM Plus cân bằng", state: "TUNED", highlight: false }
      ],
      accent: "#0B6EFF"
    },
    "illus-routines": {
      title: "Modes & Routines Tự Động",
      badge: "Auto Tiết kiệm",
      rows: [
        { label: "Có Wi-Fi nhà → Chuyển 4G", state: "AUTO", highlight: true },
        { label: "Pin < 25% → Tiết kiệm pin", state: "AUTO", highlight: true },
        { label: "00:00–06:00 → Tắt Sync", state: "SLEEP", highlight: false }
      ],
      accent: "#2563EB"
    },
    "illus-knox": {
      title: "Samsung Knox & Auto Blocker",
      badge: "Bảo vệ OTP / APK",
      rows: [
        { label: "Trình chặn tự động", state: "ON", highlight: true },
        { label: "Thư mục bảo mật (Knox)", state: "LOCK", highlight: true },
        { label: "Tìm ngoại tuyến (Offline)", state: "ON", highlight: false }
      ],
      accent: "#1428A0"
    }
  };

  function escapeXml(str) {
    return String(str).replace(/[&<>"']/g, (ch) =>
      ({ "&": "&amp;", "<": "&lt;", ">": "&gt;", '"': "&quot;", "'": "&apos;" }[ch])
    );
  }

  function renderIllustrationSvg(illusId) {
    const cfg = PRESETS[illusId] || PRESETS["illus-ss-privacy"];
    const rowsSvg = cfg.rows
      .map((row, idx) => {
        const y = 78 + idx * 36;
        const isOff = row.state === "OFF";
        const pillFill = isOff ? "#E2E8F0" : cfg.accent;
        const pillText = isOff ? "#334155" : "#FFFFFF";
        const rowBg = row.highlight ? "rgba(255,255,255,0.96)" : "rgba(241,247,255,0.85)";
        return `
          <rect x="26" y="${y}" width="308" height="30" rx="11" fill="${rowBg}" stroke="rgba(11,110,255,0.16)"/>
          <circle cx="42" cy="${y + 15}" r="4.5" fill="${isOff ? "#94A3B8" : cfg.accent}"/>
          <text x="54" y="${y + 19}" font-family="Segoe UI, Roboto, sans-serif" font-size="11.5" font-weight="600" fill="#0F294A">${escapeXml(row.label)}</text>
          <rect x="272" y="${y + 5}" width="52" height="20" rx="10" fill="${pillFill}"/>
          <text x="298" y="${y + 18.5}" text-anchor="middle" font-family="Segoe UI, Roboto, sans-serif" font-size="9.5" font-weight="800" fill="${pillText}">${escapeXml(row.state)}</text>
        `;
      })
      .join("");

    return `
      <svg viewBox="0 0 360 202" xmlns="http://www.w3.org/2000/svg" role="img" aria-label="${escapeXml(cfg.title)}">
        <defs>
          <linearGradient id="bg-${escapeXml(illusId)}" x1="0" y1="0" x2="1" y2="1">
            <stop offset="0%" stop-color="#FFFFFF"/>
            <stop offset="55%" stop-color="#EAF4FF"/>
            <stop offset="100%" stop-color="#CFE7FF"/>
          </linearGradient>
        </defs>
        <rect width="360" height="202" fill="url(#bg-${escapeXml(illusId)})"/>
        <circle cx="322" cy="24" r="52" fill="#BAE6FD" opacity="0.45"/>
        <circle cx="24" cy="186" r="44" fill="#93C5FD" opacity="0.35"/>
        <!-- Mock One UI Glass Card -->
        <rect x="14" y="14" width="332" height="174" rx="22" fill="rgba(255,255,255,0.78)" stroke="#FFFFFF" stroke-width="1.5"/>
        <text x="28" y="42" font-family="Segoe UI, Roboto, sans-serif" font-size="14" font-weight="800" fill="#072247">${escapeXml(cfg.title)}</text>
        <rect x="224" y="25" width="108" height="22" rx="11" fill="${cfg.accent}" opacity="0.14"/>
        <text x="278" y="39.5" text-anchor="middle" font-family="Segoe UI, Roboto, sans-serif" font-size="10" font-weight="800" fill="${cfg.accent}">${escapeXml(cfg.badge)}</text>
        <line x1="26" y1="58" x2="334" y2="58" stroke="rgba(11,110,255,0.12)" stroke-width="1"/>
        ${rowsSvg}
      </svg>
    `;
  }

  global.GalaxyIllustrations = { renderIllustrationSvg };
})(window);
