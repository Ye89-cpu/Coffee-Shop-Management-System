
(function () {

    "use strict";

    const sidebar =
        document.getElementById("staffSidebar");

    const toggle =
        document.getElementById("sidebarToggle");

    if (!(sidebar instanceof HTMLElement) ||
        !(toggle instanceof HTMLButtonElement)) {

        return;
    }

    sidebar.classList.add("nav-ready");

    toggle.addEventListener("click", function () {

        const isOpen =
            sidebar.classList.toggle("is-open");

        toggle.setAttribute(
            "aria-expanded",
            String(isOpen)
        );

        toggle.textContent =
            isOpen ? "✕" : "☰";

    });

    document.addEventListener("keydown", function (event) {

        if (event.key === "Escape" &&
            sidebar.classList.contains("is-open")) {

            sidebar.classList.remove("is-open");

            toggle.setAttribute(
                "aria-expanded",
                "false"
            );

            toggle.textContent = "☰";

            toggle.focus();
        }

    });

})();
