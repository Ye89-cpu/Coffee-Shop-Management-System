(() => {
    const toggle = document.getElementById("ycToggle");
    const nav = document.getElementById("ycLinks");
    function display(open) {
        toggle.setAttribute("aria-expanded",String(open));
        nav.classList.toggle("yc-open",open);
    }
    toggle.addEventListener("click",()=>display(!nav.classList.contains("yc-open")));
    document.addEventListener("click",e=>{if(!toggle.contains(e.target)) display(false)});
    document.addEventListener("keydown",e=>{
        if(e.key==="Escape" && nav.classList.contains("yc-open")) {display(false);toggle.focus()}
    });
    const area = document.getElementById("caCustomerArea");
    if (!area) return;
    function sync() {
        document.getElementById("ycVisitor").hidden = !area.hidden;
        document.getElementById("ycMember").hidden = area.hidden;
    }
    new MutationObserver(sync).observe(area,{attributes:true,attributeFilter:["hidden"]});
    sync();
    document.querySelectorAll("[data-open-auth]").forEach(b=>b.addEventListener("click",()=>document.getElementById(b.dataset.openAuth).click()));
})();
