
(function () {
    "use strict";

    const form =
        document.getElementById("paymentForm");

    const method =
        document.getElementById("paymentMethod");

    const cash =
        document.getElementById("cashReceived");

    const cashSection =
        document.getElementById("cashSection");

    const mobileSection =
        document.getElementById("mobileSection");

    const change =
        document.getElementById("changeAmount");

    const error =
        document.getElementById("paymentError");

    const submit =
        document.getElementById("completePayment");

    if (!(form instanceof HTMLFormElement) ||
        !(method instanceof HTMLSelectElement) ||
        !(cash instanceof HTMLInputElement) ||
        !(cashSection instanceof HTMLElement) ||
        !(mobileSection instanceof HTMLElement) ||
        !(change instanceof HTMLElement) ||
        !(error instanceof HTMLElement) ||
        !(submit instanceof HTMLButtonElement)) {

        return;
    }

    function updatePayment() {

        if (!(form instanceof HTMLFormElement) ||
            !(method instanceof HTMLSelectElement) ||
            !(cash instanceof HTMLInputElement) ||
            !(cashSection instanceof HTMLElement) ||
            !(mobileSection instanceof HTMLElement) ||
            !(change instanceof HTMLElement) ||
            !(error instanceof HTMLElement) ||
            !(submit instanceof HTMLButtonElement)) {

            return;
        }

        const total = Number(form.dataset.total);

        const isCash = method.value === "Cash";

        cashSection.classList.toggle(
            "d-none", !isCash);

        mobileSection.classList.toggle(
            "d-none", isCash);

        cash.disabled = !isCash;

        error.textContent = "";

        submit.disabled = false;

        if (isCash) {

            const received = Number(cash.value);

            const difference = received - total;

            change.textContent =
                Math.max(0, difference).toLocaleString(
                    "en-US",
                    {
                        minimumFractionDigits: 2,
                        maximumFractionDigits: 2
                    }
                ) + " MMK";

            if (cash.value.trim() === "" ||
                !Number.isFinite(received) ||
                received < total) {

                error.textContent =
                    "Enter sufficient cash received.";

                submit.disabled = true;
            }
        }
    }

    method.addEventListener(
        "change", updatePayment);

    cash.addEventListener(
        "input", updatePayment);

    form.addEventListener("submit", function (event) {

        if (!(submit instanceof HTMLButtonElement)) {
            return;
        }

        if (submit.disabled) {

            event.preventDefault();

            return;
        }

        submit.disabled = true;

        submit.textContent = "Saving Payment...";
    });

    updatePayment();

})();
