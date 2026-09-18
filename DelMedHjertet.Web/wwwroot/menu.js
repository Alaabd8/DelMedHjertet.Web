// Native modal dialog provides focus trapping, Escape and focus restoration.
document.addEventListener("click", event => {
    const target = event.target;
    if (!(target instanceof Element)) return;
    const dialog = document.getElementById("site-menu");
    if (!(dialog instanceof HTMLDialogElement)) return;
    const opener = document.querySelector("[data-menu-open]");
    if (target.closest("[data-menu-open]")) {
        if (!dialog.open) dialog.showModal();
        opener?.setAttribute("aria-expanded", "true");
    }
    if (target.closest("[data-menu-close]") || target.closest("#site-menu a")) dialog.close();
    if (target === dialog) {
        const bounds = dialog.getBoundingClientRect();
        if (event.clientX < bounds.left || event.clientX > bounds.right ||
            event.clientY < bounds.top || event.clientY > bounds.bottom) dialog.close();
    }
});
document.addEventListener("close", event => {
    if (event.target instanceof HTMLDialogElement && event.target.id === "site-menu")
        document.querySelector("[data-menu-open]")?.setAttribute("aria-expanded", "false");
}, true);
