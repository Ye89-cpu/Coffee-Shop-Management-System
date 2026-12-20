(() => {
    "use strict";
    // Parse strings exactly. An invoice total is in cents, base quantity in thousandths.
    function scaled(s, digits) {
        if (!/^\d+(\.\d+)?$/.test(s)) return null;
        const [whole, frac = ""] = s.split(".");
        if (whole.length > 16 || frac.length > digits) return null;
        return BigInt(whole + frac.padEnd(digits, "0"));
    }
    function format(n) { return (n / 100n) + "." + String(n % 100n).padStart(2, "0"); }
    function compare(q, total, entered) {
        const qty = scaled(q,3), amount = scaled(total,2);
        if (!qty || !amount) return "Enter positive base quantity and line total.";
        const rate = amount * 1000n / qty;
        if (amount * 1000n % qty) return "Exact unit cost needs more than two decimals. Check the invoice and base unit.";
        if (rate > 999999999999999999n) return "Unit cost exceeds the supported range.";
        const typed = scaled(entered,2);
        return "Unit cost = " + format(rate) + " MMK per base unit. " +
            (typed === null ? "Enter this in Unit Cost." : typed === rate ? "Matches the line total." :
                "Check Unit Cost. The current entry totals " + format((typed*qty+500n)/1000n) + " MMK.");
    }
    if (typeof document === "undefined") { module.exports = compare; return; }
    const container = document.getElementById("itemsContainer");
    if (!container) return;
    function setup() {
        for (const row of container.querySelectorAll(".item-row")) {
            if (row.querySelector(".invoice-check")) continue;
            const q=row.querySelector(".quantity-input"), p=row.querySelector(".unit-cost-input");
            if (!q || !p) continue;
            const panel = document.createElement("div");
            panel.className = "invoice-check col-12";
            const label = document.createElement("label");
            label.textContent = "Invoice total for this line (MMK, optional check only)";
            const total = document.createElement("input");
            total.type="text"; total.inputMode="decimal"; total.className="form-control";
            total.placeholder="Enter total for all units in this row";
            label.append(total);
            const note=document.createElement("div");
            note.setAttribute("role","status"); note.className="form-text";
            panel.append(label,note); row.append(panel);
            function update() {
                note.textContent=total.value.trim() ? compare(q.value,total.value.trim(),p.value) :
                    "Use the inventory base unit for quantity. Unit Cost is the price of one base unit.";
                note.className = note.textContent.includes("Matches") ? "form-text text-success" :
                    total.value.trim() ? "form-text text-danger" : "form-text";
            }
            row.addEventListener("input",update);
            row.addEventListener("change",update);
            update();
        }
    }
    setup();
    new MutationObserver(setup).observe(container,{childList:true});
})();
