// The live notch on the home page: pages, themes, transparency, and the small
// per-page interactions (clock places, °C/°F, play/pause, focus timer, mixer).
(() => {
  const notch = document.getElementById("live-notch");
  if (!notch) return;

  const handleBtn = document.getElementById("notch-handle-btn");
  const pageLabel = document.getElementById("notch-page-label");
  const readPage = document.getElementById("read-page");
  const readTheme = document.getElementById("read-theme");
  const readAlpha = document.getElementById("read-alpha");
  const dots = document.querySelectorAll(".notch-dot");
  const pages = document.querySelectorAll(".notch-page");
  const dockPills = document.querySelectorAll(".dock-pill[data-dock]");
  const pageCards = document.querySelectorAll(".page-card[data-page]");
  const autoBarFill = document.getElementById("notch-auto-fill");
  const autoSlideBtn = document.getElementById("auto-slide-btn");

  const pageOrder = ["clock", "weather", "media", "focus", "notes", "notifications", "messages", "mixer"];
  const pageLabels = {
    pill: "Closed",
    clock: "Clock",
    weather: "Weather",
    media: "Now Playing",
    focus: "Focus Timer",
    notes: "Notes",
    notifications: "Notifications",
    messages: "Messages",
    mixer: "Volume Mixer"
  };
  // The notch itself stays in English like the app; the page around it uses these.
  const pageNames = {
    pill: tr("Closed"), clock: tr("Clock"), weather: tr("Weather"), media: tr("Now Playing"), focus: tr("Focus Timer"),
    notes: tr("Notes"), notifications: tr("Notifications"), messages: tr("Messages"), mixer: tr("Volume Mixer")
  };
  const SLIDE_MS = 3600;

  let activeIndex = 0;
  let autoSlide = !window.matchMedia("(prefers-reduced-motion: reduce)").matches;
  let hovering = false;
  let slideTimer = null;

  const isOpen = () => notch.classList.contains("expanded");

  function stopAutoSlide() {
    clearTimeout(slideTimer);
    slideTimer = null;
    autoBarFill?.classList.remove("running");
  }

  function scheduleNextSlide() {
    stopAutoSlide();
    if (!autoSlide || hovering || !isOpen()) return;
    if (autoBarFill) {
      void autoBarFill.offsetWidth; // restart the progress animation from zero
      autoBarFill.classList.add("running");
    }
    slideTimer = setTimeout(() => show(pageOrder[(activeIndex + 1) % pageOrder.length]), SLIDE_MS);
  }

  function markActive(key) {
    dockPills.forEach((dp) => dp.classList.toggle("active", dp.dataset.dock === key));
    if (readPage) readPage.textContent = pageNames[key];
  }

  function show(key) {
    if (key === "pill") {
      stopAutoSlide();
      notch.classList.remove("expanded");
      notch.setAttribute("aria-expanded", "false");
      markActive("pill");
      return;
    }
    const idx = pageOrder.indexOf(key);
    if (idx === -1) return;
    activeIndex = idx;
    notch.classList.add("expanded");
    notch.setAttribute("aria-expanded", "true");

    pages.forEach((p) => {
      const pIdx = pageOrder.indexOf(p.dataset.page);
      p.classList.toggle("active", pIdx === idx);
      p.classList.toggle("is-prev", pIdx < idx);
    });
    dots.forEach((d) => {
      const on = d.dataset.dot === key;
      d.classList.toggle("active", on);
      d.setAttribute("aria-selected", String(on));
    });
    if (pageLabel) pageLabel.textContent = pageLabels[key];
    markActive(key);
    scheduleNextSlide();
  }

  autoSlideBtn?.addEventListener("click", () => {
    autoSlide = !autoSlide;
    autoSlideBtn.classList.toggle("active", autoSlide);
    autoSlideBtn.setAttribute("aria-pressed", String(autoSlide));
    if (!autoSlide) stopAutoSlide();
    else if (isOpen()) scheduleNextSlide();
    else show(pageOrder[activeIndex]);
  });
  if (autoSlideBtn && !autoSlide) {
    autoSlideBtn.classList.remove("active");
    autoSlideBtn.setAttribute("aria-pressed", "false");
  }

  notch.addEventListener("pointerenter", () => {
    hovering = true;
    stopAutoSlide();
  });
  notch.addEventListener("pointerleave", () => {
    hovering = false;
    scheduleNextSlide();
  });
  notch.addEventListener("click", () => {
    if (!isOpen()) show(pageOrder[activeIndex]);
  });

  let wheelLocked = false;
  notch.addEventListener(
    "wheel",
    (e) => {
      if (!isOpen()) return;
      e.preventDefault();
      if (wheelLocked) return;
      wheelLocked = true;
      const dir = e.deltaY > 0 ? 1 : -1;
      show(pageOrder[(activeIndex + dir + pageOrder.length) % pageOrder.length]);
      setTimeout(() => (wheelLocked = false), 260);
    },
    { passive: false }
  );

  handleBtn?.addEventListener("click", (e) => {
    e.stopPropagation();
    show("pill");
  });
  dots.forEach((dot) =>
    dot.addEventListener("click", (e) => {
      e.stopPropagation();
      show(dot.dataset.dot);
    })
  );
  dockPills.forEach((pill) => pill.addEventListener("click", () => show(pill.dataset.dock)));
  // A page card opens its page in the live notch and brings the hero screen back into view.
  const screen = document.getElementById("monitor-stage");
  function openFromCard(card) {
    show(card.dataset.page);
    screen?.scrollIntoView({ behavior: "smooth", block: "center" });
  }
  pageCards.forEach((card) => {
    card.tabIndex = 0;
    card.setAttribute("role", "button");
    card.setAttribute("aria-label", tr("Open {page} in the live demo").replace("{page}", pageNames[card.dataset.page]));
    card.addEventListener("click", () => openFromCard(card));
    card.addEventListener("keydown", (e) => {
      if (e.key === "Enter" || e.key === " ") {
        e.preventDefault();
        openFromCard(card);
      }
    });
  });
  document.addEventListener("keydown", (e) => {
    if (e.key === "Escape" && isOpen()) show("pill");
  });

  setTimeout(() => show("clock"), 600);

  // Themes: the same values as Services/Themes.cs in the app.
  const THEMES = {
    midnight: { name: "Midnight", bgRgb: "10, 10, 11", edge: "#26262b", fg: "#f5f5f7", sub: "#9a9aa3", faint: "#55555c", field: "#1c1c1f", card: "#1a1a1d", border: "rgba(255, 255, 255, 0.1)", accent: "#7dd3fc", accentRgb: "125, 211, 252", onAccent: "#0b0b0c", focus: "#fdba74", hover: "rgba(255, 255, 255, 0.1)", press: "rgba(255, 255, 255, 0.18)", handle: "#353540", primaryBg: "#ffffff", primaryFg: "#050507" },
    graphite: { name: "Graphite", bgRgb: "27, 27, 31", edge: "#34343a", fg: "#f2f2f5", sub: "#a3a3ad", faint: "#5f5f68", field: "#28282e", card: "#24242a", border: "rgba(255, 255, 255, 0.11)", accent: "#a5b4fc", accentRgb: "165, 180, 252", onAccent: "#111114", focus: "#fdba74", hover: "rgba(255, 255, 255, 0.1)", press: "rgba(255, 255, 255, 0.18)", handle: "#45454e", primaryBg: "#f2f2f5", primaryFg: "#111114" },
    ocean: { name: "Ocean", bgRgb: "7, 19, 31", edge: "#1c3350", fg: "#eaf4ff", sub: "#8fa8c4", faint: "#4a6380", field: "#10233a", card: "#0e1f33", border: "rgba(56, 189, 248, 0.16)", accent: "#38bdf8", accentRgb: "56, 189, 248", onAccent: "#04121f", focus: "#fdba74", hover: "rgba(255, 255, 255, 0.1)", press: "rgba(255, 255, 255, 0.18)", handle: "#284668", primaryBg: "#eaf4ff", primaryFg: "#04121f" },
    forest: { name: "Forest", bgRgb: "11, 20, 16", edge: "#1f3a2b", fg: "#eef7f0", sub: "#93ae9c", faint: "#4e6a57", field: "#13261b", card: "#112117", border: "rgba(134, 239, 172, 0.15)", accent: "#86efac", accentRgb: "134, 239, 172", onAccent: "#06120b", focus: "#fcd34d", hover: "rgba(255, 255, 255, 0.1)", press: "rgba(255, 255, 255, 0.18)", handle: "#2a4a37", primaryBg: "#eef7f0", primaryFg: "#06120b" },
    rose: { name: "Rose", bgRgb: "22, 13, 18", edge: "#3a2230", fg: "#fff1f6", sub: "#c29aae", faint: "#6e4b5c", field: "#26151d", card: "#21131a", border: "rgba(249, 168, 212, 0.16)", accent: "#f9a8d4", accentRgb: "249, 168, 212", onAccent: "#1a0710", focus: "#fdba74", hover: "rgba(255, 255, 255, 0.1)", press: "rgba(255, 255, 255, 0.18)", handle: "#4b2d3e", primaryBg: "#fff1f6", primaryFg: "#1a0710" },
    light: { name: "Light", bgRgb: "246, 246, 248", edge: "#d4d4da", fg: "#141417", sub: "#5c5c66", faint: "#a1a1aa", field: "#eaeaee", card: "#ffffff", border: "rgba(20, 20, 23, 0.11)", accent: "#2563eb", accentRgb: "37, 99, 235", onAccent: "#ffffff", focus: "#ea580c", hover: "rgba(0, 0, 0, 0.07)", press: "rgba(0, 0, 0, 0.12)", handle: "#c4c4cc", primaryBg: "#141417", primaryFg: "#ffffff" }
  };
  const VAR_NAMES = {
    bgRgb: "--n-bg-rgb", edge: "--n-edge", fg: "--n-fg", sub: "--n-sub", faint: "--n-faint", field: "--n-field",
    card: "--n-card", border: "--n-border", accent: "--n-accent", accentRgb: "--n-accent-rgb", onAccent: "--n-on-accent",
    focus: "--n-focus", hover: "--n-hover", press: "--n-press", handle: "--n-handle",
    primaryBg: "--n-btn-primary-bg", primaryFg: "--n-btn-primary-fg"
  };

  const swatches = document.querySelectorAll(".theme-swatch[data-theme]");
  const themeName = document.getElementById("look-theme-name");
  const slider = document.getElementById("look-transparency-slider");
  const sliderValue = document.getElementById("look-transparency-val");
  const previewName = document.getElementById("preview-name");
  const previewAlpha = document.getElementById("preview-alpha");
  const themeTargets = document.querySelectorAll("[data-notch-theme-target]");
  let themeId = "midnight";
  let transparency = 0;

  function applyLook(id, pct) {
    themeId = id in THEMES ? id : "midnight";
    transparency = Math.min(70, Math.max(0, Math.round(pct)));
    const t = THEMES[themeId];
    themeTargets.forEach((el) => {
      Object.entries(VAR_NAMES).forEach(([key, cssVar]) => el.style.setProperty(cssVar, t[key]));
      el.style.setProperty("--n-alpha", String((100 - transparency) / 100));
    });

    [themeName, readTheme, previewName].forEach((el) => el && (el.textContent = t.name));
    if (sliderValue) sliderValue.textContent = `${transparency}%`;
    if (readAlpha) readAlpha.textContent = `${transparency}%`;
    if (previewAlpha) previewAlpha.textContent = tr("{percent}% transparent").replace("{percent}", transparency);
    if (slider && Number(slider.value) !== transparency) slider.value = String(transparency);
    swatches.forEach((sw) => {
      const on = sw.dataset.theme === themeId;
      sw.classList.toggle("active", on);
      if (sw.getAttribute("role") === "radio") sw.setAttribute("aria-checked", String(on));
    });
  }

  swatches.forEach((sw) => sw.addEventListener("click", () => applyLook(sw.dataset.theme, transparency)));
  slider?.addEventListener("input", () => applyLook(themeId, Number(slider.value)));
  applyLook("midnight", 0);

  const closedTime = document.getElementById("notch-closed-time");
  const nowLabels = document.querySelectorAll(".js-now");
  const bigTime = document.getElementById("n-big-time");
  const dateEl = document.getElementById("n-date");
  const cityLabel = document.getElementById("n-city-label");
  const cityButtons = document.querySelectorAll(".n-city-btn");
  let selectedTz = null;
  let selectedCity = "Local Time";

  const format = (opts, tz) => new Intl.DateTimeFormat(undefined, tz ? { ...opts, timeZone: tz } : opts).format(new Date());
  const timeOf = (tz) => format({ hour: "2-digit", minute: "2-digit", hour12: false }, tz);

  function updateClocks() {
    if (closedTime) closedTime.textContent = timeOf(null);
    nowLabels.forEach((el) => (el.textContent = timeOf(el.dataset.tz || null)));
    if (bigTime) bigTime.textContent = timeOf(selectedTz);
    if (dateEl) dateEl.textContent = format({ weekday: "long", month: "short", day: "numeric" }, selectedTz);
    if (cityLabel) cityLabel.textContent = selectedCity;
    cityButtons.forEach((btn) => {
      const span = btn.querySelector(".city-time");
      if (span) span.textContent = timeOf(btn.dataset.tz || null);
    });
  }
  cityButtons.forEach((btn) =>
    btn.addEventListener("click", (e) => {
      e.stopPropagation();
      cityButtons.forEach((b) => b.classList.toggle("active", b === btn));
      selectedTz = btn.dataset.tz || null;
      selectedCity = btn.dataset.city || "Local Time";
      updateClocks();
    })
  );
  updateClocks();
  setInterval(updateClocks, 15000);

  const unitBtn = document.getElementById("n-unit-btn");
  const tempTargets = [document.getElementById("n-weather-temp"), document.getElementById("notch-closed-temp")];
  const hourTemps = document.querySelectorAll("[data-temp-c]");
  let fahrenheit = false;
  unitBtn?.addEventListener("click", (e) => {
    e.stopPropagation();
    fahrenheit = !fahrenheit;
    const conv = (c) => (fahrenheit ? Math.round((c * 9) / 5 + 32) : c);
    tempTargets.forEach((el) => el && (el.textContent = `${conv(21)}°`));
    hourTemps.forEach((el) => (el.textContent = `${conv(Number(el.dataset.tempC))}°`));
    unitBtn.textContent = fahrenheit ? "°F" : "°C";
  });

  const playBtn = document.getElementById("n-play-btn");
  const eqBars = document.querySelectorAll(".eq-bars");
  const seekFill = document.getElementById("n-seek-fill");
  const PAUSE_ICON = '<svg width="14" height="14" viewBox="0 0 24 24" fill="currentColor" aria-hidden="true"><rect x="6" y="4" width="4" height="16"/><rect x="14" y="4" width="4" height="16"/></svg>';
  const PLAY_ICON = '<svg width="14" height="14" viewBox="0 0 24 24" fill="currentColor" aria-hidden="true"><polygon points="6,4 20,12 6,20"/></svg>';
  let playing = true;
  let seekPct = 46;
  playBtn?.addEventListener("click", (e) => {
    e.stopPropagation();
    playing = !playing;
    playBtn.innerHTML = playing ? PAUSE_ICON : PLAY_ICON;
    eqBars.forEach((eq) => eq.classList.toggle("paused", !playing));
  });
  setInterval(() => {
    if (!playing || !seekFill) return;
    seekPct = seekPct >= 98 ? 10 : seekPct + 0.5;
    seekFill.style.width = `${seekPct}%`;
  }, 1000);

  const focusTimer = document.getElementById("n-focus-timer");
  const focusToggle = document.getElementById("n-focus-toggle");
  const noisePills = document.querySelectorAll("[data-noise]");
  let focusSeconds = 25 * 60;
  let focusRunning = false;
  focusToggle?.addEventListener("click", (e) => {
    e.stopPropagation();
    focusRunning = !focusRunning;
    focusToggle.textContent = focusRunning ? "Pause" : "Start focus";
  });
  setInterval(() => {
    if (!focusRunning || !focusTimer) return;
    focusSeconds = focusSeconds > 0 ? focusSeconds - 1 : 25 * 60;
    const m = String(Math.floor(focusSeconds / 60)).padStart(2, "0");
    const s = String(focusSeconds % 60).padStart(2, "0");
    focusTimer.textContent = `${m}:${s}`;
  }, 1000);
  noisePills.forEach((pill) =>
    pill.addEventListener("click", (e) => {
      e.stopPropagation();
      noisePills.forEach((p) => p.classList.toggle("active", p === pill));
    })
  );

  document.querySelectorAll(".n-mixer-row input[type='range']").forEach((range) =>
    range.addEventListener("input", (e) => {
      e.stopPropagation();
      const value = range.parentElement?.querySelector(".n-mixer-val");
      if (value) value.textContent = `${range.value}%`;
    })
  );
})();
