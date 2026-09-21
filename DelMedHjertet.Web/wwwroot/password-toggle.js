// Show/hide password. One click handler covers every [data-password-toggle] button.
document.addEventListener("click", event => {
    const target = event.target;
    if (!(target instanceof Element)) return;
    const button = target.closest("[data-password-toggle]");
    if (!button) return;
    const input = button.closest(".form-floating")?.querySelector("input");
    if (!input) return;
    const show = input.type === "password";
    input.type = show ? "text" : "password";
    button.textContent = show ? "Skjul" : "Vis";
    button.setAttribute("aria-pressed", String(show));
    button.setAttribute("aria-label", show ? "Skjul adgangskode" : "Vis adgangskode");
});
