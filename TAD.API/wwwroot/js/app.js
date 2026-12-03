// Auth guard: every page under app.html requires a session. This is a UX
// redirect only - every endpoint below is still independently enforced by
// [Authorize]/[Authorize(Roles=...)] on the server regardless of this file.
if (!TAD.isLoggedIn()) {
    window.location.href = "/index.html";
}

function formatDate(value) {
    if (!value) return "-";
    return new Date(value).toLocaleDateString();
}
function toDateInputValue(value) {
    return value ? value.substring(0, 10) : "";
}

// ---------------------------------------------------------------------
// Status computation - the core "signature element" of this UI.
// A camera's displayed status is NOT just its stored Status field: an
// overdue calibration always takes priority (shown as red/"Inactive"),
// and "Service Center" is relabeled "Attention" for the person reading
// the dashboard. Retired cameras are handled by the caller (excluded on
// the Dashboard, shown plainly with no colored dot on the Asset List).
// ---------------------------------------------------------------------
function computeDisplayStatus(camera) {
    if (camera.status === "Retired") {
        return { cls: null, label: "Retired" };
    }

    const today = new Date();
    today.setHours(0, 0, 0, 0);
    const in30Days = new Date(today);
    in30Days.setDate(in30Days.getDate() + 30);

    const calNext = camera.calDateNext ? new Date(camera.calDateNext) : null;

    // Red: Service Center, or calibration already overdue.
    if (camera.status === "Service Center") {
        return { cls: "inactive", label: "Service Center" };
    }
    if (calNext && calNext < today) {
        return { cls: "inactive", label: "Inactive" };
    }

    // Orange: Under Repair, or calibration due within 30 days.
    if (camera.status === "Under Repair") {
        return { cls: "attention", label: "Under Repair" };
    }
    if (calNext && calNext <= in30Days) {
        return { cls: "attention", label: "Due Soon" };
    }

    if (camera.status === "Stored") {
        return { cls: "stored", label: "Stored" };
    }
    return { cls: "active", label: "Active" };
}

function statusBadgeHtml(camera) {
    const s = computeDisplayStatus(camera);
    const dot = s.cls ? `<i class="dot ${s.cls}"></i>` : "";
    return `<span class="status-badge">${dot}${s.label}</span>`;
}

// ---------------------------------------------------------------------
// Top bar / role-aware visibility
// ---------------------------------------------------------------------
document.getElementById("who-am-i").textContent = TAD.getUsername();
document.getElementById("role-badge").textContent = TAD.getRole();

document.getElementById("sign-out").addEventListener("click", () => {
    TAD.clearSession();
    window.location.href = "/index.html";
});

// Mirrors server-side [Authorize(Roles=...)] - see Helpers/Roles.cs and
// each controller. This only controls what's shown; the API independently
// enforces the real rule regardless of what this function decides.
//
// NOTE: Edit/Delete on Cameras and Locations are shown to Admins only,
// per the request that added them. The API itself is broader for
// Locations (Operations can also create/update - unchanged, matching the
// original proposal's role design) and for Cameras (Engineer/Operations/
// Admin can all PUT - also unchanged). So a non-Admin Engineer or
// Operations user could still edit via a direct API call even though the
// button isn't shown to them here - flagged in the Word doc rather than
// silently narrowing the API to match the UI.
const isAdmin = () => TAD.hasAnyRole("Admin");

function applyRoleVisibility() {
    document.getElementById("nav-users").hidden = !TAD.hasAnyRole("Admin");
    document.getElementById("nav-reports").hidden = !TAD.hasAnyRole("Operations", "Admin");

    document.getElementById("open-add-camera").hidden = !TAD.hasAnyRole("Engineer", "Admin");
    document.getElementById("open-add-location").hidden = !TAD.hasAnyRole("Operations", "Admin");
    document.getElementById("open-add-engineering").hidden = !TAD.hasAnyRole("Engineer", "Admin");
    document.getElementById("open-add-software").hidden = !TAD.hasAnyRole("Engineer", "Admin");
    document.getElementById("open-add-connectivity").hidden = !TAD.hasAnyRole("Engineer", "Admin");
}
applyRoleVisibility();

// ---------------------------------------------------------------------
// Nav / view switching
// ---------------------------------------------------------------------
document.querySelectorAll(".nav-link").forEach((link) => {
    link.addEventListener("click", () => {
        document.querySelectorAll(".nav-link").forEach((l) => l.classList.remove("active"));
        document.querySelectorAll(".view").forEach((v) => v.classList.remove("active"));
        link.classList.add("active");
        document.getElementById("view-" + link.dataset.view).classList.add("active");
    });
});

// ---------------------------------------------------------------------
// Dashboard - proposal's "overview" (section 3.1), distinct from the
// full Asset List: retired units are deliberately left off here.
// ---------------------------------------------------------------------
let selectedRegion = ""; // "" means All

async function loadDashboard() {
    const groupsEl = document.getElementById("dashboard-groups");
    try {
        const allCameras = (await TAD.api("/api/cameras")).filter((c) => c.status !== "Retired");

        // Cameras with no location (Unassigned) have no region, so they only
        // appear under "All" - they can't match a specific Central/COCT filter.
        const cameras = selectedRegion
            ? allCameras.filter((c) => c.location && c.location.region === selectedRegion)
            : allCameras;

        document.getElementById("dashboard-count").textContent = `${cameras.length} active unit${cameras.length === 1 ? "" : "s"}`;

        if (cameras.length === 0) {
            groupsEl.innerHTML = `<p class="hint-text">No cameras match this region.</p>`;
            return;
        }

        const groups = {};
        cameras.forEach((c) => {
            const suburb = (c.location && c.location.suburb) || "Unassigned";
            if (!groups[suburb]) groups[suburb] = [];
            groups[suburb].push(c);
        });

        const suburbNames = Object.keys(groups).sort((a, b) => {
            if (a === "Unassigned") return 1;
            if (b === "Unassigned") return -1;
            return a.localeCompare(b);
        });

        groupsEl.innerHTML = suburbNames.map((suburb) => `
          <details class="location-group" open>
            <summary>
              <span>${suburb}</span>
              <span class="badge-count">${groups[suburb].length} unit${groups[suburb].length === 1 ? "" : "s"}</span>
            </summary>
            <table class="data-table">
              <thead><tr><th>Serial #</th><th>Type</th><th>Status</th></tr></thead>
              <tbody>
                ${groups[suburb].map((c) => `
                  <tr>
                    <td class="mono">${c.iCamSerialNumber}</td>
                    <td>${c.iCamType ?? "-"}</td>
                    <td>${statusBadgeHtml(c)}</td>
                  </tr>
                `).join("")}
              </tbody>
            </table>
          </details>
        `).join("");
    } catch (err) {
      groupsEl.innerHTML = `<p class="error-text">${err.message}</p>`;
    }
}

document.querySelectorAll("#region-toggle .toggle-btn").forEach((btn) => {
    btn.addEventListener("click", () => {
        document.querySelectorAll("#region-toggle .toggle-btn").forEach((b) => b.classList.remove("active"));
        btn.classList.add("active");
        selectedRegion = btn.dataset.region;
        loadDashboard();
    });
});

// ---------------------------------------------------------------------
// Asset List (full registry, including retired units)
// ---------------------------------------------------------------------
async function loadRegistry() {
    const status = document.getElementById("filter-status").value;
    const query = status ? `?status=${encodeURIComponent(status)}` : "";
    const rowsEl = document.getElementById("registry-rows");

    try {
        const cameras = await TAD.api("/api/cameras" + query);
        document.getElementById("registry-count").textContent = `${cameras.length} unit${cameras.length === 1 ? "" : "s"}`;

        if (cameras.length === 0) {
            rowsEl.innerHTML = `<tr class="empty-row"><td colspan="8">No cameras match this filter yet.</td></tr>`;
            return;
        }

        rowsEl.innerHTML = cameras.map((c) => `
      <tr>
        <td class="mono">${c.iCamSerialNumber}</td>
        <td>${c.iCamType ?? "-"}</td>
        <td>${statusBadgeHtml(c)}</td>
        <td>${c.modelNumber ?? "-"}</td>
        <td>${c.location ? `${c.location.locCode} - ${c.location.locName}` : "Unassigned"}</td>
        <td>${formatDate(c.deploymentDate)}</td>
        <td>${formatDate(c.calDateNext)}</td>
        <td>
          <div class="row-actions">
            ${isAdmin() ? `<button class="btn-secondary btn-sm" data-edit="${c.iCamSerialNumber}">Edit</button>` : ""}
            ${isAdmin() ? `<button class="btn-danger btn-sm" data-delete="${c.iCamSerialNumber}">Delete</button>` : ""}
          </div>
        </td>
      </tr>
    `).join("");

        rowsEl.querySelectorAll("[data-edit]").forEach((btn) => {
            btn.addEventListener("click", () => openCameraModal("edit", btn.dataset.edit));
        });
        rowsEl.querySelectorAll("[data-delete]").forEach((btn) => {
            btn.addEventListener("click", async () => {
                if (!confirm(`Delete camera #${btn.dataset.delete}? This cannot be undone.`)) return;
                try {
                    await TAD.api(`/api/cameras/${btn.dataset.delete}`, { method: "DELETE" });
                    loadRegistry();
                    loadDashboard();
                } catch (err) {
                    alert(err.message);
                }
            });
        });
    } catch (err) {
        rowsEl.innerHTML = `<tr class="empty-row"><td colspan="8">${err.message}</td></tr>`;
    }
}
document.getElementById("filter-status").addEventListener("change", loadRegistry);

// ---------------------------------------------------------------------
// Add/Edit camera modal (shared form, mode-switched)
// ---------------------------------------------------------------------
const addCameraModal = document.getElementById("add-camera-modal");
let editingCameraId = null;

async function populateLocationDropdown() {
    const select = document.getElementById("cam-location");
    select.innerHTML = `<option value="">Unassigned</option>`;
    try {
        const locations = await TAD.api("/api/locations");
        locations.forEach((loc) => {
            const option = document.createElement("option");
            option.value = loc.locId;
            option.textContent = `${loc.locCode} - ${loc.locName}${loc.siteType ? " (" + loc.siteType + ")" : ""}`;
            select.appendChild(option);
        });
    } catch (err) {
        console.error("Could not load locations for dropdown:", err.message);
    }
}

async function openCameraModal(mode, id) {
    await populateLocationDropdown();
    document.getElementById("add-camera-error").textContent = "";
    document.getElementById("add-camera-form").reset();
    /* document.getElementById("cam-wifi").closest(".field-row").parentElement
        ? null : null; // no-op guard, see note below */

    editingCameraId = mode === "edit" ? id : null;

    document.getElementById("camera-modal-title").textContent = mode === "edit" ? `Edit camera #${id}` : "Add camera";
    document.getElementById("save-camera-btn").textContent = mode === "edit" ? "Save changes" : "Save camera";
    document.getElementById("cam-serial").disabled = mode === "edit"; // serial number is the key - not editable
    document.getElementById("camera-connectivity-fields").hidden = mode === "edit"; //connectivity IP fields editable in dedicated page only

    if (mode === "edit") {
        try {
            const c = await TAD.api(`/api/cameras/${id}`);
            document.getElementById("cam-serial").value = c.iCamSerialNumber;
            document.getElementById("cam-type").value = c.iCamType ?? "";
            document.getElementById("cam-model").value = c.modelNumber ?? "";
            document.getElementById("cam-hardware").value = c.hardwareId ?? "";
            document.getElementById("cam-status").value = c.status ?? "";
            document.getElementById("cam-location").value = c.locId ?? "";
            document.getElementById("cam-deployed").value = toDateInputValue(c.deploymentDate);
            document.getElementById("cam-sysver").value = c.sysVer ?? "";
            document.getElementById("cam-cal-last").value = toDateInputValue(c.calDateLast);
            document.getElementById("cam-cal-next").value = toDateInputValue(c.calDateNext);
            document.getElementById("cam-owner").value = c.owner ?? "";
        } catch (err) {
            document.getElementById("add-camera-error").textContent = err.message;
        }
    }

    addCameraModal.hidden = false;
}

document.getElementById("open-add-camera").addEventListener("click", () => openCameraModal("add"));
document.getElementById("cancel-add-camera").addEventListener("click", () => addCameraModal.hidden = true);

document.getElementById("add-camera-form").addEventListener("submit", async (event) => {
    event.preventDefault();
    const errorEl = document.getElementById("add-camera-error");
    errorEl.textContent = "";

    const locValue = document.getElementById("cam-location").value;
    const request = {
        iCamSerialNumber: Number(document.getElementById("cam-serial").value),
        iCamType: document.getElementById("cam-type").value,
        modelNumber: document.getElementById("cam-model").value || null,
        hardwareId: document.getElementById("cam-hardware").value || null,
        status: document.getElementById("cam-status").value || null,
        locId: locValue ? Number(locValue) : null,
        deploymentDate: document.getElementById("cam-deployed").value || null,
        sysVer: document.getElementById("cam-sysver").value ? Number(document.getElementById("cam-sysver").value) : null,
        calDateLast: document.getElementById("cam-cal-last").value || null,
        calDateNext: document.getElementById("cam-cal-next").value || null,
        owner: document.getElementById("cam-owner").value || null
    };

    if (!editingCameraId) {
        request.wiFiIp = document.getElementById("cam-wifi").value || null;
        request.ethernetIp = document.getElementById("cam-eth").value || null;
        request.lanIp = document.getElementById("cam-lan").value || null;
        request.threeGIp = document.getElementById("cam-3g").value || null;
    }

    try {
        if (editingCameraId) {
            await TAD.api(`/api/cameras/${editingCameraId}`, { method: "PUT", body: request });
        } else {
            await TAD.api("/api/cameras", { method: "POST", body: request });
        }
        addCameraModal.hidden = true;
        loadRegistry();
        loadDashboard();
    } catch (err) {
        errorEl.textContent = err.message;
    }
});

// ---------------------------------------------------------------------
// Locations
// ---------------------------------------------------------------------
async function loadLocations() {
    const rowsEl = document.getElementById("locations-rows");
    try {
        const locations = await TAD.api("/api/locations");
        document.getElementById("locations-count").textContent = `${locations.length} site${locations.length === 1 ? "" : "s"}`;

        if (locations.length === 0) {
            rowsEl.innerHTML = `<tr class="empty-row"><td colspan="8">No locations yet - add one to start assigning cameras to sites.</td></tr>`;
            return;
        }

        rowsEl.innerHTML = locations.map((l) => `
      <tr>
        <td class="mono">${l.locCode}</td>
        <td>${l.locName}</td>
        <td>${l.suburb ?? "-"}</td>
        <td>${l.region ?? "-"}</td>
        <td>${l.direction ?? "-"}</td>
        <td>${l.siteType ?? "-"}</td>
        <td>${l.measType ?? "-"}</td>
        <td>
          <div class="row-actions">
            ${isAdmin() ? `<button class="btn-secondary btn-sm" data-edit="${l.locId}">Edit</button>` : ""}
            ${isAdmin() ? `<button class="btn-danger btn-sm" data-delete="${l.locId}">Delete</button>` : ""}
          </div>
        </td>
      </tr>
    `).join("");

        rowsEl.querySelectorAll("[data-edit]").forEach((btn) => {
            btn.addEventListener("click", () => openLocationModal("edit", btn.dataset.edit));
        });
        rowsEl.querySelectorAll("[data-delete]").forEach((btn) => {
            btn.addEventListener("click", async () => {
                if (!confirm(`Delete this location? This cannot be undone.`)) return;
                try {
                    await TAD.api(`/api/locations/${btn.dataset.delete}`, { method: "DELETE" });
                    loadLocations();
                } catch (err) {
                    alert(err.message);
                }
            });
        });
    } catch (err) {
        rowsEl.innerHTML = `<tr class="empty-row"><td colspan="8">${err.message}</td></tr>`;
    }
}

const addLocationModal = document.getElementById("add-location-modal");
let editingLocationId = null;

async function openLocationModal(mode, id) {
    document.getElementById("add-location-error").textContent = "";
    document.getElementById("add-location-form").reset();
    editingLocationId = mode === "edit" ? id : null;

    document.getElementById("location-modal-title").textContent = mode === "edit" ? "Edit location" : "Add location";
    document.getElementById("save-location-btn").textContent = mode === "edit" ? "Save changes" : "Save location";

    if (mode === "edit") {
        try {
            const l = await TAD.api(`/api/locations/${id}`);
            document.getElementById("loc-code").value = l.locCode;
            document.getElementById("loc-name").value = l.locName;
            document.getElementById("loc-descr").value = l.locDescr ?? "";
            document.getElementById("loc-suburb").value = l.suburb ?? "";
            document.getElementById("loc-region").value = l.region ?? "";
            document.getElementById("loc-direction").value = l.direction ?? "";
            document.getElementById("loc-sitetype").value = l.siteType ?? "";
            document.getElementById("loc-meastype").value = l.measType ?? "";
        } catch (err) {
            document.getElementById("add-location-error").textContent = err.message;
        }
    }

    addLocationModal.hidden = false;
}

document.getElementById("open-add-location").addEventListener("click", () => openLocationModal("add"));
document.getElementById("cancel-add-location").addEventListener("click", () => addLocationModal.hidden = true);

document.getElementById("add-location-form").addEventListener("submit", async (event) => {
    event.preventDefault();
    const errorEl = document.getElementById("add-location-error");
    errorEl.textContent = "";

    const request = {
        locCode: Number(document.getElementById("loc-code").value),
        locName: document.getElementById("loc-name").value,
        locDescr: document.getElementById("loc-descr").value || null,
        suburb: document.getElementById("loc-suburb").value || null,
        region: document.getElementById("loc-region").value || null,
        direction: document.getElementById("loc-direction").value || null,
        siteType: document.getElementById("loc-sitetype").value || null,
        measType: document.getElementById("loc-meastype").value || null
    };

    try {
        if (editingLocationId) {
            await TAD.api(`/api/locations/${editingLocationId}`, { method: "PUT", body: request });
        } else {
            await TAD.api("/api/locations", { method: "POST", body: request });
        }
        addLocationModal.hidden = true;
        loadLocations();
    } catch (err) {
        errorEl.textContent = err.message;
    }
});

// ---------------------------------------------------------------------
// Engineering Logs
// ---------------------------------------------------------------------
async function loadEngineering() {
    const rowsEl = document.getElementById("engineering-rows");
    try {
        const entries = await TAD.api("/api/servicehistory");
        document.getElementById("engineering-count").textContent = `${entries.length} entr${entries.length === 1 ? "y" : "ies"}`;

        if (entries.length === 0) {
            rowsEl.innerHTML = `<tr class="empty-row"><td colspan="4">No engineering log entries yet.</td></tr>`;
            return;
        }

        rowsEl.innerHTML = entries.map((e) => `
      <tr>
        <td>${formatDate(e.date)}</td>
        <td class="mono">${e.iCamSerialNumber}</td>
        <td>${e.componentChange ? "Yes" : "No"}</td>
        <td>${e.workDone ?? "-"}</td>
      </tr>
    `).join("");
    } catch (err) {
        rowsEl.innerHTML = `<tr class="empty-row"><td colspan="4">${err.message}</td></tr>`;
    }
}

const addEngineeringModal = document.getElementById("add-engineering-modal");
document.getElementById("open-add-engineering").addEventListener("click", () => {
    document.getElementById("add-engineering-error").textContent = "";
    document.getElementById("add-engineering-form").reset();
    addEngineeringModal.hidden = false;
});
document.getElementById("cancel-add-engineering").addEventListener("click", () => addEngineeringModal.hidden = true);

document.getElementById("add-engineering-form").addEventListener("submit", async (event) => {
    event.preventDefault();
    const errorEl = document.getElementById("add-engineering-error");
    errorEl.textContent = "";

    const request = {
        iCamSerialNumber: Number(document.getElementById("eng-serial").value),
        iCamType: document.getElementById("eng-type").value || null,
        componentChange: document.getElementById("eng-component-change").checked,
        workDone: document.getElementById("eng-work-done").value || null
    };

    try {
        await TAD.api("/api/servicehistory", { method: "POST", body: request });
        addEngineeringModal.hidden = true;
        loadEngineering();
    } catch (err) {
        errorEl.textContent = err.message;
    }
});

// ---------------------------------------------------------------------
// Software
// ---------------------------------------------------------------------
async function loadSoftware() {
    const rowsEl = document.getElementById("software-rows");
    try {
        const items = await TAD.api("/api/software");
        document.getElementById("software-count").textContent = `${items.length} version${items.length === 1 ? "" : "s"}`;

        if (items.length === 0) {
            rowsEl.innerHTML = `<tr class="empty-row"><td colspan="5">No software versions catalogued yet.</td></tr>`;
            return;
        }

        rowsEl.innerHTML = items.map((s) => `
      <tr>
        <td class="mono">${s.versionNumber}</td>
        <td>${s.cpkType ?? "-"}</td>
        <td>${s.applICam ?? "-"}</td>
        <td>${s.status ?? "-"}</td>
        <td>${formatDate(s.releaseDate)}</td>
      </tr>
    `).join("");
    } catch (err) {
        rowsEl.innerHTML = `<tr class="empty-row"><td colspan="5">${err.message}</td></tr>`;
    }
}

const addSoftwareModal = document.getElementById("add-software-modal");
document.getElementById("open-add-software").addEventListener("click", () => {
    document.getElementById("add-software-error").textContent = "";
    document.getElementById("add-software-form").reset();
    addSoftwareModal.hidden = false;
});
document.getElementById("cancel-add-software").addEventListener("click", () => addSoftwareModal.hidden = true);

document.getElementById("add-software-form").addEventListener("submit", async (event) => {
    event.preventDefault();
    const errorEl = document.getElementById("add-software-error");
    errorEl.textContent = "";

    const request = {
        versionNumber: document.getElementById("sw-version").value,
        cpkType: document.getElementById("sw-type").value || null,
        applICam: document.getElementById("sw-applies").value || null,
        status: document.getElementById("sw-status").value || null,
        purpose: document.getElementById("sw-purpose").value || null,
        releaseDate: document.getElementById("sw-release").value || null
    };

    try {
        await TAD.api("/api/software", { method: "POST", body: request });
        addSoftwareModal.hidden = true;
        loadSoftware();
    } catch (err) {
        errorEl.textContent = err.message;
    }
});

// ---------------------------------------------------------------------
// Connectivity
// ---------------------------------------------------------------------
async function loadConnectivity() {
    const rowsEl = document.getElementById("connectivity-rows");
    try {
        const items = await TAD.api("/api/connectivity");
        document.getElementById("connectivity-count").textContent = `${items.length} record${items.length === 1 ? "" : "s"}`;

        if (items.length === 0) {
            rowsEl.innerHTML = `<tr class="empty-row"><td colspan="7">No connectivity records yet.</td></tr>`;
            return;
        }

        rowsEl.innerHTML = items.map((c) => `
      <tr>
        <td>${formatDate(c.date)}</td>
        <td class="mono">${c.iCamSerialNumber}</td>
        <td class="mono">${c.wiFiIp ?? "-"}</td>
        <td class="mono">${c.ethernetIp ?? "-"}</td>
        <td class="mono">${c.lanIp ?? "-"}</td>
        <td class="mono">${c.threeGIp ?? "-"}</td>
        <td>${TAD.hasAnyRole("Engineer", "Admin") ? `<button class="btn-secondary btn-sm" data-edit-conn="${c.iCamSerialNumber}">Edit</button>` : ""}</td>
      </tr>
    `).join("");

        rowsEl.querySelectorAll("[data-edit-conn]").forEach((btn) => {
            btn.addEventListener("click", () => openConnectivityModal(btn.dataset.editConn));
        });
    } catch (err) {
        rowsEl.innerHTML = `<tr class="empty-row"><td colspan="7">${err.message}</td></tr>`;
    }
}

let editingConnectivitySerial = null;

function openConnectivityModal(serialNumber) {
    document.getElementById("add-connectivity-error").textContent = "";
    document.getElementById("add-connectivity-form").reset();
    editingConnectivitySerial = serialNumber || null;

    document.getElementById("connectivity-modal-title").textContent =
        editingConnectivitySerial ? `Edit connectivity - camera #${editingConnectivitySerial}` : "Add connectivity record";
    document.getElementById("conn-serial").disabled = !!editingConnectivitySerial;
    if (editingConnectivitySerial) document.getElementById("conn-serial").value = editingConnectivitySerial;

    addConnectivityModal.hidden = false;
}

document.getElementById("open-add-connectivity").addEventListener("click", () => openConnectivityModal(null));
document.getElementById("cancel-add-connectivity").addEventListener("click", () => addConnectivityModal.hidden = true);

document.getElementById("add-connectivity-form").addEventListener("submit", async (event) => {
    event.preventDefault();
    const errorEl = document.getElementById("add-connectivity-error");
    errorEl.textContent = "";

    const serial = document.getElementById("conn-serial").value;
    const request = {
        wiFiIp: document.getElementById("conn-wifi").value || null,
        ethernetIp: document.getElementById("conn-eth").value || null,
        lanIp: document.getElementById("conn-lan").value || null,
        threeGIp: document.getElementById("conn-3g").value || null,
        trigger: document.getElementById("conn-trigger").value || null
    };

    try {
        await TAD.api(`/api/cameras/${serial}/connectivity`, { method: "PUT", body: request });
        addConnectivityModal.hidden = true;
        loadConnectivity();
    } catch (err) {
        errorEl.textContent = err.message;
    }
});

// ---------------------------------------------------------------------
// Users (Admin only - the nav link itself is hidden for everyone else)
// ---------------------------------------------------------------------
async function loadUsers() {
    if (!TAD.hasAnyRole("Admin")) return;
    const rowsEl = document.getElementById("users-rows");
    try {
        const users = await TAD.api("/api/users");
        document.getElementById("users-count").textContent = `${users.length} user${users.length === 1 ? "" : "s"}`;

        rowsEl.innerHTML = users.map((u) => `
      <tr>
        <td class="mono">${u.username}</td>
        <td>${u.name} ${u.surname}</td>
        <td>${u.tmtEmail}</td>
        <td>${u.department ?? "-"}</td>
        <td>${u.permissionLevel}</td>
        <td>${u.isActive ? "Yes" : "No"}</td>
        <td>${u.isActive ? `<button class="btn-danger btn-sm" data-deactivate="${u.usrId}">Deactivate</button>` : ""}</td>
      </tr>
    `).join("");

        rowsEl.querySelectorAll("[data-deactivate]").forEach((btn) => {
            btn.addEventListener("click", async () => {
                if (!confirm("Deactivate this user? They will no longer be able to log in.")) return;
                try {
                    await TAD.api(`/api/users/${btn.dataset.deactivate}/deactivate`, { method: "PUT" });
                    loadUsers();
                } catch (err) {
                    alert(err.message);
                }
            });
        });
    } catch (err) {
        rowsEl.innerHTML = `<tr class="empty-row"><td colspan="7">${err.message}</td></tr>`;
    }
}

const addUserModal = document.getElementById("add-user-modal");
document.getElementById("open-add-user").addEventListener("click", () => {
    document.getElementById("add-user-error").textContent = "";
    document.getElementById("add-user-form").reset();
    addUserModal.hidden = false;
});
document.getElementById("cancel-add-user").addEventListener("click", () => addUserModal.hidden = true);

document.getElementById("add-user-form").addEventListener("submit", async (event) => {
    event.preventDefault();
    const errorEl = document.getElementById("add-user-error");
    errorEl.textContent = "";

    const request = {
        username: document.getElementById("usr-username").value,
        password: document.getElementById("usr-password").value,
        name: document.getElementById("usr-name").value,
        surname: document.getElementById("usr-surname").value,
        tmtEmail: document.getElementById("usr-email").value,
        department: document.getElementById("usr-department").value || null,
        permissionLevel: document.getElementById("usr-role").value
    };

    try {
        await TAD.api("/api/users", { method: "POST", body: request });
        addUserModal.hidden = true;
        loadUsers();
    } catch (err) {
        errorEl.textContent = err.message;
    }
});

// ---------------------------------------------------------------------
// Reports (Operations/Admin only - nav link hidden for everyone else)
// ---------------------------------------------------------------------
async function loadReports() {
    if (!TAD.hasAnyRole("Operations", "Admin")) return;
    const rowsEl = document.getElementById("reports-rows");
    try {
        const entries = await TAD.api("/api/reports/auditlog");
        document.getElementById("reports-count").textContent = `${entries.length} change${entries.length === 1 ? "" : "s"}`;

        rowsEl.innerHTML = entries.map((a) => `
      <tr>
        <td>${formatDate(a.changedDate)}</td>
        <td>${a.tableName}</td>
        <td class="mono">${a.recordId}</td>
        <td>${a.action}</td>
        <td class="mono">${a.usrId}</td>
      </tr>
    `).join("");
    } catch (err) {
        rowsEl.innerHTML = `<tr class="empty-row"><td colspan="5">${err.message}</td></tr>`;
    }
}

// File download needs the auth header attached manually (a plain <a href>
// can't carry an Authorization header), so this fetches the CSV as a blob
// and triggers the download itself rather than navigating to the URL.
document.getElementById("export-csv").addEventListener("click", async () => {
    try {
        const response = await fetch("/api/reports/cameras/csv", {
            headers: { Authorization: "Bearer " + TAD.getToken() }
        });
        if (!response.ok) throw new Error("Export failed (" + response.status + ")");
        const blob = await response.blob();
        const url = URL.createObjectURL(blob);
        const link = document.createElement("a");
        link.href = url;
        link.download = "icam_registry.csv";
        document.body.appendChild(link);
        link.click();
        link.remove();
        URL.revokeObjectURL(url);
    } catch (err) {
        alert(err.message);
    }
});

// ---------------------------------------------------------------------
// Initial load
// ---------------------------------------------------------------------
loadDashboard();
loadRegistry();
loadLocations();
loadEngineering();
loadSoftware();
loadConnectivity();
loadUsers();
loadReports();