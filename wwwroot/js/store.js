// =====================================================================
// Your Watches – store front scripts
// =====================================================================
(function () {
  "use strict";

  // ---------- Header shadow + back-to-top -------------------------------
  const header = document.getElementById("siteHeader");
  const toTop = document.getElementById("toTop");
  function onScroll() {
    const y = window.scrollY;
    header?.classList.toggle("scrolled", y > 10);
    toTop?.classList.toggle("show", y > 600);
  }
  window.addEventListener("scroll", onScroll, { passive: true });
  onScroll();
  toTop?.addEventListener("click", () => window.scrollTo({ top: 0, behavior: "smooth" }));

  // ---------- Search bar in the header ----------------------------------
  const searchToggle = document.getElementById("searchToggle");
  const searchBar = document.getElementById("headerSearch");
  searchToggle?.addEventListener("click", () => {
    const open = searchBar.hidden;
    searchBar.hidden = !open;
    searchToggle.setAttribute("aria-expanded", String(open));
    if (open) searchBar.querySelector("input")?.focus();
  });
  document.addEventListener("keydown", (e) => {
    if (e.key === "Escape" && searchBar && !searchBar.hidden) {
      searchBar.hidden = true;
      searchToggle?.setAttribute("aria-expanded", "false");
      searchToggle?.focus();
    }
  });

  // ---------- Toast -----------------------------------------------------
  const toastArea = document.getElementById("toastArea");
  function toast(message, kind, action) {
    if (!toastArea) return;
    const el = document.createElement("div");
    el.className = "toast-msg " + (kind || "ok");
    const icon = document.createElement("i");
    icon.className = "fa " + (kind === "err" ? "fa-exclamation-circle" : kind === "warn" ? "fa-info-circle" : "fa-check-circle");
    el.appendChild(icon);
    const text = document.createElement("span");
    text.textContent = message;
    el.appendChild(text);
    if (action) {
      const a = document.createElement("a");
      a.href = action.href;
      a.textContent = action.label;
      el.appendChild(a);
    }
    toastArea.appendChild(el);
    setTimeout(() => el.classList.add("hide"), 3800);
    setTimeout(() => el.remove(), 4300);
  }
  window.storeToast = toast;

  // ---------- Cart badge ------------------------------------------------
  function setCartCount(n) {
    const badge = document.getElementById("cartBadge");
    if (!badge) return;
    badge.textContent = n;
    badge.classList.toggle("d-none", n <= 0);
    badge.classList.remove("bump");
    void badge.offsetWidth; // restart the animation
    badge.classList.add("bump");
    badge.closest("a")?.setAttribute("aria-label", "Cart, " + n + " items");
  }

  // ---------- Add to cart without leaving the page ----------------------
  async function addToCart(form, button) {
    const data = new FormData(form);
    if (button) button.disabled = true;
    try {
      const res = await fetch(form.action, {
        method: "POST",
        body: data,
        headers: { "X-Requested-With": "XMLHttpRequest" },
      });
      const json = await res.json().catch(() => ({}));
      if (!res.ok) throw new Error(json.error || "Could not add to cart.");
      setCartCount(json.count);
      toast(json.message, json.warning ? "warn" : "ok", { href: "/cart", label: "View cart" });
    } catch (err) {
      toast(err.message || "Could not add to cart.", "err");
    } finally {
      if (button) button.disabled = false;
    }
  }

  // product cards
  document.querySelectorAll("form.js-add-to-cart").forEach((form) => {
    form.addEventListener("submit", (e) => {
      e.preventDefault();
      addToCart(form, form.querySelector("button"));
    });
  });

  // product page: "Add to cart" stays on the page, "Buy now" goes to checkout
  document.querySelectorAll("form.buy-box").forEach((form) => {
    form.addEventListener("submit", (e) => {
      const btn = e.submitter;
      if (btn && btn.classList.contains("js-add-btn")) {
        e.preventDefault();
        addToCart(form, btn);
      }
    });
  });

  // ---------- Quantity steppers ----------------------------------------
  document.querySelectorAll(".qty").forEach((box) => {
    const input = box.querySelector("input");
    const max = parseInt(box.dataset.max || input.max || "99", 10);
    const min = parseInt(input.min || "1", 10);
    const auto = box.dataset.autosubmit === "true";
    let timer;

    function clamp() {
      let v = parseInt(input.value, 10);
      if (isNaN(v)) v = min;
      input.value = Math.max(min, Math.min(max, v));
    }
    function submitSoon() {
      if (!auto) return;
      clearTimeout(timer);
      timer = setTimeout(() => box.closest("form").submit(), 450);
    }

    box.querySelectorAll(".qty-btn").forEach((b) =>
      b.addEventListener("click", () => {
        input.value = (parseInt(input.value, 10) || 0) + parseInt(b.dataset.step, 10);
        clamp();
        submitSoon();
      })
    );
    input.addEventListener("change", () => {
      clamp();
      submitSoon();
    });
  });

  // ---------- Product gallery -------------------------------------------
  const mainImg = document.getElementById("galleryMain");
  document.querySelectorAll(".gallery-thumbs .thumb").forEach((t) => {
    t.addEventListener("click", () => {
      if (!mainImg) return;
      mainImg.src = t.dataset.src;
      document.querySelectorAll(".gallery-thumbs .thumb").forEach((x) => x.classList.toggle("active", x === t));
    });
  });

  // ---------- Disabled links (e.g. checkout with problems) -------------
  document.querySelectorAll("a.disabled").forEach((a) =>
    a.addEventListener("click", (e) => e.preventDefault())
  );
})();
