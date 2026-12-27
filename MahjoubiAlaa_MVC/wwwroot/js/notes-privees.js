(() => {
    "use strict";
    const form = document.querySelector("[data-notes-privees]");
    if (!form) return;
    const bouton = form.querySelector("button");
    const texte = form.querySelector("#texte-notes");
    const erreur = form.querySelector('[role="alert"]');
    let requete;
    let delai;

    function masquer() {
        clearTimeout(delai);
        requete?.abort();
        requete = null;
        texte.hidden = true;
        texte.textContent = "";
        bouton.disabled = false;
        bouton.textContent = "Afficher mes notes";
        bouton.setAttribute("aria-expanded", "false");
    }

    form.addEventListener("submit", async event => {
        event.preventDefault();
        if (!texte.hidden) return masquer();
        if (requete) return;
        erreur.textContent = "";
        bouton.disabled = true;
        const controle = new AbortController();
        requete = controle;
        try {
            const reponse = await fetch(form.action, {
                method: "POST", body: new FormData(form), cache: "no-store", redirect: "error",
                credentials: "same-origin", signal: controle.signal
            });
            if (!reponse.ok) throw new Error();
            const note = await reponse.json();
            if (controle.signal.aborted || document.hidden) return;
            texte.textContent = note.texte?.trim() ? note.texte : "Aucune note privée.";
            texte.hidden = false;
            bouton.textContent = "Masquer mes notes";
            bouton.setAttribute("aria-expanded", "true");
            delai = setTimeout(masquer, 60000);
        } catch {
            if (!controle.signal.aborted) erreur.textContent = "Lecture impossible. Rechargez la séance et vérifiez votre connexion.";
        } finally {
            if (requete === controle) {
                requete = null;
                bouton.disabled = false;
            }
        }
    });
    document.addEventListener("visibilitychange", () => { if (document.hidden) masquer(); });
    window.addEventListener("pagehide", masquer);
    window.addEventListener("beforeprint", masquer);
    bouton.disabled = false;
})();
