/* ============================================================
   GénieSchool — comportements partagés à tous les écrans.
   JS vanilla, aucune dépendance externe.
   ============================================================ */
(function () {
  "use strict";

  /* ---------- 1. Thème clair / sombre, persisté ---------- */
  const THEME_KEY = "geniesoft-theme";

  function applyTheme(theme) {
    if (theme === "dark" || theme === "light") {
      document.documentElement.setAttribute("data-theme", theme);
    } else {
      document.documentElement.removeAttribute("data-theme");
    }
    const isDark = theme === "dark" || (!theme && window.matchMedia("(prefers-color-scheme: dark)").matches);
    document.querySelectorAll("[data-theme-toggle]").forEach((btn) => {
      btn.setAttribute("aria-pressed", String(isDark));
      const use = btn.querySelector("use");
      if (use) use.setAttribute("href", "#" + (isDark ? "i-sun" : "i-moon"));
      const label = btn.querySelector("[data-theme-toggle-label]");
      if (label) label.textContent = isDark ? "Thème clair" : "Thème sombre";
    });
  }

  function initTheme() {
    applyTheme(localStorage.getItem(THEME_KEY));
    document.querySelectorAll("[data-theme-toggle]").forEach((btn) => {
      btn.addEventListener("click", () => {
        const current = document.documentElement.getAttribute("data-theme")
          || (window.matchMedia("(prefers-color-scheme: dark)").matches ? "dark" : "light");
        const next = current === "dark" ? "light" : "dark";
        localStorage.setItem(THEME_KEY, next);
        applyTheme(next);
      });
    });
  }

  /* ---------- 2. Barre latérale : réduite (desktop) / tiroir (mobile) ---------- */
  const SIDEBAR_KEY = "geniesoft-sidebar-collapsed";

  function initSidebar() {
    const shell = document.querySelector(".app-shell");
    if (!shell) return;
    if (localStorage.getItem(SIDEBAR_KEY) === "1") shell.classList.add("is-sidebar-collapsed");

    document.querySelectorAll("[data-sidebar-collapse]").forEach((btn) => {
      btn.addEventListener("click", () => {
        const collapsed = shell.classList.toggle("is-sidebar-collapsed");
        localStorage.setItem(SIDEBAR_KEY, collapsed ? "1" : "0");
      });
    });
    document.querySelectorAll("[data-sidebar-open]").forEach((btn) => {
      btn.addEventListener("click", () => shell.classList.add("is-drawer-open"));
    });
    document.querySelectorAll("[data-sidebar-close]").forEach((el) => {
      el.addEventListener("click", () => shell.classList.remove("is-drawer-open"));
    });
    document.addEventListener("keydown", (e) => {
      if (e.key === "Escape") shell.classList.remove("is-drawer-open");
    });
  }

  /* ---------- 3. Menus déroulants génériques (data-dropdown-trigger -> id) ---------- */
  function closeAllDropdowns(except) {
    document.querySelectorAll(".dropdown.is-open").forEach((dd) => {
      if (dd !== except) {
        dd.classList.remove("is-open");
        const trigger = document.querySelector('[data-dropdown-trigger="' + dd.id + '"]');
        if (trigger) trigger.setAttribute("aria-expanded", "false");
      }
    });
  }

  function initDropdowns() {
    document.addEventListener("click", (e) => {
      const trigger = e.target.closest("[data-dropdown-trigger]");
      if (trigger) {
        const dd = document.getElementById(trigger.getAttribute("data-dropdown-trigger"));
        if (dd) {
          const willOpen = !dd.classList.contains("is-open");
          closeAllDropdowns();
          dd.classList.toggle("is-open", willOpen);
          trigger.setAttribute("aria-expanded", String(willOpen));
          if (willOpen) {
            const first = dd.querySelector(".dropdown-item");
            if (first) first.focus();
          }
        }
        return;
      }
      if (!e.target.closest(".dropdown")) closeAllDropdowns();
    });
    document.addEventListener("keydown", (e) => {
      if (e.key === "Escape") closeAllDropdowns();
    });
  }

  /* ---------- 4. Modales (data-modal-open -> id / data-modal-close) ---------- */
  let lastFocusedBeforeModal = null;

  function openModal(id) {
    const scrim = document.getElementById(id);
    if (!scrim) return;
    lastFocusedBeforeModal = document.activeElement;
    scrim.hidden = false;
    scrim.classList.add("is-open");
    const focusable = scrim.querySelector("[data-autofocus]") || scrim.querySelector("input, button, select, textarea");
    if (focusable) focusable.focus();
  }

  function closeModal(scrim) {
    if (!scrim) return;
    scrim.hidden = true;
    scrim.classList.remove("is-open");
    if (lastFocusedBeforeModal && document.contains(lastFocusedBeforeModal)) lastFocusedBeforeModal.focus();
  }

  function currentOpenOverlay() {
    return document.querySelector(".overlay-scrim.is-open:not([hidden])");
  }

  function initModals() {
    document.addEventListener("click", (e) => {
      const opener = e.target.closest("[data-modal-open]");
      if (opener) { openModal(opener.getAttribute("data-modal-open")); return; }
      const closer = e.target.closest("[data-modal-close]");
      if (closer) { closeModal(closer.closest(".overlay-scrim")); return; }
      if (e.target.classList.contains("overlay-scrim")) closeModal(e.target);
    });
    document.addEventListener("keydown", (e) => {
      if (e.key === "Escape") { const open = currentOpenOverlay(); if (open) closeModal(open); }
      if (e.key === "Tab") {
        const open = currentOpenOverlay();
        if (!open) return;
        const focusables = Array.from(open.querySelectorAll(
          'a[href], button:not([disabled]), input:not([disabled]), select:not([disabled]), textarea:not([disabled]), [tabindex]:not([tabindex="-1"])'
        )).filter((el) => el.offsetParent !== null);
        if (!focusables.length) return;
        const first = focusables[0], last = focusables[focusables.length - 1];
        if (e.shiftKey && document.activeElement === first) { e.preventDefault(); last.focus(); }
        else if (!e.shiftKey && document.activeElement === last) { e.preventDefault(); first.focus(); }
      }
    });
  }
  window.geniesoftOpenModal = openModal;
  window.geniesoftCloseModal = (id) => closeModal(document.getElementById(id));

  /* ---------- 5. Formulaires modaux de modification (data-edit-modal) ----------
     Un déclencheur (bouton "Modifier") porte data-modal-open="<id>" plus des
     data-edit-* : chaque data-edit-xxx remplit le champ portant data-field="xxx"
     dans ce modal (plusieurs éléments avec le même data-field = cases à cocher,
     valeurs séparées par « · »). data-edit-title fixe aussi le titre du modal.
     Pure démo : "Enregistrer" ne persiste rien, juste un toast de confirmation. */
  function initEditModals() {
    document.addEventListener("click", (e) => {
      const trigger = e.target.closest("[data-modal-open]");
      if (!trigger) return;
      const modal = document.getElementById(trigger.getAttribute("data-modal-open"));
      if (!modal || !modal.hasAttribute("data-edit-modal")) return;

      const titleEl = modal.querySelector("[data-edit-title]");
      if (titleEl && trigger.dataset.editTitle) titleEl.textContent = "Modifier " + trigger.dataset.editTitle;

      Object.keys(trigger.dataset).forEach((key) => {
        if (key === "editTitle" || !key.startsWith("edit")) return;
        const field = key.charAt(4).toLowerCase() + key.slice(5);
        const targets = modal.querySelectorAll('[data-field="' + field + '"]');
        if (!targets.length) return;
        if (targets[0].type === "checkbox") {
          const values = trigger.dataset[key].split(" · ");
          targets.forEach((cb) => { cb.checked = values.includes(cb.value); });
        } else {
          targets[0].value = trigger.dataset[key];
        }
      });
      modal.querySelectorAll(".field.is-error").forEach((f) => f.classList.remove("is-error"));
      modal.querySelectorAll(".field-error").forEach((err) => { err.hidden = true; });
    });

    document.querySelectorAll("[data-edit-modal] [data-edit-save]").forEach((btn) => {
      btn.addEventListener("click", () => {
        const modal = btn.closest(".overlay-scrim");
        let firstInvalid = null;
        modal.querySelectorAll("[required]").forEach((field) => {
          const empty = field.value.trim() === "";
          const wrap = field.closest(".field");
          if (wrap) wrap.classList.toggle("is-error", empty);
          const err = wrap ? wrap.querySelector(".field-error") : null;
          if (err) err.hidden = !empty;
          if (empty && !firstInvalid) firstInvalid = field;
        });
        if (firstInvalid) { firstInvalid.focus(); return; }

        const label = (modal.querySelector("[data-edit-title]").textContent || "").replace(/^Modifier\s*/, "");
        closeModal(modal);
        geniesoftToast({ type: "success", text: "Modifications enregistrées pour " + label + "." });
      });
    });
  }

  /* ---------- 6. Palette de commandes (Ctrl/Cmd+K) ---------- */
  function initCommandPalette() {
    const scrim = document.getElementById("command-palette");
    if (!scrim) return;
    const input = scrim.querySelector("input");
    const items = Array.from(scrim.querySelectorAll(".command-palette-item"));
    let highlighted = 0;

    function setHighlight(list, idx) {
      list.forEach((i) => i.classList.remove("is-highlighted"));
      if (list[idx]) list[idx].classList.add("is-highlighted");
    }
    function filter(q) {
      const query = q.trim().toLowerCase();
      items.forEach((item) => { item.hidden = !item.textContent.toLowerCase().includes(query); });
      highlighted = 0;
      setHighlight(items.filter((i) => !i.hidden), 0);
    }
    document.addEventListener("keydown", (e) => {
      if ((e.metaKey || e.ctrlKey) && e.key.toLowerCase() === "k") {
        e.preventDefault();
        openModal("command-palette");
        input.value = "";
        filter("");
      }
    });
    input.addEventListener("input", () => filter(input.value));
    input.addEventListener("keydown", (e) => {
      const visible = items.filter((i) => !i.hidden);
      if (!visible.length) return;
      if (e.key === "ArrowDown") { e.preventDefault(); highlighted = Math.min(highlighted + 1, visible.length - 1); setHighlight(visible, highlighted); visible[highlighted].scrollIntoView({ block: "nearest" }); }
      else if (e.key === "ArrowUp") { e.preventDefault(); highlighted = Math.max(highlighted - 1, 0); setHighlight(visible, highlighted); visible[highlighted].scrollIntoView({ block: "nearest" }); }
      else if (e.key === "Enter") { const href = visible[highlighted]?.getAttribute("data-href"); if (href) window.location.href = href; }
    });
  }

  /* ---------- 7. Notifications transitoires ---------- */
  function toast({ type = "success", text }) {
    let stack = document.querySelector(".toast-stack");
    if (!stack) {
      stack = document.createElement("div");
      stack.className = "toast-stack";
      stack.setAttribute("role", "status");
      stack.setAttribute("aria-live", "polite");
      document.body.appendChild(stack);
    }
    const el = document.createElement("div");
    el.className = "toast toast--" + type;
    const iconId = type === "danger" ? "i-alert-circle" : "i-check";
    el.innerHTML =
      '<svg class="icon"><use href="#' + iconId + '"></use></svg>' +
      '<span class="toast-text"></span>' +
      '<button class="toast-close" aria-label="Fermer la notification"><svg class="icon icon--sm"><use href="#i-x"></use></svg></button>';
    el.querySelector(".toast-text").textContent = text;
    el.querySelector(".toast-close").addEventListener("click", () => el.remove());
    stack.appendChild(el);
    setTimeout(() => el.remove(), 5000);
  }
  window.geniesoftToast = toast;

  /* ---------- 8. Tableaux : recherche, tri, sélection multiple ---------- */
  function initDataTables() {
    document.querySelectorAll("[data-table]").forEach((wrapper) => {
      const table = wrapper.querySelector("table.data-table");
      if (!table) return;
      const tbody = table.querySelector("tbody");
      const rows = Array.from(tbody.querySelectorAll("tr:not([data-empty-row])"));
      const searchInput = wrapper.querySelector("[data-table-search]");
      const countEl = wrapper.querySelector("[data-table-count]");
      const emptyRow = wrapper.querySelector("[data-empty-row]");
      const selectAll = wrapper.querySelector("[data-select-all]");
      const bulkBar = wrapper.querySelector("[data-bulk-bar]");
      const bulkCount = wrapper.querySelector("[data-bulk-count]");

      function visibleRows() { return rows.filter((r) => r.style.display !== "none"); }
      function updateCount() {
        const n = visibleRows().length;
        if (countEl) countEl.textContent = n + (n > 1 ? " résultats" : " résultat");
        if (emptyRow) emptyRow.hidden = n !== 0;
        return n;
      }

      if (searchInput) {
        let t;
        searchInput.addEventListener("input", () => {
          clearTimeout(t);
          t = setTimeout(() => {
            const q = searchInput.value.trim().toLowerCase();
            rows.forEach((r) => { r.style.display = r.textContent.toLowerCase().includes(q) ? "" : "none"; });
            updateCount();
          }, 150);
        });
        const clearBtn = wrapper.querySelector("[data-table-search-clear]");
        if (clearBtn) clearBtn.addEventListener("click", () => { searchInput.value = ""; searchInput.dispatchEvent(new Event("input")); searchInput.focus(); });
      }

      table.querySelectorAll("[data-sort-key]").forEach((th) => {
        const btn = th.querySelector(".th-sort");
        if (!btn) return;
        let asc = true;
        btn.addEventListener("click", () => {
          const key = th.getAttribute("data-sort-key");
          table.querySelectorAll(".th-sort").forEach((b) => { if (b !== btn) { b.classList.remove("is-active"); const u = b.querySelector("use"); if (u) u.setAttribute("href", "#i-sort"); } });
          btn.classList.add("is-active");
          rows.sort((a, b) => {
            const av = a.querySelector("[data-sort-value='" + key + "']")?.getAttribute("data-value") || "";
            const bv = b.querySelector("[data-sort-value='" + key + "']")?.getAttribute("data-value") || "";
            const an = parseFloat(av), bn = parseFloat(bv);
            const cmp = (!isNaN(an) && !isNaN(bn) && av !== "" && bv !== "") ? an - bn : av.localeCompare(bv, "fr");
            return asc ? cmp : -cmp;
          });
          rows.forEach((r) => tbody.appendChild(r));
          const icon = btn.querySelector("use");
          if (icon) icon.setAttribute("href", "#" + (asc ? "i-chevron-up" : "i-chevron-down"));
          asc = !asc;
        });
      });

      function refreshBulk() {
        const checked = rows.filter((r) => r.querySelector(".row-select")?.checked);
        if (bulkBar) bulkBar.hidden = checked.length === 0;
        if (bulkCount) bulkCount.textContent = String(checked.length);
        if (selectAll) selectAll.checked = checked.length > 0 && checked.length === visibleRows().length;
      }
      tbody.addEventListener("change", (e) => {
        if (e.target.classList.contains("row-select")) {
          e.target.closest("tr").classList.toggle("is-selected", e.target.checked);
          refreshBulk();
        }
      });
      if (selectAll) {
        selectAll.addEventListener("change", () => {
          visibleRows().forEach((r) => {
            const cb = r.querySelector(".row-select");
            if (cb) { cb.checked = selectAll.checked; r.classList.toggle("is-selected", selectAll.checked); }
          });
          refreshBulk();
        });
      }
      wrapper.querySelectorAll("[data-bulk-clear]").forEach((btn) => {
        btn.addEventListener("click", () => {
          rows.forEach((r) => { const cb = r.querySelector(".row-select"); if (cb) cb.checked = false; r.classList.remove("is-selected"); });
          if (selectAll) selectAll.checked = false;
          refreshBulk();
        });
      });
      updateCount();
    });
  }

  /* ---------- 9. Mot de passe : afficher / masquer ---------- */
  function initPasswordToggles() {
    document.querySelectorAll("[data-password-toggle]").forEach((btn) => {
      btn.addEventListener("click", () => {
        const input = document.getElementById(btn.getAttribute("data-password-toggle"));
        if (!input) return;
        const showing = input.type === "text";
        input.type = showing ? "password" : "text";
        const use = btn.querySelector("use");
        if (use) use.setAttribute("href", "#" + (showing ? "i-eye" : "i-eye-off"));
        btn.setAttribute("aria-label", showing ? "Afficher le mot de passe" : "Masquer le mot de passe");
      });
    });
  }

  /* ---------- 10. Onglets (visuel libre : .tab horizontal ou .settings-nav-item vertical, même comportement) ----------
     Un lien externe peut cibler un onglet précis via l'ancre d'URL (ex. presences.html#registre) :
     au chargement, si le fragment correspond à un data-tab-target, cet onglet s'active directement. */
  function initTabs() {
    document.querySelectorAll("[data-tabs]").forEach((group) => {
      const tabs = Array.from(group.querySelectorAll("[data-tab-target]"));
      const panelHost = group.closest("[data-tabs-scope]") || document;

      function activate(tab) {
        tabs.forEach((t) => { t.classList.remove("is-active"); t.setAttribute("aria-selected", "false"); });
        tab.classList.add("is-active");
        tab.setAttribute("aria-selected", "true");
        const panelId = tab.getAttribute("data-tab-target");
        panelHost.querySelectorAll("[data-tab-panel]").forEach((p) => { p.hidden = p.getAttribute("data-tab-panel") !== panelId; });
      }

      tabs.forEach((tab) => tab.addEventListener("click", () => activate(tab)));

      const targeted = tabs.find((t) => t.getAttribute("data-tab-target") === window.location.hash.slice(1));
      if (targeted) activate(targeted);
    });
  }

  /* ---------- 11. Simulation d'état de synchronisation (démo) ----------
     Pas d'appel réseau réel : illustre le principe « conçu pour
     l'intermittence » en faisant cycler l'indicateur pour la démo. */
  function initSyncDemo() {
    const el = document.querySelector("[data-sync-demo]");
    if (!el) return;
    el.addEventListener("click", () => {
      const label = el.querySelector("[data-sync-label]");
      const use = el.querySelector("use");
      el.classList.add("is-syncing");
      el.classList.remove("is-offline");
      if (use) use.setAttribute("href", "#i-sync");
      if (label) label.textContent = "Synchronisation…";
      setTimeout(() => {
        el.classList.remove("is-syncing");
        if (use) use.setAttribute("href", "#i-cloud-check");
        if (label) label.textContent = "Synchronisé à l'instant";
        geniesoftToast({ type: "success", text: "12 fiches synchronisées avec le serveur central." });
      }, 1600);
    });
  }

  /* ---------- 12. Jetons de filtre retirables (.chip > .chip-remove) ---------- */
  function initChips() {
    document.addEventListener("click", (e) => {
      const btn = e.target.closest(".chip-remove");
      if (!btn) return;
      const chip = btn.closest(".chip");
      if (chip) chip.remove();
    });
  }

  /* ---------- 13. Pagination : bascule la page courante parmi les numéros visibles ----------
     Démo statique — les données ne changent pas de page réelle, mais l'état visuel,
     aria-current et les bornes précédent/suivant répondent réellement au clavier/clic. */
  function initPagination() {
    document.querySelectorAll(".pagination-controls").forEach((nav) => {
      const prev = nav.querySelector('[aria-label="Page précédente"]');
      const next = nav.querySelector('[aria-label="Page suivante"]');
      const pages = Array.from(nav.querySelectorAll(".pagination-page")).filter((b) => b !== prev && b !== next);
      if (!pages.length) return;

      function setCurrent(btn) {
        pages.forEach((p) => { p.classList.toggle("is-current", p === btn); p.removeAttribute("aria-current"); });
        btn.setAttribute("aria-current", "page");
        if (prev) prev.disabled = btn === pages[0];
        if (next) next.disabled = btn === pages[pages.length - 1];
      }
      pages.forEach((btn) => btn.addEventListener("click", () => setCurrent(btn)));
      if (prev) prev.addEventListener("click", () => {
        const idx = pages.findIndex((p) => p.classList.contains("is-current"));
        if (idx > 0) setCurrent(pages[idx - 1]);
      });
      if (next) next.addEventListener("click", () => {
        const idx = pages.findIndex((p) => p.classList.contains("is-current"));
        if (idx > -1 && idx < pages.length - 1) setCurrent(pages[idx + 1]);
      });
    });
  }

  document.addEventListener("DOMContentLoaded", () => {
    initTheme();
    initSidebar();
    initDropdowns();
    initModals();
    initEditModals();
    initCommandPalette();
    initDataTables();
    initPasswordToggles();
    initTabs();
    initSyncDemo();
    initChips();
    initPagination();
  });
})();
