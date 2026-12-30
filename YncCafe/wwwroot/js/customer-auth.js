document.addEventListener("DOMContentLoaded", function () {

    const get = id => document.getElementById(id);

    const dialog = get("customerAuthDialog");

    if (!dialog) return;

    const loginPanel = get("caLoginPanel");
    const registerPanel = get("caRegisterPanel");

    const loginTab = get("caLoginTab");
    const registerTab = get("caRegisterTab");

    const loginForm = get("caLoginForm");
    const registerForm = get("caRegisterForm");

    const message = get("caMessage");

    const password = get("caRegisterPassword");
    const confirmPassword = get("caConfirmPassword");

    // =====================================
    // 1. SHOW MESSAGE
    // =====================================

    function showMessage(text, type = "error") {

        message.hidden = false;

        message.className =
            "ca-message " + type;

        message.textContent = text;

        dialog.scrollTop = 0;
    }

    function clearMessage() {

        message.hidden = true;
        message.textContent = "";
    }

    // =====================================
    // 2. OPEN LOGIN
    // =====================================

    function openLogin() {

        clearMessage();

        loginPanel.hidden = false;
        registerPanel.hidden = true;

        loginTab.classList.add("active");

        registerTab.classList.remove("active");

        dialog.setAttribute(
            "aria-label",
            "Customer Login"
        );

        if (!dialog.open) {
            dialog.showModal();
        }

        dialog.scrollTop = 0;

        get("caLoginEmail").focus();
    }

    // =====================================
    // 3. OPEN REGISTER
    // =====================================

    function openRegister() {

        clearMessage();

        loginPanel.hidden = true;
        registerPanel.hidden = false;

        registerTab.classList.add("active");

        loginTab.classList.remove("active");

        dialog.setAttribute(
            "aria-label",
            "Customer Registration"
        );

        if (!dialog.open) {
            dialog.showModal();
        }

        dialog.scrollTop = 0;

        get("caFullName").focus();
    }

    // =====================================
    // 4. BUTTON EVENTS
    // =====================================

    get("caOpenLogin")?.addEventListener(
        "click",
        openLogin
    );

    get("caOpenRegister")?.addEventListener(
        "click",
        openRegister
    );

    loginTab.addEventListener(
        "click",
        openLogin
    );

    registerTab.addEventListener(
        "click",
        openRegister
    );

    get("caGoRegister").addEventListener(
        "click",
        openRegister
    );

    get("caGoLogin").addEventListener(
        "click",
        openLogin
    );

    get("caClose").addEventListener(
        "click",
        function () {
            dialog.close();
        }
    );

    // Close when clicking outside

    dialog.addEventListener("click", function (event) {

        if (event.target === dialog) {
            dialog.close();
        }
    });

    // =====================================
    // 5. SHOW / HIDE PASSWORD
    // =====================================

    document.querySelectorAll(".ca-eye")
        .forEach(function (button) {

            button.addEventListener(
                "click",
                function () {

                    const input =
                        get(button.dataset.password);

                    const icon =
                        button.querySelector("i");

                    if (input.type === "password") {

                        input.type = "text";

                        icon.className =
                            "fa-regular fa-eye-slash";

                        button.setAttribute(
                            "aria-label",
                            "Hide password"
                        );

                    } else {

                        input.type = "password";

                        icon.className =
                            "fa-regular fa-eye";

                        button.setAttribute(
                            "aria-label",
                            "Show password"
                        );
                    }
                }
            );
        });

    // =====================================
    // 6. PROFILE PHOTO PREVIEW
    // =====================================

    const photoInput = get("caPhoto");

    const preview = get("caPhotoPreview");

    const defaultAvatar = get("caDefaultAvatar");

    let previewUrl = null;

    photoInput.addEventListener("change", function () {

        clearMessage();

        if (previewUrl) {
            URL.revokeObjectURL(previewUrl);
            previewUrl = null;
        }

        preview.hidden = true;
        defaultAvatar.hidden = false;

        const file = this.files[0];

        if (!file) return;

        const allowedTypes = [
            "image/jpeg",
            "image/png"
        ];

        if (!allowedTypes.includes(file.type)) {

            showMessage(
                "Only JPG and PNG images are allowed."
            );

            this.value = "";

            return;
        }

        if (file.size > 5 * 1024 * 1024) {

            showMessage(
                "Profile photo must be under 5 MB."
            );

            this.value = "";

            return;
        }

        previewUrl = URL.createObjectURL(file);

        preview.src = previewUrl;

        preview.hidden = false;

        defaultAvatar.hidden = true;
    });

    // =====================================
    // 7. PASSWORD VALIDATION
    // =====================================

    function updateRule(id, condition, text) {

        const element = get(id);

        element.classList.toggle(
            "valid",
            condition
        );

        element.textContent =
            (condition ? "✓ " : "○ ") + text;
    }

    function validatePassword() {

        const value = password.value;

        const lengthValid = value.length >= 8;

        const letterValid =
            /[A-Za-z]/.test(value);

        const numberValid =
            /[0-9]/.test(value);

        const specialValid =
            /[^A-Za-z0-9\s]/.test(value);

        const spaceValid =
            value.length > 0 && !/\s/.test(value);

        updateRule(
            "caRuleLength",
            lengthValid,
            "At least 8 characters"
        );

        updateRule(
            "caRuleLetter",
            letterValid,
            "One English letter"
        );

        updateRule(
            "caRuleNumber",
            numberValid,
            "One number"
        );

        updateRule(
            "caRuleSpecial",
            specialValid,
            "One special character"
        );

        updateRule(
            "caRuleSpace",
            spaceValid,
            "No spaces"
        );

        return lengthValid &&
            letterValid &&
            numberValid &&
            specialValid &&
            spaceValid;
    }

    // =====================================
    // 8. CONFIRM PASSWORD
    // =====================================

    function checkPasswordMatch() {

        const result = get("caPasswordMatch");

        if (!confirmPassword.value) {

            result.textContent = "";

            return false;
        }

        if (password.value === confirmPassword.value) {

            result.textContent =
                "✓ Passwords match";

            result.style.color = "#237348";

            return true;
        }

        result.textContent =
            "Passwords do not match.";

        result.style.color = "#b42318";

        return false;
    }

    password.addEventListener("input", function () {

        validatePassword();

        checkPasswordMatch();
    });

    confirmPassword.addEventListener(
        "input",
        checkPasswordMatch
    );

    // =====================================
    // 9. AJAX FORM SUBMISSION
    // =====================================

    async function submitForm(form) {

        clearMessage();

        const button =
            form.querySelector('button[type="submit"]');

        const originalContent = button.innerHTML;

        button.disabled = true;

        button.innerHTML =
            '<i class="fa-solid fa-spinner fa-spin"></i> Please wait...';

        let success = false;

        try {

            const data = new FormData(form);

            const response = await fetch(
                form.action,
                {
                    method: "POST",
                    body: data,
                    credentials: "same-origin",
                    headers: {
                        "X-Requested-With": "XMLHttpRequest"
                    }
                }
            );

            if (response.status === 429) {

                showMessage(
                    "Too many attempts. Please wait one minute."
                );

                return;
            }

            if (response.status === 413) {

                showMessage(
                    "The uploaded image is too large."
                );

                return;
            }

            if (!response.ok) {

                showMessage(
                    "Request failed. Please refresh and try again."
                );

                return;
            }

            const result = await response.json();

            if (result.success) {

                success = true;

                showMessage(
                    result.message,
                    "success"
                );

                // A table menu refreshes only the account panel so the cart stays intact.
                if (!document.dispatchEvent(new Event("ync:customer-signed-in", { cancelable: true }))) return;

                setTimeout(function () {

                    window.location.reload();

                }, 1000);

            } else {

                showMessage(
                    result.message ||
                    "Please check your information."
                );
            }

        } catch (error) {

            console.error(error);

            showMessage(
                "Connection failed. Please try again."
            );

        } finally {

            if (!success) {

                button.disabled = false;

                button.innerHTML = originalContent;
            }
        }
    }

    // =====================================
    // 10. LOGIN SUBMIT
    // =====================================

    loginForm.addEventListener(
        "submit",
        async function (event) {

            event.preventDefault();

            await submitForm(loginForm);
        }
    );

    // =====================================
    // 11. REGISTER SUBMIT
    // =====================================

    registerForm.addEventListener(
        "submit",
        async function (event) {

            event.preventDefault();

            const email =
                get("caRegisterEmail")
                    .value.trim().toLowerCase();

            if (!/^[a-z0-9]+(?:\.[a-z0-9]+)*@gmail\.com$/.test(email)) {

                showMessage(
                    "Please enter a valid Gmail address."
                );

                return;
            }

            if (!validatePassword()) {

                showMessage(
                    "Please meet all password requirements."
                );

                return;
            }

            if (!checkPasswordMatch()) {

                showMessage(
                    "Passwords do not match."
                );

                return;
            }

            await submitForm(registerForm);
        }
    );

    // =====================================
    // 12. LOAD CURRENT CUSTOMER
    // =====================================

    async function loadCurrentCustomer() {

        const accountArea =
            get("caAccountArea");

        if (!accountArea) return;

        try {

            const response = await fetch(
                accountArea.dataset.customerUrl,
                {
                    credentials: "same-origin",
                    cache: "no-store"
                }
            );

            if (!response.ok) return;

            const customer = await response.json();

            if (!customer.isLoggedIn) {

                get("caGuestArea").hidden = false;

                get("caCustomerArea").hidden = true;

                return;
            }

            get("caGuestArea").hidden = true;

            get("caCustomerArea").hidden = false;

            get("caCustomerName").textContent =
                customer.fullName;

            const avatar =
                get("caMiniAvatar");

            avatar.replaceChildren();

            function showInitial() {

                avatar.textContent =
                    Array.from(customer.fullName.trim())[0]
                        ?.toUpperCase() || "C";
            }

            if (customer.hasPhoto) {

                const img =
                    document.createElement("img");

                img.src =
                    accountArea.dataset.photoUrl;

                img.alt = "Customer profile";

                img.onerror = showInitial;

                avatar.appendChild(img);

            } else {

                showInitial();
            }

        } catch (error) {

            console.error(
                "Customer information unavailable.",
                error
            );
        }
    }

    loadCurrentCustomer();

});