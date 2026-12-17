(() => {
    const container = document.getElementById("em-toast-container");
    if (!container) return;

    const allowedTypes = new Set(["success", "warning", "error"]);

    window.showToast = (message, type = "success") => {
        const normalizedType = allowedTypes.has(type) ? type : "success";
        const toast = document.createElement("div");
        toast.className = `em-toast em-toast-${normalizedType}`;
        toast.setAttribute("role", normalizedType === "error" ? "alert" : "status");
        toast.textContent = String(message);
        container.append(toast);

        window.setTimeout(() => {
            toast.remove();
        }, 5000);
    };
})();
