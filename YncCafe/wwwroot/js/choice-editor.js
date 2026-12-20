(() => {
    const kind = document.getElementById("choiceKind");
    if (!kind) return;
    function update() {
        const size = kind.value === "true";
        document.getElementById("choiceLabel").textContent = size ? "Full selling price (MMK)" : "Extra charge (MMK)";
        document.getElementById("choicePrice").min = size ? "0.01" : "0";
        document.getElementById("choiceHelp").textContent = size
            ? "Enter replacement amounts for a size. Blank ingredients keep the standard quantities."
            : "Enter additional amounts only. These are added once per serving to the selected size.";
        for (const row of document.querySelectorAll("[data-other='yes']")) {
            row.hidden = size;
            row.querySelector("input").disabled = size;
        }
    }
    kind.addEventListener("change",update);
    update();
})();
