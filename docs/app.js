// Site chrome: header state, full-screen menu, install tabs (including the #install-linux deep link), copy buttons.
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

  // The About doors stick under the header slightly apart, then close over the first
  // three quarters of the pinned scroll; the last quarter holds them shut to read.
  // Wheel scrolling moves in steps, so the drawn value glides toward the scroll
  // target each frame instead of jumping with every notch.
  const about = document.querySelector(".about");
  const doors = about?.querySelector(".doors");
  if (doors && !window.matchMedia("(prefers-reduced-motion: reduce)").matches) {
    about.classList.add("about--pinned");
    let drawn = null;
    let frame = 0;
    const targetSplit = () => {
      const pinnedRange = about.offsetHeight - doors.offsetHeight;
      const scrolled = doors.getBoundingClientRect().top - about.getBoundingClientRect().top;
      const progress = pinnedRange > 0 ? Math.min(1, scrolled / (pinnedRange * 0.75)) : 1;
      return 1 - progress * progress * (3 - 2 * progress);
    };
    const step = () => {
      const target = targetSplit();
      drawn = drawn === null ? target : drawn + (target - drawn) * 0.12;
      if (Math.abs(target - drawn) < 0.001) drawn = target;
      doors.style.setProperty("--split", drawn.toFixed(4));
      frame = drawn === target ? 0 : requestAnimationFrame(step);
    };
    const queueDoors = () => {
      if (!frame) frame = requestAnimationFrame(step);
    };
    window.addEventListener("scroll", queueDoors, { passive: true });
    window.addEventListener("resize", queueDoors);
    step();
  }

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

  // "#install-linux" is linked from the hero and shared elsewhere: open the Linux tab.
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
