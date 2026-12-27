namespace MahjoubiAlaa_MVC.Models
{
    public class ErrorViewModel
    {
        public int Code { get; init; }

        public (string Titre, string Conseil, string Icone) Contenu => Code switch
        {
            400 => ("Demande invalide", "Le formulaire est peut-être expiré. Rouvrez la page depuis l’accueil avant de réessayer.", "controle"),
            401 => ("Connexion requise", "Connectez-vous pour retrouver votre espace de travail.", "bouclier"),
            403 => ("Accès refusé", "Votre compte ne permet pas d’ouvrir cette page. Si vous avez besoin de cet accès, contactez l’administrateur du cabinet.", "bouclier"),
            404 => ("Page introuvable", "Le lien est peut-être incomplet ou la page a été déplacée. Retrouvez votre rubrique depuis l’accueil.", "accueil"),
            405 => ("Action indisponible", "Cette action doit être effectuée depuis le formulaire prévu à cet effet.", "controle"),
            409 => ("Données modifiées", "Rouvrez la fiche pour consulter sa dernière version avant de poursuivre.", "controle"),
            413 => ("Envoi trop volumineux", "Réduisez la taille des données envoyées, puis réessayez.", "controle"),
            429 => ("Trop de demandes", "Patientez quelques instants avant de réessayer.", "heure"),
            502 or 503 or 504 => ("Service momentanément indisponible", "Réessayez dans quelques minutes. Si le problème persiste, contactez l’administrateur.", "heure"),
            >= 500 => ("Une erreur est survenue", "Vérifiez si votre dernière action a été enregistrée avant de la répéter. Si le problème persiste, communiquez la référence ci-dessous à l’administrateur.", "controle"),
            _ => ("Demande non traitée", "Revenez à l’accueil pour reprendre votre activité.", "controle")
        };

        public string? RequestId { get; set; }

        public bool ShowRequestId => !string.IsNullOrEmpty(RequestId);
    }
}
