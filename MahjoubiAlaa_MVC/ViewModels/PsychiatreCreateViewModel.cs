using System.ComponentModel.DataAnnotations;

namespace MahjoubiAlaa_MVC.ViewModels;

public class PsychiatreCreateViewModel
{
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

    // Compte de connexion
    [Required(ErrorMessage = "L'email est obligatoire."), EmailAddress(ErrorMessage = "Format d'email invalide.")]
    [StringLength(256, ErrorMessage = "L’adresse e-mail est limitée à 256 caractères.")]
    public string Email { get; set; } = string.Empty;

    [Required(ErrorMessage = "Le mot de passe est obligatoire."), DataType(DataType.Password)]
    [RegularExpression(ReglesFormulaires.MotDePasse, ErrorMessage = ReglesFormulaires.AideMotDePasse)]
    [StringLength(100, MinimumLength = 8, ErrorMessage = "Utilisez entre 8 et 100 caractères.")]
    [Display(Name = "Mot de passe")]
    public string MotDePasse { get; set; } = string.Empty;

    [Required(ErrorMessage = "Confirmez le mot de passe.")]
    [DataType(DataType.Password)]
    [Compare(nameof(MotDePasse), ErrorMessage = "Les mots de passe ne correspondent pas.")]
    [Display(Name = "Confirmer le mot de passe")]
    public string ConfirmerMotDePasse { get; set; } = string.Empty;
}
