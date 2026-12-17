(function () {
    "use strict";

    // ===== Sidebar Toggle (Desktop collapse + Mobile/Tablet drawer) =====
    const toggleBtn = document.getElementById("sidebarToggleBtn");
    const backdrop = document.getElementById("sidebarBackdrop");
    const STORAGE_KEY = "piep_sidebar_collapsed";

    if (window.innerWidth >= 992 && localStorage.getItem(STORAGE_KEY) === "1") {
        document.body.classList.add("sidebar-collapsed");
    }

    if (toggleBtn) {
        toggleBtn.addEventListener("click", function () {
            if (window.innerWidth < 992) {
                document.body.classList.toggle("sidebar-mobile-open");
            } else {
                const collapsed = document.body.classList.toggle("sidebar-collapsed");
                localStorage.setItem(STORAGE_KEY, collapsed ? "1" : "0");
            }
        });
    }

    if (backdrop) {
        backdrop.addEventListener("click", function () {
            document.body.classList.remove("sidebar-mobile-open");
        });
    }

    // ===== Safe JSON Response Parser (Prevents uncaught parse errors on 4xx/5xx) =====
    window.piepParseJson = async function (resp) {
        try {
            const text = await resp.text();
            return text ? JSON.parse(text) : { success: resp.ok };
        } catch {
            return { success: false, message: `Server returned status ${resp.status}.` };
        }
    };

    function escapeHtml(text) {
        if (!text) return "";
        const div = document.createElement("div");
        div.textContent = text;
        return div.innerHTML;
    }

    // ===== Bootstrap 5 Toast Notification System =====
    const TOAST_QUEUE_KEY = "piep_queued_toast";

    window.piepShowToast = function (message, variant) {
        const toastEl = document.getElementById("piepToast");
        const bodyEl = document.getElementById("piepToastBody");
        const closeBtn = document.getElementById("piepToastCloseBtn");
        if (!toastEl || !bodyEl || typeof bootstrap === "undefined") return;

        const type = variant || "info";
        const themeMap = {
            success: { bg: "text-bg-success", icon: "bi-check-circle-fill", whiteClose: true },
            danger: { bg: "text-bg-danger", icon: "bi-exclamation-octagon-fill", whiteClose: true },
            warning: { bg: "text-bg-warning", icon: "bi-exclamation-triangle-fill", whiteClose: false },
            info: { bg: "text-bg-primary", icon: "bi-info-circle-fill", whiteClose: true }
        };
        const cfg = themeMap[type] || themeMap.info;

        toastEl.className = `toast align-items-center border-0 shadow-lg ${cfg.bg}`;
        if (closeBtn) {
            closeBtn.className = cfg.whiteClose ? "btn-close btn-close-white me-2 m-auto" : "btn-close me-2 m-auto";
        }

        bodyEl.innerHTML = `<i class="bi ${cfg.icon} mt-1 flex-shrink-0"></i><div>${message}</div>`;
        bootstrap.Toast.getOrCreateInstance(toastEl, { delay: 4200 }).show();
    };

    window.piepQueueToast = function (message, variant) {
        try {
            sessionStorage.setItem(TOAST_QUEUE_KEY, JSON.stringify({ message: message, variant: variant || "success" }));
        } catch { /* ignore storage restrictions */ }
    };

    // Show queued client toast or server TempData toast on load
    document.addEventListener("DOMContentLoaded", function () {
        try {
            const queued = sessionStorage.getItem(TOAST_QUEUE_KEY);
            if (queued) {
                sessionStorage.removeItem(TOAST_QUEUE_KEY);
                const parsed = JSON.parse(queued);
                if (parsed && parsed.message) {
                    window.piepShowToast(escapeHtml(parsed.message), parsed.variant || "success");
                    return;
                }
            }
        } catch { /* ignore */ }

        const container = document.getElementById("piepToastContainer");
        if (container) {
            const serverMsg = (container.getAttribute("data-server-toast") || "").trim();
            const serverType = container.getAttribute("data-server-toast-type") || "info";
            if (serverMsg) {
                window.piepShowToast(escapeHtml(serverMsg), serverType);
            }
        }
    });

    // Upcoming roadmap links fallback
    document.querySelectorAll(".js-module-roadmap").forEach(function (link) {
        link.addEventListener("click", function (e) {
            e.preventDefault();
            const moduleName = this.getAttribute("data-module") || "Module";
            window.piepShowToast(`<strong>${escapeHtml(moduleName)}</strong> is active in the workspace.`, "info");
        });
    });

    // ===== Simulated Email Alerts Bell Drawer =====
    const drawerEl = document.getElementById("emailAlertsDrawer");
    const containerEl = document.getElementById("emailAlertsContainer");
    const searchInput = document.getElementById("emailDrawerSearch");
    const refreshBtn = document.getElementById("refreshEmailsBtn");
    const navbarBadge = document.getElementById("navbarEmailBadge");
    const sidebarBadge = document.getElementById("sidebarEmailCount");

    let cachedEmails = [];

    function renderEmails(items) {
        if (!containerEl) return;

        if (!items || items.length === 0) {
            containerEl.innerHTML = `
                <div class="text-center py-5 text-muted">
                    <i class="bi bi-envelope-open fs-1 d-block mb-2 opacity-50"></i>
                    <div class="fw-semibold">No matching simulated email alerts</div>
                    <div class="small">Workflow actions automatically log notifications here.</div>
                </div>`;
            return;
        }

        containerEl.innerHTML = items.map(function (mail, idx) {
            const collapseId = `emailBody_${mail.emailId}_${idx}`;
            const ccHtml = mail.ccEmails
                ? `<div class="email-meta-line"><strong>CC:</strong> ${escapeHtml(mail.ccEmails)}</div>`
                : "";

            return `
                <div class="email-alert-card">
                    <div class="d-flex justify-content-between align-items-start gap-2 mb-1">
                        <span class="badge bg-primary-subtle text-primary border border-primary-subtle" style="font-size:0.68rem;">
                            ${escapeHtml(mail.triggeredByAction || "WORKFLOW")}
                        </span>
                        <span class="text-muted" style="font-size:0.72rem; white-space:nowrap;">
                            <i class="bi bi-clock me-1"></i>${escapeHtml(mail.timestamp)}
                        </span>
                    </div>
                    <div class="fw-bold mb-1" style="color: var(--pfc-navy); font-size:0.86rem;">
                        ${escapeHtml(mail.subject)}
                    </div>
                    <div class="email-meta-line"><strong>To:</strong> ${escapeHtml(mail.toEmails)}</div>
                    ${ccHtml}
                    <div class="d-flex justify-content-between align-items-center mt-2 pt-2 border-top">
                        <span class="badge bg-light text-dark border" style="font-size:0.7rem;">
                            <i class="bi bi-file-earmark-text me-1"></i>${escapeHtml(mail.proposalRef || "General")}
                        </span>
                        <button class="btn btn-link btn-sm p-0 text-decoration-none fw-semibold"
                                type="button" data-bs-toggle="collapse" data-bs-target="#${collapseId}">
                            Preview Body <i class="bi bi-chevron-down small"></i>
                        </button>
                    </div>
                    <div class="collapse ${idx === 0 ? "show" : ""}" id="${collapseId}">
                        <div class="email-body-preview">${mail.bodyHtml || ""}</div>
                    </div>
                </div>`;
        }).join("");
    }

    async function loadSimulatedEmails() {
        if (!containerEl) return;
        containerEl.innerHTML = `
            <div class="text-center py-5 text-muted">
                <div class="spinner-border spinner-border-sm text-primary me-2" role="status"></div>
                Loading simulated emails...
            </div>`;

        try {
            const resp = await fetch("/api/email-alerts", { headers: { "Accept": "application/json" } });
            if (!resp.ok) throw new Error("Failed to load email log");

            const data = await resp.json();
            cachedEmails = data.items || [];

            if (navbarBadge) navbarBadge.textContent = data.count ?? cachedEmails.length;
            if (sidebarBadge) sidebarBadge.textContent = data.count ?? cachedEmails.length;

            applyEmailFilter();
        } catch {
            containerEl.innerHTML = `
                <div class="alert alert-danger small">
                    <i class="bi bi-exclamation-triangle-fill me-1"></i>
                    Unable to fetch simulated email alerts. Please try refreshing.
                </div>`;
        }
    }

    function applyEmailFilter() {
        const q = (searchInput ? searchInput.value : "").trim().toLowerCase();
        if (!q) {
            renderEmails(cachedEmails);
            return;
        }
        const filtered = cachedEmails.filter(function (m) {
            return (m.subject || "").toLowerCase().includes(q)
                || (m.toEmails || "").toLowerCase().includes(q)
                || (m.ccEmails || "").toLowerCase().includes(q)
                || (m.proposalRef || "").toLowerCase().includes(q)
                || (m.triggeredByAction || "").toLowerCase().includes(q);
        });
        renderEmails(filtered);
    }

    window.piepRefreshEmailBadge = async function () {
        try {
            const resp = await fetch("/api/email-alerts", { headers: { "Accept": "application/json" } });
            if (!resp.ok) return;
            const data = await resp.json();
            if (navbarBadge) navbarBadge.textContent = data.count ?? 0;
            if (sidebarBadge) sidebarBadge.textContent = data.count ?? 0;
        } catch { /* ignore */ }
    };

    if (drawerEl) {
        drawerEl.addEventListener("show.bs.offcanvas", loadSimulatedEmails);
    }
    if (refreshBtn) {
        refreshBtn.addEventListener("click", loadSimulatedEmails);
    }
    if (searchInput) {
        searchInput.addEventListener("input", applyEmailFilter);
    }
})();
