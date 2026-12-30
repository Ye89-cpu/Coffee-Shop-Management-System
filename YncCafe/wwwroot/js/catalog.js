(() => {
    const input = document.getElementById("menuSearch");
    const groups = document.querySelectorAll(".yc-chips [data-group]");
    const originals = document.querySelectorAll("[data-menu-card]");
    let group = "";
    const normalize = value => value.normalize("NFC").trim().toLowerCase();
    const grid = document.getElementById("menuGrid");
    if (!grid || !input) return;
    let limit = 10;
    const more = document.createElement("button");
    more.type = "button";
    more.style.cssText = "margin:20px auto;padding:12px 24px;border:0;border-radius:24px;background:#523425;color:white;cursor:pointer";
    more.setAttribute("aria-controls", grid.id);
    grid.after(more);
    function expand() {
        if (more.hidden) return;
        limit += 10;
        render();
    }
    more.addEventListener("click", expand);
    if ("IntersectionObserver" in window) {
        const observer = new IntersectionObserver(entries => {
            if (entries.some(e => e.isIntersecting)) expand();
        }, {rootMargin:"0px 0px 150px 0px"});
        observer.observe(more);
    }
    function updateMore(count) {
        more.hidden = count <= limit;
        more.style.display = more.hidden ? "none" : "block";
        more.textContent = "Show " + Math.max(0, Math.min(count - limit, 10)) + " more items";
    }

    function refresh() {
        limit = 10;
        render();
    }
    function render() {
        const term = normalize(input.value);
        let count = 0;
        const cards = document.querySelectorAll("[data-menu-card]");
        let hide = false;
        for (const card of cards) {
            if (!card.dataset.copy) {
                const match = (!group || group === card.dataset.category) &&
                    normalize(card.dataset.name).includes(term);
                hide = !match || count >= limit;
                if (match) count++;
            }
            // Additional combinations follow the original and retain their form fields.
            card.hidden = hide;
        }
        updateMore(count);
        for (const chip of groups)
            chip.setAttribute("aria-pressed", String(chip.dataset.group === group));
        document.getElementById("matchCount").textContent = Math.min(limit, count) + " of " + count + " matches";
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
            limit = originals.length;
            render();
        }
    }, true);
    window.addEventListener("pageshow", render);
    refresh();
})();
