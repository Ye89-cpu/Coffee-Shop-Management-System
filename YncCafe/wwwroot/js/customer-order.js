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
    const searchInput = document.getElementById("menuSearch");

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
        const items = getSelectedItems();
        const count = items.reduce((sum, item) => sum + item.quantity, 0);
        const total = items.reduce((sum, item) => sum + item.quantity * item.price, 0);

        const countElement = document.getElementById("cartCount");
        const totalElement = document.getElementById("cartTotal");

        if (countElement) countElement.textContent = String(count);
        if (totalElement) totalElement.textContent = formatMoney(total);

        return { count, total, items };
    }

    function updateAvailability(menus) {
        if (!Array.isArray(menus)) return;

        for (const input of getQuantityInputs()) {
            const menuId = Number(input.dataset.menuId);
            const menu = menus.find((item) => item.menuId === menuId);
            if (!menu) continue;

            const available = Number(menu.availableCups) || 0;
            const stockElement = document.getElementById("stock-" + menuId);

            if (!stockElement) continue;

            stockElement.textContent = available > 0
                ? available + " available"
                : "Sold out";

            stockElement.classList.toggle("is-available", available > 0);
            stockElement.classList.toggle("is-sold-out", available <= 0);
        }
    }

    async function checkStock() {
        if (submitting) return;

        const currentRequest = ++requestNumber;
        updateTotal();

        reviewButton.disabled = true;
        placeOrderButton.disabled = true;

        if (!form.checkValidity()) {
            statusBox.className = "notice danger";
            statusBox.textContent = "Please enter a valid whole-number quantity.";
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

        try {
            const response = await fetch(checkUrl, {
                method: "POST",
                body: new FormData(form),
                cache: "no-store",
                credentials: "same-origin"
            });

            if (!response.ok) throw new Error("Stock check failed.");

            const data = await response.json();
            if (currentRequest !== requestNumber || submitting) return;

            statusBox.textContent = data.message || "Availability checked.";
            statusBox.className = data.canOrder
                ? "notice success"
                : data.hasSelection
                    ? "notice danger"
                    : "notice";

            reviewButton.disabled = !data.canOrder;
            placeOrderButton.disabled = !data.canOrder;
            updateAvailability(data.menus);
        } catch {
            if (currentRequest !== requestNumber || submitting) return;

            statusBox.className = "notice danger";
            statusBox.textContent = "Unable to check stock. Please try again.";
            reviewButton.disabled = true;
            placeOrderButton.disabled = true;
        }
    }

    function scheduleStockCheck() {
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
            statusBox.textContent = "Choose at least one available drink before continuing.";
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
        if (submitting || placeOrderButton.disabled) {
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

    if (searchInput instanceof HTMLInputElement) {
        searchInput.addEventListener("input", function () {
            const query = searchInput.value.trim().toLowerCase();
            const cards = Array.from(document.querySelectorAll("[data-menu-card]"));
            let visibleCount = 0;

            for (const card of cards) {
                if (!(card instanceof HTMLElement)) continue;
                const matches = (card.dataset.name || "").includes(query);
                card.hidden = !matches;
                if (matches) visibleCount++;
            }

            const noResults = document.getElementById("noSearchResults");
            if (noResults) noResults.hidden = visibleCount > 0;
        });
    }

    window.addEventListener("pageshow", function () {
        submitting = false;
        placeOrderButton.disabled = true;
        void checkStock();
    });

    updateTotal();
    void checkStock();
})();
