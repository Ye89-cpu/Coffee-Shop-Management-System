(() => {
    const panel = document.getElementById("ycConsent");
    if (!panel) return;
    const notice = document.getElementById("ycConsentNotice");
    const sort = document.getElementById("ymSort");
    const preference = "ync_choice_v1";
    const order = "ync_menu_sort";
    const read = name => document.cookie.split(";").map(s => s.trim()).find(s => s.startsWith(name+"="))?.slice(name.length+1);
    function set(name, value, age) {
        document.cookie = name+"="+value+"; Max-Age="+age+"; Path=/; SameSite=Lax"+(location.protocol==="https:"?"; Secure":"");
    }
    let choice = read(preference);
    let opener;
    const message = panel.querySelector("[data-choice-message]");
    function open(button) {
        opener = button;
        panel.hidden = false;
        message.textContent = choice === "all" ? "Your current choice includes menu preferences." :
            choice === "essential" ? "Your current choice is essential cookies only." : "";
        if (button) panel.querySelector("button").focus();
    }
    function remember() {
        if (sort && choice === "all") set(order,encodeURIComponent(sort.value),2592000);
    }
    function choose(value) {
        choice = value;
        set(preference,value,15552000);
        if (value === "essential") set(order,"",0);
        else remember();
        panel.hidden = true;
        if (opener) opener.focus();
        notice.textContent = read(preference) === choice ? "Cookie settings saved." : "Cookies are blocked. Your choice may reset on reload.";
        notice.hidden = false;
        setTimeout(() => notice.hidden = true,3500);
    }
    document.querySelectorAll("[data-yc-settings]").forEach(b => b.addEventListener("click",()=>open(b)));
    panel.querySelectorAll("[data-consent]").forEach(b => b.addEventListener("click",()=>choose(b.dataset.consent)));
    if (choice !== "all" && read(order) !== undefined) set(order,"",0);
    if (!["all","essential"].includes(choice)) open(null);
    if (sort) {
        const stored = read(order);
        if (choice === "all" && [...sort.options].some(o => encodeURIComponent(o.value) === stored)) {
            sort.value = decodeURIComponent(stored);
            sort.dispatchEvent(new Event("change",{bubbles:true}));
        }
        sort.addEventListener("change",remember);
        for (const id of ["ymReset","ymEmptyReset"]) document.getElementById(id)?.addEventListener("click",()=>queueMicrotask(remember));
    }
})();
