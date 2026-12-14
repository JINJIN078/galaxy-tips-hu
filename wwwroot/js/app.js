(function (global) {
  "use strict";

  // Global crash-proof error guard for low-end devices
  window.addEventListener("error", (ev) => {
    console.warn("[SafeGuard] Caught UI error:", ev.message);
  });
  window.addEventListener("unhandledrejection", (ev) => {
    console.warn("[SafeGuard] Caught promise rejection:", ev.reason);
    ev.preventDefault();
  });

  const STORAGE_KEYS = {
    device: "galaxy_selected_device_id",
    token: "galaxy_auth_token",
    fingerprint: "galaxy_device_fingerprint",
    cert: "galaxy_device_link_cert",
    apiBase: "galaxy_api_base_url"
  };

  const state = {
    catalog: { devices: [], tips: [], goodLockModules: [], actions: [] },
    selectedDeviceId: "galaxy-a55",
    activeTab: "tips",
    categoryFilter: "all",
    searchQuery: "",
    authToken: null,
    user: null,
    deviceFingerprint: "",
    deviceCert: null,
    oauthPendingProvider: null,
    activeFirstOtpChallenge: null,
    activeForgotOtpChallenge: null,
    geminiStatus: null,
    lastInteractionId: null,
    diagImageBase64: null,
    diagImageMime: null,
    navController: null,
    apiBase: ""
  };

  function escapeHtml(str) {
    return String(str ?? "").replace(/[&<>"']/g, (ch) =>
      ({ "&": "&amp;", "<": "&lt;", ">": "&gt;", '"': "&quot;", "'": "&#39;" }[ch])
    );
  }

  function showToast(message) {
    const stack = document.getElementById("toastStack");
    if (!stack) return;
    const item = document.createElement("div");
    item.className = "glass-toast";
    item.textContent = message;
    stack.appendChild(item);
    while (stack.children.length > 3) {
      stack.firstElementChild?.remove();
    }
    setTimeout(() => item.remove(), 3600);
  }
  global.AppToast = showToast;

  function getOrCreateDeviceFingerprint() {
    try {
      let fp = localStorage.getItem(STORAGE_KEYS.fingerprint);
      if (!fp) {
        const rand = crypto.getRandomValues ? Array.from(crypto.getRandomValues(new Uint8Array(8)), (b) => b.toString(16).padStart(2, "0")).join("") : String(Date.now());
        fp = `GALAXY-${rand.toUpperCase()}`;
        localStorage.setItem(STORAGE_KEYS.fingerprint, fp);
      }
      return fp;
    } catch {
      return "GALAXY-SESSION";
    }
  }

  function resolveApiUrl(path) {
    if (!path.startsWith("/")) return path;
    const base = (state.apiBase || "").trim().replace(/\/+$/, "");
    if (base) return `${base}${path}`;
    if (location.protocol === "file:") return ""; // APK offline mode without server configured
    return path;
  }

  async function apiFetch(url, options = {}, timeoutMs = 15000) {
    const resolved = resolveApiUrl(url);
    if (!resolved) {
      return {
        ok: false,
        status: 0,
        data: { message: "Đang chạy APK chế độ Offline. Hãy vào tab Tài Khoản → Kết nối Backend API để dùng tính năng online (Gemini AI / OTP Server)." }
      };
    }
    const ctrl = new AbortController();
    const timer = setTimeout(() => ctrl.abort(), timeoutMs);
    const headers = { ...(options.headers || {}) };
    if (state.authToken) headers.Authorization = `Bearer ${state.authToken}`;
    if (options.body && typeof options.body === "string" && !headers["Content-Type"]) {
      headers["Content-Type"] = "application/json";
    }

    try {
      const resp = await fetch(resolved, { ...options, headers, signal: ctrl.signal });
      const text = await resp.text();
      let data = null;
      try { data = text ? JSON.parse(text) : {}; } catch { data = { raw: text }; }
      return { ok: resp.ok, status: resp.status, data };
    } catch {
      return { ok: false, status: 0, data: { message: "Không kết nối được tới máy chủ Backend API." } };
    } finally {
      clearTimeout(timer);
    }
  }

  function getSelectedDevice() {
    return (
      state.catalog.devices.find((d) => d.id === state.selectedDeviceId) ||
      state.catalog.devices[0] ||
      { id: "galaxy-a55", name: "Galaxy A55 5G", tier: "upper-mid", chipset: "Exynos 1480", ramRange: "8GB", oneUiVersion: "One UI 6.1", goodLockSupport: "full", goodLockNote: "", recommendedPerfMode: "balanced", supportedModules: [] }
    );
  }

  function getActionById(actionId) {
    return state.catalog.actions.find((a) => a.id === actionId) || null;
  }

  function triggerActionById(actionId) {
    const action = getActionById(actionId);
    if (action) {
      global.DeviceLinker.launchAction(action);
    } else {
      showToast("Không tìm thấy tác vụ liên kết.");
    }
  }

  function switchTab(tabKey, opts = {}) {
    const valid = ["tips", "goodlock", "privacy", "ai", "account"];
    if (!valid.includes(tabKey)) return;
    state.activeTab = tabKey;

    document.querySelectorAll(".tab-panel").forEach((panel) => {
      const isTarget = panel.dataset.tab === tabKey;
      panel.classList.toggle("active", isTarget);
      panel.hidden = !isTarget;
    });

    if (!opts.fromGlide && state.navController) {
      state.navController.syncTab(tabKey);
    }
  }

  function renderDeviceSelectorAndHero() {
    const select = document.getElementById("deviceSelect");
    const dev = getSelectedDevice();

    if (select && select.options.length === 0) {
      state.catalog.devices.forEach((d) => {
        const opt = document.createElement("option");
        opt.value = d.id;
        const tierLbl = d.tier === "flagship" ? "Cao cấp" : d.tier === "upper-mid" ? "Cận cao cấp" : "Tầm trung";
        opt.textContent = `${d.name} (${tierLbl})`;
        select.appendChild(opt);
      });
    }
    if (select) select.value = dev.id;

    document.getElementById("headerDeviceSummary").textContent = `${dev.name} • ${dev.oneUiVersion}`;
    document.getElementById("specName").textContent = dev.name;
    document.getElementById("specChipRam").textContent = `${dev.chipset} / ${dev.ramRange}`;
    document.getElementById("specOneUi").textContent = dev.oneUiVersion;
    document.getElementById("aiCurrentDeviceLabel").textContent = dev.name;

    const glBadge = document.getElementById("heroGoodLockBadge");
    if (glBadge) {
      glBadge.className = "badge-pill";
      if (dev.goodLockSupport === "full") {
        glBadge.classList.add("badge-green");
        glBadge.textContent = "✓ Hỗ trợ Good Lock đầy đủ";
      } else if (dev.goodLockSupport === "partial") {
        glBadge.classList.add("badge-amber");
        glBadge.textContent = "◐ Good Lock một phần / Fine Lock";
      } else {
        glBadge.classList.add("badge-amber");
        glBadge.textContent = "⚡ Dùng Fine Lock + OHO+ (Máy yếu)";
      }
    }

    const tierBadge = document.getElementById("heroTierBadge");
    if (tierBadge) {
      tierBadge.textContent = dev.tier === "flagship" ? "Flagship Samsung" : dev.tier === "upper-mid" ? "Tầm trung cao cấp" : "Tầm trung / Tiết kiệm";
    }
  }

  function createTipCardHtml(tip, dev) {
    const action = getActionById(tip.actionId);
    const actionBtnLabel = action ? action.label : "Mở ngay";
    const illusSvg = global.GalaxyIllustrations.renderIllustrationSvg(tip.illustrationId);
    const catLabel = {
      "privacy-battery": "Chống hao pin & Telemetry",
      "good-lock": "Good Lock Tutorial",
      "performance": "Tối ưu Máy yếu / Mượt",
      "security": "Bảo mật Samsung Knox"
    }[tip.category] || "Mẹo Samsung";

    const stepsPreview = tip.steps
      .slice(0, 2)
      .map((s) => `<li><strong>B${s.stepNumber}:</strong> ${escapeHtml(s.title)}</li>`)
      .join("");

    const compatNote = tip.compatibleGoodLockModules?.length
      ? `<span class="badge-pill badge-soft">${escapeHtml(tip.batterySavingEstimate)}</span>`
      : `<span class="badge-pill badge-green">${escapeHtml(tip.batterySavingEstimate)}</span>`;

    return `
      <article class="glass-card tip-card">
        <div class="tip-illus-box">${illusSvg}</div>
        <div class="tip-top-row">
          <span class="badge-pill badge-blue">${escapeHtml(catLabel)}</span>
          ${compatNote}
        </div>
        <h3 class="tip-title">${escapeHtml(tip.title)}</h3>
        <p class="tip-subtitle">${escapeHtml(tip.subtitle)}</p>
        <ul class="tip-steps-preview">${stepsPreview}</ul>
        <div class="tip-card-actions">
          <button type="button" class="btn-primary-glass" data-action-open="${escapeHtml(tip.actionId)}">
            ⚡ ${escapeHtml(actionBtnLabel)}
          </button>
          <button type="button" class="btn-secondary-glass" data-open-tip="${escapeHtml(tip.id)}">
            📖 Hướng dẫn chi tiết
          </button>
        </div>
      </article>
    `;
  }

  function renderTips() {
    const grid = document.getElementById("tipsGrid");
    const privGrid = document.getElementById("privacyTipsGrid");
    const dev = getSelectedDevice();

    if (grid) {
      const q = state.searchQuery.trim().toLowerCase();
      const filtered = state.catalog.tips.filter((t) => {
        const matchCat = state.categoryFilter === "all" || t.category === state.categoryFilter;
        const matchQ =
          !q ||
          t.title.toLowerCase().includes(q) ||
          t.subtitle.toLowerCase().includes(q) ||
          t.summary.toLowerCase().includes(q) ||
          t.steps.some((s) => s.title.toLowerCase().includes(q) || s.detail.toLowerCase().includes(q));
        return matchCat && matchQ;
      });

      grid.innerHTML = filtered.length
        ? filtered.map((t) => createTipCardHtml(t, dev)).join("")
        : `<div class="glass-card">Không tìm thấy mẹo phù hợp từ khóa "${escapeHtml(state.searchQuery)}".</div>`;
    }

    if (privGrid) {
      const privacyTips = state.catalog.tips.filter((t) => t.category === "privacy-battery" || t.category === "security");
      privGrid.innerHTML = privacyTips.map((t) => createTipCardHtml(t, dev)).join("");
    }
  }

  function renderGoodLock() {
    const dev = getSelectedDevice();
    const grid = document.getElementById("goodLockGrid");
    const tbody = document.getElementById("deviceMatrixBody");

    if (grid) {
      grid.innerHTML = state.catalog.goodLockModules
        .map((m) => {
          const supported = dev.supportedModules.includes(m.id);
          const supportPill = supported
            ? `<span class="badge-pill badge-green">✓ Tương thích ${escapeHtml(dev.name)}</span>`
            : `<span class="badge-pill badge-amber">Dùng Fine Lock / Tùy dòng</span>`;

          const settingsHtml = m.bestSettings
            .slice(0, 3)
            .map((s) => `<li>${escapeHtml(s)}</li>`)
            .join("");

          return `
            <article class="glass-card tip-card">
              <div class="tip-illus-box">${global.GalaxyIllustrations.renderIllustrationSvg(m.illustrationId)}</div>
              <div class="tip-top-row">
                <span class="badge-pill badge-blue">${escapeHtml(m.category)} • ${escapeHtml(m.minOneUi)}</span>
                ${supportPill}
              </div>
              <h3 class="tip-title">${escapeHtml(m.name)} — ${escapeHtml(m.tagline)}</h3>
              <p class="tip-subtitle">${escapeHtml(m.description)}</p>
              <ul class="tip-steps-preview">${settingsHtml}</ul>
              <div class="tip-card-actions">
                <button type="button" class="btn-primary-glass" data-action-open="${escapeHtml(m.actionId)}">
                  ⚡ Mở ${escapeHtml(m.name)} ngay
                </button>
                <button type="button" class="btn-secondary-glass" data-action-open="${dev.goodLockSupport === "finelock" ? "fine-lock" : "good-lock"}">
                  📥 Nguồn tải / APK
                </button>
              </div>
            </article>
          `;
        })
        .join("");
    }

    if (tbody) {
      tbody.innerHTML = state.catalog.devices
        .map((d) => {
          const isCur = d.id === dev.id;
          const glBadge =
            d.goodLockSupport === "full"
              ? `<span class="badge-pill badge-green">Đầy đủ (Galaxy Store)</span>`
              : d.goodLockSupport === "partial"
                ? `<span class="badge-pill badge-amber">Một phần + Fine Lock</span>`
                : `<span class="badge-pill badge-amber">Fine Lock + OHO+</span>`;

          const tierText = d.tier === "flagship" ? "Cao cấp" : d.tier === "upper-mid" ? "Cận cao cấp" : "Tầm trung / Máy yếu";
          return `
            <tr class="${isCur ? "is-current-device" : ""}">
              <td><strong>${escapeHtml(d.name)}</strong><br/><span class="muted-small">${escapeHtml(d.chipset)}</span></td>
              <td>${escapeHtml(tierText)}</td>
              <td>${escapeHtml(d.oneUiVersion)}<br/><span class="muted-small">${escapeHtml(d.ramRange)}</span></td>
              <td>${glBadge}</td>
              <td>${escapeHtml(d.goodLockNote)}</td>
              <td>
                <button type="button" class="glass-chip-btn" data-select-device="${escapeHtml(d.id)}">
                  ${isCur ? "Đang chọn" : "Chọn máy"}
                </button>
              </td>
            </tr>
          `;
        })
        .join("");
    }
  }

  function openTipModal(tipId) {
    const tip = state.catalog.tips.find((t) => t.id === tipId);
    const modal = document.getElementById("tipDetailModal");
    const body = document.getElementById("modalTipBody");
    if (!tip || !modal || !body) return;

    const dev = getSelectedDevice();
    const action = getActionById(tip.actionId);

    const stepsHtml = tip.steps
      .map(
        (s) => `
        <div class="step-card">
          <div style="display:flex;justify-content:space-between;align-items:center;gap:8px;flex-wrap:wrap;">
            <strong>Bước ${s.stepNumber}: ${escapeHtml(s.title)}</strong>
            <span class="badge-pill badge-blue">${escapeHtml(s.highlightControl)}</span>
          </div>
          <p class="muted-small" style="margin-top:5px;">${escapeHtml(s.detail)}</p>
        </div>`
      )
      .join("");

    body.innerHTML = `
      <span class="badge-pill badge-blue">${escapeHtml(tip.impactBadge)} • ${escapeHtml(dev.name)}</span>
      <h2 id="modalTipTitle" style="margin:10px 0 6px;color:#072247;">${escapeHtml(tip.title)}</h2>
      <p class="muted-small" style="margin-bottom:12px;">${escapeHtml(tip.summary)}</p>
      <div class="tip-illus-box" style="margin-bottom:12px;">
        ${global.GalaxyIllustrations.renderIllustrationSvg(tip.illustrationId)}
      </div>
      ${stepsHtml}
      <div class="inline-actions" style="margin-top:12px;">
        <button type="button" class="btn-primary-glass" data-action-open="${escapeHtml(tip.actionId)}">
          ⚡ ${escapeHtml(action ? action.label : "Mở ngay trên máy")}
        </button>
        <button type="button" class="btn-secondary-glass" id="personalizeTipGeminiBtn" data-tip-id="${escapeHtml(tip.id)}">
          ✨ Tùy biến riêng cho ${escapeHtml(dev.name)} (Gemini 3.5 Flash-Lite)
        </button>
      </div>
      <div id="personalizedTipBox" class="glass-subpanel" style="margin-top:12px;" hidden></div>
    `;

    const pBtn = body.querySelector("#personalizeTipGeminiBtn");
    if (pBtn) {
      pBtn.addEventListener("click", () => runPersonalizeTip(tip.id));
    }

    modal.hidden = false;
  }

  async function runPersonalizeTip(tipId) {
    const box = document.getElementById("personalizedTipBox");
    if (!box) return;
    box.hidden = false;
    box.innerHTML = "Đang phân tích cấu hình thiết bị với Gemini...";

    const res = await apiFetch("/api/gemini/personalize-tip", {
      method: "POST",
      body: JSON.stringify({
        tipId,
        deviceId: state.selectedDeviceId,
        weakDeviceMode: global.LiquidPhysics.getPerfMode() === "lite"
      })
    });

    if (!res.ok || !res.data?.result) {
      box.innerHTML = "Không thể kết nối AI lúc này — hãy làm theo các bước chuẩn ở trên.";
      return;
    }

    const r = res.data.result;
    const modeTag = r.mode === "live_gemini_api"
      ? `<span class="badge-pill badge-green">Live ${escapeHtml(r.modelUsed)}</span>`
      : `<span class="badge-pill badge-amber">Gợi ý nội bộ (chưa gắn GEMINI_API_KEY)</span>`;

    const checks = (r.extraChecklist || []).map((c) => `<li>${escapeHtml(c)}</li>`).join("");
    box.innerHTML = `
      <div style="display:flex;justify-content:space-between;align-items:center;gap:8px;margin-bottom:6px;">
        <strong>Khuyến nghị riêng cho ${escapeHtml(r.deviceName)}</strong>
        ${modeTag}
      </div>
      <p style="margin:0 0 6px;font-size:0.84rem;">${escapeHtml(r.personalizedAdvice)}</p>
      <ul class="tip-steps-preview">${checks}</ul>
    `;
  }

  // ---- Gemini AI Streaming Copilot & Multimodal Troubleshooter ----
  async function loadGeminiStatus() {
    const res = await apiFetch("/api/gemini/status");
    if (!res.ok) return;
    state.geminiStatus = res.data;
    const heroPill = document.getElementById("heroGeminiBadge");
    const aiPill = document.getElementById("aiEnginePill");
    const live = res.data.geminiConfigured;
    if (heroPill) {
      heroPill.textContent = live ? "✨ Gemini 4 Hydrogen Live" : "✨ Galaxy AI (Cài GEMINI_API_KEY để bật Live)";
    }
    if (aiPill) {
      aiPill.textContent = live ? `${res.data.primaryModel} (Live)` : `${res.data.primaryModel} (Local Fallback)`;
    }
  }

  function appendChatBubble(role, initialText = "") {
    const list = document.getElementById("aiMessages");
    if (!list) return null;
    const bubble = document.createElement("div");
    bubble.className = `chat-bubble ${role}`;
    bubble.textContent = initialText;
    list.appendChild(bubble);
    list.scrollTop = list.scrollHeight;
    return bubble;
  }

  function appendActionChipsToBubble(bubble, actionIds) {
    if (!bubble || !Array.isArray(actionIds) || actionIds.length === 0) return;
    const wrap = document.createElement("div");
    wrap.className = "bubble-actions";
    actionIds.forEach((aid) => {
      const act = getActionById(aid);
      if (!act) return;
      const btn = document.createElement("button");
      btn.type = "button";
      btn.className = "glass-chip-btn accent-chip";
      btn.textContent = `⚡ ${act.label}`;
      btn.addEventListener("click", () => triggerActionById(aid));
      wrap.appendChild(btn);
    });
    bubble.appendChild(wrap);
  }

  async function sendAiChatMessage(message) {
    if (!message.trim()) return;
    const sendBtn = document.getElementById("aiSendBtn");
    if (sendBtn) sendBtn.disabled = true;

    appendChatBubble("user", message);
    const assistantBubble = appendChatBubble("assistant", "Đang suy nghĩ...");
    const list = document.getElementById("aiMessages");

    try {
      const streamUrl = resolveApiUrl("/api/gemini/chat/stream");
      if (!streamUrl) {
        assistantBubble.textContent = "Đang ở chế độ APK Offline. Hãy nhập địa chỉ Backend API ở tab Tài Khoản để trò chuyện với Gemini 4 Hydrogen, hoặc mở tab Mẹo Hay / Good Lock / Chống Hao Pin để dùng ngay toàn bộ hướng dẫn offline!";
        return;
      }
      const resp = await fetch(streamUrl, {
        method: "POST",
        headers: { "Content-Type": "application/json" },
        body: JSON.stringify({
          message,
          deviceId: state.selectedDeviceId,
          previousInteractionId: state.lastInteractionId,
          weakDeviceMode: global.LiquidPhysics.getPerfMode() === "lite"
        })
      });

      if (!resp.ok || !resp.body) {
        assistantBubble.textContent = "Không thể kết nối Galaxy AI lúc này.";
        return;
      }

      const reader = resp.body.getReader();
      const decoder = new TextDecoder();
      let buffer = "";
      let accumulated = "";
      assistantBubble.textContent = "";

      while (true) {
        const { value, done } = await reader.read();
        if (done) break;
        buffer += decoder.decode(value, { stream: true });

        const frames = buffer.split("\n\n");
        buffer = frames.pop() || "";

        for (const frame of frames) {
          const lines = frame.split("\n");
          let evName = "message";
          let dataRaw = "";
          for (const ln of lines) {
            if (ln.startsWith("event:")) evName = ln.slice(6).trim();
            else if (ln.startsWith("data:")) dataRaw += ln.slice(5).trim();
          }
          if (!dataRaw) continue;
          try {
            const payload = JSON.parse(dataRaw);
            if (evName === "delta" && payload.text) {
              accumulated += payload.text;
              assistantBubble.textContent = accumulated;
              if (list) list.scrollTop = list.scrollHeight;
            } else if (evName === "done") {
              if (payload.interactionId) state.lastInteractionId = payload.interactionId;
              appendActionChipsToBubble(assistantBubble, payload.recommendedActionIds);
            }
          } catch { /* ignore partial frame */ }
        }
      }
    } catch {
      assistantBubble.textContent = "Kết nối bị gián đoạn — bạn có thể bấm thử lại hoặc xem mục Mẹo Hay.";
    } finally {
      if (sendBtn) sendBtn.disabled = false;
    }
  }

  // Memory-safe downscale for weak phones before sending screenshot to Gemini
  function compressScreenshotFile(file) {
    return new Promise((resolve, reject) => {
      if (!file || file.size > 15 * 1024 * 1024) {
        reject(new Error("Ảnh vượt quá 15MB."));
        return;
      }
      const img = new Image();
      const url = URL.createObjectURL(file);
      img.onload = () => {
        try {
          const maxDim = 1024;
          let w = img.width;
          let h = img.height;
          if (w > maxDim || h > maxDim) {
            const ratio = Math.min(maxDim / w, maxDim / h);
            w = Math.round(w * ratio);
            h = Math.round(h * ratio);
          }
          const canvas = document.createElement("canvas");
          canvas.width = w;
          canvas.height = h;
          const ctx = canvas.getContext("2d");
          ctx.drawImage(img, 0, 0, w, h);
          const dataUrl = canvas.toDataURL("image/jpeg", 0.82);
          resolve({ base64: dataUrl, mime: "image/jpeg" });
        } catch (err) {
          reject(err);
        } finally {
          URL.revokeObjectURL(url);
        }
      };
      img.onerror = () => {
        URL.revokeObjectURL(url);
        reject(new Error("Không đọc được ảnh chụp màn hình."));
      };
      img.src = url;
    });
  }

  // ---- Auth, OTP & On-Device 4-Way Identity Linking ----
  function showAuthNotice(html) {
    const el = document.getElementById("authNoticeBanner");
    if (!el) return;
    el.innerHTML = html;
    el.hidden = false;
  }

  function updateAccountUi() {
    const headerLbl = document.getElementById("headerAccountLabel");
    const specStatus = document.getElementById("specIdentityStatus");
    const progressPill = document.getElementById("linkProgressPill");
    const grid = document.getElementById("identityStatusGrid");
    const logoutBtn = document.getElementById("logoutBtn");
    const fpDisplay = document.getElementById("deviceFingerprintDisplay");
    const certLabel = document.getElementById("deviceBindCertLabel");

    if (fpDisplay) fpDisplay.textContent = state.deviceFingerprint;
    if (certLabel) {
      certLabel.textContent = state.deviceCert
        ? `✓ Chứng thực thiết bị: ${state.deviceCert}`
        : "Chưa đồng bộ khóa thiết bị";
    }

    const user = state.user;
    const ids = user?.identities || {};
    const count = user?.linkedCount || 0;

    if (headerLbl) headerLbl.textContent = user ? `${user.displayName} (${count}/4)` : "Đăng nhập";
    if (specStatus) specStatus.textContent = user ? `${count}/4 danh tính trên thiết bị` : "Chưa liên kết đủ 4";
    if (progressPill) progressPill.textContent = `${count} / 4 Đã liên kết`;
    if (logoutBtn) logoutBtn.hidden = !user;

    if (user) {
      const sEl = document.getElementById("linkSamsung");
      const gEl = document.getElementById("linkGoogle");
      const eEl = document.getElementById("linkEmail");
      const pEl = document.getElementById("linkPhone");
      if (sEl && !sEl.value) sEl.value = ids.samsungAccount || "";
      if (gEl && !gEl.value) gEl.value = ids.googleAccount || "";
      if (eEl && !eEl.value) eEl.value = ids.email || "";
      if (pEl && !pEl.value) pEl.value = ids.phoneNumber || "";
    }

    if (grid) {
      const tiles = [
        { name: "Samsung Account", val: ids.samsungAccount, ok: !!ids.samsungAccount },
        { name: "Google Account", val: ids.googleAccount, ok: !!ids.googleAccount },
        { name: "Email xác thực", val: ids.email, ok: !!ids.email },
        { name: "Số điện thoại (SĐT)", val: ids.phoneNumber, ok: !!ids.phoneNumber }
      ];
      grid.innerHTML = tiles
        .map(
          (t) => `
          <div class="identity-tile ${t.ok ? "is-linked" : ""}">
            <strong>${t.ok ? "✓" : "○"} ${escapeHtml(t.name)}</strong><br/>
            <span class="muted-small">${t.val ? escapeHtml(t.val) : "Chưa liên kết"}</span>
          </div>`
        )
        .join("");
    }
  }

  function handleAuthSuccess(payload, message) {
    if (payload?.token) {
      state.authToken = payload.token;
      try { localStorage.setItem(STORAGE_KEYS.token, payload.token); } catch { /* ignore */ }
    }
    if (payload?.user) {
      state.user = payload.user;
    }
    updateAccountUi();
    showAuthNotice(`✓ ${escapeHtml(message)}`);
    showToast(message);
  }

  function switchAuthMode(mode) {
    document.querySelectorAll(".auth-tab").forEach((btn) => {
      btn.classList.toggle("active", btn.dataset.authMode === mode);
    });
    document.getElementById("formLogin").hidden = mode !== "login";
    document.getElementById("formSignup").hidden = mode !== "signup";
    document.getElementById("formOtpLogin").hidden = mode !== "otp-login";
    document.getElementById("formForgotOtp").hidden = mode !== "forgot";
  }

  function bindEventListeners() {
    // Device selection
    document.getElementById("deviceSelect")?.addEventListener("change", (e) => {
      state.selectedDeviceId = e.target.value;
      try { localStorage.setItem(STORAGE_KEYS.device, state.selectedDeviceId); } catch { /* ignore */ }
      renderDeviceSelectorAndHero();
      renderTips();
      renderGoodLock();
      showToast(`Đã chuyển thiết bị sang ${getSelectedDevice().name}`);
    });

    // Performance mode toggle (for weak devices)
    document.getElementById("perfToggleBtn")?.addEventListener("click", () => {
      const next = global.LiquidPhysics.cyclePerfMode();
      const msgs = {
        ultra: "Đã bật Kính Lỏng Siêu Mượt",
        balanced: "Đã bật chế độ Cân Bằng",
        lite: "Đã bật Chế độ Máy Yếu — tắt blur nặng, chống văng app!"
      };
      showToast(msgs[next]);
    });

    document.getElementById("headerAccountBtn")?.addEventListener("click", () => switchTab("account"));

    // Delegated clicks for "Mở ngay", Jump Tab, Tip Modal, Device Matrix select
    document.body.addEventListener("click", (e) => {
      const actionBtn = e.target.closest("[data-action-open]");
      if (actionBtn) {
        triggerActionById(actionBtn.dataset.actionOpen);
        return;
      }

      const jumpBtn = e.target.closest("[data-jump-tab]");
      if (jumpBtn) {
        switchTab(jumpBtn.dataset.jumpTab);
        return;
      }

      const tipBtn = e.target.closest("[data-open-tip]");
      if (tipBtn) {
        openTipModal(tipBtn.dataset.openTip);
        return;
      }

      const selDevBtn = e.target.closest("[data-select-device]");
      if (selDevBtn) {
        state.selectedDeviceId = selDevBtn.dataset.selectDevice;
        try { localStorage.setItem(STORAGE_KEYS.device, state.selectedDeviceId); } catch { /* ignore */ }
        renderDeviceSelectorAndHero();
        renderTips();
        renderGoodLock();
        showToast(`Đã chọn ${getSelectedDevice().name}`);
      }
    });

    // Category filter & search
    document.getElementById("categoryFilters")?.addEventListener("click", (e) => {
      const pill = e.target.closest(".filter-pill");
      if (!pill) return;
      document.querySelectorAll(".filter-pill").forEach((p) => p.classList.remove("active"));
      pill.classList.add("active");
      state.categoryFilter = pill.dataset.cat;
      renderTips();
    });

    document.getElementById("tipSearchInput")?.addEventListener("input", (e) => {
      state.searchQuery = e.target.value;
      renderTips();
    });

    // Modals close
    const closeTip = () => { document.getElementById("tipDetailModal").hidden = true; };
    const closeLauncher = () => { document.getElementById("actionLauncherModal").hidden = true; };
    document.getElementById("closeTipModalBtn")?.addEventListener("click", closeTip);
    document.getElementById("closeLauncherModalBtn")?.addEventListener("click", closeLauncher);
    document.getElementById("tipDetailModal")?.addEventListener("click", (e) => {
      if (e.target.id === "tipDetailModal") closeTip();
    });
    document.getElementById("actionLauncherModal")?.addEventListener("click", (e) => {
      if (e.target.id === "actionLauncherModal") closeLauncher();
    });

    // Gemini AI Chat & Quick Prompts
    document.getElementById("aiChatForm")?.addEventListener("submit", (e) => {
      e.preventDefault();
      const input = document.getElementById("aiChatInput");
      const msg = input.value.trim();
      if (!msg) return;
      input.value = "";
      sendAiChatMessage(msg);
    });

    document.querySelectorAll("[data-ai-prompt]").forEach((btn) => {
      btn.addEventListener("click", () => sendAiChatMessage(btn.dataset.aiPrompt));
    });

    document.getElementById("aiNewChatBtn")?.addEventListener("click", () => {
      state.lastInteractionId = null;
      const list = document.getElementById("aiMessages");
      if (list) list.innerHTML = "";
      appendChatBubble("assistant", `Xin chào! Tôi là Galaxy AI Copilot. Bạn đang dùng ${getSelectedDevice().name} — hãy hỏi tôi bất cứ điều gì về Good Lock, chống hao pin Google/Samsung hoặc tối ưu máy yếu.`);
    });

    // Screenshot Upload + Gemini Structured Diagnosis
    const imgInput = document.getElementById("diagImageInput");
    imgInput?.addEventListener("change", async () => {
      const file = imgInput.files?.[0];
      if (!file) return;
      try {
        const compressed = await compressScreenshotFile(file);
        state.diagImageBase64 = compressed.base64;
        state.diagImageMime = compressed.mime;
        document.getElementById("diagPreviewImg").src = compressed.base64;
        document.getElementById("diagPreviewWrap").hidden = false;
      } catch (err) {
        showToast(err.message || "Không thể xử lý ảnh.");
      }
    });

    document.getElementById("diagClearImgBtn")?.addEventListener("click", () => {
      state.diagImageBase64 = null;
      state.diagImageMime = null;
      if (imgInput) imgInput.value = "";
      document.getElementById("diagPreviewWrap").hidden = true;
    });

    document.getElementById("aiDiagForm")?.addEventListener("submit", async (e) => {
      e.preventDefault();
      const symptom = document.getElementById("diagSymptom").value.trim();
      const box = document.getElementById("diagResultBox");
      const btn = document.getElementById("diagSubmitBtn");
      if (!symptom && !state.diagImageBase64) {
        showToast("Hãy nhập triệu chứng hoặc chọn ảnh màn hình.");
        return;
      }
      btn.disabled = true;
      box.hidden = false;
      box.innerHTML = "Đang phân tích dữ liệu qua Gemini Interactions API...";

      const res = await apiFetch("/api/gemini/diagnose", {
        method: "POST",
        body: JSON.stringify({
          symptom,
          deviceId: state.selectedDeviceId,
          imageBase64: state.diagImageBase64,
          imageMimeType: state.diagImageMime
        })
      }, 30000);

      btn.disabled = false;
      if (!res.ok || !res.data?.diagnosis) {
        box.innerHTML = escapeHtml(res.data?.message || "Lỗi phân tích chẩn đoán.");
        return;
      }

      const d = res.data.diagnosis;
      const drainers = (d.suspectedBatteryDrainers || []).map((x) => `<li>${escapeHtml(x)}</li>`).join("");
      const steps = (d.recommendedSteps || []).map((x) => `<li>${escapeHtml(x)}</li>`).join("");
      const actBtns = (d.recommendedActionIds || [])
        .map((id) => {
          const act = getActionById(id);
          return act ? `<button type="button" class="btn-primary-glass" data-action-open="${escapeHtml(id)}">⚡ ${escapeHtml(act.label)}</button>` : "";
        })
        .join("");

      box.innerHTML = `
        <div style="display:flex;justify-content:space-between;align-items:center;gap:8px;margin-bottom:8px;">
          <strong>Kết quả Chẩn đoán</strong>
          <span class="badge-pill ${d.mode === "live_gemini_api" ? "badge-green" : "badge-amber"}">
            ${d.mode === "live_gemini_api" ? `Live ${escapeHtml(d.modelUsed)}` : "Chẩn đoán nội bộ (chưa gắn GEMINI_API_KEY)"}
          </span>
        </div>
        <p style="margin:0 0 8px;">${escapeHtml(d.summary)}</p>
        <strong>Tác nhân nghi ngờ gây hao pin / nóng máy:</strong>
        <ul class="tip-steps-preview" style="margin:4px 0 8px;">${drainers}</ul>
        <strong>Các bước xử lý ngay:</strong>
        <ol class="tip-steps-preview" style="margin:4px 0 8px;">${steps}</ol>
        <p class="muted-small" style="margin-bottom:10px;"><strong>Good Lock:</strong> ${escapeHtml(d.goodLockAdvice)}</p>
        <div class="inline-actions">${actBtns}</div>
      `;
    });

    // Auth Tabs & Flows
    document.querySelectorAll(".auth-tab").forEach((btn) => {
      btn.addEventListener("click", () => switchAuthMode(btn.dataset.authMode));
    });

    // Google / Samsung OAuth drawer
    const openOAuthDrawer = (provider) => {
      state.oauthPendingProvider = provider;
      const drawer = document.getElementById("oauthInputDrawer");
      document.getElementById("oauthDrawerTitle").textContent =
        provider === "google" ? "Đăng nhập / Liên kết Google Account" : "Đăng nhập / Liên kết Samsung Account";
      document.getElementById("oauthDrawerHint").textContent =
        "Nhập tài khoản để đăng nhập và gắn liên kết trực tiếp ngay trên thiết bị này.";
      drawer.hidden = false;
      document.getElementById("oauthEmailInput").focus();
    };
    document.getElementById("btnGoogleOAuth")?.addEventListener("click", () => openOAuthDrawer("google"));
    document.getElementById("btnSamsungOAuth")?.addEventListener("click", () => openOAuthDrawer("samsung"));

    document.getElementById("oauthConfirmBtn")?.addEventListener("click", async () => {
      const accountIdentifier = document.getElementById("oauthEmailInput").value.trim();
      if (!state.oauthPendingProvider || !accountIdentifier) {
        showToast("Vui lòng nhập email tài khoản.");
        return;
      }
      const res = await apiFetch("/api/auth/oauth", {
        method: "POST",
        body: JSON.stringify({
          provider: state.oauthPendingProvider,
          accountIdentifier,
          deviceId: state.selectedDeviceId,
          deviceFingerprint: state.deviceFingerprint
        })
      });
      if (!res.ok) {
        showAuthNotice(escapeHtml(res.data?.message || "Đăng nhập thất bại."));
        return;
      }
      document.getElementById("oauthInputDrawer").hidden = true;
      handleAuthSuccess(res.data.data, res.data.message);
    });

    // Login Password
    document.getElementById("formLogin")?.addEventListener("submit", async (e) => {
      e.preventDefault();
      const identifier = document.getElementById("loginIdentifier").value.trim();
      const password = document.getElementById("loginPassword").value;
      const res = await apiFetch("/api/auth/login", {
        method: "POST",
        body: JSON.stringify({ identifier, password, deviceFingerprint: state.deviceFingerprint })
      });
      if (!res.ok) {
        showAuthNotice(escapeHtml(res.data?.message || "Đăng nhập thất bại."));
        return;
      }
      const payload = res.data.data;
      if (payload.requiresFirstLoginOtp) {
        state.activeFirstOtpChallenge = { challengeId: payload.challengeId, target: payload.rawTarget };
        switchAuthMode("otp-login");
        document.getElementById("otpLoginTarget").value = payload.rawTarget;
        document.getElementById("otpLoginVerifyBlock").hidden = false;
        const preview = payload.devOtpPreview
          ? ` (Local Dev OTP Preview: <strong>${escapeHtml(payload.devOtpPreview)}</strong>)`
          : "";
        showAuthNotice(`🔐 ${escapeHtml(res.data.message)} Gửi tới ${escapeHtml(payload.otpTarget)}${preview}`);
        return;
      }
      handleAuthSuccess(payload, res.data.message);
    });

    // Register -> First-Login OTP
    document.getElementById("formSignup")?.addEventListener("submit", async (e) => {
      e.preventDefault();
      const res = await apiFetch("/api/auth/register", {
        method: "POST",
        body: JSON.stringify({
          displayName: document.getElementById("regName").value.trim(),
          email: document.getElementById("regEmail").value.trim() || null,
          phoneNumber: document.getElementById("regPhone").value.trim() || null,
          password: document.getElementById("regPassword").value,
          samsungAccount: document.getElementById("regSamsung").value.trim() || null,
          googleAccount: document.getElementById("regGoogle").value.trim() || null,
          deviceId: state.selectedDeviceId,
          deviceFingerprint: state.deviceFingerprint
        })
      });
      if (!res.ok) {
        showAuthNotice(escapeHtml(res.data?.message || "Đăng ký thất bại."));
        return;
      }
      const p = res.data.data;
      state.activeFirstOtpChallenge = { challengeId: p.challengeId, target: p.rawTarget };
      switchAuthMode("otp-login");
      document.getElementById("otpLoginTarget").value = p.rawTarget;
      document.getElementById("otpLoginVerifyBlock").hidden = false;
      const preview = p.devOtpPreview ? `<br/>Mã OTP test nội bộ: <strong>${escapeHtml(p.devOtpPreview)}</strong>` : "";
      showAuthNotice(`📩 ${escapeHtml(res.data.message)} (Tới ${escapeHtml(p.otpTarget)})${preview}`);
    });

    // Send OTP First Login
    document.getElementById("sendFirstLoginOtpBtn")?.addEventListener("click", async () => {
      const target = document.getElementById("otpLoginTarget").value.trim();
      const channel = document.getElementById("otpLoginChannel").value;
      const res = await apiFetch("/api/auth/otp/send", {
        method: "POST",
        body: JSON.stringify({ target, channel, purpose: "first_login" })
      });
      if (!res.ok) {
        showAuthNotice(escapeHtml(res.data?.message || "Không gửi được OTP."));
        return;
      }
      const p = res.data.data;
      state.activeFirstOtpChallenge = { challengeId: p.challengeId, target };
      document.getElementById("otpLoginVerifyBlock").hidden = false;
      const preview = p.devOtpPreview ? `<br/>Mã OTP test nội bộ: <strong>${escapeHtml(p.devOtpPreview)}</strong>` : "";
      showAuthNotice(`📩 ${escapeHtml(res.data.message)}${preview}`);
    });

    // Verify OTP Login
    document.getElementById("formOtpLogin")?.addEventListener("submit", async (e) => {
      e.preventDefault();
      if (!state.activeFirstOtpChallenge) {
        showAuthNotice("Hãy bấm 'Gửi mã OTP 6 số' trước.");
        return;
      }
      const code = document.getElementById("otpLoginCode").value.trim();
      const res = await apiFetch("/api/auth/otp/verify-login", {
        method: "POST",
        body: JSON.stringify({
          challengeId: state.activeFirstOtpChallenge.challengeId,
          target: state.activeFirstOtpChallenge.target,
          code,
          deviceFingerprint: state.deviceFingerprint
        })
      });
      if (!res.ok) {
        showAuthNotice(escapeHtml(res.data?.message || "OTP không hợp lệ."));
        return;
      }
      state.activeFirstOtpChallenge = null;
      handleAuthSuccess(res.data.data, res.data.message);
    });

    // Send OTP Forgot Password
    document.getElementById("sendForgotOtpBtn")?.addEventListener("click", async () => {
      const target = document.getElementById("forgotTarget").value.trim();
      const channel = document.getElementById("forgotChannel").value;
      const res = await apiFetch("/api/auth/otp/send", {
        method: "POST",
        body: JSON.stringify({ target, channel, purpose: "reset_password" })
      });
      if (!res.ok) {
        showAuthNotice(escapeHtml(res.data?.message || "Không gửi được OTP khôi phục."));
        return;
      }
      const p = res.data.data;
      state.activeForgotOtpChallenge = { challengeId: p.challengeId, target };
      document.getElementById("forgotVerifyBlock").hidden = false;
      const preview = p.devOtpPreview ? `<br/>Mã OTP khôi phục (nội bộ): <strong>${escapeHtml(p.devOtpPreview)}</strong>` : "";
      showAuthNotice(`🔐 ${escapeHtml(res.data.message)}${preview}`);
    });

    // Reset Password with OTP
    document.getElementById("formForgotOtp")?.addEventListener("submit", async (e) => {
      e.preventDefault();
      if (!state.activeForgotOtpChallenge) {
        showAuthNotice("Hãy gửi mã OTP quên mật khẩu trước.");
        return;
      }
      const res = await apiFetch("/api/auth/otp/reset-password", {
        method: "POST",
        body: JSON.stringify({
          challengeId: state.activeForgotOtpChallenge.challengeId,
          target: state.activeForgotOtpChallenge.target,
          code: document.getElementById("forgotOtpCode").value.trim(),
          newPassword: document.getElementById("forgotNewPass").value
        })
      });
      if (!res.ok) {
        showAuthNotice(escapeHtml(res.data?.message || "Đổi mật khẩu thất bại."));
        return;
      }
      state.activeForgotOtpChallenge = null;
      switchAuthMode("login");
      showAuthNotice(`✓ ${escapeHtml(res.data.message)}`);
      showToast(res.data.message);
    });

    // Link all 4 identities on device
    document.getElementById("linkIdentitiesForm")?.addEventListener("submit", async (e) => {
      e.preventDefault();
      if (!state.authToken) {
        showAuthNotice("Bạn cần đăng nhập (Google, Samsung, Email hoặc OTP) trước khi lưu liên kết 4 tài khoản trên thiết bị.");
        return;
      }
      const res = await apiFetch("/api/auth/link-identities", {
        method: "POST",
        body: JSON.stringify({
          samsungAccount: document.getElementById("linkSamsung").value.trim() || null,
          googleAccount: document.getElementById("linkGoogle").value.trim() || null,
          email: document.getElementById("linkEmail").value.trim() || null,
          phoneNumber: document.getElementById("linkPhone").value.trim() || null,
          deviceId: state.selectedDeviceId,
          deviceModel: getSelectedDevice().name,
          deviceFingerprint: state.deviceFingerprint,
          preferredPerfMode: global.LiquidPhysics.getPerfMode()
        })
      });
      if (!res.ok) {
        showAuthNotice(escapeHtml(res.data?.message || "Không thể liên kết danh tính."));
        return;
      }
      state.user = res.data.data.user;
      state.deviceCert = res.data.data.deviceLinkCert;
      try { localStorage.setItem(STORAGE_KEYS.cert, state.deviceCert); } catch { /* ignore */ }
      updateAccountUi();
      showAuthNotice(`✓ ${escapeHtml(res.data.message)}`);
      showToast(res.data.message);
    });

    document.getElementById("logoutBtn")?.addEventListener("click", () => {
      state.authToken = null;
      state.user = null;
      state.deviceCert = null;
      try {
        localStorage.removeItem(STORAGE_KEYS.token);
        localStorage.removeItem(STORAGE_KEYS.cert);
      } catch { /* ignore */ }
      ["linkSamsung", "linkGoogle", "linkEmail", "linkPhone"].forEach((id) => {
        const inp = document.getElementById(id);
        if (inp) inp.value = "";
      });
      updateAccountUi();
      showToast("Đã đăng xuất an toàn.");
    });

    // Save custom backend API URL (for standalone Android APK)
    document.getElementById("saveApiBaseBtn")?.addEventListener("click", async () => {
      const inp = document.getElementById("apiBaseUrlInput");
      const val = (inp?.value || "").trim().replace(/\/+$/, "");
      state.apiBase = val;
      try {
        if (val) localStorage.setItem(STORAGE_KEYS.apiBase, val);
        else localStorage.removeItem(STORAGE_KEYS.apiBase);
      } catch { /* ignore */ }
      await loadGeminiStatus();
      showToast(val ? `Đã lưu server API: ${val}` : "Đã xóa server API tùy chỉnh.");
    });
  }

  async function loadBundledCatalogFallback() {
    // 1. Native Android APK bridge (avoids Chromium file:// fetch restrictions)
    if (global.GalaxyNativeBridge && typeof global.GalaxyNativeBridge.getOfflineCatalogJson === "function") {
      try {
        const raw = global.GalaxyNativeBridge.getOfflineCatalogJson();
        if (raw) return JSON.parse(raw);
      } catch { /* fall through */ }
    }
    // 2. Standard HTTP/HTTPS fetch
    try {
      const resp = await fetch("data/catalog.json");
      if (resp.ok) return await resp.json();
    } catch { /* fall through */ }
    // 3. XHR fallback for file:// contexts without bridge
    return new Promise((resolve) => {
      try {
        const xhr = new XMLHttpRequest();
        xhr.open("GET", "data/catalog.json", true);
        xhr.onload = () => {
          try { resolve(xhr.responseText ? JSON.parse(xhr.responseText) : null); } catch { resolve(null); }
        };
        xhr.onerror = () => resolve(null);
        xhr.send();
      } catch {
        resolve(null);
      }
    });
  }

  async function bootstrap() {
    global.LiquidPhysics.init();
    state.navController = global.LiquidPhysics.initHoldAndSlideNav((tabKey, opts) => switchTab(tabKey, opts));
    state.deviceFingerprint = getOrCreateDeviceFingerprint();

    try {
      const savedDev = localStorage.getItem(STORAGE_KEYS.device);
      if (savedDev) state.selectedDeviceId = savedDev;
      state.authToken = localStorage.getItem(STORAGE_KEYS.token);
      state.deviceCert = localStorage.getItem(STORAGE_KEYS.cert);
      state.apiBase = localStorage.getItem(STORAGE_KEYS.apiBase) || "";
      const apiInput = document.getElementById("apiBaseUrlInput");
      if (apiInput && state.apiBase) apiInput.value = state.apiBase;
    } catch { /* ignore */ }

    const catRes = await apiFetch("/api/catalog");
    if (catRes.ok && catRes.data) {
      state.catalog = catRes.data;
    } else {
      const offlineCat = await loadBundledCatalogFallback();
      if (offlineCat) state.catalog = offlineCat;
    }

    renderDeviceSelectorAndHero();
    renderTips();
    renderGoodLock();
    bindEventListeners();

    if (state.authToken) {
      const meRes = await apiFetch("/api/auth/me");
      if (meRes.ok && meRes.data?.user) {
        state.user = meRes.data.user;
      } else if (meRes.status === 401) {
        state.authToken = null;
      }
    }
    updateAccountUi();
    await loadGeminiStatus();

    appendChatBubble(
      "assistant",
      `Xin chào! Tôi là Galaxy AI Copilot (powered by Gemini API). Đang tối ưu cho ${getSelectedDevice().name}. Hãy chọn câu hỏi nhanh bên trên hoặc tải ảnh pin để tôi phân tích nhé!`
    );

    if ("serviceWorker" in navigator && (location.protocol === "https:" || location.hostname === "localhost" || location.hostname === "127.0.0.1")) {
      navigator.serviceWorker.register("sw.js").catch(() => {});
    }
  }

  document.addEventListener("DOMContentLoaded", bootstrap);
})(window);
