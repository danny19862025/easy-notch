(() => {
  // --------------------------------------------------------------------------
  // 1. Top Scroll Progress Beam
  // --------------------------------------------------------------------------
  const progressBar = document.getElementById("scroll-progress");
  function updateProgress() {
    if (!progressBar) return;
    const h = document.documentElement.scrollHeight - window.innerHeight;
    const pct = h > 0 ? Math.min(100, Math.max(0, (window.scrollY / h) * 100)) : 0;
    progressBar.style.width = `${pct}%`;
  }
  window.addEventListener("scroll", updateProgress, { passive: true });
  updateProgress();

  // --------------------------------------------------------------------------
  // 2. Cinematic Reveal Observer (Masked Lines + Blur-Up Cards)
  // --------------------------------------------------------------------------
  const revealTargets = document.querySelectorAll(".reveal, .reveal-line");
  if ("IntersectionObserver" in window && revealTargets.length) {
    const io = new IntersectionObserver(
      (entries) => {
        entries.forEach((entry) => {
          if (entry.isIntersecting) {
            entry.target.classList.add("is-visible");
            io.unobserve(entry.target);
          }
        });
      },
      { threshold: 0.12, rootMargin: "0px 0px -28px 0px" }
    );
    revealTargets.forEach((el) => io.observe(el));
  } else {
    revealTargets.forEach((el) => el.classList.add("is-visible"));
  }

  // Trigger hero headline reveal immediately on load
  requestAnimationFrame(() => {
    document.querySelectorAll(".hero-reveal .reveal-line, .hero-reveal .reveal").forEach((el) => {
      el.classList.add("is-visible");
    });
  });

  // --------------------------------------------------------------------------
  // 3. Cursor-Tracking Specular Spotlight on Bento Cards
  // --------------------------------------------------------------------------
  document.querySelectorAll(".spotlight-card").forEach((card) => {
    card.addEventListener("pointermove", (e) => {
      const rect = card.getBoundingClientRect();
      card.style.setProperty("--mx", `${e.clientX - rect.left}px`);
      card.style.setProperty("--my", `${e.clientY - rect.top}px`);
    });
  });

  // --------------------------------------------------------------------------
  // 4. Mobile Navigation
  // --------------------------------------------------------------------------
  const mobileBtn = document.getElementById("mobile-menu-btn");
  const navLinks = document.getElementById("nav-links");
  if (mobileBtn && navLinks) {
    mobileBtn.addEventListener("click", () => {
      const open = navLinks.classList.toggle("open");
      mobileBtn.setAttribute("aria-expanded", String(open));
    });
    navLinks.querySelectorAll("a").forEach((a) => {
      a.addEventListener("click", () => {
        navLinks.classList.remove("open");
        mobileBtn.setAttribute("aria-expanded", "false");
      });
    });
  }

  // Hero top pill jumps smoothly to the interactive reveal showcase
  const heroMiniNotch = document.getElementById("hero-mini-notch");
  if (heroMiniNotch) {
    heroMiniNotch.addEventListener("click", () => {
      document.getElementById("reveal-story")?.scrollIntoView({ behavior: "smooth" });
    });
  }

  // --------------------------------------------------------------------------
  // 5. Scroll-Driven Sticky Notch Reveal Engine
  // --------------------------------------------------------------------------
  const monitorStage = document.getElementById("monitor-stage");
  const notch = document.getElementById("live-notch");
  const handleBtn = document.getElementById("notch-handle-btn");
  const pageLabel = document.getElementById("notch-page-label");
  const dots = document.querySelectorAll(".notch-dot");
  const pages = document.querySelectorAll(".notch-page");
  const dockPills = document.querySelectorAll(".dock-pill[data-dock]");
  const chapters = document.querySelectorAll(".chapter-card");
  const autoBarFill = document.getElementById("notch-auto-fill");
  const autoSlideBtn = document.getElementById("auto-slide-btn");

  const pageOrder = ["clock", "weather", "media", "focus", "notes", "mixer"];
  const pageMeta = {
    pill: { label: "Closed Pill", rgb: "125, 211, 252" },
    clock: { label: "Clock", rgb: "125, 211, 252" },
    weather: { label: "Weather", rgb: "56, 189, 248" },
    media: { label: "Now Playing", rgb: "129, 140, 248" },
    focus: { label: "Focus Timer", rgb: "253, 186, 116" },
    notes: { label: "Notes", rgb: "134, 239, 172" },
    mixer: { label: "Volume Mixer", rgb: "134, 239, 172" }
  };

  let activeIndex = 0;
  let autoSlideEnabled = !window.matchMedia("(prefers-reduced-motion: reduce)").matches;
  let isHoveringNotch = false;
  let autoSlideTimer = null;
  const SLIDE_MS = 3600;

  function restartAutoProgressBar() {
    if (!autoBarFill) return;
    autoBarFill.classList.remove("running");
    void autoBarFill.offsetWidth; // trigger reflow for smooth restart
    if (autoSlideEnabled && !isHoveringNotch && notch?.classList.contains("expanded")) {
      autoBarFill.classList.add("running");
    }
  }

  function stopAutoTimer() {
    if (autoSlideTimer) {
      clearTimeout(autoSlideTimer);
      autoSlideTimer = null;
    }
    if (autoBarFill) autoBarFill.classList.remove("running");
  }

  function scheduleNextSlide() {
    stopAutoTimer();
    if (!autoSlideEnabled || isHoveringNotch || !notch?.classList.contains("expanded")) {
      return;
    }
    restartAutoProgressBar();
    autoSlideTimer = setTimeout(() => {
      const nextIdx = (activeIndex + 1) % pageOrder.length;
      showNotchState(pageOrder[nextIdx]);
    }, SLIDE_MS);
  }

  function setStageRGB(key) {
    const meta = pageMeta[key] || pageMeta.clock;
    if (monitorStage) monitorStage.style.setProperty("--stage-rgb", meta.rgb);
  }

  function highlightChapter(stateKey) {
    chapters.forEach((ch) => {
      ch.classList.toggle("is-active", ch.dataset.chapter === stateKey);
    });
    dockPills.forEach((dp) => {
      dp.classList.toggle("active", dp.dataset.dock === stateKey);
    });
  }

  function showNotchState(stateKey) {
    if (stateKey === "pill") {
      stopAutoTimer();
      if (notch) {
        notch.classList.remove("expanded");
        notch.setAttribute("aria-expanded", "false");
      }
      setStageRGB("pill");
      highlightChapter("pill");
      return;
    }

    const idx = pageOrder.indexOf(stateKey);
    if (idx === -1) return;
    activeIndex = idx;

    if (notch) {
      notch.classList.add("expanded");
      notch.setAttribute("aria-expanded", "true");
    }

    pages.forEach((p) => {
      const pIdx = pageOrder.indexOf(p.dataset.page);
      const isAct = pIdx === idx;
      p.classList.toggle("active", isAct);
      p.classList.toggle("is-prev", pIdx < idx);
    });
    dots.forEach((d) => {
      const act = d.dataset.dot === stateKey;
      d.classList.toggle("active", act);
      d.setAttribute("aria-selected", String(act));
    });
    if (pageLabel) pageLabel.textContent = pageMeta[stateKey]?.label || stateKey;
    setStageRGB(stateKey);
    highlightChapter(stateKey);
    scheduleNextSlide();
  }

  if (autoSlideBtn) {
    autoSlideBtn.addEventListener("click", () => {
      autoSlideEnabled = !autoSlideEnabled;
      autoSlideBtn.textContent = autoSlideEnabled ? "Auto ●" : "Auto ○";
      autoSlideBtn.classList.toggle("active", autoSlideEnabled);
      if (autoSlideEnabled) {
        if (!notch?.classList.contains("expanded")) {
          showNotchState(pageOrder[activeIndex]);
        } else {
          scheduleNextSlide();
        }
      } else {
        stopAutoTimer();
      }
    });
  }

  if (notch) {
    notch.addEventListener("pointerenter", () => {
      isHoveringNotch = true;
      stopAutoTimer();
    });
    notch.addEventListener("pointerleave", () => {
      isHoveringNotch = false;
      scheduleNextSlide();
    });
  }

  // Kick off the reveal: start expanded on Clock and auto-slide smoothly
  setTimeout(() => {
    showNotchState("clock");
  }, 650);

  // Click interactions on notch, dots, dock, and chapters
  if (notch) {
    notch.addEventListener("click", () => {
      if (!notch.classList.contains("expanded")) {
        showNotchState(pageOrder[activeIndex]);
      }
    });

    let wheelLock = false;
    notch.addEventListener(
      "wheel",
      (e) => {
        if (!notch.classList.contains("expanded")) return;
        e.preventDefault();
        if (wheelLock) return;
        wheelLock = true;
        const dir = e.deltaY > 0 ? 1 : -1;
        const nextIdx = (activeIndex + dir + pageOrder.length) % pageOrder.length;
        showNotchState(pageOrder[nextIdx]);
        setTimeout(() => {
          wheelLock = false;
        }, 260);
      },
      { passive: false }
    );
  }

  if (handleBtn) {
    handleBtn.addEventListener("click", (e) => {
      e.stopPropagation();
      showNotchState("pill");
    });
  }

  dots.forEach((dot) => {
    dot.addEventListener("click", (e) => {
      e.stopPropagation();
      showNotchState(dot.dataset.dot);
    });
  });

  dockPills.forEach((pill) => {
    pill.addEventListener("click", () => showNotchState(pill.dataset.dock));
  });

  chapters.forEach((ch) => {
    ch.addEventListener("click", () => showNotchState(ch.dataset.chapter));
  });

  document.addEventListener("keydown", (e) => {
    if (e.key === "Escape" && notch?.classList.contains("expanded")) {
      showNotchState("pill");
    }
  });

  // Scroll-Driven Chapter Activation (desktop sticky storytelling)
  if ("IntersectionObserver" in window && chapters.length) {
    const chapterObserver = new IntersectionObserver(
      (entries) => {
        entries.forEach((entry) => {
          if (entry.isIntersecting) {
            const key = entry.target.dataset.chapter;
            if (key && !(key === "pill" && autoSlideEnabled)) {
              showNotchState(key);
            }
          }
        });
      },
      {
        rootMargin: "-38% 0px -42% 0px",
        threshold: 0.05
      }
    );
    chapters.forEach((ch) => chapterObserver.observe(ch));
  }

  // --------------------------------------------------------------------------
  // 5b. Live Look Controls: 6 Themes & 0-70% Notch Transparency (v0.2.4)
  // --------------------------------------------------------------------------
  const themeSwatches = document.querySelectorAll(".theme-swatch[data-theme]");
  const themeNameEl = document.getElementById("look-theme-name");
  const transparencySlider = document.getElementById("look-transparency-slider");
  const transparencyValEl = document.getElementById("look-transparency-val");

  const NOTCH_THEMES = {
    midnight: {
      name: "Midnight",
      bgRgb: "10, 10, 11",
      edge: "#26262b",
      fg: "#f5f5f7",
      sub: "#9a9aa3",
      faint: "#55555c",
      field: "#1c1c1f",
      card: "#1a1a1d",
      border: "rgba(255, 255, 255, 0.1)",
      accent: "#7dd3fc",
      accentRgb: "125, 211, 252",
      onAccent: "#0b0b0c",
      focus: "#fdba74",
      rest: "#86efac",
      hover: "rgba(255, 255, 255, 0.1)",
      press: "rgba(255, 255, 255, 0.18)",
      handle: "#353540",
      primaryBg: "#ffffff",
      primaryFg: "#050507"
    },
    graphite: {
      name: "Graphite",
      bgRgb: "27, 27, 31",
      edge: "#34343a",
      fg: "#f2f2f5",
      sub: "#a3a3ad",
      faint: "#5f5f68",
      field: "#28282e",
      card: "#24242a",
      border: "rgba(255, 255, 255, 0.11)",
      accent: "#a5b4fc",
      accentRgb: "165, 180, 252",
      onAccent: "#111114",
      focus: "#fdba74",
      rest: "#86efac",
      hover: "rgba(255, 255, 255, 0.1)",
      press: "rgba(255, 255, 255, 0.18)",
      handle: "#45454e",
      primaryBg: "#f2f2f5",
      primaryFg: "#111114"
    },
    ocean: {
      name: "Ocean",
      bgRgb: "7, 19, 31",
      edge: "#1c3350",
      fg: "#eaf4ff",
      sub: "#8fa8c4",
      faint: "#4a6380",
      field: "#10233a",
      card: "#0e1f33",
      border: "rgba(56, 189, 248, 0.16)",
      accent: "#38bdf8",
      accentRgb: "56, 189, 248",
      onAccent: "#04121f",
      focus: "#fdba74",
      rest: "#5eead4",
      hover: "rgba(255, 255, 255, 0.1)",
      press: "rgba(255, 255, 255, 0.18)",
      handle: "#284668",
      primaryBg: "#eaf4ff",
      primaryFg: "#04121f"
    },
    forest: {
      name: "Forest",
      bgRgb: "11, 20, 16",
      edge: "#1f3a2b",
      fg: "#eef7f0",
      sub: "#93ae9c",
      faint: "#4e6a57",
      field: "#13261b",
      card: "#112117",
      border: "rgba(134, 239, 172, 0.15)",
      accent: "#86efac",
      accentRgb: "134, 239, 172",
      onAccent: "#06120b",
      focus: "#fcd34d",
      rest: "#a7f3d0",
      hover: "rgba(255, 255, 255, 0.1)",
      press: "rgba(255, 255, 255, 0.18)",
      handle: "#2a4a37",
      primaryBg: "#eef7f0",
      primaryFg: "#06120b"
    },
    rose: {
      name: "Rose",
      bgRgb: "22, 13, 18",
      edge: "#3a2230",
      fg: "#fff1f6",
      sub: "#c29aae",
      faint: "#6e4b5c",
      field: "#26151d",
      card: "#21131a",
      border: "rgba(249, 168, 212, 0.16)",
      accent: "#f9a8d4",
      accentRgb: "249, 168, 212",
      onAccent: "#1a0710",
      focus: "#fdba74",
      rest: "#86efac",
      hover: "rgba(255, 255, 255, 0.1)",
      press: "rgba(255, 255, 255, 0.18)",
      handle: "#4b2d3e",
      primaryBg: "#fff1f6",
      primaryFg: "#1a0710"
    },
    light: {
      name: "Light",
      bgRgb: "246, 246, 248",
      edge: "#d4d4da",
      fg: "#141417",
      sub: "#5c5c66",
      faint: "#a1a1aa",
      field: "#eaeaee",
      card: "#ffffff",
      border: "rgba(20, 20, 23, 0.11)",
      accent: "#2563eb",
      accentRgb: "37, 99, 235",
      onAccent: "#ffffff",
      focus: "#ea580c",
      rest: "#16a34a",
      hover: "rgba(0, 0, 0, 0.07)",
      press: "rgba(0, 0, 0, 0.12)",
      handle: "#c4c4cc",
      primaryBg: "#141417",
      primaryFg: "#ffffff"
    }
  };

  let currentThemeId = "midnight";
  let currentTransparency = 0;

  function applyNotchLook(themeId, transparencyPct) {
    const t = NOTCH_THEMES[themeId] || NOTCH_THEMES.midnight;
    currentThemeId = themeId in NOTCH_THEMES ? themeId : "midnight";
    currentTransparency = Math.min(70, Math.max(0, Math.round(transparencyPct)));

    if (notch) {
      notch.style.setProperty("--n-bg-rgb", t.bgRgb);
      notch.style.setProperty("--n-alpha", String((100 - currentTransparency) / 100));
      notch.style.setProperty("--n-edge", t.edge);
      notch.style.setProperty("--n-fg", t.fg);
      notch.style.setProperty("--n-sub", t.sub);
      notch.style.setProperty("--n-faint", t.faint);
      notch.style.setProperty("--n-field", t.field);
      notch.style.setProperty("--n-card", t.card);
      notch.style.setProperty("--n-border", t.border);
      notch.style.setProperty("--n-accent", t.accent);
      notch.style.setProperty("--n-accent-rgb", t.accentRgb);
      notch.style.setProperty("--n-on-accent", t.onAccent);
      notch.style.setProperty("--n-focus", t.focus);
      notch.style.setProperty("--n-rest", t.rest);
      notch.style.setProperty("--n-hover", t.hover);
      notch.style.setProperty("--n-press", t.press);
      notch.style.setProperty("--n-handle", t.handle);
      notch.style.setProperty("--n-btn-primary-bg", t.primaryBg);
      notch.style.setProperty("--n-btn-primary-fg", t.primaryFg);
      notch.dataset.notchTheme = currentThemeId;
    }

    if (themeNameEl) themeNameEl.textContent = t.name;
    if (transparencyValEl) transparencyValEl.textContent = `${currentTransparency}%`;
    if (transparencySlider && Number(transparencySlider.value) !== currentTransparency) {
      transparencySlider.value = String(currentTransparency);
    }

    themeSwatches.forEach((sw) => {
      const isAct = sw.dataset.theme === currentThemeId;
      sw.classList.toggle("active", isAct);
      if (sw.getAttribute("role") === "radio") {
        sw.setAttribute("aria-checked", String(isAct));
      }
    });
  }

  themeSwatches.forEach((sw) => {
    sw.addEventListener("click", (e) => {
      e.stopPropagation();
      applyNotchLook(sw.dataset.theme, currentTransparency);
    });
  });

  if (transparencySlider) {
    transparencySlider.addEventListener("input", (e) => {
      e.stopPropagation();
      applyNotchLook(currentThemeId, Number(transparencySlider.value));
    });
  }

  applyNotchLook("midnight", 0);

  // --------------------------------------------------------------------------
  // 6. Live Clocks (Hero Pill + Notch Pill + World Places)
  // --------------------------------------------------------------------------
  const heroTimeEl = document.getElementById("hero-pill-time");
  const closedTimeEl = document.getElementById("notch-closed-time");
  const bigTimeEl = document.getElementById("n-big-time");
  const dateEl = document.getElementById("n-date");
  const cityLabelEl = document.getElementById("n-city-label");
  const cityButtons = document.querySelectorAll(".n-city-btn");

  let selectedTz = null;
  let selectedCityName = "Local Time";

  function formatTime(tz) {
    const opts = { hour: "2-digit", minute: "2-digit", hour12: false };
    if (tz) opts.timeZone = tz;
    return new Intl.DateTimeFormat(undefined, opts).format(new Date());
  }

  function formatDate(tz) {
    const opts = { weekday: "long", month: "short", day: "numeric" };
    if (tz) opts.timeZone = tz;
    return new Intl.DateTimeFormat(undefined, opts).format(new Date());
  }

  function updateClocks() {
    const localNow = formatTime(null);
    if (heroTimeEl) heroTimeEl.textContent = localNow;
    if (closedTimeEl) closedTimeEl.textContent = localNow;
    if (bigTimeEl) bigTimeEl.textContent = formatTime(selectedTz);
    if (dateEl) dateEl.textContent = formatDate(selectedTz);
    if (cityLabelEl) cityLabelEl.textContent = selectedCityName;

    cityButtons.forEach((btn) => {
      const span = btn.querySelector(".city-time");
      if (span) span.textContent = formatTime(btn.dataset.tz || null);
    });
  }

  cityButtons.forEach((btn) => {
    btn.addEventListener("click", (e) => {
      e.stopPropagation();
      cityButtons.forEach((b) => b.classList.remove("active"));
      btn.classList.add("active");
      selectedTz = btn.dataset.tz || null;
      selectedCityName = btn.dataset.city || "Local Time";
      updateClocks();
    });
  });

  updateClocks();
  setInterval(updateClocks, 15000);

  // --------------------------------------------------------------------------
  // 7. Weather °C / °F Toggle
  // --------------------------------------------------------------------------
  const unitBtn = document.getElementById("n-unit-btn");
  const tempMain = document.getElementById("n-weather-temp");
  const closedTemp = document.getElementById("notch-closed-temp");
  const heroTemp = document.getElementById("hero-pill-temp");
  const hourVals = document.querySelectorAll("[data-temp-c]");
  let isF = false;

  if (unitBtn) {
    unitBtn.addEventListener("click", (e) => {
      e.stopPropagation();
      isF = !isF;
      const conv = (c) => (isF ? Math.round((c * 9) / 5 + 32) : c);
      if (tempMain) tempMain.textContent = `${conv(21)}°`;
      if (closedTemp) closedTemp.textContent = `${conv(21)}°`;
      if (heroTemp) heroTemp.textContent = `${conv(21)}°`;
      unitBtn.textContent = isF ? "°F" : "°C";
      hourVals.forEach((el) => {
        el.textContent = `${conv(Number(el.dataset.tempC))}°`;
      });
    });
  }

  // --------------------------------------------------------------------------
  // 8. Media Play/Pause & Equalizer Sync
  // --------------------------------------------------------------------------
  const playBtn = document.getElementById("n-play-btn");
  const eqBarsAll = document.querySelectorAll(".eq-bars");
  const seekFill = document.getElementById("n-seek-fill");
  let isPlaying = true;
  let seekPct = 46;

  if (playBtn) {
    playBtn.addEventListener("click", (e) => {
      e.stopPropagation();
      isPlaying = !isPlaying;
      playBtn.innerHTML = isPlaying
        ? '<svg width="14" height="14" viewBox="0 0 24 24" fill="currentColor"><rect x="6" y="4" width="4" height="16"/><rect x="14" y="4" width="4" height="16"/></svg>'
        : '<svg width="14" height="14" viewBox="0 0 24 24" fill="currentColor"><polygon points="6,4 20,12 6,20"/></svg>';
      eqBarsAll.forEach((eq) => eq.classList.toggle("paused", !isPlaying));
    });
  }

  setInterval(() => {
    if (!isPlaying || !seekFill) return;
    seekPct = seekPct >= 98 ? 10 : seekPct + 0.5;
    seekFill.style.width = `${seekPct}%`;
  }, 1000);

  // --------------------------------------------------------------------------
  // 9. Focus Timer & Ambient Noise Selector
  // --------------------------------------------------------------------------
  const focusTimerEl = document.getElementById("n-focus-timer");
  const focusToggleBtn = document.getElementById("n-focus-toggle");
  const noisePills = document.querySelectorAll("[data-noise]");
  let focusSeconds = 25 * 60;
  let focusRunning = false;

  if (focusToggleBtn) {
    focusToggleBtn.addEventListener("click", (e) => {
      e.stopPropagation();
      focusRunning = !focusRunning;
      focusToggleBtn.textContent = focusRunning ? "Pause" : "Start Focus";
    });
  }

  setInterval(() => {
    if (!focusRunning || !focusTimerEl) return;
    focusSeconds = focusSeconds > 0 ? focusSeconds - 1 : 25 * 60;
    const m = String(Math.floor(focusSeconds / 60)).padStart(2, "0");
    const s = String(focusSeconds % 60).padStart(2, "0");
    focusTimerEl.textContent = `${m}:${s}`;
  }, 1000);

  noisePills.forEach((pill) => {
    pill.addEventListener("click", (e) => {
      e.stopPropagation();
      noisePills.forEach((p) => p.classList.remove("active"));
      pill.classList.add("active");
    });
  });

  // --------------------------------------------------------------------------
  // 10. Mixer Sliders & Install Tabs + Copy
  // --------------------------------------------------------------------------
  document.querySelectorAll(".n-mixer-row input[type='range']").forEach((slider) => {
    slider.addEventListener("input", (e) => {
      e.stopPropagation();
      const valEl = slider.parentElement?.querySelector(".n-mixer-val");
      if (valEl) valEl.textContent = `${slider.value}%`;
    });
  });

  const installTabs = document.querySelectorAll("[data-install-tab]");
  const installPanels = document.querySelectorAll("[data-install-panel]");

  installTabs.forEach((tab) => {
    tab.addEventListener("click", () => {
      const target = tab.dataset.installTab;
      installTabs.forEach((t) => {
        t.classList.remove("active");
        t.setAttribute("aria-selected", "false");
      });
      installPanels.forEach((p) =>
        p.classList.toggle("active", p.dataset.installPanel === target)
      );
      tab.classList.add("active");
      tab.setAttribute("aria-selected", "true");
    });
  });

  // "#install-linux" (hero button, shared links) opens the Linux tab of the install box.
  const openInstallTabFromHash = (e) => {
    if (location.hash !== "#install-linux") return;
    e?.preventDefault?.();
    document.querySelector('[data-install-tab="linux"]')?.click();
    document.getElementById("install")?.scrollIntoView({ behavior: "smooth", block: "start" });
  };
  window.addEventListener("hashchange", openInstallTabFromHash);
  document.querySelectorAll('a[href="#install-linux"]').forEach((a) =>
    a.addEventListener("click", (e) => {
      e.preventDefault();
      if (location.hash === "#install-linux") openInstallTabFromHash();
      else location.hash = "install-linux";
    })
  );
  openInstallTabFromHash();

  document.querySelectorAll(".copy-btn").forEach((btn) => {
    btn.addEventListener("click", async () => {
      const code = btn.closest(".code-block")?.querySelector("pre")?.innerText;
      if (!code) return;
      try {
        await navigator.clipboard.writeText(code.trim());
        const prev = btn.textContent;
        btn.textContent = "Copied!";
        btn.classList.add("copied");
        setTimeout(() => {
          btn.textContent = prev;
          btn.classList.remove("copied");
        }, 1800);
      } catch {
        btn.textContent = "Copy manually";
      }
    });
  });
})();
