(() => {
    "use strict";
    const fiche = document.getElementById("fiche-flottante");
    const halo = document.getElementById("halo-centre");
    if (!fiche || !halo || typeof fiche.showModal !== "function") return;
    document.documentElement.classList.add("hd-ready");

    for (const boite of [fiche, halo]) {
        boite.addEventListener("click", event => {
            const fermer = event.target.closest("[data-fermer]");
            const zone = boite.getBoundingClientRect();
            const dehors = event.target === boite && (event.clientX < zone.left || event.clientX > zone.right
                || event.clientY < zone.top || event.clientY > zone.bottom);
            if (fermer || dehors) {
                event.preventDefault();
                boite.close();
            }
        });
        boite.addEventListener("close", () => {
            if (!boite.open) (boite === halo ? halo : fiche.querySelector(".hd-content")).replaceChildren();
        });
    }

    function ouvrirFiche(modele) {
        const corps = fiche.querySelector(".hd-content");
        corps.replaceChildren(modele.content.cloneNode(true));
        corps.querySelector("h2").id = "hd-nom";
        fiche.querySelector(".hd-caption").textContent = modele.dataset.titre;
        fiche.showModal();
        fiche.scrollTop = 0;
    }

    // Les pages de confirmation serveur fournissent les avertissements, la version et le jeton du formulaire.
    async function chargerSuppression(lien) {
        if (lien.hasAttribute("aria-busy")) return;
        lien.setAttribute("aria-busy", "true");
        try {
            const reponse = await fetch(lien.href, { mode: "same-origin", cache: "no-store" });
            if (!lien.isConnected || halo.open) return;
            if (!reponse.ok || reponse.redirected) throw new Error();
            const page = new DOMParser().parseFromString(await reponse.text(), "text/html");
            const carte = page.querySelector(".hd-standalone");
            if (!carte) throw new Error();
            if (!lien.isConnected || halo.open) return;
            carte.classList.remove("hd-standalone");
            carte.querySelector("[data-fermer]").setAttribute("autofocus", "");
            halo.replaceChildren(carte);
            halo.showModal();
            halo.scrollTop = 0;
        } catch {
            if (lien.isConnected) location.assign(lien.href);
        } finally {
            lien.removeAttribute("aria-busy");
        }
    }

    function confirmer(form) {
        const { question, cible, message, symbole } = form.dataset;
        const carte = document.getElementById("hd-action").content.cloneNode(true);
        carte.querySelector("#hd-question").textContent = question;
        carte.querySelector(".hd-target").textContent = cible;
        carte.querySelector("#hd-message").textContent = message || "Cette action est définitive.";
        const valider = carte.querySelector("[data-confirmer]");
        valider.textContent = form.querySelector("button").textContent.trim();
        if (symbole) {
            carte.querySelector(".hd-halo").dataset.symbole = symbole;
            valider.className = "btn btn-primary";
        }
        valider.addEventListener("click", () => {
            valider.disabled = true;
            halo.close();
            HTMLFormElement.prototype.submit.call(form);
        }, { once: true });
        halo.replaceChildren(carte);
        halo.showModal();
        halo.scrollTop = 0;
    }

    document.addEventListener("click", event => {
        if (event.defaultPrevented || event.button !== 0 || event.ctrlKey || event.metaKey || event.shiftKey || event.altKey) return;
        const lien = event.target.closest("[data-fiche],a[data-supprimer]");
        if (!lien) return;
        if (lien.hasAttribute("data-supprimer")) {
            event.preventDefault();
            chargerSuppression(lien);
            return;
        }
        const modele = document.getElementById(lien.dataset.fiche);
        if (!(modele instanceof HTMLTemplateElement)) return;
        event.preventDefault();
        ouvrirFiche(modele);
    });

    // En l’absence de dialogue natif, les formulaires gardent leur confirmation de secours.
    document.addEventListener("submit", event => {
        const form = event.target;
        if (!form.matches("form[data-question]")) return;
        event.preventDefault();
        event.stopPropagation();
        confirmer(form);
    }, true);
})();
