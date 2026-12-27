(() => {
    const format = new Intl.NumberFormat('fr-FR', { minimumFractionDigits: 2, maximumFractionDigits: 2 });

    // Aperçu en centimes. Le serveur recalcule le montant à partir de la base.
    function centimes(texte) {
        const parties = /^([0-9]{1,7})(?:[.,]([0-9]{1,2}))?$/.exec(texte.trim());
        if (!parties) return null;
        return Number(parties[1]) * 100 + Number((parties[2] || '').padEnd(2, '0'));
    }

    function afficher(champ, sortie, plafond, paiement) {
        const actualiser = () => {
            const valeur = centimes(champ.value);
            let erreur = '';
            if (valeur === null) erreur = 'Entrez un montant avec deux décimales au maximum.';
            else if (paiement && valeur === 0) erreur = 'Le paiement doit être supérieur à zéro.';
            else if (valeur > plafond) erreur = paiement
                ? 'Le paiement dépasse le solde de la facture.'
                : 'La remise dépasse le tarif de la séance.';
            champ.setCustomValidity(champ.value ? erreur : '');
            sortie.textContent = erreur ? '—' : format.format((plafond - valeur) / 100) + ' DH';
        };
        champ.addEventListener('input', actualiser);
        actualiser();
    }

    const creation = document.getElementById('nouvelle-facture');
    if (creation) {
        afficher(creation.elements.Remise, document.getElementById('apercu-total'),
            centimes(creation.elements.TarifAffiche.value), false);
    }

    const paiement = document.getElementById('encaissement');
    if (paiement) {
        const montant = paiement.elements.Montant;
        afficher(montant, document.getElementById('apercu-solde'), centimes(paiement.dataset.solde), true);
        document.getElementById('solder').addEventListener('click', () => {
            montant.value = paiement.dataset.solde.replace('.', ',');
            montant.dispatchEvent(new Event('input'));
            paiement.elements.Mode.focus();
        });
    }
})();
