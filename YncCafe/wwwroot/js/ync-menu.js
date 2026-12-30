(function () {

    "use strict";

    // =====================================
    // INITIALIZATION
    // =====================================

    const grid = document.getElementById("ymGrid");

    if (!grid) return;

    const cards = Array.from(
        grid.querySelectorAll(".ym-card")
    );

    const search = document.getElementById("ymSearch");

    const sort = document.getElementById("ymSort");

    const chips = document.querySelectorAll(".ym-chip");

    const availableOnly =
        document.getElementById("ymAvailableOnly");

    const resultCount =
        document.getElementById("ymResultCount");

    const empty =
        document.getElementById("ymEmpty");

    const dialog =
        document.getElementById("ymDialog");

    const dialogContent =
        document.getElementById("ymDialogContent");

    let selectedCategory = "";

    let quantity = 1;

    // =====================================
    // SEARCH NORMALIZATION
    // =====================================

    function normalize(value) {

        return String(value || "")
            .normalize("NFC")
            .trim()
            .toLowerCase();
    }

    // =====================================
    // FILTER MENU
    // =====================================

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

    function filterMenu() {
        limit = 10;
        render();
    }

    function render() {

        const keyword = normalize(search ? search.value : "");

        let visibleCount = 0;

        grid.querySelectorAll(".ym-card").forEach(card => {

            const category = card.dataset.category;

            const text = normalize(
                card.dataset.search
            );

            const available =
                card.dataset.available === "true";

            const matchSearch =
                text.includes(keyword);

            const matchCategory =
                selectedCategory === "" ||
                category === selectedCategory;

            const matchStock =
                !availableOnly ||
                !availableOnly.checked ||
                available;

            const show =
                matchSearch &&
                matchCategory &&
                matchStock;

            card.hidden = !show || visibleCount >= limit;

            if (show) visibleCount++;
        });

        updateMore(visibleCount);
        if (resultCount) {

            resultCount.textContent =
                `Showing ${Math.min(limit, visibleCount)} of ${visibleCount} matches`;
        }

        if (empty) {

            empty.hidden = visibleCount > 0;
        }
    }

    // =====================================
    // SORT MENU
    // =====================================

    function sortMenu() {

        const sorted = [...cards];

        const sortValue = sort ? sort.value : "default";

        switch (sortValue) {

            case "low":

                sorted.sort((a, b) =>
                    Number(a.dataset.price) -
                    Number(b.dataset.price)
                );

                break;

            case "high":

                sorted.sort((a, b) =>
                    Number(b.dataset.price) -
                    Number(a.dataset.price)
                );

                break;

            case "az":

                sorted.sort((a, b) =>
                    a.dataset.title.localeCompare(
                        b.dataset.title
                    )
                );

                break;

            case "za":

                sorted.sort((a, b) =>
                    b.dataset.title.localeCompare(
                        a.dataset.title
                    )
                );

                break;

            default:

                break;
        }

        sorted.forEach(card => {

            grid.appendChild(card);

        });

        filterMenu();
    }

    // =====================================
    // CATEGORY CLICK
    // =====================================

    chips.forEach(chip => {

        chip.addEventListener("click", () => {

            selectedCategory = chip.dataset.category;

            chips.forEach(item => {

                const active = item === chip;

                item.classList.toggle(
                    "active",
                    active
                );

                item.setAttribute(
                    "aria-pressed",
                    String(active)
                );
            });

            filterMenu();
        });
    });

    // =====================================
    // SEARCH AND STOCK EVENTS
    // =====================================

    if (search) {

        search.addEventListener(
            "input",
            filterMenu
        );
    }

    if (availableOnly) {

        availableOnly.addEventListener(
            "change",
            filterMenu
        );
    }

    if (sort) {

        sort.addEventListener(
            "change",
            sortMenu
        );
    }

    // =====================================
    // RESET FILTERS
    // =====================================

    function resetFilters() {

        if (search) search.value = "";

        if (sort) sort.value = "default";

        selectedCategory = "";

        if (availableOnly) availableOnly.checked = false;

        chips.forEach(chip => {

            const active =
                chip.dataset.category === "";

            chip.classList.toggle("active", active);

            chip.setAttribute(
                "aria-pressed",
                String(active)
            );
        });

        sortMenu();

        if (search) search.focus();
    }

    const resetBtn = document.getElementById("ymReset");

    if (resetBtn) {

        resetBtn.addEventListener("click", resetFilters);
    }

    const emptyResetBtn = document.getElementById("ymEmptyReset");

    if (emptyResetBtn) {

        emptyResetBtn.addEventListener("click", resetFilters);
    }

    // =====================================
    // PRICE FORMATTING
    // =====================================

    function formatMoney(value) {

        return new Intl.NumberFormat("en-US", {
            minimumFractionDigits: 0,
            maximumFractionDigits: 2
        }).format(value) + " MMK";
    }

    // =====================================
    // LIVE PRICE CALCULATION
    // =====================================

    function calculateTotal() {

        if (!dialogContent) return;

        const selectedSize = dialogContent
            .querySelector(
                'input[name="ymSize"]:checked'
            );

        if (!selectedSize) return;

        const basePrice = Math.round(
            Number(selectedSize.value) * 100
        );

        let extrasPrice = 0;

        dialogContent.querySelectorAll(
            'input[name="ymExtra"]:checked'
        ).forEach(extra => {

            extrasPrice += Math.round(
                Number(extra.value) * 100
            );
        });

        const total =
            ((basePrice + extrasPrice) * quantity) / 100;

        const quantityLabel =
            document.getElementById("ymQuantity");

        const totalLabel =
            document.getElementById("ymTotal");

        if (quantityLabel) {

            quantityLabel.textContent =
                String(quantity);
        }

        if (totalLabel) {

            totalLabel.textContent =
                formatMoney(total);
        }

        const minusBtn = dialogContent.querySelector(
            '[data-qty="minus"]'
        );

        const plusBtn = dialogContent.querySelector(
            '[data-qty="plus"]'
        );

        if (minusBtn) minusBtn.disabled = quantity <= 1;

        if (plusBtn) plusBtn.disabled = quantity >= 99;
    }

    // =====================================
    // OPEN PRODUCT DETAILS
    // =====================================

    function openProduct(id) {

        if (!dialog || !dialogContent) return;

        const template =
            document.getElementById(
                "ymProduct-" + id
            );

        if (!template) return;

        dialogContent.replaceChildren(
            template.content.cloneNode(true)
        );

        quantity = 1;

        calculateTotal();

        dialog.showModal();

        dialog.scrollTop = 0;

        document.body.style.overflow = "hidden";
    }

    // =====================================
    // CARD CLICK EVENTS
    // =====================================

    grid.addEventListener("click", event => {

        const details = event.target.closest(
            "[data-open]"
        );

        if (details) {

            openProduct(details.dataset.open);
        }
    });

    // =====================================
    // SIZE AND EXTRA CHANGES
    // =====================================

    if (dialogContent) {

        dialogContent.addEventListener(
            "change",
            calculateTotal
        );

        // =====================================
        // QUANTITY EVENTS
        // =====================================

        dialogContent.addEventListener(
            "click",
            event => {

                const button =
                    event.target.closest("[data-qty]");

                if (!button) return;

                if (button.dataset.qty === "plus") {

                    quantity = Math.min(
                        99,
                        quantity + 1
                    );
                }

                if (button.dataset.qty === "minus") {

                    quantity = Math.max(
                        1,
                        quantity - 1
                    );
                }

                calculateTotal();
            }
        );
    }

    // =====================================
    // CLOSE POPUP
    // =====================================

    const closeBtn = document.getElementById("ymClose");

    if (closeBtn && dialog) {

        closeBtn.addEventListener("click", () => {

            dialog.close();
        });
    }

    if (dialog && dialogContent) {

        dialog.addEventListener("close", () => {

            document.body.style.overflow = "";

            dialogContent.replaceChildren();

            quantity = 1;
        });

        // CLOSE WHEN CLICKING BACKDROP

        dialog.addEventListener("click", event => {

            if (event.target !== dialog) return;

            const rect = dialog.getBoundingClientRect();

            const outside =
                event.clientX < rect.left ||
                event.clientX > rect.right ||
                event.clientY < rect.top ||
                event.clientY > rect.bottom;

            if (outside) {

                dialog.close();
            }
        });
    }

    // =====================================
    // INITIAL LOAD
    // =====================================

    filterMenu();

})();