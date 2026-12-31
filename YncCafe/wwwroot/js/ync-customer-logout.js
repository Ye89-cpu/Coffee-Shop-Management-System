// Prepare the request using the same customer identity as the POST action.
// A normal GET confirmation remains available if JavaScript or fetch fails.
(() => {
    "use strict";
    document.addEventListener("submit", async (event) => {
        const form = event.target;
        if (!(form instanceof HTMLFormElement) || !form.matches("[data-customer-logout]")) return;
        event.preventDefault();
        if (form.dataset.logoutPending === "true") return;
        form.dataset.logoutPending = "true";
        const button = form.querySelector('button[type="submit"]');
        if (button) button.disabled = true;
        try {
            const endpoint = new URL(form.action, window.location.href);
            if (endpoint.origin !== window.location.origin) throw new Error("Invalid logout URL");
            endpoint.searchParams.set("prepare", "true");
            const response = await fetch(endpoint.href, {
                method: "GET",
                credentials: "same-origin",
                cache: "no-store",
                headers: { Accept: "application/json" }
            });
            if (!response.ok || response.redirected) throw new Error("Logout preparation unavailable");
            const token = await response.json();
            if (!token || typeof token.fieldName !== "string" || !token.fieldName ||
                typeof token.requestToken !== "string" || !token.requestToken) {
                throw new Error("Invalid logout token");
            }
            // The GET form deliberately has no stale token. Native submission
            // skips this handler and the browser follows the server redirect.
            const input = document.createElement("input");
            input.type = "hidden";
            input.name = token.fieldName;
            input.value = token.requestToken;
            form.appendChild(input);
            form.method = "post";
            HTMLFormElement.prototype.submit.call(form);
        } catch {
            // GET only displays confirmation (or redirects an expired session home).
            window.location.assign(form.action);
        }
    });
})();
