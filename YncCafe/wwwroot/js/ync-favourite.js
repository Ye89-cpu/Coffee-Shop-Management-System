(() => {
    "use strict";

    if (window.yncFavouriteStarted) {
        return;
    }

    window.yncFavouriteStarted = true;

    let favouriteIds = new Set();

    let token = null;

    let loggedIn = false;

    let ready = false;

    let saving = false;

    let toastTimer;

    function showToast(message, error = false) {

        let toast = document.getElementById("yfToast");

        if (!toast) {

            toast = document.createElement("div");

            toast.id = "yfToast";

            toast.setAttribute("role", "status");

            document.body.appendChild(toast);
        }

        toast.className = error
            ? "yf-toast yf-error"
            : "yf-toast";

        toast.textContent = message;

        toast.hidden = false;

        clearTimeout(toastTimer);

        toastTimer = setTimeout(() => {

            toast.hidden = true;

        }, 3000);
    }

    function updateButtons() {

        document
            .querySelectorAll("[data-yf-menu]")
            .forEach(button => {

                const menuId = Number(
                    button.dataset.yfMenu
                );

                const selected =
                    favouriteIds.has(menuId);

                button.classList.toggle(
                    "yf-selected",
                    selected
                );

                button.textContent =
                    selected ? "♥" : "♡";

                button.setAttribute(
                    "aria-pressed",
                    String(selected)
                );

                button.setAttribute(
                    "aria-label",
                    selected
                        ? "Remove from favourites"
                        : "Add to favourites"
                );

                button.title = selected
                    ? "Remove from favourites"
                    : "Add to favourites";

                button.disabled = saving;
            });
    }

    function updateCount(count) {

        document
            .querySelectorAll("[data-yf-count]")
            .forEach(element => {

                element.textContent = count;
            });

        const empty =
            document.getElementById("yfEmpty");

        if (empty) {

            empty.hidden = count > 0;
        }
    }

    function requestLogin() {

        showToast(
            "Please sign in to save your favourites."
        );

        const loginButton =
            document.querySelector(
                "#caOpenLogin, [data-customer-login]"
            );

        if (loginButton) {

            loginButton.click();

            return;
        }

        const accountButton =
            document.getElementById("caOpenRegister");

        if (accountButton) {

            accountButton.click();
        }
    }

    async function loadFavourites() {

        try {

            const response = await fetch(
                "/CustomerFavourite/List",
                {
                    method: "GET",
                    credentials: "same-origin",
                    cache: "no-store",
                    headers: {
                        "Accept": "application/json"
                    }
                }
            );

            if (
                response.redirected ||
                response.status === 401 ||
                response.status === 403
            ) {

                loggedIn = false;

                token = null;

                favouriteIds.clear();

                updateCount(0);

                updateButtons();

                return;
            }

            if (!response.ok) {

                throw new Error(
                    "Cannot load favourites."
                );
            }

            const result = await response.json();

            if (!result.success || !result.token) {

                throw new Error(
                    "Invalid favourite response."
                );
            }

            loggedIn = true;

            token = result.token;

            favouriteIds = new Set(
                result.ids.map(Number)
            );

            updateCount(result.count);

            updateButtons();

        } catch (error) {

            console.error(error);

            showToast(
                "Could not load favourites. Please refresh.",
                true
            );

        } finally {

            ready = true;
        }
    }

    async function changeFavourite(button) {

        if (saving) {
            return;
        }

        if (!ready) {

            showToast("Loading favourites...");

            return;
        }

        if (!loggedIn || !token) {

            requestLogin();

            return;
        }

        const menuId = Number(
            button.dataset.yfMenu
        );

        if (
            !Number.isInteger(menuId) ||
            menuId <= 0
        ) {

            showToast("Invalid menu item.", true);

            return;
        }

        const selected = favouriteIds.has(menuId);

        const action = selected
            ? "Remove"
            : "Add";

        saving = true;

        updateButtons();

        try {

            const form = new URLSearchParams();

            form.append(
                "menuId",
                String(menuId)
            );

            form.append(
                "__RequestVerificationToken",
                token
            );

            const response = await fetch(
                `/CustomerFavourite/${action}`,
                {
                    method: "POST",

                    credentials: "same-origin",

                    headers: {
                        "Accept": "application/json",
                        "Content-Type":
                            "application/x-www-form-urlencoded"
                    },

                    body: form.toString()
                }
            );

            if (
                response.redirected ||
                response.status === 401 ||
                response.status === 403
            ) {

                loggedIn = false;

                token = null;

                requestLogin();

                return;
            }

            if (!response.ok) {

                throw new Error(
                    "Unable to save favourite."
                );
            }

            const result = await response.json();

            if (!result.success) {

                throw new Error(
                    result.message ||
                    "Unable to update favourite."
                );
            }

            if (result.isFavourite) {

                favouriteIds.add(menuId);

            } else {

                favouriteIds.delete(menuId);

                const card =
                    document.querySelector(
                        `[data-yf-card="${menuId}"]`
                    );

                if (card) {

                    card.remove();
                }
            }

            updateCount(result.count);

            showToast(result.message);

        } catch (error) {

            console.error(error);

            showToast(
                "Could not update favourites. Please refresh and try again.",
                true
            );

        } finally {

            saving = false;

            updateButtons();
        }
    }

    document.addEventListener(
        "click",
        event => {

            const button = event.target.closest(
                "[data-yf-menu]"
            );

            if (!button) {
                return;
            }

            event.preventDefault();

            event.stopPropagation();

            changeFavourite(button);

        },
        true
    );

    function start() {

        loadFavourites();

        window.addEventListener(
            "pageshow",
            event => {

                if (event.persisted) {

                    loadFavourites();
                }
            }
        );
    }

    if (document.readyState === "loading") {

        document.addEventListener(
            "DOMContentLoaded",
            start
        );

    } else {

        start();
    }

})();