(() => {
    const button = document.querySelector("[data-menu-toggle]");
    const menu = document.getElementById("em-menu");
    const backdrop = document.querySelector("[data-menu-backdrop]");

    if (!button || !menu || !backdrop) return;

    const menuItems = () => [...menu.querySelectorAll("[data-menu-item]")];

    const closeMenu = (returnFocus = false) => {
        button.setAttribute("aria-expanded", "false");
        menu.setAttribute("aria-hidden", "true");
        menu.classList.remove("is-open");
        backdrop.classList.remove("is-visible");
        window.setTimeout(() => {
            if (button.getAttribute("aria-expanded") === "false") menu.hidden = true;
        }, 170);
        if (returnFocus) button.focus();
    };

    const openMenu = () => {
        menu.hidden = false;
        requestAnimationFrame(() => menu.classList.add("is-open"));
        button.setAttribute("aria-expanded", "true");
        menu.setAttribute("aria-hidden", "false");
        backdrop.classList.add("is-visible");
    };

    button.setAttribute("aria-haspopup", "true");
    button.setAttribute("aria-expanded", "false");
    button.addEventListener("click", () => {
        if (button.getAttribute("aria-expanded") === "true") closeMenu();
        else openMenu();
    });

    document.addEventListener("click", event => {
        if (button.getAttribute("aria-expanded") === "true" && !menu.contains(event.target) && !button.contains(event.target)) {
            closeMenu();
        }
    });

    backdrop.addEventListener("click", closeMenu);

    menu.addEventListener("click", event => {
        if (event.target.closest("[data-menu-item]")) closeMenu();
    });

    document.addEventListener("keydown", event => {
        if (button.getAttribute("aria-expanded") !== "true") return;

        if (event.key === "Escape") {
            event.preventDefault();
            closeMenu(true);
            return;
        }

        const items = menuItems();
        const currentIndex = items.indexOf(document.activeElement);
        if (event.key === "ArrowDown" || event.key === "ArrowUp") {
            event.preventDefault();
            const direction = event.key === "ArrowDown" ? 1 : -1;
            const nextIndex = currentIndex < 0
                ? (direction > 0 ? 0 : items.length - 1)
                : (currentIndex + direction + items.length) % items.length;
            items[nextIndex]?.focus();
        } else if (event.key === "Home" && items.length) {
            event.preventDefault();
            items[0].focus();
        } else if (event.key === "End" && items.length) {
            event.preventDefault();
            items[items.length - 1].focus();
        } else if (event.key === "Tab") {
            const first = items[0];
            const last = items[items.length - 1];
            if (event.shiftKey && document.activeElement === first) {
                event.preventDefault();
                button.focus();
            } else if (!event.shiftKey && document.activeElement === last) {
                event.preventDefault();
                closeMenu();
                button.focus();
            }
        }
    });
})();
