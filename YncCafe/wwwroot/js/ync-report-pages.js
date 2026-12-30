(() => {
    "use strict";
    const size = 10;
    for (const section of document.querySelectorAll(".coffee-reports section.report-panel")) {
        const rows = Array.from(section.querySelectorAll("tbody tr")).filter(row => !row.querySelector("[colspan]"));
        const controls = section.querySelector("[data-stock]");
        if (!controls && rows.length <= size) continue;
        const bar = document.createElement("div");
        bar.className = "yc-pages d-print-none";
        bar.innerHTML = '<span role="status"></span><button type="button">Previous</button><button type="button">Next</button>';
        section.append(bar);
        const [summary,prev,next] = bar.children;
        const search = controls?.querySelector("input");
        const filters = controls ? Array.from(controls.querySelectorAll("button")) : [];
        let status = "all", page = 0;
        const matches = (row, key) => key === "all" || row.dataset.flags.split(" ").includes(key);
        function show() {
            const term = search?.value.trim().toLowerCase() || "";
            const found = rows.filter(row => row.cells[0].textContent.toLowerCase().includes(term));
            const selected = found.filter(row => matches(row, status));
            const pages = Math.max(1, Math.ceil(selected.length / size));
            page = Math.max(0, Math.min(pages - 1, page));
            const start = page * size;
            const visible = new Set(selected.slice(start, start + size));
            rows.forEach(row => row.classList.toggle("yc-offpage", !visible.has(row)));
            filters.forEach(btn => {
                btn.setAttribute("aria-pressed", String(status === btn.dataset.status));
                btn.querySelector("span").textContent = found.filter(row => matches(row,btn.dataset.status)).length;
            });
            summary.textContent = selected.length
                ? (start+1)+"–"+(start+visible.size)+" of "+selected.length+" · Page "+(page+1)+" / "+pages
                : "No matching items. Try All or clear the search.";
            prev.disabled = page === 0;
            next.disabled = page + 1 >= pages;
        }
        for (const btn of filters) btn.onclick = () => { status = btn.dataset.status; page = 0; show(); };
        if (search) search.oninput = () => { page = 0; show(); };
        function move(step) {
            page += step;
            show();
            if (section.getBoundingClientRect().top < 0) section.scrollIntoView({block:"start"});
        }
        prev.onclick = () => move(-1);
        next.onclick = () => move(1);
        show();
        if (controls) controls.hidden = false;
    }
})();
