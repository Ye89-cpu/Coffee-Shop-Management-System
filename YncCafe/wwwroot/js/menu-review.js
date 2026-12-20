document.addEventListener("DOMContentLoaded", function () {

    const priceInput =
        document.getElementById("sellingPrice");

    const costElement =
        document.getElementById("ingredientCost");

    const marginElement =
        document.getElementById("estimatedMargin");

    const percentageElement =
        document.getElementById("marginPercentage");

    const warning =
        document.getElementById("priceWarning");

    const publishButton =
        document.getElementById("publishButton");

    const cost = Number(costElement.dataset.cost);

    function calculateMargin() {

        const price = Number(priceInput.value);

        const margin = price - cost;

        const percentage =
            price > 0
                ? (margin / price) * 100
                : 0;

        marginElement.textContent =
            margin.toLocaleString("en-US", {
                minimumFractionDigits: 2,
                maximumFractionDigits: 2
            }) + " MMK";

        percentageElement.textContent =
            percentage.toFixed(2) + "%";

        marginElement.className =
            margin >= 0
                ? "text-success"
                : "text-danger";

        percentageElement.className =
            margin >= 0
                ? "text-success"
                : "text-danger";

        warning.classList.add("d-none");

        publishButton.disabled = false;

        if (!Number.isFinite(price) || price <= 0) {

            warning.textContent =
                "Selling price must be greater than zero.";

            warning.classList.remove("d-none");

            publishButton.disabled = true;

        } else if (price < cost) {

            warning.textContent =
                "Warning: Selling price is below ingredient cost.";

            warning.classList.remove("d-none");

        } else if (price === cost) {

            warning.textContent =
                "Selling price equals ingredient cost.";

            warning.classList.remove("d-none");
        }
    }

    priceInput.addEventListener(
        "input",
        calculateMargin
    );

    calculateMargin();
});