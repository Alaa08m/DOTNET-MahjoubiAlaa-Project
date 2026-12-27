using System.ComponentModel.DataAnnotations;

namespace MahjoubiAlaa_MVC.ViewModels;

public class PsychiatreEditViewModel
{
    public int PsychiatreId { get; set; }

    [Required(ErrorMessage = "Le nom est obligatoire."), StringLength(100, ErrorMessage = "Limitez ce champ à 100 caractères.")]
    public string Nom { get; set; } = string.Empty;

    [Required(ErrorMessage = "Le prénom est obligatoire."), StringLength(100, ErrorMessage = "Limitez ce champ à 100 caractères.")]
    [Display(Name = "Prénom")]
    public string Prenom { get; set; } = string.Empty;

    [DataType(DataType.PhoneNumber), RegularExpression(ReglesFormulaires.Telephone, ErrorMessage = ReglesFormulaires.AideTelephone), StringLength(20, ErrorMessage = "Limitez ce champ à 20 caractères.")]
    [Display(Name = "Téléphone")]
    public string? Telephone { get; set; }

    [Required(ErrorMessage = "Indiquez le tarif de la séance.")]
    [StringLength(12, ErrorMessage = ReglesFormulaires.AideTarif)]
    [Display(Name = "Tarif de la séance (DH)")]
    public string? TarifSeance { get; set; }

    [StringLength(300, ErrorMessage = "Limitez ce champ à 300 caractères.")]
    public string? Horaires { get; set; }

    [Required(ErrorMessage = "Choisissez une spécialité.")]
    [Display(Name = "Spécialité")]
    public int? SpecialiteId { get; set; }
}
