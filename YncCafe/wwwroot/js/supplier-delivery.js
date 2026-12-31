
// @ts-nocheck

document.addEventListener("DOMContentLoaded", function () {

    const itemsContainer =
        document.getElementById("itemsContainer");

    const template =
        document.getElementById("itemRowTemplate");

    const addButton =
        document.getElementById("addItemBtn");

    const excelButton =
        document.getElementById("AddExcelBtn");

    const excelInput =
        document.getElementById("supplierDeliveryExcelInput");

    const excelImportMessage =
        document.getElementById("excelImportMessage");

    // Check required HTML elements
    if (!itemsContainer || !template || !addButton) {
        return;
    }

    // Get all item rows
    function getRows() {
        return Array.from(
            itemsContainer.querySelectorAll(".item-row")
        );
    }

    // Reindex after removing rows
    function reindexRows() {

        const rows = getRows();

        rows.forEach((row, index) => {

            row.querySelectorAll("[name]").forEach(input => {

                const oldName = input.getAttribute("name");

                if (oldName) {
                    input.setAttribute(
                        "name",
                        oldName.replace(
                            /Items\[\d+\]/,
                            `Items[${index}]`
                        )
                    );
                }

            });

        });
    }

    // Add new item
    function addItem() {

        const index = getRows().length;

        const html = template.innerHTML.replace(
            /__index__/g,
            String(index)
        );

        const wrapper = document.createElement("div");

        wrapper.innerHTML = html.trim();

        const newRow = wrapper.firstElementChild;

        if (!newRow) return;

        itemsContainer.appendChild(newRow);

        updateTotal();
    }

    function addImportedItem(item) {
        const rows = getRows();

        if (rows.length === 1) {
            const row = rows[0];
            const rawItemSelect = row.querySelector("select");
            const quantityInput = row.querySelector(".quantity-input");
            const costInput = row.querySelector(".unit-cost-input");
            const batchInput = row.querySelector('input[name$=".BatchNumber"]');
            const expiryInput = row.querySelector('input[name$=".ExpiryDate"]');

            if (
                (!rawItemSelect || !rawItemSelect.value) &&
                Number(quantityInput?.value || 0) <= 0 &&
                Number(costInput?.value || 0) === 0 &&
                !batchInput?.value &&
                !expiryInput?.value
            ) {
                rows[0].remove();
            }
        }

        addItem();

        const row = getRows()[getRows().length - 1];
        const rawItemSelect = row.querySelector("select");
        const batchInput = row.querySelector('input[name$=".BatchNumber"]');
        const quantityInput = row.querySelector(".quantity-input");
        const costInput = row.querySelector(".unit-cost-input");
        const expiryInput = row.querySelector('input[name$=".ExpiryDate"]');

        if (rawItemSelect) rawItemSelect.value = String(item.rawItemId);
        if (batchInput) batchInput.value = item.batchNumber || "";
        if (quantityInput) quantityInput.value = String(item.quantityReceived);
        if (costInput) costInput.value = String(item.unitCost);
        if (expiryInput) {
            expiryInput.value = item.expiryDate
                ? String(item.expiryDate).slice(0, 10)
                : "";
        }
    }

    if (excelButton && excelInput && excelImportMessage) {
        excelButton.addEventListener("click", function () {
            excelInput.click();
        });

        excelInput.addEventListener("change", async function () {
            const file = excelInput.files?.[0];
            if (!file) return;

            excelImportMessage.classList.add("d-none");
            excelImportMessage.textContent = "";
            excelButton.disabled = true;

            try {
                const form = excelButton.closest("form");
                const token = form?.querySelector(
                    'input[name="__RequestVerificationToken"]'
                )?.value;
                const formData = new FormData();
                formData.append("file", file);
                if (token) {
                    formData.append("__RequestVerificationToken", token);
                }

                const response = await fetch(
                    excelButton.dataset.importUrl,
                    {
                        method: "POST",
                        headers: {
                            "X-Requested-With": "XMLHttpRequest",
                            "Accept": "application/json"
                        },
                        body: formData,
                        credentials: "same-origin"
                    }
                );

                const contentType =
                    response.headers.get("content-type") || "";

                // Do not parse HTML login/access-denied/error pages as JSON.
                if (!contentType.toLowerCase().includes("application/json")) {
                    const responseText = await response.text();

                    if (response.status === 401) {
                        throw new Error("Your session has expired. Please log in again.");
                    }

                    if (response.status === 403) {
                        throw new Error("You do not have permission to import Excel files. Ask an administrator to enable the 'Receive deliveries and import Excel files' permission.");
                    }

                    if (response.redirected || responseText.trimStart().startsWith("<")) {
                        throw new Error("The server returned a page instead of an Excel import response. Please refresh the page and try again. If the problem continues, contact the administrator.");
                    }

                    throw new Error(
                        `Unexpected server response (HTTP ${response.status}). Please try again.`
                    );
                }

                const result = await response.json();

                if (!response.ok) {
                    throw new Error(
                        Array.isArray(result.errors)
                            ? result.errors.join("\\n")
                            : (result.message || "The Excel file could not be imported.")
                    );
                }

                if (!Array.isArray(result.items)) {
                    throw new Error("The server response did not contain a valid list of imported items.");
                }

                result.items.forEach(addImportedItem);
                updateTotal();
            } catch (error) {
                excelImportMessage.textContent =
                    error instanceof Error
                        ? error.message
                        : "The Excel file could not be imported.";
                excelImportMessage.classList.remove("d-none");
            } finally {
                excelButton.disabled = false;
                excelInput.value = "";
            }
        });
    }

    // Add button
    addButton.addEventListener("click", addItem);

    // Remove item
    itemsContainer.addEventListener("click", function (event) {

        const target = event.target;

        if (!(target instanceof Element)) return;

        const button = target.closest(".remove-item");

        if (!button) return;

        const row = button.closest(".item-row");

        if (!row) return;

        row.remove();

        reindexRows();

        if (getRows().length === 0) {
            addItem();
        } else {
            updateTotal();
        }

    });

    // Calculate total
    function updateTotal() {

        let grandTotal = 0;

        getRows().forEach(row => {

            const quantityInput =
                row.querySelector(".quantity-input");

            const costInput =
                row.querySelector(".unit-cost-input");

            const totalElement =
                row.querySelector(".line-total");

            const quantity =
                Number(quantityInput?.value || 0);

            const unitCost =
                Number(costInput?.value || 0);

            const lineTotal =
                quantity * unitCost;

            if (totalElement) {

                totalElement.textContent =
                    lineTotal.toLocaleString(undefined, {
                        minimumFractionDigits: 2,
                        maximumFractionDigits: 2
                    });

            }

            grandTotal += lineTotal;

        });

        const grandTotalElement =
            document.getElementById("grandTotal");

        if (grandTotalElement) {

            grandTotalElement.textContent =
                grandTotal.toLocaleString(undefined, {
                    minimumFractionDigits: 2,
                    maximumFractionDigits: 2
                });

        }
    }

    // Update calculation when values change
    itemsContainer.addEventListener("input", function (event) {

        const target = event.target;

        if (!(target instanceof HTMLInputElement)) return;

        if (
            target.classList.contains("quantity-input") ||
            target.classList.contains("unit-cost-input")
        ) {
            updateTotal();
        }

    });

    // Initial calculation
    updateTotal();

});
