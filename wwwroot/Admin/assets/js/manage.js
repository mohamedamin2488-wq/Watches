// Behaviour shared by the dashboard's management pages.
(function () {
  "use strict";
  const t = window.t || ((s) => s);

  // ---------------------------------------------------------------
  // Confirm before submitting: <form data-confirm="Delete this?" data-confirm-title="..." data-confirm-ok="Delete">
  // (also works on a submit button with data-confirm)
  // ---------------------------------------------------------------
  let dialog = null;

  function buildDialog() {
    dialog = document.createElement("dialog");
    dialog.className = "mg-dialog";
    dialog.innerHTML =
      '<form method="dialog">' +
      '  <div class="body"><div class="ic"><i class="bi bi-exclamation-triangle"></i></div>' +
      '    <div><h3></h3><p></p></div></div>' +
      '  <div class="foot">' +
      '    <button value="cancel" class="btn-secondary mg-btn-sm"></button>' +
      '    <button value="ok" class="mg-btn-danger mg-btn-sm"></button>' +
      "  </div>" +
      "</form>";
    document.body.appendChild(dialog);
  }

  function ask(opts) {
    if (typeof HTMLDialogElement === "undefined") {
      return Promise.resolve(window.confirm(opts.text));
    }
    if (!dialog) buildDialog();
    dialog.querySelector("h3").textContent = opts.title || t("Are you sure?");
    dialog.querySelector('button[value="cancel"]').textContent = t("Cancel");
    dialog.querySelector("p").textContent = opts.text || "";
    const ok = dialog.querySelector('button[value="ok"]');
    ok.textContent = opts.ok || t("Delete");
    ok.className = opts.neutral ? "btn-primary mg-btn-sm" : "mg-btn-danger mg-btn-sm";
    dialog.querySelector(".body").classList.toggle("neutral", !!opts.neutral);
    dialog.querySelector(".ic i").className = opts.neutral ? "bi bi-question-circle" : "bi bi-exclamation-triangle";

    return new Promise((resolve) => {
      dialog.addEventListener("close", function onClose() {
        dialog.removeEventListener("close", onClose);
        resolve(dialog.returnValue === "ok");
      });
      dialog.returnValue = "cancel";
      dialog.showModal();
      dialog.querySelector('button[value="cancel"]').focus();
    });
  }

  document.addEventListener("submit", (e) => {
    const form = e.target;
    if (!(form instanceof HTMLFormElement)) return;
    const submitter = e.submitter;
    const source = submitter && submitter.dataset.confirm ? submitter : form.dataset.confirm ? form : null;
    if (!source || form.dataset.confirmed === "1") return;

    e.preventDefault();
    ask({
      title: source.dataset.confirmTitle,
      text: source.dataset.confirm,
      ok: source.dataset.confirmOk,
      neutral: source.dataset.confirmNeutral === "1",
    }).then((yes) => {
      if (!yes) return;
      form.dataset.confirmed = "1";
      if (submitter && submitter.name) {
        // keep the clicked button's name/value
        const hidden = document.createElement("input");
        hidden.type = "hidden";
        hidden.name = submitter.name;
        hidden.value = submitter.value;
        form.appendChild(hidden);
      }
      form.submit();
    });
  });

  // ---------------------------------------------------------------
  // Filters: <select data-autosubmit> submits its form when changed
  // ---------------------------------------------------------------
  document.querySelectorAll("[data-autosubmit]").forEach((el) => {
    el.addEventListener("change", () => el.form && el.form.submit());
  });

  // ---------------------------------------------------------------
  // Whole table row opens a link: <tr data-href="/Admin/...">
  // ---------------------------------------------------------------
  document.querySelectorAll("tr[data-href]").forEach((row) => {
    row.classList.add("row-link");
    row.addEventListener("click", (e) => {
      if (e.target.closest("a, button, form, input, select, label")) return;
      if (window.getSelection && String(window.getSelection())) return;
      window.location.href = row.dataset.href;
    });
  });

  // ---------------------------------------------------------------
  // Image upload boxes: <label class="mg-drop"><input type="file" data-preview="#id"></label>
  // ---------------------------------------------------------------
  const MAX = 5 * 1024 * 1024;
  const OK = ["image/jpeg", "image/png", "image/webp", "image/gif"];

  document.querySelectorAll('.mg-drop input[type="file"]').forEach((input) => {
    const drop = input.closest(".mg-drop");
    const target = input.dataset.preview ? document.querySelector(input.dataset.preview) : null;
    const label = drop.querySelector("[data-drop-label]");
    const original = label ? label.textContent : "";
    const swap = input.dataset.swap ? document.querySelector(input.dataset.swap) : null;

    ["dragenter", "dragover"].forEach((t) =>
      drop.addEventListener(t, () => drop.classList.add("over"))
    );
    ["dragleave", "drop"].forEach((t) =>
      drop.addEventListener(t, () => drop.classList.remove("over"))
    );

    input.addEventListener("change", () => {
      const files = Array.from(input.files || []);
      let bad = 0;
      if (target) target.innerHTML = "";

      files.forEach((f) => {
        const wrong = !OK.includes(f.type) || f.size > MAX;
        if (wrong) bad++;
        if (!target) return;
        const fig = document.createElement("figure");
        if (wrong) fig.className = "bad";
        const img = document.createElement("img");
        img.alt = "";
        img.src = URL.createObjectURL(f);
        img.onload = () => URL.revokeObjectURL(img.src);
        const cap = document.createElement("figcaption");
        cap.textContent = wrong ? (f.size > MAX ? t("Over 5 MB") : t("Not an image")) : f.name;
        fig.append(img, cap);
        target.appendChild(fig);
      });

      // single-image forms: show the new picture in place of the old one
      if (swap && files[0] && OK.includes(files[0].type)) {
        swap.src = URL.createObjectURL(files[0]);
      }

      drop.classList.toggle("has-error", bad > 0);
      if (label) {
        label.textContent = files.length === 0
          ? original
          : files.length === 1 ? files[0].name : files.length + " " + t("images selected");
      }
      if (bad > 0 && window.adminToast) {
        window.adminToast(bad + " " + t("file(s) are not a JPG/PNG/WEBP/GIF under 5 MB."), true);
      }
    });
  });

  // ---------------------------------------------------------------
  // Character counter: <textarea data-count="160"> + <span data-count-for="id">
  // ---------------------------------------------------------------
  document.querySelectorAll("[data-count]").forEach((el) => {
    const out = document.querySelector('[data-count-for="' + el.id + '"]');
    if (!out) return;
    const max = parseInt(el.dataset.count, 10);
    const update = () => {
      out.textContent = el.value.length + " / " + max;
      out.style.color = el.value.length > max ? "var(--danger)" : "";
    };
    el.addEventListener("input", update);
    update();
  });

  // ---------------------------------------------------------------
  // Show / hide password: <button data-reveal="#inputId">
  // ---------------------------------------------------------------
  document.querySelectorAll("[data-reveal]").forEach((btn) => {
    btn.addEventListener("click", () => {
      const input = document.querySelector(btn.dataset.reveal);
      if (!input) return;
      const show = input.type === "password";
      input.type = show ? "text" : "password";
      const i = btn.querySelector("i");
      if (i) i.className = show ? "bi bi-eye-slash" : "bi bi-eye";
    });
  });

  // ---------------------------------------------------------------
  // Print button: <button data-print>
  // ---------------------------------------------------------------
  document.querySelectorAll("[data-print]").forEach((b) => b.addEventListener("click", () => window.print()));
})();
