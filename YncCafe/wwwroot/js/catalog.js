(() => {
    const input = document.getElementById("menuSearch");
    const groups = document.querySelectorAll(".yc-chips [data-group]");
    const originals = document.querySelectorAll("[data-menu-card]");
    let group = "";
    const normalize = value => value.normalize("NFC").trim().toLowerCase();
    function refresh() {
        const term = normalize(input.value);
        let count = 0;
        const cards = document.querySelectorAll("[data-menu-card]");
        for (const card of cards) {
            card.hidden = (group !== "" && group !== card.dataset.category) ||
                !normalize(card.dataset.name).includes(term);
            if (!card.hidden && !card.dataset.copy) count++;
        }
        for (const chip of groups)
            chip.setAttribute("aria-pressed", String(chip.dataset.group === group));
        document.getElementById("matchCount").textContent = count + " of " + originals.length + " items";
        document.getElementById("noSearchResults").hidden = count > 0 || cards.length === 0;
    }
    for (const chip of groups) chip.addEventListener("click", () => {
        group = chip.dataset.group;
        refresh();
    });
    input.addEventListener("input", refresh);
    input.addEventListener("keydown", e => { if (e.key === "Enter") e.preventDefault(); });
    document.getElementById("clearFilters").addEventListener("click", () => {
        group = "";
        input.value = "";
        refresh();
        input.focus();
    });
    // Reveal invalid quantities so native form validation can focus the field.
    document.getElementById("customerCart")?.addEventListener("invalid", e => {
        if (e.target.closest("[data-menu-card][hidden]")) {
            group = "";
            input.value = "";
            refresh();
        }
    }, true);
    window.addEventListener("pageshow", refresh);
    refresh();
})();
