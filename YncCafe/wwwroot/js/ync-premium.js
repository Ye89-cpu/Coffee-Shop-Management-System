(function () {

    "use strict";

    function initializePremiumWebsite() {

        const website = document.querySelector(".yp");

        if (!website) return;

        // =====================================
        // SCROLL REVEAL ANIMATION
        // =====================================

        const sections =
            website.querySelectorAll(".yp-reveal");

        const reducedMotion =
            window.matchMedia(
                "(prefers-reduced-motion: reduce)"
            ).matches;

        if ("IntersectionObserver" in window &&
            !reducedMotion) {

            const observer =
                new IntersectionObserver(entries => {

                    entries.forEach(entry => {

                        if (entry.isIntersecting) {

                            entry.target.classList.add(
                                "yp-visible"
                            );

                            observer.unobserve(entry.target);
                        }
                    });

                }, {
                    threshold: 0.01,
                    rootMargin: "0px 0px 40px 0px"
                });

            website.classList.add("yp-motion");

            sections.forEach(section => {

                observer.observe(section);

            });
        }

        // =====================================
        // JOIN COFFEE CLUB
        // =====================================

        const joinClub =
            document.getElementById("ypJoinClub");

        if (joinClub) {

            joinClub.addEventListener("click", () => {

                const registerButton =
                    document.getElementById(
                        "caOpenRegister"
                    );

                if (registerButton) {

                    registerButton.click();

                } else {

                    window.location.href =
                        "/CustomerAccount/MyAccount";
                }
            });
        }

        // =====================================
        // SMOOTH SCROLL
        // =====================================

        website.querySelectorAll('a[href^="#"]')
            .forEach(link => {

                link.addEventListener("click", event => {

                    const href = link.getAttribute("href");

                    if (!href || href === "#") return;

                    const target =
                        document.getElementById(
                            href.substring(1)
                        );

                    if (!target) return;

                    event.preventDefault();

                    const position =
                        target.getBoundingClientRect().top
                        + window.scrollY
                        - 85;

                    window.scrollTo({
                        top: position,
                        behavior: reducedMotion
                            ? "auto"
                            : "smooth"
                    });
                });
            });
    }

    if (document.readyState === "loading") {

        document.addEventListener(
            "DOMContentLoaded",
            initializePremiumWebsite
        );

    } else {

        initializePremiumWebsite();
    }

})();