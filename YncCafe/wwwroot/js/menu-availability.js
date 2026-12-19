
(function () {
    "use strict";

    const form = document.getElementById(
        "availabilityForm");

    const resultBox = document.getElementById(
        "validationResult");

    if (!(form instanceof HTMLFormElement) ||
        !(resultBox instanceof HTMLElement)) {
        return;
    }

    let debounceTimer = 0;

    let requestNumber = 0;

    // =====================================
    // DISPLAY VALIDATION MESSAGE
    // =====================================

    /**
     * @param {string} message
     * @param {string} type
     */
    function showResult(message, type) {
        if (!(resultBox instanceof HTMLElement)) {
            return;
        }

        resultBox.className = "alert alert-" + type;

        resultBox.textContent = message;
    }

    // =====================================
    // REQUEST LATEST STOCK FROM SERVER
    // =====================================

    async function validateStock() {

        if (!(form instanceof HTMLFormElement)) {
            return;
        }

        const currentRequest = ++requestNumber;

        const formData = new FormData(form);

        const inputs = form.querySelectorAll(
            "input[data-menu-id]");

        let index = 0;

        for (const element of inputs) {

            if (!(element instanceof HTMLInputElement)) {
                continue;
            }

            const quantity = Number(element.value);

            const menuId = element.dataset.menuId;

            if (!element.validity.valid ||
                !Number.isInteger(quantity) ||
                quantity < 0 ||
                quantity > 1000 ||
                !menuId) {

                showResult(
                    "Enter a valid whole-number quantity.",
                    "danger");

                return;
            }

            if (quantity === 0) {
                continue;
            }

            formData.append(
                `Lines[${index}].MenuId`,
                menuId);

            formData.append(
                `Lines[${index}].Quantity`,
                String(quantity));

            index++;
        }

        if (index > 50) {
            showResult(
                "Too many menu selections.",
                "danger");

            return;
        }

        showResult(
            "Checking latest inventory...",
            "secondary");

        try {

            const response = await fetch(form.action, {
                method: "POST",
                body: formData,
                cache: "no-store"
            });

            if (!response.ok) {
                throw new Error(
                    "Stock validation request failed.");
            }

            const data = await response.json();

            // Ignore an outdated response
            if (currentRequest !== requestNumber) {
                return;
            }

            // =====================================
            // UPDATE MENU STOCK INFORMATION
            // =====================================

            let availableCount = 0;

            for (const item of data.menus) {

                const availableElement =
                    document.getElementById(
                        "available-" + item.menuId);

                const limitingElement =
                    document.getElementById(
                        "limiting-" + item.menuId);

                const statusElement =
                    document.getElementById(
                        "status-" + item.menuId);

                if (availableElement) {
                    availableElement.textContent =
                        String(item.availableCups);
                }

                if (limitingElement) {
                    limitingElement.textContent =
                        item.limitingIngredient;
                }

                if (statusElement) {

                    statusElement.textContent =
                        item.status;

                    statusElement.className =
                        item.availableCups > 0
                            ? "badge bg-success"
                            : "badge bg-danger";
                }

                if (item.availableCups > 0) {
                    availableCount++;
                }
            }

            // Update dashboard counters
            const totalElement =
                document.getElementById("totalMenus");

            const availableMenus =
                document.getElementById("availableMenus");

            const unavailableMenus =
                document.getElementById("unavailableMenus");

            if (totalElement) {
                totalElement.textContent =
                    String(data.menus.length);
            }

            if (availableMenus) {
                availableMenus.textContent =
                    String(availableCount);
            }

            if (unavailableMenus) {
                unavailableMenus.textContent =
                    String(data.menus.length - availableCount);
            }

            // =====================================
            // SHOW ORDER VALIDATION RESULT
            // =====================================

            if (data.errors.length > 0) {

                showResult(
                    data.errors.join(" | "),
                    "danger");

            }
            else if (!data.hasSelection) {

                showResult(
                    "Stock updated. Enter an order quantity.",
                    "secondary");

            }
            else if (data.canOrder) {

                showResult(
                    "Stock is sufficient for all selected menus.",
                    "success");

            }
            else {

                showResult(
                    "Order quantity cannot be fulfilled.",
                    "danger");
            }

        }
        catch {

            if (currentRequest === requestNumber) {

                showResult(
                    "Unable to verify stock. Please try again.",
                    "danger");
            }
        }
    }

    // =====================================
    // VALIDATE WHEN QUANTITY CHANGES
    // =====================================

    form.addEventListener("input", function (event) {

        const target = event.target;

        if (!(target instanceof HTMLInputElement)) {
            return;
        }

        if (!target.matches("input[data-menu-id]")) {
            return;
        }

        // Invalidate previous server responses
        requestNumber++;

        showResult(
            "Checking new quantity...",
            "secondary");

        window.clearTimeout(debounceTimer);

        debounceTimer = window.setTimeout(
            validateStock,
            300);
    });

    // =====================================
    // MANUAL STOCK CHECK
    // =====================================

    form.addEventListener("submit", function (event) {

        event.preventDefault();

        window.clearTimeout(debounceTimer);

        void validateStock();
    });

    // =====================================
    // AUTOMATIC STOCK REFRESH
    // =====================================

    window.setInterval(function () {

        if (document.visibilityState === "visible") {
            void validateStock();
        }

    }, 10000);

    // Initial stock check
    void validateStock();

})();
