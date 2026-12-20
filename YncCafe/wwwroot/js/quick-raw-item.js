document.addEventListener("DOMContentLoaded", function () {

    const form =
        document.getElementById("quickRawItemForm");

    const tbody =
        document.getElementById("ingredientRows");

    const template =
        document.getElementById("ingredientRowTemplate");

    const addButton =
        document.getElementById("addIngredient");

    const saveButton =
        document.getElementById("saveQuickRawItem");

    const modalElement =
        document.getElementById("quickRawItemModal");

    const errorBox =
        document.getElementById("quickRawItemError");

    const statusBox =
        document.getElementById("quickRawItemStatus");

    if (!form || !tbody || !template ||
        !addButton || !saveButton ||
        !modalElement || !errorBox || !statusBox) {
        return;
    }

    // =====================================
    // 1. ADD OPTION TO DROPDOWN
    // =====================================

    function addOption(select, item) {

        const value = String(item.rawItemId);

        const exists = Array.from(select.options)
            .some(option => option.value === value);

        if (!exists) {

            select.add(
                new Option(
                    `${item.name} (${item.baseUnit})`,
                    value
                )
            );
        }
    }

    // =====================================
    // 2. UPDATE ALL INGREDIENT DROPDOWNS
    // =====================================

    function updateDropdowns(item) {

        tbody.querySelectorAll(".raw-item")
            .forEach(select => addOption(select, item));

        const templateSelect =
            template.content.querySelector(".raw-item");

        if (templateSelect) {
            addOption(templateSelect, item);
        }
    }

    // =====================================
    // 3. FIND AN EMPTY INGREDIENT ROW
    // =====================================

    function findEmptyRow() {

        return Array.from(
            tbody.querySelectorAll(".ingredient-row")
        ).find(row => {

            const raw =
                row.querySelector(".raw-item");

            const unit =
                row.querySelector(".unit-conversion");

            const quantity =
                row.querySelector(".ingredient-quantity");

            return raw.value === "" &&
                unit.value === "" &&
                quantity.value === "";
        });
    }

    // =====================================
    // 4. SELECT NEW RAW ITEM
    // =====================================

    function selectNewItem(item) {

        let row = findEmptyRow();

        if (!row && !addButton.disabled) {

            addButton.click();

            row = findEmptyRow();
        }

        if (!row) {
            return false;
        }

        const select =
            row.querySelector(".raw-item");

        select.value =
            String(item.rawItemId);

        select.dispatchEvent(
            new Event("change", { bubbles: true })
        );

        return true;
    }

    // =====================================
    // 5. SAVE RAW ITEM
    // =====================================

    form.addEventListener("submit", async function (event) {

        event.preventDefault();

        errorBox.classList.add("d-none");
        statusBox.classList.add("d-none");

        saveButton.disabled = true;
        saveButton.textContent = "Saving...";

        try {

            const response = await fetch(form.action, {

                method: "POST",

                body: new FormData(form),

                credentials: "same-origin",

                headers: {
                    "Accept": "application/json"
                }
            });

            const contentType =
                response.headers.get("content-type") || "";

            if (!contentType.includes("application/json")) {

                throw new Error(
                    "Unexpected response. Check your login session."
                );
            }

            const result = await response.json();

            if (!response.ok) {

                const message = Array.isArray(result.errors)
                    ? result.errors.join(" ")
                    : "Unable to create raw item.";

                throw new Error(message);
            }

            // Update current rows and future rows
            updateDropdowns(result);

            const selected = selectNewItem(result);

            statusBox.textContent = selected
                ? `${result.name} added to recipe. Enter its quantity.`
                : `${result.name} created. Select it from an existing row.`;

            statusBox.classList.remove("d-none");

            const modal =
                bootstrap.Modal.getOrCreateInstance(
                    modalElement
                );

            modal.hide();

            form.reset();

        } catch (error) {

            errorBox.textContent =
                error.message || "Failed to save raw item.";

            errorBox.classList.remove("d-none");

        } finally {

            saveButton.disabled = false;

            saveButton.textContent =
                "Save & Add to Recipe";
        }
    });
});