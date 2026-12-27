// Complète la validation MVC. Les contrôles métier restent côté serveur.
(($) => {
    if (!$?.validator) return;

    $.extend($.validator.messages, {
        required: "Renseignez ce champ.",
        email: "Saisissez une adresse e-mail valide.",
        number: "Saisissez un nombre valide.",
        digits: "Saisissez un nombre entier.",
        date: "Saisissez une date valide.",
        dateISO: "Saisissez une date valide.",
        rangelength: "Utilisez entre {0} et {1} caractères.",
        step: "Saisissez une valeur entière.",
        min: "La valeur minimum est {0}.",
        max: "La valeur maximum est {0}.",
        range: "Saisissez une valeur entre {0} et {1}.",
        minlength: "Saisissez au moins {0} caractères.",
        maxlength: "Limitez ce champ à {0} caractères.",
        equalTo: "Les deux valeurs doivent être identiques."
    });

    $.validator.addMethod("tarifCabinet", function (valeur, champ) {
        return this.optional(champ) || (/^[0-9]{1,7}([.,][0-9]{1,2})?$/.test(valeur)
            && Number(valeur.replace(",", ".")) <= 10000);
    }, "Indiquez un tarif de 0 à 10 000 DH, avec deux décimales au maximum.");

    // facturation.js calcule le solde en centimes et fournit le message du contrôle.
    $.validator.addMethod("montantFacture", (_, champ) => !champ.validity.customError,
        (_, champ) => champ.validationMessage);
    $.validator.addMethod("borneSuperieure", (valeur, champ) => {
        const minimum = champ.form.elements.ScoreMin.value;
        return !minimum || !valeur || Number(valeur) > Number(minimum);
    }, "Le maximum doit être supérieur au minimum.");

    $.validator.addMethod("medicamentUnique", (valeur, champ) => {
        if (!valeur) return true;
        for (const choix of champ.form.querySelectorAll(".choix-medicament")) {
            if (choix === champ) break;
            if (choix.value === valeur) return false;
        }
        return true;
    }, "Ce médicament figure déjà sur l’ordonnance.");
    $.validator.addClassRules("choix-medicament", { medicamentUnique: true });

    function relierMessages(formulaire) {
        for (const zone of formulaire.querySelectorAll("[data-valmsg-for]")) {
            const champ = formulaire.elements.namedItem(zone.dataset.valmsgFor);
            if (!champ?.id || champ.type === "hidden") continue;
            // Les nouvelles lignes d’ordonnance héritent aussi des messages MVC.
            if (champ.dataset.valRequired) champ.dataset.msgRequired = champ.dataset.valRequired;
            if (!["checkbox", "radio"].includes(champ.type)) {
                const obligatoire = champ.required || !!champ.dataset.valRequired;
                champ.setAttribute("aria-required", String(obligatoire));
                for (const etiquette of champ.labels || []) {
                    etiquette.classList.toggle("hz-obligatoire", obligatoire);
                }
            }
            zone.id ||= champ.id + "-aide";
            zone.setAttribute("aria-live", "polite");
            const ids = new Set((champ.getAttribute("aria-describedby") || "").split(/\s+/).filter(Boolean));
            ids.add(zone.id);
            champ.setAttribute("aria-describedby", [...ids].join(" "));
            if (champ.classList.contains("input-validation-error")) champ.setAttribute("aria-invalid", "true");
        }
    }

    function guider(formulaire) {
        const champ = formulaire.querySelector(".input-validation-error:not([type=hidden]):enabled");
        if (champ) {
            const section = champ.closest("details");
            if (section) section.open = true;
            champ.focus();
            return;
        }
        const resume = formulaire.querySelector(".validation-summary-errors");
        if (resume) {
            resume.tabIndex = -1;
            resume.focus();
        }
    }

    $(() => {
        for (const formulaire of document.querySelectorAll('form[method="post"]')) {
            const validateur = $(formulaire).data("validator");
            if (!validateur) continue;
            relierMessages(formulaire);
            validateur.settings.normalizer = function (valeur) {
                // Ne jamais modifier les mots de passe ou le contenu des notes.
                return typeof valeur === "string" && this.type !== "password" && !valeur.trim() ? "" : valeur;
            };
            validateur.settings.focusInvalid = false;
            $(formulaire).on("invalid-form.horizon", () => requestAnimationFrame(() => guider(formulaire)));

            if (formulaire.id === "compte") {
                formulaire.elements.Role.addEventListener("change", () => relierMessages(formulaire));
            }
            for (const zone of formulaire.querySelectorAll(".validation-summary-valid, .validation-summary-errors")) {
                zone.setAttribute("role", "alert");
            }
            for (const champ of formulaire.querySelectorAll("[data-tarif]")) {
                $(champ).rules("add", { tarifCabinet: true });
            }
            const champs = formulaire.elements;
            if (champs.ScoreMax && champs.ScoreMin) {
                $(champs.ScoreMax).rules("add", { borneSuperieure: true });
                champs.ScoreMin.addEventListener("change", () => {
                    if (champs.ScoreMax.value) validateur.element(champs.ScoreMax);
                });
            }
            if (formulaire.id === "nouvelle-facture" || formulaire.id === "encaissement") {
                const montant = champs.Remise || champs.Montant;
                $(montant).rules("add", { montantFacture: true });
            }
            if (formulaire.id === "ordonnance") {
                // Les indices changent au retrait d’une ligne. Les règles de classe suivent chaque sélection.
                const actualiser = () => {
                    for (const choix of formulaire.querySelectorAll(".choix-medicament")) {
                        if (choix.value) validateur.element(choix);
                    }
                };
                formulaire.addEventListener("lignes-modifiees", () => {
                    relierMessages(formulaire);
                    actualiser();
                });
                $(formulaire).on("change", ".choix-medicament", actualiser);
            }

            $(formulaire).on("input change", "input, select, textarea", function () {
                if (this.classList.contains("input-validation-error")) validateur.element(this);
            });
            const dialogue = formulaire.closest(".modal");
            if (dialogue) dialogue.addEventListener("shown.bs.modal", () => guider(formulaire));
            else guider(formulaire);
        }
    });
})(window.jQuery);
