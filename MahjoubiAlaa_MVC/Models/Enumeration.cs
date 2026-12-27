using System.ComponentModel.DataAnnotations;

namespace MahjoubiAlaa_MVC.Models;

public enum StatutRendezVous
{
    [Display(Name = "Planifié")] Planifie,
    [Display(Name = "Confirmé")] Confirme,
    [Display(Name = "Terminé")] Termine,
    [Display(Name = "Annulé")] Annule,
    [Display(Name = "Absent")] Absent
}

public enum TypeSeance
{
    [Display(Name = "Première consultation")] PremiereConsultation,
    [Display(Name = "Suivi")] Suivi,
    [Display(Name = "Psychothérapie")] Psychotherapie,
    [Display(Name = "Urgence")] Urgence
}

public enum NiveauRisque
{
    [Display(Name = "Faible")] Faible,
    [Display(Name = "Modéré")] Modere,
    [Display(Name = "Élevé")] Eleve
}

public enum ModePaiement
{
    [Display(Name = "Espèces")] Especes,
    [Display(Name = "Carte")] Carte,
    [Display(Name = "Chèque")] Cheque
}