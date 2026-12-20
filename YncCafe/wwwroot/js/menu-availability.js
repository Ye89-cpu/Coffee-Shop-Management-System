(() => {
    "use strict";
    const byId = id => document.getElementById(id);
    const form = byId("availabilityForm");
    if (!form) return;
    const table = byId("menuRows");
    const box = byId("validationResult");
    const money = new Intl.NumberFormat("en-US", { minimumFractionDigits: 2, maximumFractionDigits: 2 });
    const labels = new Map([["MadeToOrder","Made to Order"],["FinishedProduct","Finished Product"],["PurchasedProduct","Purchased Product"]]);
    let timer, current;
    function show(text, color = "secondary") {
        box.className = "alert alert-" + color;
        box.textContent = text;
    }
    function label(cell, text, sub) {
        cell.textContent = text || "—";
        const detail = document.createElement("small");
        detail.className = "d-block text-muted";
        detail.textContent = sub;
        cell.append(detail);
    }
    function update(menus) {
        const rows = new Map([...table.rows].map(r => [Number(r.dataset.row), r]));
        for (const m of menus) {
            let row = rows.get(m.menuId);
            rows.delete(m.menuId);
            if (!row) {
                row = table.insertRow();
                row.dataset.row = m.menuId;
                for (let i = 0; i < 7; ++i) row.insertCell();
                const q = document.createElement("input");
                Object.assign(q, { type:"number", min:"0", max:"1000", step:"1", required:true, value:"0", className:"form-control" });
                q.dataset.menuId = m.menuId;
                q.style.width = "105px";
                row.cells[6].append(q);
            }
            const c = row.cells;
            label(c[0], m.name, labels.get(m.menuType) || m.menuType);
            c[1].textContent = money.format(m.sellingPrice);
            c[2].textContent = m.isPublished ? "Published" : "Unpublished";
            c[3].textContent = m.hasPlan ? String(m.availableCups) : "—";
            label(c[4], m.limitingIngredient, m.stockDetail);
            const badge = document.createElement("span");
            badge.className = "badge " + (!m.hasPlan ? "bg-warning text-dark" : m.availableCups > 0 ? "bg-success" : "bg-danger");
            badge.textContent = m.status;
            c[5].replaceChildren(badge);
            c[6].querySelector("input").setAttribute("aria-label", m.name + " test quantity");
        }
        for (const row of rows.values()) row.remove();
        byId("emptyMenus").hidden = menus.length > 0;
        byId("totalMenus").textContent = menus.length;
        byId("inStock").textContent = menus.filter(m => m.availableCups > 0).length;
        byId("outStock").textContent = menus.filter(m => m.hasPlan && m.availableCups === 0).length;
        byId("needsReview").textContent = menus.filter(m => !m.hasPlan).length;
    }
    async function check() {
        current?.abort();
        current = undefined;
        const body = new FormData(form);
        let i = 0;
        for (const input of form.querySelectorAll("input[data-menu-id]")) {
            const n = input.valueAsNumber;
            if (!input.validity.valid || !Number.isInteger(n) || n < 0 || n > 1000)
                return show("Enter a whole number from 0 to 1,000.", "danger");
            if (!n) continue;
            if (i >= 50) return show("Select up to 50 menus.", "danger");
            body.append("Lines["+i+"].MenuId", input.dataset.menuId);
            body.append("Lines["+i+"].Quantity", String(n));
            ++i;
        }
        const request = new AbortController();
        current = request;
        const timeout = setTimeout(() => request.abort(), 15000);
        try {
            const response = await fetch(form.action, {method:"POST", body, cache:"no-store", signal:request.signal});
            if (!response.ok) throw new Error();
            const data = await response.json();
            if (request !== current) return;
            if (!data.isStockPreview) throw new Error();
            update(data.menus);
            if (data.errors.length) show(data.errors.join(" | "), "danger");
            else if (!data.hasSelection) show("Enter a quantity to check shared stock.");
            else if (data.stockSufficient) show("Stock covers this selection. Publication and ordering are separate.", "success");
            else show("Stock could not be verified.", "warning");
        } catch {
            if (request === current) show("Stock check failed. Displayed values may be outdated. Try again.", "danger");
        } finally {
            clearTimeout(timeout);
            if (request === current) current = undefined;
        }
    }
    form.addEventListener("input", e => {
        if (!e.target.matches("input[data-menu-id]")) return;
        current?.abort();
        current = undefined;
        clearTimeout(timer);
        show("Checking quantities…");
        timer = setTimeout(check, 300);
    });
    form.addEventListener("submit", e => {
        e.preventDefault();
        clearTimeout(timer);
        void check();
    });
    setInterval(() => {
        if (!current && document.visibilityState === "visible") void check();
    }, 10000);
    void check();
})();
