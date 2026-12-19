
// @ts-nocheck

document.addEventListener("DOMContentLoaded", function () {

    const itemsContainer =
        document.getElementById("itemsContainer");

    const template =
        document.getElementById("itemRowTemplate");

    const addButton =
        document.getElementById("addItemBtn");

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
