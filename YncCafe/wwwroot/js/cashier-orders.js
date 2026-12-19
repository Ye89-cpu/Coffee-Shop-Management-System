
(function () {
    "use strict";

    let submitting = false;

    document.addEventListener("submit", function () {

        submitting = true;

    });

    window.setInterval(function () {

        if (!submitting &&
            document.visibilityState === "visible") {

            window.location.reload();
        }

    }, 15000);

})();
