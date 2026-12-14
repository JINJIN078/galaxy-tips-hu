// Liquid Glass Water-Droplet Physics:
// 1. Touch/Click anywhere liquid ripple (pooled DOM, zero leaks, crash-safe)
// 2. Touch-hold & slide horizontal navigation across tabs
// 3. Auto weak-device performance tiering
(function (global) {
  "use strict";

  const PERF_MODES = ["ultra", "balanced", "lite"];
  const PERF_LABELS = {
    ultra: "Kính Lỏng",
    balanced: "Cân Bằng",
    lite: "Máy Yếu (Nhẹ)"
  };

  let currentPerf = "ultra";
  let ripplePool = [];
  let rippleCursor = 0;
  let lastMoveRippleTs = 0;

  function detectRecommendedPerfMode() {
    try {
      const reducedMotion = global.matchMedia && global.matchMedia("(prefers-reduced-motion: reduce)").matches;
      const ram = navigator.deviceMemory || 8;
      const cores = navigator.hardwareConcurrency || 8;
      if (reducedMotion || ram <= 4 || cores <= 4) return "lite";
      if (ram <= 6) return "balanced";
      return "ultra";
    } catch {
      return "balanced";
    }
  }

  function applyPerfMode(mode) {
    if (!PERF_MODES.includes(mode)) mode = "ultra";
    currentPerf = mode;
    const html = document.documentElement;
    html.classList.remove("perf-ultra", "perf-balanced", "perf-lite");
    html.classList.add(`perf-${mode}`);
    try {
      localStorage.setItem("galaxy_perf_mode", mode);
    } catch { /* ignore storage quota */ }

    const labelEl = document.getElementById("perfToggleLabel");
    if (labelEl) labelEl.textContent = PERF_LABELS[mode];
    rebuildRipplePool();
  }

  function cyclePerfMode() {
    const idx = PERF_MODES.indexOf(currentPerf);
    const next = PERF_MODES[(idx + 1) % PERF_MODES.length];
    applyPerfMode(next);
    return next;
  }

  function rebuildRipplePool() {
    const stage = document.getElementById("rippleStage");
    if (!stage) return;
    const maxPool = currentPerf === "lite" ? 2 : currentPerf === "balanced" ? 4 : 7;
    if (ripplePool.length === maxPool) return;
    stage.innerHTML = "";
    ripplePool = [];
    rippleCursor = 0;
    for (let i = 0; i < maxPool; i++) {
      const el = document.createElement("span");
      el.className = "liquid-ripple";
      stage.appendChild(el);
      ripplePool.push(el);
    }
  }

  function spawnLiquidRipple(clientX, clientY, scale = 1) {
    if (ripplePool.length === 0) rebuildRipplePool();
    if (ripplePool.length === 0) return;

    const el = ripplePool[rippleCursor];
    rippleCursor = (rippleCursor + 1) % ripplePool.length;

    el.classList.remove("is-active");
    el.style.setProperty("--rx", `${Math.round(clientX)}px`);
    el.style.setProperty("--ry", `${Math.round(clientY)}px`);
    el.style.width = `${Math.round(92 * scale)}px`;
    el.style.height = `${Math.round(92 * scale)}px`;
    el.style.marginLeft = `${Math.round(-46 * scale)}px`;
    el.style.marginTop = `${Math.round(-46 * scale)}px`;

    // Force reflow cleanly for pooled node reuse
    void el.offsetWidth;
    el.classList.add("is-active");
  }

  function initTouchAnywhereRipples() {
    rebuildRipplePool();

    document.addEventListener("pointerdown", (e) => {
      if (e.button !== undefined && e.button !== 0 && e.pointerType === "mouse") return;
      spawnLiquidRipple(e.clientX, e.clientY, 1.05);
    }, { passive: true });

    document.addEventListener("pointermove", (e) => {
      if (currentPerf === "lite") return;
      if (e.buttons === 0 && e.pointerType === "mouse") return;
      const now = performance.now();
      if (now - lastMoveRippleTs < 130) return;
      lastMoveRippleTs = now;
      spawnLiquidRipple(e.clientX, e.clientY, 0.62);
    }, { passive: true });
  }

  // Touch-Hold & Slide Tab Navigation across the Liquid Glass Pill
  function initHoldAndSlideNav(onSelectTab) {
    const pill = document.getElementById("liquidNavPill");
    const indicator = document.getElementById("navDropletIndicator");
    const tooltip = document.getElementById("navGlideTooltip");
    if (!pill || !indicator) return;

    const items = Array.from(pill.querySelectorAll(".nav-item"));
    let activeIndex = Math.max(0, items.findIndex((b) => b.classList.contains("active")));
    let isPointerDown = false;
    let isGliding = false;
    let holdTimer = null;
    let startX = 0;
    let previewIndex = activeIndex;
    let downTargetBtn = null;

    function moveIndicatorToIndex(idx, instant = false) {
      activeIndex = Math.max(0, Math.min(items.length - 1, idx));
      const pct = activeIndex * 100;
      if (instant) indicator.style.transition = "none";
      indicator.style.transform = `translate3d(${pct}%, 0, 0) scale(1)`;
      if (instant) {
        void indicator.offsetWidth;
        indicator.style.transition = "";
      }
      items.forEach((btn, i) => {
        const isAct = i === activeIndex;
        btn.classList.toggle("active", isAct);
        btn.setAttribute("aria-selected", isAct ? "true" : "false");
      });
    }

    function updateGlidePosition(clientX) {
      const rect = pill.getBoundingClientRect();
      const pad = 6;
      const innerWidth = Math.max(1, rect.width - pad * 2);
      const tabWidth = innerWidth / items.length;
      const relX = Math.max(0, Math.min(innerWidth - tabWidth, clientX - rect.left - pad - tabWidth / 2));
      const pctFromLeft = (relX / tabWidth) * 100;

      indicator.style.transform = `translate3d(${pctFromLeft}%, 0, 0) scale(1.12, 1.07)`;

      const hoveredIdx = Math.max(
        0,
        Math.min(items.length - 1, Math.floor(((clientX - rect.left - pad) / innerWidth) * items.length))
      );

      if (hoveredIdx !== previewIndex) {
        previewIndex = hoveredIdx;
        if (navigator.vibrate) {
          try { navigator.vibrate(8); } catch { /* ignore */ }
        }
        onSelectTab(items[previewIndex].dataset.tabTarget, { fromGlide: true });
        items.forEach((b, i) => b.classList.toggle("active", i === previewIndex));
      }

      if (tooltip) {
        const label = items[previewIndex].querySelector(".nav-lbl")?.textContent || "";
        tooltip.textContent = label;
        const tipX = Math.max(16, Math.min(rect.width - 96, clientX - rect.left - 38));
        tooltip.style.left = `${tipX}px`;
      }
    }

    function beginGlide(clientX) {
      if (isGliding) return;
      isGliding = true;
      pill.classList.add("is-gliding");
      if (navigator.vibrate) {
        try { navigator.vibrate(14); } catch { /* ignore */ }
      }
      updateGlidePosition(clientX);
    }

    pill.addEventListener("pointerdown", (e) => {
      isPointerDown = true;
      isGliding = false;
      startX = e.clientX;
      previewIndex = activeIndex;
      downTargetBtn = e.target.closest(".nav-item");
      try { pill.setPointerCapture(e.pointerId); } catch { /* ignore */ }

      clearTimeout(holdTimer);
      holdTimer = setTimeout(() => {
        if (isPointerDown) beginGlide(e.clientX);
      }, 150);
    });

    pill.addEventListener("pointermove", (e) => {
      if (!isPointerDown) return;
      if (!isGliding && Math.abs(e.clientX - startX) > 9) {
        beginGlide(e.clientX);
      }
      if (isGliding) {
        updateGlidePosition(e.clientX);
      }
    });

    function finishPointer(e) {
      if (!isPointerDown) return;
      isPointerDown = false;
      clearTimeout(holdTimer);

      if (isGliding) {
        isGliding = false;
        pill.classList.remove("is-gliding");
        moveIndicatorToIndex(previewIndex);
        onSelectTab(items[previewIndex].dataset.tabTarget, { fromGlide: false });
        spawnLiquidRipple(e.clientX, e.clientY, 1.15);
      } else {
        const hitEl = document.elementFromPoint ? document.elementFromPoint(e.clientX, e.clientY) : null;
        const btn = hitEl?.closest?.(".nav-item") || downTargetBtn || e.target.closest(".nav-item");
        const clickedIdx = btn ? items.indexOf(btn) : activeIndex;
        if (clickedIdx >= 0) {
          moveIndicatorToIndex(clickedIdx);
          onSelectTab(items[clickedIdx].dataset.tabTarget, { fromGlide: false });
        }
      }
      downTargetBtn = null;
    }

    pill.addEventListener("pointerup", finishPointer);
    pill.addEventListener("pointercancel", () => {
      isPointerDown = false;
      isGliding = false;
      clearTimeout(holdTimer);
      pill.classList.remove("is-gliding");
      moveIndicatorToIndex(activeIndex);
    });

    pill.addEventListener("keydown", (e) => {
      if (e.key === "ArrowRight") {
        e.preventDefault();
        const next = (activeIndex + 1) % items.length;
        moveIndicatorToIndex(next);
        onSelectTab(items[next].dataset.tabTarget, { fromGlide: false });
        items[next].focus();
      } else if (e.key === "ArrowLeft") {
        e.preventDefault();
        const prev = (activeIndex - 1 + items.length) % items.length;
        moveIndicatorToIndex(prev);
        onSelectTab(items[prev].dataset.tabTarget, { fromGlide: false });
        items[prev].focus();
      }
    });

    return {
      syncTab(tabKey) {
        const idx = items.findIndex((b) => b.dataset.tabTarget === tabKey);
        if (idx >= 0) moveIndicatorToIndex(idx);
      }
    };
  }

  global.LiquidPhysics = {
    init() {
      let saved = null;
      try { saved = localStorage.getItem("galaxy_perf_mode"); } catch { /* ignore */ }
      applyPerfMode(saved && PERF_MODES.includes(saved) ? saved : detectRecommendedPerfMode());
      initTouchAnywhereRipples();
    },
    applyPerfMode,
    cyclePerfMode,
    getPerfMode: () => currentPerf,
    initHoldAndSlideNav,
    spawnLiquidRipple
  };
})(window);
