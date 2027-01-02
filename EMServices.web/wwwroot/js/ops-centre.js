(() => {
    const root = document.querySelector(".ops-grid[data-alert-handler]");
    if (!root) return;

    const alertList = document.getElementById("ops-alert-list");
    const officerList = document.getElementById("ops-officer-list");
    const olderButton = document.getElementById("ops-older");
    const countdown = document.getElementById("ops-countdown");
    const announcement = document.getElementById("ops-alert-announcement");
    const dialog = document.getElementById("convert-dialog");
    const form = document.getElementById("convert-form");
    const toast = document.getElementById("ops-toast");
    const toastMessage = document.getElementById("ops-toast-message");
    const toastUndo = document.getElementById("ops-toast-undo");
    const token = form.querySelector('input[name="__RequestVerificationToken"]').value;
    const supervisor = root.dataset.supervisor === "true";
    let secondsUntilRefresh = 30;
    let refreshInProgress = false;
    let toastTimeout;
    let dismissedAlertId = null;
    let lastConvertButton = null;

    const appendQuery = (url, key, value) => `${url}${url.includes("?") ? "&" : "?"}${key}=${encodeURIComponent(value)}`;
    const handlerUrl = (url, id) => appendQuery(url, "id", id);

    async function readError(response) {
        try {
            const payload = await response.json();
            return payload.message || "The request could not be completed.";
        } catch {
            return "The request could not be completed.";
        }
    }

    async function fetchPartial(url) {
        const response = await fetch(url, { headers: { "X-Requested-With": "XMLHttpRequest" } });
        if (!response.ok) throw new Error(await readError(response));
        return { html: await response.text(), response };
    }

    function showError(id, visible) {
        const element = document.getElementById(id);
        if (element) element.hidden = !visible;
    }

    function currentIds() {
        return new Set([...alertList.querySelectorAll("[data-alert-id]")].map(card => card.dataset.alertId));
    }

    function alertOrder(left, right) {
        const leftStatus = left.dataset.alertStatus === "Converted" ? 1 : 0;
        const rightStatus = right.dataset.alertStatus === "Converted" ? 1 : 0;
        const statusRank = leftStatus - rightStatus;
        if (statusRank) return statusRank;
        const safety = Number(right.dataset.safety === "true") - Number(left.dataset.safety === "true");
        if (safety) return safety;
        const priorityRank = { Critical: 0, High: 1, Medium: 2, Low: 3 };
        const priority = (priorityRank[left.dataset.priority] ?? 4) - (priorityRank[right.dataset.priority] ?? 4);
        if (priority) return priority;
        return new Date(right.dataset.raisedAt) - new Date(left.dataset.raisedAt);
    }

    async function refreshAlerts(announceNew = true) {
        const previousIds = currentIds();
        const { html, response } = await fetchPartial(`${root.dataset.alertHandler}?skip=0`);
        const fragment = document.createElement("div");
        fragment.innerHTML = html;
        const receivedIds = [...fragment.querySelectorAll("[data-alert-id]")].map(card => card.dataset.alertId);
        const added = receivedIds.filter(id => !previousIds.has(id));
        const cards = [...fragment.querySelectorAll("[data-alert-id]")];
        const returnedIds = new Set(receivedIds);
        const convertedCutoff = Date.now() - 24 * 60 * 60 * 1000;
        const convertedCards = [...alertList.querySelectorAll('[data-alert-status="Converted"]')]
            .filter(card =>
                !returnedIds.has(card.dataset.alertId) &&
                new Date(card.dataset.raisedAt).getTime() >= convertedCutoff);
        const emptyState = fragment.querySelector(".ops-empty");
        cards.push(...convertedCards);
        cards.sort(alertOrder);
        alertList.replaceChildren(...(cards.length ? cards : emptyState ? [emptyState] : []));
        olderButton.hidden = response.headers.get("X-Has-More") !== "true";
        olderButton.dataset.nextSkip = response.headers.get("X-Next-Skip") || String(receivedIds.length);
        showError("ops-alert-error", false);
        if (announceNew && added.length) {
            const titles = [...alertList.querySelectorAll("[data-alert-id]")]
                .filter(card => added.includes(card.dataset.alertId))
                .map(card => card.querySelector("h3")?.textContent.trim())
                .filter(Boolean);
            announcement.textContent = `${added.length} new alert${added.length === 1 ? "" : "s"}: ${titles.join(", ")}.`;
        }
    }

    async function refreshBoard() {
        const { html } = await fetchPartial(root.dataset.boardHandler);
        const fragment = document.createElement("div");
        fragment.innerHTML = html;
        officerList.replaceChildren(...fragment.childNodes);
        showError("ops-board-error", false);
    }

    async function refreshAll() {
        if (refreshInProgress) return;
        refreshInProgress = true;
        const feedStatus = document.getElementById("ops-feed-status");
        feedStatus.hidden = false;
        feedStatus.textContent = "Refreshing alerts and officer board…";
        try {
            await Promise.all([refreshAlerts(true), refreshBoard()]);
            feedStatus.hidden = true;
            document.getElementById("ops-board-status").hidden = true;
            document.querySelector(".ops-error")?.remove();
        } catch {
            showError("ops-alert-error", true);
            showError("ops-board-error", true);
            feedStatus.hidden = true;
        } finally {
            refreshInProgress = false;
            secondsUntilRefresh = 30;
            setCountdown();
        }
    }

    function setCountdown() {
        const seconds = Math.max(0, secondsUntilRefresh);
        countdown.textContent = `Next in 0:${String(seconds).padStart(2, "0")}`;
    }

    function showToast(message, undoId = null) {
        window.clearTimeout(toastTimeout);
        toastMessage.textContent = message;
        dismissedAlertId = undoId;
        toastUndo.hidden = undoId === null;
        toast.hidden = false;
        if (undoId !== null) toastTimeout = window.setTimeout(() => { toast.hidden = true; }, 8000);
        else toastTimeout = window.setTimeout(() => { toast.hidden = true; }, 5000);
    }

    function clearErrors() {
        form.querySelectorAll("[data-error-for]").forEach(element => { element.textContent = ""; });
        document.getElementById("convert-request-error").hidden = true;
        document.getElementById("convert-request-error").textContent = "";
    }

    function showFieldErrors(errors) {
        clearErrors();
        if (!errors || typeof errors !== "object") return;
        Object.entries(errors).forEach(([field, messages]) => {
            const normalizedField = field.charAt(0).toLowerCase() + field.slice(1);
            const target = form.querySelector(`[data-error-for="${CSS.escape(normalizedField)}"]`);
            if (target) target.textContent = Array.isArray(messages) ? messages.join(" ") : String(messages);
        });
    }

    function updateLeaveWarning() {
        const select = document.getElementById("convert-assignee");
        const warning = document.getElementById("leave-warning");
        if (!select || !warning) return;
        const isOnLeave = select.selectedOptions[0]?.dataset.onLeave === "true";
        warning.hidden = !isOnLeave;
        if (!isOnLeave) document.getElementById("confirm-on-leave").checked = false;
    }

    function openConvertDialog(button) {
        lastConvertButton = button;
        const card = button.closest(".ops-alert-card");
        const title = card.dataset.title;
        document.getElementById("convert-title").value = title;
        document.getElementById("convert-category").value = card.dataset.category;
        document.getElementById("convert-block").value = card.dataset.block;
        const today = new Date();
        document.getElementById("convert-due-date").value = `${today.getFullYear()}-${String(today.getMonth() + 1).padStart(2, "0")}-${String(today.getDate()).padStart(2, "0")}`;
        document.getElementById("convert-effort").value = "1";
        const select = document.getElementById("convert-assignee");
        if (select) {
            const current = [...select.options].find(option => option.value === card.dataset.defaultAssignee);
            if (current) select.value = current.value;
        }
        clearErrors();
        updateLeaveWarning();
        dialog.showModal();
        document.getElementById("convert-due-date").focus();
    }

    function closeDialog() {
        if (dialog.open) dialog.close();
    }

    function validateForm() {
        clearErrors();
        const dueInput = document.getElementById("convert-due-date");
        const effortInput = document.getElementById("convert-effort");
        const today = new Date();
        today.setHours(0, 0, 0, 0);
        const due = new Date(`${dueInput.value}T00:00:00`);
        const effort = Number(effortInput.value);
        let valid = true;
        if (!dueInput.value || due < today) {
            form.querySelector('[data-error-for="dueDate"]').textContent = "Enter today or a future due date.";
            valid = false;
        }
        if (!Number.isFinite(effort) || effort < 0.25 || effort > 8) {
            form.querySelector('[data-error-for="effortHours"]').textContent = "Effort must be between 0.25 and 8 hours.";
            valid = false;
        }
        const select = document.getElementById("convert-assignee");
        if (select?.selectedOptions[0]?.dataset.onLeave === "true" && !document.getElementById("confirm-on-leave").checked) {
            document.getElementById("convert-request-error").textContent = "Confirm the on-leave assignment before converting.";
            document.getElementById("convert-request-error").hidden = false;
            valid = false;
        }
        return valid;
    }

    function showConverted(card, taskId) {
        card.dataset.alertStatus = "Converted";
        const tags = card.querySelector(".ops-tags");
        const convertedTag = document.createElement("span");
        convertedTag.className = "ops-tag ops-tag-converted";
        convertedTag.textContent = "Converted";
        tags.append(convertedTag);
        const actions = card.querySelector(".ops-alert-actions");
        actions.replaceChildren();
        const label = document.createElement("span");
        label.className = "ops-converted-label";
        label.textContent = "Converted";
        const link = document.createElement("a");
        link.className = "ops-button ops-button-outline";
        link.href = `/Tasks/Index?taskId=${encodeURIComponent(taskId)}`;
        link.textContent = "Open task";
        link.setAttribute("aria-label", `Open task ${card.dataset.title}`);
        actions.append(label, link);
        lastConvertButton = link;
    }

    async function submitConvert(event) {
        event.preventDefault();
        if (!validateForm()) return;
        const card = document.getElementById(`ops-alert-${form.dataset.alertId}`);
        const submit = document.getElementById("convert-submit");
        submit.disabled = true;
        try {
            const assignee = document.getElementById("convert-assignee");
            const request = {
                dueDate: document.getElementById("convert-due-date").value,
                effortHours: Number(document.getElementById("convert-effort").value),
                assigneeId: supervisor ? assignee?.value || null : null,
                confirmOnLeave: document.getElementById("confirm-on-leave")?.checked || false
            };
            const response = await fetch(handlerUrl(root.dataset.convertHandler, form.dataset.alertId), {
                method: "POST",
                headers: { "Content-Type": "application/json", "RequestVerificationToken": token },
                body: JSON.stringify(request)
            });
            const payload = await response.json();
            if (!response.ok) {
                showFieldErrors(payload.errors);
                const requestError = document.getElementById("convert-request-error");
                requestError.textContent = payload.message || "Check the highlighted fields and try again.";
                requestError.hidden = !payload.message;
                return;
            }
            if (payload.warning && !payload.isConverted) {
                const requestError = document.getElementById("convert-request-error");
                requestError.textContent = payload.warning;
                requestError.hidden = false;
                return;
            }
            showConverted(card, payload.taskId);
            closeDialog();
            showToast("Alert converted to task.");
        } catch {
            const requestError = document.getElementById("convert-request-error");
            requestError.textContent = "The alert could not be converted. Check your connection and retry.";
            requestError.hidden = false;
        } finally {
            submit.disabled = false;
        }
    }

    async function dismissAlert(id) {
        try {
            const response = await fetch(handlerUrl(root.dataset.dismissHandler, id), {
                method: "POST",
                headers: { "RequestVerificationToken": token }
            });
            if (!response.ok) throw new Error(await readError(response));
            const card = document.getElementById(`ops-alert-${id}`);
            card?.remove();
            await refreshAlerts(false);
            showToast("Alert dismissed", id);
        } catch (error) {
            showToast(error.message || "Could not dismiss this alert.");
        }
    }

    async function undoDismiss() {
        if (dismissedAlertId === null) return;
        const id = dismissedAlertId;
        try {
            const response = await fetch(handlerUrl(root.dataset.undoHandler, id), {
                method: "POST",
                headers: { "RequestVerificationToken": token }
            });
            if (!response.ok) throw new Error(await readError(response));
            toast.hidden = true;
            await refreshAlerts(false);
            showToast("Dismissal undone.");
        } catch (error) {
            showToast(error.message || "Could not undo the dismissal.");
        }
    }

    async function loadOlderAlerts() {
        olderButton.disabled = true;
        try {
            const skip = Number(olderButton.dataset.nextSkip || 5);
            const { html, response } = await fetchPartial(`${root.dataset.alertHandler}&skip=${skip}`);
            const fragment = document.createElement("div");
            fragment.innerHTML = html;
            const cards = [...fragment.children];
            cards.forEach(card => alertList.append(card));
            olderButton.dataset.nextSkip = response.headers.get("X-Next-Skip") || String(skip + cards.filter(card => card.dataset.alertId).length);
            olderButton.hidden = response.headers.get("X-Has-More") !== "true";
            if (cards.some(card => card.dataset.alertId)) {
                announcement.textContent = "Older alerts loaded.";
            }
        } catch {
            showError("ops-alert-error", true);
        } finally {
            olderButton.disabled = false;
        }
    }

    document.addEventListener("click", event => {
        const convertButton = event.target.closest("[data-convert-alert]");
        if (convertButton) {
            form.dataset.alertId = convertButton.dataset.convertAlert;
            openConvertDialog(convertButton);
            return;
        }
        const dismissButton = event.target.closest("[data-dismiss-alert]");
        if (dismissButton) {
            dismissAlert(dismissButton.dataset.dismissAlert);
            return;
        }
        if (event.target.closest("[data-dialog-close]")) closeDialog();
        if (event.target.closest("[data-retry]")) refreshAll();
    });

    dialog.addEventListener("close", () => {
        if (lastConvertButton?.isConnected) lastConvertButton.focus();
    });
    form.addEventListener("submit", submitConvert);
    document.getElementById("convert-assignee")?.addEventListener("change", updateLeaveWarning);
    olderButton.addEventListener("click", loadOlderAlerts);
    toastUndo.addEventListener("click", undoDismiss);
    document.getElementById("ops-toast-close").addEventListener("click", () => { toast.hidden = true; });

    setCountdown();
    window.setInterval(() => {
        secondsUntilRefresh -= 1;
        if (secondsUntilRefresh <= 0) {
            refreshAll();
        } else {
            setCountdown();
        }
    }, 1000);
})();
