(() => {
    "use strict";

    // En revenant via l'historique, revalider la session sans renvoyer un ancien formulaire.
    if (document.body.classList.contains("hz-session")) {
        window.addEventListener("pagehide", event => {
            if (event.persisted) document.documentElement.style.visibility = "hidden";
        });
        window.addEventListener("pageshow", event => {
            if (!event.persisted) return;
            const accueil = document.body.dataset.reprise;
            if (accueil) window.location.replace(accueil);
            else window.location.reload();
        });
    }

    const mouvementReduit = window.matchMedia("(prefers-reduced-motion: reduce)");
    const menu = document.getElementById("navigation");
    const journee = document.getElementById("journee");

    if (menu) {
        const actif = menu.querySelector("[aria-current]");
        const liste = menu.querySelector(".hz-links");
        if (actif && liste) {
            const decalage = actif.getBoundingClientRect().bottom - liste.getBoundingClientRect().bottom;
            if (decalage > 0) liste.scrollTop = decalage + 10;
        }
        menu.addEventListener("click", event => {
            if (event.target.closest("a") && menu.classList.contains("show")) {
                window.bootstrap?.Offcanvas.getInstance(menu)?.hide();
            }
        });
    }

    // Parallaxe légère, uniquement au pointeur et sans boucle d'animation continue.
    for (const paysage of document.querySelectorAll(".hz-hero")) {
        let frame = 0;
        function placer(x, y) {
            cancelAnimationFrame(frame);
            frame = requestAnimationFrame(() => {
                paysage.style.setProperty("--hx", x.toFixed(3));
                paysage.style.setProperty("--hy", y.toFixed(3));
            });
        }
        paysage.addEventListener("pointermove", event => {
            if (mouvementReduit.matches || event.pointerType !== "mouse") return;
            const zone = paysage.getBoundingClientRect();
            placer((event.clientX - zone.left) * 2 / zone.width - 1,
                   (event.clientY - zone.top) * 2 / zone.height - 1);
        });
        paysage.addEventListener("pointerleave", () => placer(0, 0));
    }

    if (!journee) return;

    const filtre = journee.querySelector(".db-filtre");
    if (filtre) {
        const lignes = [...journee.querySelectorAll(".db-rdv")];
        const agenda = journee.querySelector(".db-agenda");
        const vide = journee.querySelector("[data-vide]");
        const boutons = filtre.querySelectorAll("button");
        filtre.hidden = false;
        for (const bouton of boutons) {
            bouton.addEventListener("click", () => {
                const futurs = bouton.dataset.filtre === "futurs";
                const confirmer = bouton.dataset.filtre === "confirmer";
                filtre.classList.toggle("futurs", futurs);
                for (const option of boutons) option.setAttribute("aria-pressed", String(option === bouton));
                let visibles = 0;
                for (const ligne of lignes) {
                    ligne.hidden = (futurs && ligne.dataset.futur !== "oui")
                        || (confirmer && ligne.dataset.confirmer !== "oui");
                    if (!ligne.hidden) {
                        if (!mouvementReduit.matches && ligne.animate) {
                            ligne.animate([{opacity: 0, transform: "translateY(7px)"}, {opacity: 1, transform: "none"}],
                                {duration: 290, delay: Math.min(visibles, 5) * 35, fill: "backwards", easing: "ease-out"});
                        }
                        visibles++;
                    }
                }
                agenda.scrollTop = 0;
                agenda.hidden = visibles === 0;
                if (!visibles && vide.querySelector("[data-message]")) {
                    vide.querySelector("[data-message]").textContent = confirmer
                        ? "Aucun rendez-vous à confirmer" : "Aucun rendez-vous aujourd’hui";
                    vide.querySelector("[data-precision]").textContent = confirmer
                        ? "Aucun appel de confirmation prévu." : "Le planning de la journée est libre.";
                }
                vide.hidden = visibles !== 0;
            });
        }
    }
})();
