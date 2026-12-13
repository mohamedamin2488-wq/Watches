// =====================================================================
// Your Watches – dashboard shell: theme, side menu, page search, toasts.
// Loaded on every dashboard page. Texts go through window.t() so they
// follow the dashboard language (see _Layout.cshtml).
// =====================================================================
(function () {
  "use strict";

  const t = window.t || ((s) => s);
  const body = document.body;

  // ---------- Theme (light / dark / automatic) -------------------------
  const themeBtn = document.getElementById("themeToggle");
  const themeIcon = document.getElementById("themeIcon");
  const systemDark = window.matchMedia("(prefers-color-scheme: dark)");

  function paintThemeIcon() {
    if (themeIcon) {
      themeIcon.className = "bi " + (body.classList.contains("dark-mode") ? "bi-sun" : "bi-moon-stars");
    }
  }

  // "light" | "dark" | "auto" (used by Settings > Appearance too)
  window.setTheme = function (theme) {
    if (theme === "auto") {
      localStorage.removeItem("theme");
      body.classList.toggle("dark-mode", systemDark.matches);
    } else {
      localStorage.setItem("theme", theme);
      body.classList.toggle("dark-mode", theme === "dark");
    }
    paintThemeIcon();
  };

  themeBtn?.addEventListener("click", () => {
    window.setTheme(body.classList.contains("dark-mode") ? "light" : "dark");
  });
  systemDark.addEventListener("change", () => {
    if (!localStorage.getItem("theme")) window.setTheme("auto");
  });
  paintThemeIcon();

  // ---------- Side menu ------------------------------------------------
  const sidebar = document.getElementById("sidebar");
  const hamb = document.getElementById("hambBtn");
  const collapseBtn = document.getElementById("collapseBtn");
  const backdrop = document.getElementById("sidebarBackdrop");

  hamb?.addEventListener("click", () => sidebar?.classList.toggle("show"));
  backdrop?.addEventListener("click", () => sidebar?.classList.remove("show"));

  function setCollapsed(on) {
    if (!sidebar) return;
    sidebar.classList.toggle("collapsed", on);
    collapseBtn?.setAttribute("aria-pressed", on ? "true" : "false");
    localStorage.setItem("sidebarCollapsed", on ? "1" : "0");
  }
  window.setSidebarCollapsed = setCollapsed;

  if (localStorage.getItem("sidebarCollapsed") === "1" && window.innerWidth >= 992) {
    sidebar?.classList.add("collapsed");
    collapseBtn?.setAttribute("aria-pressed", "true");
  }
  collapseBtn?.addEventListener("click", () => setCollapsed(!sidebar.classList.contains("collapsed")));

  // ---------- Escape closes menus --------------------------------------
  document.addEventListener("keydown", (e) => {
    if (e.key !== "Escape") return;
    sidebar?.classList.remove("show");
  });

  // ---------- Search box in the header: filters the current page --------
  const input = document.getElementById("pageSearchInput");
  const hint = document.getElementById("pageSearchHint");
  const searchBtn = document.getElementById("searchBtn");

  const SEARCHABLE = [
    "#main table tbody tr",
    "#main .mail-item",
    "#main .wc-user",
    "#main .searchable-item",
    "#main .rows li",
    "#main .mg-cat",
  ].join(",");

  function filterPage() {
    const term = (input.value || "").trim().toLowerCase();
    const items = document.querySelectorAll(SEARCHABLE);
    let shown = 0;

    items.forEach((el) => {
      if (el.querySelector("td[colspan]")) return; // keep "empty" rows
      const match = !term || el.textContent.toLowerCase().includes(term);
      el.classList.toggle("search-hidden", !match);
      if (match) shown++;
    });

    if (!hint) return;
    if (!term) hint.textContent = "";
    else if (items.length === 0) hint.textContent = t("Nothing to search on this page.");
    else hint.textContent = shown + " " + t("result(s) on this page");
  }

  if (input) {
    input.addEventListener("input", filterPage);
    input.addEventListener("keydown", (e) => {
      if (e.key === "Escape") {
        input.value = "";
        filterPage();
      }
    });
  }
  searchBtn?.addEventListener("shown.bs.dropdown", () => input?.focus());

  // Ctrl+K / Cmd+K opens the search
  document.addEventListener("keydown", (e) => {
    if ((e.ctrlKey || e.metaKey) && e.key.toLowerCase() === "k" && searchBtn && window.bootstrap) {
      e.preventDefault();
      bootstrap.Dropdown.getOrCreateInstance(searchBtn).show();
    }
  });

  // ---------- Toasts ---------------------------------------------------
  const toast = document.getElementById("adminToast");
  if (toast) {
    setTimeout(() => toast.classList.add("hide"), 3500);
    setTimeout(() => toast.remove(), 4000);
  }

  const toastError = document.getElementById("adminToastError");
  if (toastError) {
    const close = () => {
      toastError.classList.add("hide");
      setTimeout(() => toastError.remove(), 400);
    };
    toastError.addEventListener("click", close);
    setTimeout(close, 8000);
  }

  window.adminToast = function (message, isError) {
    const el = document.createElement("div");
    el.className = "admin-toast" + (isError ? " error" : "");
    el.setAttribute("role", "status");
    el.innerHTML = '<i class="bi ' + (isError ? "bi-exclamation-circle" : "bi-check-circle") + '"></i> ';
    el.appendChild(document.createTextNode(message));
    document.body.appendChild(el);
    setTimeout(() => el.classList.add("hide"), 3500);
    setTimeout(() => el.remove(), 4000);
  };

  // ---------- Theme colours for charts ---------------------------------
  window.themeColor = function (name) {
    return getComputedStyle(document.body).getPropertyValue(name).trim();
  };

  // Tell pages when the theme changes (body.dark-mode toggled)
  let wasDark = body.classList.contains("dark-mode");
  new MutationObserver(() => {
    const dark = body.classList.contains("dark-mode");
    if (dark === wasDark) return;
    wasDark = dark;
    paintThemeIcon();
    document.dispatchEvent(new CustomEvent("themechange"));
  }).observe(body, { attributes: true, attributeFilter: ["class"] });
})();
