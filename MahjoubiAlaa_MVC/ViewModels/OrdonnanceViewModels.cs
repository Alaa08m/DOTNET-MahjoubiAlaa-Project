using Microsoft.AspNetCore.Mvc.ModelBinding;
using System.ComponentModel.DataAnnotations;

namespace MahjoubiAlaa_MVC.ViewModels;

public class LigneOrdonnanceForm
{
    [Required(ErrorMessage = "Sélectionnez un médicament.")]
    [Display(Name = "Médicament")]
    public int? MedicamentId { get; set; }

    [Required(ErrorMessage = "Précisez la posologie.")]
    [StringLength(200, ErrorMessage = "La posologie est limitée à 200 caractères.")]
    public string Posologie { get; set; } = "";

    [Display(Name = "Durée")]
    [Required(ErrorMessage = "Indiquez la durée.")]
    [StringLength(100, ErrorMessage = "La durée est limitée à 100 caractères.")]
    public string Duree { get; set; } = "";

    [StringLength(300, ErrorMessage = "Les instructions sont limitées à 300 caractères.")]
    public string? Instructions { get; set; }
}

public class OrdonnanceFormViewModel
{
    public int ConsultationId { get; set; }
    public int? OrdonnanceId { get; set; }

    [StringLength(500, ErrorMessage = "Les remarques sont limitées à 500 caractères.")]
    public string? Remarques { get; set; }

    [MinLength(1, ErrorMessage = "Ajoutez au moins un médicament.")]
    public List<LigneOrdonnanceForm> Lignes { get; set; } = new();

    [BindNever] public string Patient { get; set; } = "";
    [BindNever] public DateTime DateSeance { get; set; }
    [BindNever] public List<ChoixMedicament> Catalogue { get; set; } = new();
    [BindNever] public List<string> Alertes { get; set; } = new();
    [BindNever] public string? SelectionAConfirmer { get; set; }
}

public record ChoixMedicament(int Id, string Libelle, string Classe);
public record LigneOrdonnanceListe(int Id, DateTime Date, string Patient, string Praticien, int Nombre);
public record ListeOrdonnances(List<LigneOrdonnanceListe> Lignes, int? PatientId, string? Recherche,
    int Page, int Pages, int Total);
public record OrdonnancesSeance(int ConsultationId, List<LigneOrdonnanceListe> Lignes);

public record LigneOrdonnanceImpression(string Nom, string? Forme, string? Dosage,
    string? Posologie, string? Duree, string? Instructions);

public record OrdonnanceImpression(int Id, int ConsultationId, DateTime Date, string Patient,
    DateTime Naissance, string Praticien, string Specialite, string? Remarques,
    List<LigneOrdonnanceImpression> Lignes);
