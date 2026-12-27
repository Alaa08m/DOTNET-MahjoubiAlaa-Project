using System.ComponentModel.DataAnnotations;

namespace MahjoubiAlaa_MVC.ViewModels;

public class PsychiatreCreateViewModel
{
    [Required(ErrorMessage = "Le nom est obligatoire."), StringLength(100)]
    public string Nom { get; set; } = string.Empty;

    [Required(ErrorMessage = "Le prénom est obligatoire."), StringLength(100)]
    [Display(Name = "Prénom")]
    public string Prenom { get; set; } = string.Empty;

    [Phone(ErrorMessage = "Numéro de téléphone invalide."), StringLength(20)]
    [Display(Name = "Téléphone")]
    public string? Telephone { get; set; }

    [Range(0, 10000, ErrorMessage = "Le tarif doit être entre 0 et 10000.")]
    [Display(Name = "Tarif de la séance")]
    public decimal TarifSeance { get; set; }

    [StringLength(300)]
    public string? Horaires { get; set; }

    [Required(ErrorMessage = "Choisissez une spécialité.")]
    [Display(Name = "Spécialité")]
    public int? SpecialiteId { get; set; }

    // Compte de connexion
    [Required(ErrorMessage = "L'email est obligatoire."), EmailAddress(ErrorMessage = "Format d'email invalide.")]
    public string Email { get; set; } = string.Empty;

    [Required(ErrorMessage = "Le mot de passe est obligatoire."), DataType(DataType.Password)]
    [StringLength(100, MinimumLength = 8, ErrorMessage = "Au moins 8 caractères.")]
    [Display(Name = "Mot de passe")]
    public string MotDePasse { get; set; } = string.Empty;

    [DataType(DataType.Password)]
    [Compare(nameof(MotDePasse), ErrorMessage = "Les mots de passe ne correspondent pas.")]
    [Display(Name = "Confirmer le mot de passe")]
    public string ConfirmerMotDePasse { get; set; } = string.Empty;
}