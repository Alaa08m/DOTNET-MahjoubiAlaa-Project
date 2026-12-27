(() => {
    "use strict";
    const page = document.getElementById("evolution");
    const el = nom => document.getElementById("ev-" + nom);
    if (!page || !el("donnees")) return;

    // Conserver l'heure locale du cabinet, quel que soit le fuseau du navigateur.
    const series = JSON.parse(el("donnees").textContent);
    for (const serie of series) {
        for (const point of serie.points) point.instant = Date.parse(point.date + "Z");
    }
    const jour = new Intl.DateTimeFormat("fr-FR", { day: "numeric", month: "short", timeZone: "UTC" });
    const date = new Intl.DateTimeFormat("fr-FR", { day: "numeric", month: "short", year: "numeric", timeZone: "UTC" });
    const heure = new Intl.DateTimeFormat("fr-FR", { hour: "2-digit", minute: "2-digit", timeZone: "UTC" });
    const echelles = page.querySelectorAll("[data-id]");
    const periodes = page.querySelectorAll("[data-mois]");
    const trace = el("trace");
    const historique = new URL(el("historique").href);
    const mouvement = window.matchMedia("(prefers-reduced-motion: no-preference)");
    let serie = series.find(s => s.id === Number(page.dataset.echelle)) ?? series[0];
    let mois = 0;
    let mesures = [];
    let selection = 0;
    let positions = [];
    let largeur = 0;

    function debutPeriode(fin) {
        // Un mois avant le 31 mars est le dernier jour de février.
        const d = new Date(fin);
        const an = d.getUTCFullYear(), m = d.getUTCMonth() - mois;
        const dernier = new Date(Date.UTC(an, m + 1, 0)).getUTCDate();
        return Date.UTC(an, m, Math.min(d.getUTCDate(), dernier));
    }

    function texte(id, valeur) {
        el(id).textContent = valeur;
    }

    function svg(nom, attributs, contenu) {
        const noeud = document.createElementNS("http://www.w3.org/2000/svg", nom);
        for (const [cle, valeur] of Object.entries(attributs)) noeud.setAttribute(cle, valeur);
        if (contenu !== undefined) noeud.textContent = contenu;
        return noeud;
    }

    function dessiner() {
        largeur = trace.clientWidth;
        if (!largeur || !mesures.length) return;
        const mobile = largeur < 540;
        const hauteur = mobile ? 244 : Math.min(345, Math.max(258, largeur * .265));
        const gauche = 26 + 7 * Math.max(String(serie.min).length, String(serie.max).length);
        const droite = largeur - 32, haut = 28, bas = hauteur - 38;
        const debut = mesures[0].instant, fin = mesures.at(-1).instant;
        const amplitude = Math.max(1, serie.max - serie.min);
        const y = score => bas - (score - serie.min) * (bas - haut) / amplitude;
        positions = mesures.map(p => ({
            x: fin === debut ? (gauche + droite) / 2 : gauche + (p.instant - debut) * (droite - gauche) / (fin - debut),
            y: y(p.score)
        }));

        const dessin = svg("svg", {
            viewBox: "0 0 " + largeur + " " + hauteur, width: largeur, height: hauteur,
            role: "img", "aria-labelledby": "ev-titre ev-dates", "aria-describedby": "ev-date ev-valeur"
        });
        const fond = svg("linearGradient", { id: "ev-fond", x1: "0", x2: "0", y1: "0", y2: "1" });
        fond.append(svg("stop", { offset: "0%", "stop-color": "currentColor", "stop-opacity": ".19" }),
                    svg("stop", { offset: "100%", "stop-color": "currentColor", "stop-opacity": ".01" }));
        const defs = svg("defs", {});
        defs.append(fond);
        dessin.append(defs);

        const divisions = Math.min(4, amplitude % 3 === 0 ? 3 : amplitude);
        for (let i = 0; i <= divisions; i++) {
            const niveau = serie.min + Math.round(amplitude * i / divisions);
            const ligne = y(niveau);
            dessin.append(svg("line", { x1: gauche - 5, x2: droite + 5, y1: ligne, y2: ligne,
                class: "ev-grid", "stroke-dasharray": i ? "4 4" : "none" }));
            dessin.append(svg("text", { x: gauche - 13, y: ligne + 4, "text-anchor": "end" }, niveau));
        }

        const active = positions[selection];
        if (mesures.length > 1) {
            const chemin = positions.map(p => p.x + "," + p.y).join(" ");
            dessin.append(svg("polygon", { points: gauche + "," + bas + " " + chemin + " " + droite + "," + bas, fill: "url(#ev-fond)" }));
            dessin.append(svg("polyline", { points: chemin, class: "ev-line", fill: "none" }));
        }
        dessin.append(svg("line", { x1: active.x, x2: active.x, y1: haut, y2: bas, class: "ev-guide" }));

        // Réserver la place du point sélectionné avant de répartir les autres libellés.
        const memeJour = mesures[0].date.slice(0, 10) === mesures.at(-1).date.slice(0, 10);
        const surPlusieursAnnees = mesures[0].date.slice(0, 4) !== mesures.at(-1).date.slice(0, 4);
        const format = memeJour && mesures.length > 1 ? heure : jour;
        const pas = Math.max(1, Math.ceil(mesures.length / Math.max(1, (droite - gauche) / 54)));
        const rayon = pas === 1 ? 4.5 : 2.6;
        let dernierX = -Infinity;
        for (let i = 0; i < mesures.length; i++) {
            const p = positions[i], m = mesures[i];
            if (i !== selection) {
                dessin.append(svg("circle", { cx: p.x, cy: p.y, r: rayon, class: "ev-dot" }));
            }
            const choisi = i === selection;
            if (!choisi && (i % pas !== 0 || p.x - dernierX < 54 || Math.abs(p.x - active.x) < 54)) continue;
            dernierX = p.x;
            const libelle = surPlusieursAnnees
                ? m.date.slice(8, 10) + "/" + m.date.slice(5, 7) + "/" + m.date.slice(2, 4)
                : format.format(m.instant);
            dessin.append(svg("text", { x: p.x, y: bas + 24, class: choisi ? "ev-active" : "" }, libelle));
            if (choisi || pas === 1) {
                dessin.append(svg("text", { x: p.x, y: p.y - 14, class: "ev-label" }, m.score));
            }
        }
        dessin.append(svg("circle", { cx: active.x, cy: active.y, r: 12, fill: "currentColor", opacity: ".16" }),
                      svg("circle", { cx: active.x, cy: active.y, r: 6.5, class: "ev-chosen" }));
        trace.replaceChildren(dessin);
    }

    function choisir(index) {
        if (!mesures.length) return;
        selection = Math.max(0, Math.min(index, mesures.length - 1));
        const point = mesures[selection];
        texte("seance", point.seance);
        texte("date", date.format(point.instant) + " · " + heure.format(point.instant) +
            " · " + (selection + 1) + " sur " + mesures.length);
        texte("valeur", point.score + " / " + serie.max);
        el("lien").href = point.lien;
        el("prec").disabled = selection === 0;
        el("suiv").disabled = selection === mesures.length - 1;
        dessiner();
    }

    function afficher() {
        for (const bouton of echelles) {
            const actif = Number(bouton.dataset.id) === serie.id;
            bouton.setAttribute("aria-pressed", String(actif));
            if (actif) el("panneau").dataset.ton = bouton.dataset.ton;
        }
        for (const bouton of periodes) {
            bouton.setAttribute("aria-pressed", String(Number(bouton.dataset.mois) === mois));
            bouton.disabled = !serie.points.length;
        }
        historique.searchParams.set("echelleId", serie.id);
        el("historique").href = historique.href;
        const derniere = serie.points.at(-1);
        const debut = mois && derniere ? debutPeriode(derniere.instant) : -Infinity;
        mesures = serie.points.filter(p => p.instant >= debut);
        el("contenu").hidden = !mesures.length;
        el("vide").hidden = !!mesures.length;
        if (!mesures.length) {
            el("vide").querySelector("p").textContent = "Aucun score enregistré pour l’échelle " + serie.nom + ".";
            trace.replaceChildren();
            return;
        }

        const premiere = mesures[0], ecart = derniere.score - premiere.score;
        const unique = mesures.length === 1;
        texte("score", derniere.score);
        texte("plage", "/ " + serie.max);
        texte("depuis", unique ? "Écart sur la période" : "Écart depuis le " + date.format(premiere.instant));
        texte("ecart", unique ? "—" : (ecart > 0 ? "+" : "") + ecart + (Math.abs(ecart) > 1 ? " pts" : " pt"));
        texte("total", mesures.length);
        texte("titre", serie.nom + " · " + serie.min + " à " + serie.max);
        texte("dates", (unique ? "" : date.format(premiere.instant) + " – ") + date.format(derniere.instant));
        el("unique").hidden = !unique;
        choisir(mesures.length - 1);
        if (mouvement.matches) trace.animate([{ opacity: .3, transform: "translateY(5px)" },
            { opacity: 1, transform: "none" }], { duration: 310, easing: "ease-out" });
    }

    for (const bouton of echelles) bouton.addEventListener("click", () => {
        serie = series.find(s => s.id === Number(bouton.dataset.id));
        afficher();
    });
    for (const bouton of periodes) bouton.addEventListener("click", () => {
        mois = Number(bouton.dataset.mois);
        afficher();
    });
    el("prec").addEventListener("click", () => choisir(selection - 1));
    el("suiv").addEventListener("click", () => choisir(selection + 1));
    trace.addEventListener("click", event => {
        const cadre = trace.getBoundingClientRect();
        const x = event.clientX - cadre.left, y = event.clientY - cadre.top;
        let distance = Infinity, index = 0;
        positions.forEach((p, i) => {
            const d = Math.abs(p.x - x) + .03 * Math.abs(p.y - y);
            if (d < distance) { distance = d; index = i; }
        });
        choisir(index);
    });
    el("outils").hidden = false;
    el("panneau").hidden = false;
    afficher();
    new ResizeObserver(() => {
        if (trace.clientWidth !== largeur) dessiner();
    }).observe(trace);
})();
