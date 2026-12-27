(() => {
    "use strict";
    const page = document.querySelector(".ad-module, .psy-module");
    if (!page) return;

    // Les filtres portant sur plusieurs pages restent gérés par le serveur.
    for (const option of page.querySelectorAll("[data-auto] input[type=radio]")) {
        option.addEventListener("change", () => option.form.requestSubmit());
    }
})();
