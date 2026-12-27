(() => {
    const lignes = document.getElementById('lignes');
    if (!lignes || !lignes.firstElementChild) return;
    const modele = lignes.firstElementChild.cloneNode(true);
    const ajouter = document.getElementById('ajouter-ligne');

    // ASP.NET Core attend des indices consécutifs pour lier la collection Lignes.
    function renumeroter() {
        Array.from(lignes.children).forEach((bloc, index) => {
            bloc.querySelector('[data-numero]').textContent = index + 1;
            bloc.querySelector('[data-retirer]').disabled = lignes.childElementCount === 1;
            bloc.querySelectorAll('label, input, select, [data-valmsg-for], [id]').forEach(element => {
                for (const attr of ['name', 'id', 'for', 'data-valmsg-for', 'aria-describedby']) {
                    const valeur = element.getAttribute(attr);
                    if (valeur) element.setAttribute(attr, valeur
                        .replace(/Lignes\[\d+\]/g, 'Lignes[' + index + ']')
                        .replace(/Lignes_\d+__/g, 'Lignes_' + index + '__'));
                }
            });
        });
        lignes.dispatchEvent(new CustomEvent('lignes-modifiees', { bubbles: true }));
        ajouter.disabled = lignes.childElementCount >= modele.querySelector('select').options.length - 1;
    }

    function nouvelleSelection() {
        document.getElementById('alerte-classe')?.remove();
        document.getElementById('confirmer-classes')?.remove();
        document.getElementById('enregistrer').hidden = false;
    }

    ajouter.addEventListener('click', () => {
        const bloc = modele.cloneNode(true);
        bloc.querySelectorAll('input, select').forEach(champ => {
            champ.value = '';
            champ.classList.remove('input-validation-error');
            champ.removeAttribute('aria-invalid');
        });
        bloc.querySelectorAll('[data-valmsg-for]').forEach(message => {
            message.textContent = '';
            message.classList.remove('field-validation-error');
        });
        lignes.append(bloc);
        renumeroter();
        nouvelleSelection();
        bloc.querySelector('select').focus();
    });
    lignes.addEventListener('click', event => {
        const bouton = event.target.closest('[data-retirer]');
        if (!bouton || lignes.childElementCount <= 1) return;
        bouton.closest('[data-ligne]').remove();
        renumeroter();
        nouvelleSelection();
    });
    lignes.addEventListener('change', event => {
        if (event.target.matches('select')) nouvelleSelection();
    });
    renumeroter();
})();
