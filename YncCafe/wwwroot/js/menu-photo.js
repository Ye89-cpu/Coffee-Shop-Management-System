(() => {
    const field = document.getElementById("Photo");
    const preview = document.getElementById("photoPreview");
    const remove = document.getElementById("RemovePhoto");
    const cancel = document.getElementById("clearPhoto");
    const original = preview.getAttribute("src");
    let blob;
    function update() {
        if (blob) URL.revokeObjectURL(blob);
        const file = field.files[0];
        const invalid = file && (file.size > 5242880 || !["image/jpeg","image/png"].includes(file.type));
        field.setCustomValidity(invalid ? "Select a JPEG or PNG up to 5 MiB." : "");
        cancel.hidden = !file;
        blob = file && !invalid ? URL.createObjectURL(file) : null;
        const src = blob || original;
        preview.hidden = !src || Boolean(remove?.checked);
        if (src) preview.src = src;
        else preview.removeAttribute("src");
        if (invalid) field.reportValidity();
    }
    field.addEventListener("change", () => {
        if (remove && field.files.length) remove.checked = false;
        update();
    });
    remove?.addEventListener("change", () => {
        if (remove.checked) field.value = "";
        update();
    });
    cancel.addEventListener("click", () => { field.value = ""; update(); });
    update();
})();
