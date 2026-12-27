using System.ComponentModel.DataAnnotations;
using System.Globalization;
using MahjoubiAlaa_MVC.Models;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using Microsoft.AspNetCore.Mvc.ModelBinding.Validation;

namespace MahjoubiAlaa_MVC.ViewModels;

public static class AffichageFacture
{
    public static string Numero(int id) => $"FAC-{id:D5}";
    public static string Dh(decimal valeur) => valeur.ToString("N2", CultureInfo.GetCultureInfo("fr-FR")) + " DH";
    public static string Libelle(string statut) => statut switch
    {
        "Payee" => "Payée",
        "Partielle" => "Partielle",
        "Impayee" => "Impayée",
        _ => statut
    };
}

public class FiltreFactures : IValidatableObject
{
    public int? PatientId { get; set; }
    [StringLength(100, ErrorMessage = "La recherche est limitée à 100 caractères.")]
    public string? Recherche { get; set; }
    public DateTime? Debut { get; set; }
    public DateTime? Fin { get; set; }
    public string? Statut { get; set; }
    public int Numero { get; set; } = 1;

    public IEnumerable<ValidationResult> Validate(ValidationContext context)
    {
        if (Debut?.Date > Fin?.Date)
            yield return new ValidationResult("La date de fin doit être égale ou postérieure à la date de début.");
        if (Statut is not (null or "" or "Payee" or "Partielle" or "Impayee"))
            yield return new ValidationResult("Choisissez un statut de facture valide.");
    }
}

public record SeanceFacturable(int Id, DateTime Date, int PatientId, string Patient,
    string Praticien, decimal Tarif);

public record ResumeFacture(int Id, DateTime Date, DateTime DateSeance, string Patient,
    string Praticien, decimal Montant, decimal Remise, decimal Total, decimal Verse, string Statut)
{
    public int PatientId { get; init; }
    public decimal Reste => Total - Verse;
}

public record JournalFactures(FiltreFactures Filtre, bool AFacturer, int Pages, int Nombre,
    IReadOnlyList<ResumeFacture> Factures, IReadOnlyList<SeanceFacturable> Seances);

public class CreationFacture
{
    [BindNever, ValidateNever] public SeanceFacturable Seance { get; set; } = null!;

    [Required(ErrorMessage = "Indiquez la remise, ou 0 si aucune remise ne s’applique.")]
    [StringLength(12, ErrorMessage = "Montant trop long.")]
    public string? Remise { get; set; }

    [Required(ErrorMessage = "Rouvrez la facture pour actualiser le tarif.")] public string? TarifAffiche { get; set; }
}

public class SaisiePaiement
{
    [Required(ErrorMessage = "Saisissez le montant reçu.")]
    [StringLength(12, ErrorMessage = "Montant trop long.")]
    public string? Montant { get; set; }

    [Required(ErrorMessage = "Sélectionnez un mode de paiement.")]
    [EnumDataType(typeof(ModePaiement), ErrorMessage = "Mode de paiement inconnu.")]
    [Display(Name = "Mode de paiement")]
    public ModePaiement? Mode { get; set; }

    [Required(ErrorMessage = "Rouvrez la facture pour actualiser les paiements.")]
    [Range(0, int.MaxValue, ErrorMessage = "Rouvrez la facture pour actualiser les paiements.")]
    public int? NombrePaiements { get; set; }
}

public record LignePaiement(int Id, DateTime Date, ModePaiement Mode, decimal Montant);
public record DetailFacture(ResumeFacture Facture, IReadOnlyList<LignePaiement> Paiements, SaisiePaiement Saisie);
