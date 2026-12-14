// Direct Samsung / Android Device App Launcher + Galaxy Store / CH Play / APK Fallback
(function (global) {
  "use strict";

  function isAndroidDevice() {
    return /Android/i.test(navigator.userAgent || "");
  }

  function isSamsungDevice() {
    const ua = navigator.userAgent || "";
    return /SM-|Samsung|SamsungBrowser|Galaxy/i.test(ua);
  }

  function escapeHtml(str) {
    return String(str ?? "").replace(/[&<>"']/g, (c) =>
      ({ "&": "&amp;", "<": "&lt;", ">": "&gt;", '"': "&quot;", "'": "&#39;" }[c])
    );
  }

  function openFallbackModal(action, attemptedNative) {
    const modal = document.getElementById("actionLauncherModal");
    const body = document.getElementById("launcherBody");
    if (!modal || !body || !action) return;

    const android = isAndroidDevice();
    const samsung = isSamsungDevice();
    const hasNative = !!global.GalaxyNativeBridge;

    const statusNotice = attemptedNative
      ? `<div class="otp-preview-banner">
           Không phát hiện ứng dụng <strong>${escapeHtml(action.appName)}</strong> đã cài trên máy — hãy chọn tải từ <strong>Galaxy Store</strong>, <strong>CH Play</strong> hoặc <strong>APK chính chủ</strong> bên dưới.
         </div>`
      : `<div class="otp-preview-banner">
           ${hasNative
             ? "Đang chạy trong Android APK — có thể mở trực tiếp app hoặc màn hình Cài đặt hệ thống trên máy."
             : android
               ? "Thiết bị Android đã sẵn sàng — bấm nút mở trực tiếp hoặc cài từ kho ứng dụng bên dưới."
               : "Bạn đang xem trên trình duyệt PC/không phải Samsung. Khi mở trên điện thoại Samsung, nút này sẽ gọi thẳng app/intent trên thiết bị."}
         </div>`;

    const galaxyHref = samsung ? action.galaxyStoreUri : action.galaxyStoreWebUrl;

    body.innerHTML = `
      <span class="badge-pill badge-blue">Liên Kết Tác Vụ Thiết Bị • ${escapeHtml(action.packageName)}</span>
      <h2 id="launcherTitle" style="margin:10px 0 6px;color:#072247;">${escapeHtml(action.appName)}</h2>
      <p class="muted-small" style="margin-bottom:10px;">${escapeHtml(action.note)}</p>
      ${statusNotice}
      <div class="inline-actions" style="margin:10px 0;">
        <button type="button" class="btn-primary-glass" id="retryDirectNativeBtn">
          ⚡ Mở thẳng app trên thiết bị
        </button>
        <button type="button" class="btn-secondary-glass" id="copySettingsPathBtn">
          📋 Chép đường dẫn Cài đặt
        </button>
      </div>

      <h3 style="margin:12px 0 6px;font-size:0.92rem;color:#093572;">Chưa có trên máy? Tải ngay tại:</h3>
      <div class="launcher-grid">
        <a class="launcher-store-btn" href="${escapeHtml(galaxyHref)}" target="_blank" rel="noopener noreferrer">
          <strong>🛍️ Galaxy Store</strong>
          <span>${samsung ? "Mở thẳng app Galaxy Store" : "Mở trang Galaxy Store Web"}</span>
        </a>
        <a class="launcher-store-btn" href="${escapeHtml(action.playStoreUrl)}" target="_blank" rel="noopener noreferrer">
          <strong>▶️ Google Play (CH Play)</strong>
          <span>Tải bản chính thức / Fine Lock</span>
        </a>
        <a class="launcher-store-btn" href="${escapeHtml(action.apkUrl)}" target="_blank" rel="noopener noreferrer">
          <strong>📦 APK Chính Chủ (APKMirror)</strong>
          <span>Dành cho máy thiếu vùng / One UI Core</span>
        </a>
        <a class="launcher-store-btn" href="${escapeHtml(action.galaxyStoreWebUrl)}" target="_blank" rel="noopener noreferrer">
          <strong>🌐 Link Web Dự Phòng</strong>
          <span>Mở trang chi tiết Samsung</span>
        </a>
      </div>

      <div class="glass-subpanel" style="font-size:0.82rem;">
        <strong>Đường dẫn thủ công trên One UI:</strong><br/>
        <span>${escapeHtml(action.settingsPath)}</span>
      </div>
    `;

    const retryBtn = body.querySelector("#retryDirectNativeBtn");
    if (retryBtn) {
      retryBtn.addEventListener("click", () => {
        if (global.GalaxyNativeBridge) {
          try {
            const opened = global.GalaxyNativeBridge.openAction(JSON.stringify(action));
            if (opened) {
              modal.hidden = true;
              return;
            }
          } catch { /* fallback below */ }
        }
        window.location.href = action.androidIntentUri;
      });
    }

    const copyBtn = body.querySelector("#copySettingsPathBtn");
    if (copyBtn) {
      copyBtn.addEventListener("click", async () => {
        try {
          await navigator.clipboard.writeText(action.settingsPath);
          if (global.AppToast) global.AppToast("Đã sao chép đường dẫn Cài đặt!");
        } catch {
          if (global.AppToast) global.AppToast(action.settingsPath);
        }
      });
    }

    modal.hidden = false;
  }

  function launchAction(action) {
    if (!action) return;

    // If running inside native Android APK WebView, use native PackageManager & Intent bridge directly!
    if (global.GalaxyNativeBridge) {
      try {
        const opened = global.GalaxyNativeBridge.openAction(JSON.stringify(action));
        if (opened) return;
        openFallbackModal(action, true);
        return;
      } catch {
        openFallbackModal(action, true);
        return;
      }
    }

    if (!isAndroidDevice()) {
      openFallbackModal(action, false);
      return;
    }

    let appOpened = false;
    const onHide = () => {
      if (document.hidden) appOpened = true;
    };
    const onPageHide = () => {
      appOpened = true;
    };

    document.addEventListener("visibilitychange", onHide);
    window.addEventListener("pagehide", onPageHide);

    // Attempt direct Android Intent / Samsung Deep Link
    try {
      const anchor = document.createElement("a");
      anchor.href = action.androidIntentUri;
      anchor.style.display = "none";
      document.body.appendChild(anchor);
      anchor.click();
      anchor.remove();
    } catch {
      // Proceed straight to fallback sheet if browser blocks intent URI
      openFallbackModal(action, true);
      document.removeEventListener("visibilitychange", onHide);
      window.removeEventListener("pagehide", onPageHide);
      return;
    }

    setTimeout(() => {
      document.removeEventListener("visibilitychange", onHide);
      window.removeEventListener("pagehide", onPageHide);
      if (!appOpened && !document.hidden) {
        openFallbackModal(action, true);
      }
    }, 1350);
  }

  global.DeviceLinker = {
    isAndroidDevice,
    isSamsungDevice,
    launchAction,
    openFallbackModal
  };
})(window);
