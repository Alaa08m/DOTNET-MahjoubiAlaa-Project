(() => {
    const role = document.getElementById('Role');
    const identite = document.getElementById('identite');
    const fiche = document.getElementById('fiche-praticien');

    function afficherChamps() {
        const psychiatre = role.value === 'Psychiatre';
        identite.hidden = identite.disabled = psychiatre;
        fiche.hidden = fiche.disabled = !psychiatre;
        document.getElementById('NomComplet').required = !psychiatre;
        for (const id of ['Prenom', 'Nom', 'SpecialiteId', 'Tarif']) {
            document.getElementById(id).required = psychiatre;
        }
        const retrait = document.getElementById('RetirerFiche');
        if (retrait && psychiatre) retrait.checked = false;
    }

    role.addEventListener('change', afficherChamps);
    afficherChamps();
})();
