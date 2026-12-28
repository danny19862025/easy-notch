// Site chrome: floating header scroll state, mobile drawer, scroll reveals, install tabs, copy buttons.
(() => {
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

  // Hero headline word-by-word reveal (Dialedweb-style; skipped on RTL & reduced motion)
  const heroTitle = document.getElementById("hero-title");
  if (
    heroTitle &&
    document.documentElement.dir !== "rtl" &&
    !window.matchMedia("(prefers-reduced-motion: reduce)").matches
  ) {
    let idx = 0;
    const wrapWords = (parent) => {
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
              span.className = "hero-word";
              span.style.setProperty("--wi", String(idx++));
              span.textContent = part;
              frag.appendChild(span);
            }
          });
          parent.replaceChild(frag, node);
        } else if (node.nodeType === 1 && node.tagName !== "BR") {
          wrapWords(node);
        }
      });
    };
    wrapWords(heroTitle);
    heroTitle.classList.add("is-split");
  }

  // Smooth scroll-reveal for sections and bento grids
  const reveals = document.querySelectorAll(".reveal");
  if (reveals.length && "IntersectionObserver" in window && !window.matchMedia("(prefers-reduced-motion: reduce)").matches) {
    const io = new IntersectionObserver(
      (entries) => {
        entries.forEach((entry) => {
          if (entry.isIntersecting) {
            entry.target.classList.add("is-visible");
            io.unobserve(entry.target);
          }
        });
      },
      { threshold: 0.08, rootMargin: "0px 0px -40px 0px" }
    );
    reveals.forEach((el) => io.observe(el));
  } else {
    reveals.forEach((el) => el.classList.add("is-visible"));
  }

  // Install tabs + #install-linux deep link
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

  // Copy buttons for CLI blocks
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
