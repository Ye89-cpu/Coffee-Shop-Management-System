document.addEventListener("DOMContentLoaded", function () {

    const tbody =
        document.getElementById("ingredientRows");

    const addButton =
        document.getElementById("addIngredient");

    const rowTemplate =
        document.getElementById("ingredientRowTemplate");

    const conversionTemplate =
        document.getElementById("conversionOptionsTemplate");

    if (!tbody || !addButton ||
        !rowTemplate || !conversionTemplate) {
        return;
    }

    const maxRows =
        Number(tbody.dataset.maxRows) || 50;

    // =====================================
    // 1. UPDATE ROW INDEX
    // =====================================

    function updateIndexes() {

        const rows =
            tbody.querySelectorAll(".ingredient-row");

        rows.forEach(function (row, index) {

            row.querySelector(".row-number")
                .textContent = index + 1;

            const raw =
                row.querySelector(".raw-item");

            const unit =
                row.querySelector(".unit-conversion");

            const quantity =
                row.querySelector(".ingredient-quantity");

            raw.name =
                `Ingredients[${index}].RawItemId`;

            raw.id =
                `Ingredients_${index}__RawItemId`;

            unit.name =
                `Ingredients[${index}].UnitConversionId`;

            unit.id =
                `Ingredients_${index}__UnitConversionId`;

            quantity.name =
                `Ingredients[${index}].Quantity`;

            quantity.id =
                `Ingredients_${index}__Quantity`;

            const validation =
                row.querySelector("[data-valmsg-for]");

            if (validation) {
                validation.setAttribute(
                    "data-valmsg-for",
                    quantity.name
                );
            }
        });

        addButton.disabled =
            rows.length >= maxRows;
    }

    // =====================================
    // 2. FILTER UNIT CONVERSIONS
    // =====================================

    function filterConversions(row, preserveValue) {

        const raw =
            row.querySelector(".raw-item");

        const unit =
            row.querySelector(".unit-conversion");

        const selected =
            preserveValue ? unit.value : "";

        unit.replaceChildren(
            new Option("Base Unit", "")
        );

        const options =
            conversionTemplate.content
                .querySelectorAll("option");

        options.forEach(function (option) {

            if (option.dataset.rawItemId === raw.value) {

                unit.appendChild(
                    option.cloneNode(true)
                );
            }
        });

        const exists =
            Array.from(unit.options)
                .some(option =>
                    option.value === selected);

        unit.value = exists ? selected : "";
    }

    // =====================================
    // 3. ADD INGREDIENT
    // =====================================

    function addIngredient() {

        if (tbody.rows.length >= maxRows) {
            return;
        }

        const newRow =
            rowTemplate.content.cloneNode(true);

        tbody.appendChild(newRow);

        updateIndexes();
    }

    addButton.addEventListener(
        "click",
        addIngredient
    );

    // =====================================
    // 4. REMOVE INGREDIENT
    // =====================================

    tbody.addEventListener("click", function (event) {

        const removeButton =
            event.target.closest(".remove-ingredient");

        if (!removeButton) {
            return;
        }

        removeButton.closest(".ingredient-row")
            .remove();

        if (tbody.rows.length === 0) {
            addIngredient();
        }

        updateIndexes();
    });

    // =====================================
    // 5. RAW ITEM CHANGED
    // =====================================

    tbody.addEventListener("change", function (event) {

        if (event.target.matches(".raw-item")) {

            filterConversions(
                event.target.closest(".ingredient-row"),
                false
            );
        }
    });

    // =====================================
    // 6. INITIALIZE EXISTING ROWS
    // =====================================

    tbody.querySelectorAll(".ingredient-row")
        .forEach(function (row) {

            filterConversions(row, true);
        });

    updateIndexes();

    // Rebuild unobtrusive validation after dynamic changes.
    const form = tbody.closest("form");

    if (form && window.jQuery &&
        window.jQuery.validator &&
        window.jQuery.validator.unobtrusive) {

        form.addEventListener("submit", function () {

            updateIndexes();
        }, true);
    }
});