(function () {
    "use strict";

    const form = document.getElementById("customerCart");
    if (!(form instanceof HTMLFormElement)) return;

    const reviewButton = document.getElementById("reviewOrderButton");
    const placeOrderButton = document.getElementById("placeOrderButton");
    const backButton = document.getElementById("backToMenuButton");
    const menuSection = document.getElementById("menuSection");
    const cartSummary = document.getElementById("cartSummary");
    const reviewPanel = document.getElementById("reviewPanel");
    const statusBox = document.getElementById("cartStatus");
    const reviewLines = document.getElementById("reviewLines");


    if (!(reviewButton instanceof HTMLButtonElement) ||
        !(placeOrderButton instanceof HTMLButtonElement) ||
        !(backButton instanceof HTMLButtonElement) ||
        !(menuSection instanceof HTMLElement) ||
        !(cartSummary instanceof HTMLElement) ||
        !(reviewPanel instanceof HTMLElement) ||
        !(statusBox instanceof HTMLElement) ||
        !(reviewLines instanceof HTMLElement)) {
        return;
    }

    const retry = document.getElementById("retryStock");
    retry.addEventListener("click", () => {
        window.clearTimeout(timer);
        void checkStock();
    });

    // Keep form token, request ID, repeated extras and all selected combinations.
    // MVC needs sequential indices after removal of zero-quantity rows.
    function compactLines(fields) {
        const entries = Array.from(fields.entries());
        const rows = new Map();
        for (const [key, value] of entries) {
            const match = /^Lines\[(\d+)\]\.Quantity$/.exec(key);
            if (match && Number(value) !== 0) rows.set(match[1],rows.size);
        }
        for (const [key] of entries) if (key.startsWith("Lines[")) fields.delete(key);
        for (const [key,value] of entries) {
            const match = /^Lines\[(\d+)\]\.(\w+)$/.exec(key);
            if (match && rows.has(match[1]))
                fields.append("Lines[" + rows.get(match[1]) + "]." + match[2],value);
        }
    }
    // Both new FormData(form) and native checkout dispatch this event.
    form.addEventListener("formdata", e => compactLines(e.formData));

    let timer = 0;
    let requestNumber = 0;
    let submitting = false;

    function getQuantityInputs() {
        return Array.from(form.querySelectorAll(".quantity-input"))
            .filter((element) => element instanceof HTMLInputElement);
    }

    function formatMoney(amount) {
        return Number(amount).toLocaleString(undefined, {
            minimumFractionDigits: 0,
            maximumFractionDigits: 2
        }) + " MMK";
    }

    function syncOptions() {
        for (const select of form.querySelectorAll("[data-size]")) {
            const card = select.closest("[data-menu-card]");
            const input = card.querySelector(".quantity-input");
            input.dataset.originalName ??= input.dataset.menuName;
            const choices = [select.selectedOptions[0], ...card.querySelectorAll("[data-extra]:checked")];
            // Sum in minor units, avoiding fractional binary accumulation.
            const cents = choices.reduce((sum, c) => sum + Math.round(Number(c.dataset.fee) * 100), 0);
            const amount = (cents / 100).toFixed(2);
            input.dataset.price = amount;
            input.dataset.menuName = input.dataset.originalName + " · " + choices.map(c=>c.dataset.label).join(" + ");
            card.querySelector("[data-quoted]").value = amount;
            card.querySelector(".menu-price").textContent = formatMoney(amount);
        }
    }

    form.addEventListener("change", event => {
        if (event.target.matches("[data-size],[data-extra]")) scheduleStockCheck();
    });
    form.addEventListener("click", event => {
        const button = event.target.closest("[data-another]");
        if (!button) return;
        const card = button.closest("[data-menu-card]");
        if (button.dataset.another === "remove") {
            card.remove();
        } else {
            if (form.querySelectorAll("[data-copy]").length >= 49) return;
            const copy = card.cloneNode(true);
            copy.dataset.copy = "yes";
            copy.querySelector(".availability").removeAttribute("id");
            copy.querySelector("[data-size]").selectedIndex = 0;
            copy.querySelectorAll("[data-extra]").forEach(box => box.checked = false);
            copy.querySelector(".quantity-input").value = "0";
            const remove = copy.querySelector("[data-another]");
            remove.textContent = "Remove combination";
            remove.dataset.another = "remove";
            card.after(copy);
            copy.querySelector("[data-size]").focus();
        }
        form.querySelectorAll("[data-menu-card]").forEach((row,index) => {
            row.querySelectorAll("[name]").forEach(field => {
                field.name = field.name.replace(/^Lines\[\d+\]/, "Lines[" + index + "]");
            });
        });
        scheduleStockCheck();
    });

    function getSelectedItems() {
        return getQuantityInputs()
            .map((input) => ({
                menuId: Number(input.dataset.menuId),
                name: input.dataset.menuName || "Menu item",
                quantity: Number(input.value),
                price: Number(input.dataset.price)
            }))
            .filter((item) =>
                Number.isInteger(item.quantity) &&
                item.quantity > 0 &&
                Number.isFinite(item.price));
    }

    function updateTotal() {
        syncOptions();
        const items = getSelectedItems();
        const count = items.reduce((sum, item) => sum + item.quantity, 0);
        const total = items.reduce((sum, item) => sum + item.quantity * item.price, 0);

        const countElement = document.getElementById("cartCount");
        const totalElement = document.getElementById("cartTotal");

        const unit = document.getElementById("cartUnit");
        if (unit) unit.textContent = count === 1 ? "item" : "items";
        if (countElement) countElement.textContent = String(count);
        if (totalElement) totalElement.textContent = formatMoney(total);

        return { count, total, items };
    }

    async function checkStock() {
        if (submitting) return;

        retry.hidden = true;
        const currentRequest = ++requestNumber;
        updateTotal();

        reviewButton.disabled = true;
        placeOrderButton.disabled = true;

        if (!form.checkValidity()) {
            statusBox.className = "notice danger";
            statusBox.textContent = "Please enter a valid whole-number quantity.";
            return;
        }

        if (getSelectedItems().length === 0) {
            statusBox.className = "notice";
            statusBox.textContent = "Choose an item to check stock.";
            return;
        }

        const checkUrl = form.dataset.checkUrl;
        if (!checkUrl) {
            statusBox.className = "notice danger";
            statusBox.textContent = "Stock checking is unavailable. Please refresh the page.";
            return;
        }

        statusBox.className = "notice";
        statusBox.textContent = "Checking current availability...";

        const fail = message => {
            if (currentRequest !== requestNumber || submitting) return;
            statusBox.className = "notice danger";
            statusBox.textContent = message;
            retry.hidden = false;
            reviewButton.disabled = true;
            placeOrderButton.disabled = true;
            if (!reviewPanel.hidden) returnToMenu();
        };
        const abort = new AbortController();
        const timeout = window.setTimeout(() => abort.abort(),20000);
        try {
            const fields = new FormData(form);
            if (!("onformdata" in form)) compactLines(fields);
            const csrf = fields.get("__RequestVerificationToken");
            if (!csrf || !fields.get("Token") || !fields.get("RequestId")) {
                fail("Session missing (FORM). Reload this table menu.");
                return;
            }
            const response = await fetch(checkUrl, {
                method: "POST",
                headers: { Accept: "application/json", RequestVerificationToken: csrf },
                body: new URLSearchParams(fields),
                credentials: "same-origin",
                cache: "no-store",
                signal: abort.signal
            });
            if (currentRequest !== requestNumber || submitting) return;
            if (response.redirected) {
                fail("Stock check redirected. Rescan the current table QR code.");
                return;
            }
            const data = await response.json().catch(() => null);
            if (currentRequest !== requestNumber || submitting) return;
            if (!response.ok) {
                const code = response.status;
                if (code === 400 && data?.code === "FORM") fail("Invalid cart fields (400 FORM). Reload the menu.");
                else if (code === 400 || code === 403) fail("Session check failed (" + code + "). Open the QR link in Safari and refresh.");
                else if (code === 404) fail("Menu check unavailable (404). Scan the current QR code.");
                else fail("Stock service error (" + code + "). Retry." + (data?.reference ? " Ref " + data.reference : ""));
                return;
            }
            if (typeof data?.canOrder !== "boolean") {
                fail("Unexpected stock response (" + response.status + "). Reload the menu.");
                return;
            }
            statusBox.textContent = data.message || "Availability checked.";
            statusBox.className = data.canOrder ? "notice success" : "notice danger";
            reviewButton.disabled = !data.canOrder;
            placeOrderButton.disabled = !data.canOrder;
            retry.hidden = data.canOrder;
            if (!data.canOrder && !reviewPanel.hidden) returnToMenu();
        } catch (error) {
            fail(error.name === "AbortError" ? "Stock check timed out (20s). Retry."
                : "Stock request failed. Check Wi-Fi and the cafe server. Retry.");
        } finally {
            window.clearTimeout(timeout);
        }
    }

    function scheduleStockCheck() {
        retry.hidden = true;
        requestNumber++;
        reviewButton.disabled = true;
        placeOrderButton.disabled = true;
        updateTotal();

        window.clearTimeout(timer);
        timer = window.setTimeout(() => {
            void checkStock();
        }, 300);
    }

    function showReview() {
        const summary = updateTotal();

        if (summary.count <= 0 || reviewButton.disabled) {
            statusBox.className = "notice danger";
            statusBox.textContent = "Choose at least one available item before continuing.";
            return;
        }

        reviewLines.replaceChildren();

        for (const item of summary.items) {
            const row = document.createElement("div");
            row.className = "review-line";

            const description = document.createElement("div");
            const name = document.createElement("div");
            name.className = "review-line-name";
            name.textContent = item.name;

            const meta = document.createElement("div");
            meta.className = "review-line-meta";
            meta.textContent = item.quantity + " × " + formatMoney(item.price);

            description.append(name, meta);

            const subtotal = document.createElement("strong");
            subtotal.className = "review-line-total";
            subtotal.textContent = formatMoney(item.quantity * item.price);

            row.append(description, subtotal);
            reviewLines.append(row);
        }

        const reviewTotal = document.getElementById("reviewTotal");
        if (reviewTotal) reviewTotal.textContent = formatMoney(summary.total);

        menuSection.hidden = true;
        cartSummary.hidden = true;
        reviewPanel.hidden = false;
        window.scrollTo({ top: 0, behavior: "smooth" });
    }

    function returnToMenu() {
        reviewPanel.hidden = true;
        menuSection.hidden = false;
        cartSummary.hidden = false;
        window.scrollTo({ top: menuSection.offsetTop - 20, behavior: "smooth" });
    }

    form.addEventListener("click", function (event) {
        const target = event.target;
        if (!(target instanceof HTMLElement)) return;

        const stepButton = target.closest("[data-step]");
        if (!(stepButton instanceof HTMLButtonElement)) return;

        const control = stepButton.closest(".quantity-control");
        const input = control?.querySelector(".quantity-input");
        if (!(input instanceof HTMLInputElement)) return;

        const current = Number(input.value);
        const step = Number(stepButton.dataset.step);
        const next = Math.max(0, Math.min(1000, (Number.isInteger(current) ? current : 0) + step));

        input.value = String(next);
        scheduleStockCheck();
    });

    form.addEventListener("input", function (event) {
        const target = event.target;
        if (target instanceof HTMLInputElement && target.matches(".quantity-input")) {
            scheduleStockCheck();
        }
    });

    reviewButton.addEventListener("click", showReview);
    backButton.addEventListener("click", returnToMenu);

    form.addEventListener("submit", function (event) {
        syncOptions();
        if (submitting || reviewPanel.hidden || placeOrderButton.disabled) {
            event.preventDefault();
            return;
        }

        if (!form.checkValidity()) {
            event.preventDefault();
            form.reportValidity();
            return;
        }

        submitting = true;
        requestNumber++;
        window.clearTimeout(timer);
        placeOrderButton.disabled = true;
        placeOrderButton.textContent = "Sending your order...";
    });

    function initializeCart() {
        submitting = false;
        window.clearTimeout(timer);
        reviewButton.disabled = true;
        placeOrderButton.disabled = true;
        placeOrderButton.textContent = "Confirm and place order";
        updateTotal();
        if (getQuantityInputs().some(field => field.value !== "0")) void checkStock();
    }

    window.addEventListener("pageshow", event => {
        if (event.persisted) initializeCart();
    });
    initializeCart();

    // Local diagnostic on demand. No tokens or network data are sent.
    if (new URLSearchParams(window.location.search).get("timing") === "1") {
        window.addEventListener("load", () => {
            const nav = performance.getEntriesByType("navigation")[0];
            if (!nav) return;
            const note = document.createElement("p");
            note.className = "notice";
            const server = nav.serverTiming?.find(t=>t.name==="menu");
            note.textContent = "First byte " + Math.round(nav.responseStart) +
                " ms · Menu data " + (server ? Math.round(server.duration) + " ms" : "unavailable") +
                " · Page load " + Math.round(performance.now()) + " ms";
            form.prepend(note);
        });
    }
})();
