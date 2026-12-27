(function () {
    "use strict";

    const tracker = document.getElementById("orderTracker");
    if (!(tracker instanceof HTMLElement)) return;

    const statusUrl = tracker.dataset.statusUrl;
    if (!statusUrl) return;

    const isReward = tracker.dataset.isReward === "true";

    const statusCard = document.getElementById("orderStatusCard");
    const statusTitle = document.getElementById("orderStatusTitle");
    const statusChip = document.getElementById("orderStatusChip");
    const statusMessage = document.getElementById("orderStatusMessage");
    const liveText = document.getElementById("liveText");

    const stepPlaced = document.getElementById("stepPlaced");
    const stepAccepted = document.getElementById("stepAccepted");
    const stepCompleted = document.getElementById("stepCompleted");
    const linePlaced = document.getElementById("linePlaced");
    const lineAccepted = document.getElementById("lineAccepted");

    if (!statusCard || !statusTitle || !statusChip || !statusMessage ||
        !stepPlaced || !stepAccepted || !stepCompleted ||
        !linePlaced || !lineAccepted) {
        return;
    }

    let stopped = false;
    let timer = 0;
    let requestInProgress = false;

    function setStep(element, state, marker) {
        element.classList.remove("is-done", "is-active", "is-cancelled");
        if (state) element.classList.add(state);

        const markerElement = element.querySelector(".step-marker");
        if (markerElement && marker) markerElement.textContent = marker;
        if (markerElement && state === "is-done") markerElement.textContent = "✓";
    }

    function renderStatus(status) {
        const normalized = String(status || "").trim();
        const isPending = normalized === "Pending";
        const isConfirmed = normalized === "Confirmed";
        const isCompleted = normalized === "Completed";
        const isCancelled = normalized === "Cancelled";

        statusCard.classList.remove("is-pending", "is-confirmed", "is-completed", "is-cancelled");
        statusCard.classList.add(
            isPending ? "is-pending"
                : isConfirmed ? "is-confirmed"
                    : isCompleted ? "is-completed"
                        : isCancelled ? "is-cancelled"
                            : "is-pending"
        );

        statusChip.textContent = normalized || "Unknown";
        statusTitle.textContent = isPending
            ? "Waiting for confirmation"
            : isConfirmed
                ? "Your order is confirmed"
                : isCompleted
                    ? "Order completed"
                    : isCancelled
                        ? "Order cancelled"
                        : "Order status updated";

        statusMessage.textContent = isPending
            ? "Your order has been received and is waiting for cashier confirmation. We’ll update this page when its status changes."
            : isConfirmed
                ? "The cashier has accepted your order. Please complete payment at the counter."
                : isCompleted
                    ? "Your payment has been recorded and your order is complete. Thank you!"
                    : isCancelled
                        ? "This order was cancelled or its ingredient reservation expired. Please contact a staff member if you need help."
                        : "Your order status has changed. Please ask a staff member if you need assistance.";

        if (isReward) {
            if (isCompleted) {
                statusTitle.textContent =
                    "Reward redeemed successfully";

                statusMessage.textContent =
                    "🎁 Enjoy your free treat! No payment is required.";
            } else if (isCancelled) {
                statusTitle.textContent =
                    "Reward order cancelled";

                statusMessage.textContent =
                    "Please check your Coffee Club stamp balance.";
            } else if (isConfirmed) {
                statusTitle.textContent =
                    "Reward confirmed";

                statusMessage.textContent =
                    "Your reward has been accepted. No payment is required.";
            } else if (isPending) {
                statusTitle.textContent =
                    "Waiting for reward confirmation";

                statusMessage.textContent =
                    "Your free item is waiting for cashier confirmation.";
            }
        }

        setStep(stepPlaced, "is-done", "✓");
        setStep(
            stepAccepted,
            isConfirmed || isCompleted ? "is-done" : isCancelled ? "is-cancelled" : "is-active",
            "2"
        );
        setStep(
            stepCompleted,
            isCompleted ? "is-done" : isConfirmed ? "is-active" : "",
            "3"
        );

        linePlaced.classList.add("is-done");
        lineAccepted.classList.toggle("is-done", isCompleted);

        tracker.dataset.currentStatus = normalized;

        const reservationNote = document.getElementById("reservationNote");
        if (reservationNote) reservationNote.hidden = !isPending;

        if (isCompleted || isCancelled) {
            stopped = true;
            if (liveText) liveText.textContent = "Order updates complete";
            window.clearInterval(timer);
        }
    }

    async function refreshStatus() {
        if (stopped || requestInProgress || document.visibilityState !== "visible") return;

        requestInProgress = true;
        try {
            const response = await fetch(statusUrl, {
                method: "GET",
                cache: "no-store",
                credentials: "same-origin",
                headers: { "Accept": "application/json" }
            });

            if (!response.ok) throw new Error("Status request failed.");

            const data = await response.json();
            if (data && data.status) renderStatus(data.status);

            if (liveText && !stopped) {
                liveText.textContent = "Last checked just now";
            }
        } catch {
            if (liveText) liveText.textContent = "Trying to reconnect...";
        } finally {
            requestInProgress = false;
        }
    }

    renderStatus(tracker.dataset.currentStatus || "Pending");
    if (!stopped) {
        void refreshStatus();
        timer = window.setInterval(refreshStatus, 5000);
    }

    document.addEventListener("visibilitychange", function () {
        if (document.visibilityState === "visible") void refreshStatus();
    });
})();