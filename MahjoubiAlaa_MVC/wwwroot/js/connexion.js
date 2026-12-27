(() => {
    const aide = document.querySelector(".hz-aide-session");
    if (!aide) return;
    const bouton = aide.querySelector("button");
    const bulle = aide.querySelector('[role="tooltip"]');
    let epinglee = false;

    // Sans JavaScript, le conseil reste directement lisible.
    bulle.hidden = true;
    bouton.hidden = false;

    function fermer() {
        epinglee = false;
        bulle.hidden = true;
    }

    aide.addEventListener("pointerenter", event => {
        if (event.pointerType === "mouse") bulle.hidden = false;
    });
    aide.addEventListener("pointerleave", () => {
        if (!epinglee && !bouton.matches(":focus-visible")) fermer();
    });
    bouton.addEventListener("focus", () => { bulle.hidden = false; });
    bouton.addEventListener("blur", fermer);
    bouton.addEventListener("click", () => {
        epinglee = !epinglee;
        bulle.hidden = !epinglee;
    });
    document.addEventListener("pointerdown", event => {
        if (!aide.contains(event.target)) fermer();
    });
    document.addEventListener("keydown", event => {
        if (event.key === "Escape") fermer();
    });
})();
