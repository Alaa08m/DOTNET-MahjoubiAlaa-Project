(() => {
    "use strict";
    const espace = document.querySelector(".sc-module");
    if (!espace) return;

    // Le formulaire ne contient aucun numéro de page : tout nouveau filtre repart à la première.
    for (const filtre of espace.querySelectorAll("[data-filtre-horizon]")) {
        filtre.addEventListener("change", () => filtre.form.requestSubmit());
    }

    // Les statuts de facture doivent filtrer toutes les pages côté serveur.
    for (const statut of espace.querySelectorAll('input[type="radio"][name="statut"]')) {
        statut.addEventListener("change", () => statut.form.requestSubmit());
    }
})();
