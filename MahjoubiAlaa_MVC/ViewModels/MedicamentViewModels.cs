using System.ComponentModel.DataAnnotations;

namespace MahjoubiAlaa_MVC.ViewModels;

public class MedicamentFormViewModel
{
    public int MedicamentId { get; set; }

    [Required(ErrorMessage = "Indiquez le nom du médicament.")]
    [StringLength(100, ErrorMessage = "Le nom est limité à 100 caractères.")]
    public string Nom { get; set; } = "";

    [Display(Name = "Classe thérapeutique")]
    [Required(ErrorMessage = "Indiquez la classe thérapeutique.")]
    [StringLength(100, ErrorMessage = "La classe est limitée à 100 caractères.")]
    public string ClasseTherapeutique { get; set; } = "";

    [StringLength(50, ErrorMessage = "La forme est limitée à 50 caractères.")]
    public string? Forme { get; set; }

    [Required(ErrorMessage = "Indiquez le dosage.")]
    [StringLength(50, ErrorMessage = "Le dosage est limité à 50 caractères.")]
    public string Dosage { get; set; } = "";
}

public record MedicamentCatalogue(int Id, string Nom, string Classe, string? Forme,
    string? Dosage, bool Utilise);

public record CatalogueMedicaments(List<MedicamentCatalogue> Lignes, string? Recherche,
    int Page, int Pages, int Total);
