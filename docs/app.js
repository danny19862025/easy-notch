// Site chrome: mobile menu, install tabs (including the #install-linux deep link), copy buttons.
(() => {
  const menuBtn = document.getElementById("mobile-menu-btn");
  const navLinks = document.getElementById("nav-links");
  if (menuBtn && navLinks) {
    const setOpen = (open) => {
      navLinks.classList.toggle("open", open);
      menuBtn.setAttribute("aria-expanded", String(open));
    };
    menuBtn.addEventListener("click", () => setOpen(!navLinks.classList.contains("open")));
    navLinks.querySelectorAll("a").forEach((a) => a.addEventListener("click", () => setOpen(false)));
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
        btn.textContent = "Copied";
        btn.classList.add("copied");
      } catch (err) {
        console.warn("Clipboard write was blocked:", err);
        btn.textContent = "Select and copy";
      }
      setTimeout(() => {
        btn.textContent = label;
        btn.classList.remove("copied");
      }, 1800);
    });
  });
})();
