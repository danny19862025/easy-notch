// Site chrome: floating header, slot-roll nav/buttons, hero word reveal,
// scroll-scrubbed blur & heading reveals, animated circuit diagram, install tabs, copy buttons.
(() => {
  const reducedMotion = window.matchMedia("(prefers-reduced-motion: reduce)").matches;
  const isRtl = document.documentElement.dir === "rtl";

  // ── 1. Floating Header & Mobile Drawer ────────────────────────────────
  const head = document.getElementById("site-head");
  const menuBtn = document.getElementById("menu-btn");
  const menu = document.getElementById("menu");

  if (head) {
    const onScroll = () => head.classList.toggle("is-scrolled", window.scrollY > 24);
    window.addEventListener("scroll", onScroll, { passive: true });
    onScroll();
  }

  if (head && menuBtn && menu) {
    const setOpen = (open) => {
      head.classList.toggle("is-open", open);
      menu.classList.toggle("is-open", open);
      menuBtn.setAttribute("aria-expanded", String(open));
      menuBtn.setAttribute("aria-label", open ? tr("Close menu") : tr("Open menu"));
      document.body.style.overflow = open ? "hidden" : "";
    };
    menuBtn.addEventListener("click", () => setOpen(!head.classList.contains("is-open")));
    menu.querySelectorAll("a").forEach((a) => a.addEventListener("click", () => setOpen(false)));
    document.addEventListener("keydown", (e) => {
      if (e.key === "Escape" && head.classList.contains("is-open")) setOpen(false);
    });
  }

  // ── 2. Dialedweb Slot-Roll Hover Text & Flying Arrow Orbs ─────────────
  if (!reducedMotion) {
    const makeRoll = (el) => {
      if (!el || el.querySelector(".roll-wrap")) return;
      const text = el.textContent.trim();
      if (!text) return;
      const wrap = document.createElement("span");
      wrap.className = "roll-wrap";
      const s1 = document.createElement("span");
      s1.textContent = text;
      const s2 = document.createElement("span");
      s2.textContent = text;
      s2.setAttribute("aria-hidden", "true");
      wrap.append(s1, s2);
      el.textContent = "";
      el.appendChild(wrap);
    };

    document.querySelectorAll(".nav a").forEach(makeRoll);
    document.querySelectorAll(".btn-glass > span:not(.btn-glass__orb), .btn-white > span:not(.btn-white__cap)").forEach(makeRoll);

    document.querySelectorAll(".btn-glass__orb").forEach((orb) => {
      const svg = orb.querySelector("svg");
      if (!svg || orb.querySelector(".orb-clone")) return;
      const clone = svg.cloneNode(true);
      clone.classList.add("orb-clone");
      clone.setAttribute("aria-hidden", "true");
      orb.appendChild(clone);
    });
  }

  // ── 3. Helper to split headline words into spans ──────────────────────
  const splitWords = (el, cls) => {
    const words = [];
    const walk = (parent) => {
      Array.from(parent.childNodes).forEach((node) => {
        if (node.nodeType === 3) {
          const parts = node.textContent.split(/(\s+)/);
          const frag = document.createDocumentFragment();
          parts.forEach((part) => {
            if (!part) return;
            if (/^\s+$/.test(part)) {
              frag.appendChild(document.createTextNode(part));
            } else {
              const span = document.createElement("span");
              span.className = cls;
              span.style.setProperty("--wi", String(words.length));
              span.textContent = part;
              words.push(span);
              frag.appendChild(span);
            }
          });
          parent.replaceChild(frag, node);
        } else if (node.nodeType === 1 && node.tagName !== "BR") {
          walk(node);
        }
      });
    };
    walk(el);
    return words;
  };

  // Hero word-by-word entrance reveal
  const heroTitle = document.getElementById("hero-title");
  if (heroTitle && !isRtl && !reducedMotion) {
    splitWords(heroTitle, "hero-word");
    heroTitle.classList.add("is-split");
  }

  // ── 4. Scroll-Scrubbed Blur Reveal & Word-by-Word Sharpen ─────────────
  const reveals = Array.from(document.querySelectorAll(".reveal"));
  const scrollHeadlines = [];

  if (!reducedMotion) {
    if (!isRtl) {
      document.querySelectorAll(".subheadline").forEach((h) => {
        const words = splitWords(h, "scroll-word");
        if (words.length) scrollHeadlines.push({ el: h, words });
      });
    }

    let rafId = 0;
    const clamp01 = (v) => (v < 0 ? 0 : v > 1 ? 1 : v);

    const updateScrollBlur = () => {
      rafId = 0;
      const vh = window.innerHeight || 900;

      // Scrub every .reveal block from blurred -> sharp as it enters the viewport
      for (const el of reveals) {
        const r = el.getBoundingClientRect();
        // Enter zone: starts sharpening at 98% down viewport, crisp by 66% down viewport
        const enter = clamp01((vh * 0.98 - r.top) / (vh * 0.34));
        // Gentle exit softening only once mostly scrolled above the fixed navbar
        const exit = r.bottom < vh * 0.14 ? clamp01(r.bottom / (vh * 0.14)) : 1;
        const p = Math.min(enter, exit);
        el.style.setProperty("--p", p.toFixed(3));
      }

      // Scrub each .subheadline's words sequentially from blurred/muted -> sharp white
      for (const item of scrollHeadlines) {
        const r = item.el.getBoundingClientRect();
        const progress = clamp01((vh * 0.92 - r.top) / (vh * 0.44));
        const n = item.words.length;
        for (let i = 0; i < n; i++) {
          const start = (i / n) * 0.65;
          const wp = clamp01((progress - start) / 0.35);
          item.words[i].style.setProperty("--wp", wp.toFixed(3));
        }
      }
    };

    const queueBlur = () => {
      if (!rafId) rafId = requestAnimationFrame(updateScrollBlur);
    };

    window.addEventListener("scroll", queueBlur, { passive: true });
    window.addEventListener("resize", queueBlur, { passive: true });
    updateScrollBlur();
  }

  // ── 5. Powerhouse Circuit Diagram Sequential Animation ────────────────
  const circuitRoot = document.getElementById("powerhouse-circuit");
  if (circuitRoot) {
    const nodes = Array.from(circuitRoot.querySelectorAll("[data-circuit-node]"));
    const pulses = Array.from(circuitRoot.querySelectorAll("[data-circuit-pulse]"));
    const dropPulse = document.getElementById("circuit-drop-pulse");
    const junction = document.getElementById("circuit-junction");
    const hub = document.getElementById("circuit-hub");

    if (reducedMotion) {
      nodes.forEach((n) => n.classList.add("is-done"));
      hub?.classList.add("is-lit");
    } else if (nodes.length === 4) {
      const firePath = (pathEl) => {
        if (!pathEl) return;
        pathEl.classList.remove("is-firing");
        void pathEl.getBoundingClientRect();
        pathEl.classList.add("is-firing");
      };

      const runCycle = () => {
        // Reset cleanly
        nodes.forEach((n) => n.classList.remove("is-loading", "is-done"));
        pulses.forEach((p) => p.classList.remove("is-firing"));
        junction?.classList.remove("is-lit");
        hub?.classList.remove("is-lit");

        nodes.forEach((node, idx) => {
          const tStart = 350 + idx * 1450;

          // 1) Start circular progress loader
          setTimeout(() => {
            node.classList.add("is-loading");
          }, tStart);

          // 2) Pop emerald checkmark & fire glowing wire trace
          setTimeout(() => {
            node.classList.remove("is-loading");
            node.classList.add("is-done");
            firePath(pulses[idx]);
          }, tStart + 820);

          // 3) Hit junction dot, fire drop beam into "+ Your Desktop" hub
          setTimeout(() => {
            junction?.classList.add("is-lit");
            firePath(dropPulse);
            hub?.classList.add("is-lit");
          }, tStart + 1320);

          setTimeout(() => {
            junction?.classList.remove("is-lit");
            if (idx < nodes.length - 1) hub?.classList.remove("is-lit");
          }, tStart + 1780);
        });
      };

      runCycle();
      setInterval(runCycle, 8200);
    }
  }

  // ── 6. Install Tabs & #install-linux Deep Link ────────────────────────
  const tabs = document.querySelectorAll("[data-install-tab]");
  const panels = document.querySelectorAll("[data-install-panel]");
  function selectTab(name) {
    tabs.forEach((t) => {
      const on = t.dataset.installTab === name;
      t.classList.toggle("active", on);
      t.setAttribute("aria-selected", String(on));
    });
    panels.forEach((p) => p.classList.toggle("active", p.dataset.installPanel === name));
  }
  tabs.forEach((tab) => tab.addEventListener("click", () => selectTab(tab.dataset.installTab)));

  function openLinuxFromHash() {
    if (location.hash !== "#install-linux") return;
    selectTab("linux");
    document.getElementById("install")?.scrollIntoView({ behavior: "smooth", block: "start" });
  }
  window.addEventListener("hashchange", openLinuxFromHash);
  document.querySelectorAll('a[href="#install-linux"]').forEach((a) =>
    a.addEventListener("click", (e) => {
      e.preventDefault();
      if (location.hash === "#install-linux") openLinuxFromHash();
      else location.hash = "install-linux";
    })
  );
  openLinuxFromHash();

  // ── 7. Copy Buttons for CLI Blocks ────────────────────────────────────
  document.querySelectorAll(".copy-btn").forEach((btn) => {
    const label = btn.textContent;
    btn.addEventListener("click", async () => {
      const code = btn.closest(".code-block")?.querySelector("pre")?.innerText.trim();
      if (!code) return;
      try {
        await navigator.clipboard.writeText(code);
        btn.textContent = tr("Copied");
        btn.classList.add("copied");
      } catch (err) {
        console.warn("Clipboard write was blocked:", err);
        btn.textContent = tr("Select and copy");
      }
      setTimeout(() => {
        btn.textContent = label;
        btn.classList.remove("copied");
      }, 1800);
    });
  });
})();
