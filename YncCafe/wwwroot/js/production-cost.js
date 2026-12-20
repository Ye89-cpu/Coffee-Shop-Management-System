document.addEventListener("DOMContentLoaded", function () {

    const dataElement =
        document.getElementById("productionCostData");

    const rows =
        document.getElementById("ingredientRows");

    const yieldInput =
        document.getElementById("YieldQuantity");

    const outputInput =
        document.getElementById("OutputRawItemId");

    const totalDisplay =
        document.getElementById("totalBatchCost");

    const yieldDisplay =
        document.getElementById("batchYieldDisplay");

    const unitDisplay =
        document.getElementById("costPerUnit");

    const warning =
        document.getElementById("costWarning");

    if (!dataElement || !rows ||
        !yieldInput || !outputInput) {
        return;
    }

    const data = JSON.parse(dataElement.textContent);

    const items = new Map(
        data.items.map(x => [String(x.id), x])
    );

    const conversions = new Map(
        data.conversions.map(x => [String(x.id), x])
    );

    // SQL decimal(18,3)
    const maxQuantity = 999999999999999999n;

    // Convert decimal input to scaled integer.
    // Example: 0.250 -> 250

    function parseDecimal(value, precision) {

        const text = String(value).trim();

        if (!/^\d*\.?\d+$/.test(text)) {
            return null;
        }

        const parts = text.split(".");

        const whole = parts[0] || "0";

        const fraction = (parts[1] || "")
            .replace(/0+$/, "");

        if (fraction.length > precision) {
            return null;
        }

        return BigInt(
            whole + fraction.padEnd(precision, "0")
        );
    }

    function divideRounded(value, divisor) {

        return (value + divisor / 2n) / divisor;

    }

    function formatMoney(cents) {

        const whole = cents / 100n;

        const fraction = (cents % 100n)
            .toString()
            .padStart(2, "0");

        return whole.toLocaleString("en-US")
            + "." + fraction + " MMK";
    }

    function formatQuantity(value) {

        const whole = value / 1000n;

        const fraction = value % 1000n;

        if (fraction === 0n) {
            return whole.toLocaleString("en-US");
        }

        return whole.toLocaleString("en-US")
            + "."
            + fraction.toString().padStart(3, "0");
    }

    function calculateProductionCost() {

        let totalCost = 0n;

        let validCount = 0;

        let hasError = false;

        let hasZeroCost = false;

        const selectedItems = new Set();

        const ingredientRows =
            rows.querySelectorAll(".ingredient-row");

        ingredientRows.forEach(function (row) {

            const rawInput =
                row.querySelector(".raw-item");

            const conversionInput =
                row.querySelector(".unit-conversion");

            const quantityInput =
                row.querySelector(".ingredient-quantity");

            const convertedDisplay =
                row.querySelector(".converted-quantity");

            const costDisplay =
                row.querySelector(".ingredient-cost");

            const errorDisplay =
                row.querySelector(".conversion-error");

            if (!rawInput || !conversionInput ||
                !quantityInput || !convertedDisplay ||
                !costDisplay || !errorDisplay) {

                hasError = true;
                return;
            }

            convertedDisplay.textContent = "—";

            costDisplay.textContent = "—";

            errorDisplay.textContent = "";

            const rawId = rawInput.value;

            const conversionId = conversionInput.value;

            const quantityText = quantityInput.value;

            function showError(message) {

                errorDisplay.textContent = message;

                hasError = true;
            }

            // Ignore completely empty rows

            if (!rawId && !quantityText && !conversionId) {
                return;
            }

            const item = items.get(rawId);

            if (!item || item.isFinishedProduct) {

                showError("Select a valid raw item.");
                return;
            }

            if (selectedItems.has(rawId)) {

                showError("Duplicate ingredient.");
                return;
            }

            selectedItems.add(rawId);

            const quantity =
                parseDecimal(quantityText, 3);

            if (quantity === null ||
                quantity <= 0n ||
                quantity > maxQuantity) {

                showError(
                    "Enter a positive quantity with up to 3 decimals."
                );

                return;
            }

            let baseQuantity = quantity;

            // Convert selected measurement
            // into inventory base unit

            if (conversionId) {

                const conversion =
                    conversions.get(conversionId);

                if (!conversion ||
                    String(conversion.rawItemId) !== rawId ||
                    conversion.toUnit !== item.baseUnit) {

                    showError("Invalid measurement conversion.");
                    return;
                }

                if (conversion.error) {

                    showError(conversion.error);
                    return;
                }

                const factor =
                    parseDecimal(conversion.factor, 6);

                if (factor === null || factor <= 0n) {

                    showError("Invalid conversion factor.");
                    return;
                }

                const converted =
                    quantity * factor;

                // Inventory supports 3 decimals

                if (converted % 1000000n !== 0n) {

                    showError(
                        "Too many decimals. Check quantity and unit."
                    );

                    return;
                }

                baseQuantity =
                    converted / 1000000n;
            }

            if (baseQuantity <= 0n ||
                baseQuantity > maxQuantity) {

                showError("Converted quantity is out of range.");
                return;
            }

            if (item.baseUnit.toLowerCase() === "pcs" &&
                baseQuantity % 1000n !== 0n) {

                showError("Pieces must be whole numbers.");
                return;
            }

            const unitCost =
                parseDecimal(item.unitCost, 2);

            if (unitCost === null) {

                showError("Invalid unit cost.");
                return;
            }

            if (unitCost === 0n) {
                hasZeroCost = true;
            }

            // Cost is stored temporarily at
            // 5 decimal places for accurate totals

            const ingredientCost =
                baseQuantity * unitCost;

            totalCost += ingredientCost;

            validCount++;

            convertedDisplay.textContent =
                formatQuantity(baseQuantity)
                + " " + item.baseUnit;

            costDisplay.textContent =
                formatMoney(
                    divideRounded(ingredientCost, 1000n)
                );

        });

        // ==================================
        // Batch Yield
        // ==================================

        const output =
            items.get(outputInput.value);

        const yieldQuantity =
            parseDecimal(yieldInput.value, 3);

        const validYield =
            output &&
            output.isFinishedProduct &&
            yieldQuantity !== null &&
            yieldQuantity > 0n &&
            yieldQuantity <= maxQuantity &&
            (
                output.baseUnit.toLowerCase() !== "pcs" ||
                yieldQuantity % 1000n === 0n
            );

        yieldDisplay.textContent = validYield
            ? formatQuantity(yieldQuantity)
            + " " + output.baseUnit
            : "—";

        // ==================================
        // Cost Summary
        // ==================================

        warning.classList.add("d-none");

        warning.textContent = "";

        if (hasError || validCount === 0) {

            totalDisplay.textContent = "—";

            unitDisplay.textContent = "—";

            warning.textContent = hasError
                ? "Please correct the ingredient errors."
                : "Add at least one ingredient.";

            warning.classList.remove("d-none");

            return;
        }

        totalDisplay.textContent =
            formatMoney(
                divideRounded(totalCost, 1000n)
            );

        if (!validYield) {

            unitDisplay.textContent = "—";

            warning.textContent =
                "Select a finished product and enter a valid yield.";

            warning.classList.remove("d-none");

            return;
        }

        const costPerUnit =
            divideRounded(totalCost, yieldQuantity);

        unitDisplay.textContent =
            formatMoney(costPerUnit);

        if (hasZeroCost) {

            warning.textContent =
                "Some ingredients have zero unit cost. "
                + "The estimated cost may be incomplete.";

            warning.classList.remove("d-none");
        }
    }

    // ==================================
    // Live calculation events
    // ==================================

    rows.addEventListener(
        "input",
        calculateProductionCost
    );

    rows.addEventListener("change", function () {

        queueMicrotask(calculateProductionCost);

    });

    yieldInput.addEventListener(
        "input",
        calculateProductionCost
    );

    outputInput.addEventListener(
        "change",
        calculateProductionCost
    );

    // Detect ingredient addition and removal

    const observer = new MutationObserver(function () {

        calculateProductionCost();

    });

    observer.observe(rows, {
        childList: true
    });

    // Calculate existing recipe when editing

    calculateProductionCost();

});