(() => {
    for (const fenetre of document.querySelectorAll(".pf-modal")) {
        // Sortir du conteneur animé avant que Bootstrap ajoute son arrière-plan.
        document.body.append(fenetre);
        fenetre.addEventListener("hidden.bs.modal", () => {
            for (const champ of fenetre.querySelectorAll('input[type="password"]')) champ.value = "";
        });
        if (fenetre.dataset.ouvrir === "oui") bootstrap.Modal.getOrCreateInstance(fenetre).show();
    }
})();
