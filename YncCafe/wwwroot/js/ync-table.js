(() => {
    "use strict";
    const byId = id => document.getElementById(id);
    const form = byId("customerCart");
    if (!form) return;
    const review = byId("reviewPanel");
    const count = byId("cartCount");
    const note = byId("qrFeedback");
    const retry = byId("qrReconnect");
    const dialog = byId("customerAuthDialog");
    let disconnected = false;
    function update() {
        document.body.classList.toggle("qr-review", !review.hidden);
        document.body.classList.toggle("qr-filled", Number(count.textContent) > 0);
        for (const input of form.querySelectorAll(".quantity-input")) {
            input.closest("[data-menu-card]").classList.toggle("qr-picked", Number(input.value) > 0);
        }
    }
    const observer = new MutationObserver(update);
    observer.observe(review, { attributes:true, attributeFilter:["hidden"] });
    observer.observe(count, { childList:true, subtree:true, characterData:true });
    update();
    // A successful login changes the cookie, never the user's selections.
    // Refresh the signed server fields together, without rebuilding the cart.
    async function reconnect() {
        disconnected = true;
        dialog?.close();
        retry.hidden = true;
        note.hidden = false;
        note.textContent = "Connecting your account…";
        form.inert = true;
        byId("tableAccount").inert = true;
        const abort = new AbortController();
        const timer = setTimeout(()=>abort.abort(),20000);
        try {
            const url = new URL(form.dataset.menuUrl,location.href);
            url.search = "";
            url.searchParams.set("token",form.elements.namedItem("Token").value);
            const response = await fetch(url,{credentials:"same-origin",cache:"no-store",redirect:"error",signal:abort.signal});
            if (!response.ok) throw new Error("Menu unavailable");
            const fresh = new DOMParser().parseFromString(await response.text(),"text/html");
            const member = fresh.getElementById("tableAccount");
            const who = fresh.getElementById("qrIdentity");
            const checkout = fresh.getElementById("customerCart");
            if (member?.dataset.member !== "yes" || who?.dataset.member !== "yes" ||
                checkout.elements.namedItem("Token").value !== form.elements.namedItem("Token").value)
                throw new Error("Customer cookie unavailable");
            const pairs = ["RequestId","checkoutProof","__RequestVerificationToken"].map(key =>
                [form.elements.namedItem(key),checkout.elements.namedItem(key)]);
            if (pairs.some(([old,input]) => !old || !input?.value)) throw new Error("Missing checkout fields");
            for (const [old,input] of pairs) old.value = input.value;
            byId("tableAccount").replaceWith(member);
            byId("qrIdentity").replaceWith(who);
            dialog?.remove();
            disconnected = false;
            form.inert = false;
            note.textContent = "Account connected. Your selections are still here.";
            byId("retryStock").click();
        } catch {
            note.textContent = "Could not verify your account. Check Wi-Fi and allow cookies in this browser, then retry. Your cart is still here.";
            retry.hidden = false;
            note.scrollIntoView({block:"center"});
        } finally {
            clearTimeout(timer);
        }
    }
    retry.addEventListener("click",reconnect);
    document.addEventListener("ync:customer-signed-in",event=>{
        event.preventDefault();
        void reconnect();
    });
    document.addEventListener("submit",event=>{
        if (disconnected && (event.target === form || event.target.id === "rewardRedemptionForm")) {
            event.preventDefault();
            event.stopImmediatePropagation();
        }
    },true);
    document.addEventListener("click",event=>{
        const auth = event.target.closest("[data-qr-auth]");
        if (auth) byId(auth.dataset.qrAuth)?.click();
    });
    form.addEventListener("click",event=>{
        const button = event.target.closest("[data-another]");
        if (button && button.dataset.another !== "remove") {
            const copy = button.closest("[data-menu-card]").nextElementSibling;
            if (copy?.dataset.copy) {
                copy.querySelector("details").open = true;
                copy.querySelector("select").focus();
            }
        }
    });
})();
