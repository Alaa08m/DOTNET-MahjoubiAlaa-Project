using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace MahjoubiAlaa_MVC.ViewModels;

public static class RolesCabinet
{
    public const string Admin = "Administrateur";
    public const string Psy = "Psychiatre";
    public const string Accueil = "Secretaire";
    public static bool Connu(string? role) => role is Admin or Psy or Accueil;
    public static string Libelle(string role) => role == Accueil ? "Secrétaire" : role;
}

public record LigneUtilisateur(string Id, string Nom, string Email, string Role, bool Actif,
    bool Verrouille, bool Moi, string? Version);

public record ListeUtilisateurs(List<LigneUtilisateur> Comptes, string? Recherche, string? Role,
    string? Etat, int Page, int Pages, int Total);

public class UtilisateurFormViewModel
{
    [BindNever] public string? Id { get; set; }
    [BindNever] public bool Moi { get; set; }
    [BindNever] public int? FicheId { get; set; }
    [BindNever] public List<SelectListItem> Specialites { get; set; } = new();

    public string? Version { get; set; }

    [Required(ErrorMessage = "Choisissez un rôle.")]
    [Display(Name = "Rôle")]
    public string Role { get; set; } = "";

    [Display(Name = "Nom complet")]
    [StringLength(150, ErrorMessage = "Le nom complet est limité à 150 caractères.")]
    public string? NomComplet { get; set; }

    [Required(ErrorMessage = "Saisissez une adresse e-mail.")]
    [StringLength(256, ErrorMessage = "Limitez ce champ à 256 caractères."), EmailAddress(ErrorMessage = "Adresse e-mail invalide.")]
    [Display(Name = "Adresse e-mail")]
    public string Email { get; set; } = "";

    [DataType(DataType.Password), Display(Name = "Mot de passe")]
    [RegularExpression(ReglesFormulaires.MotDePasse, ErrorMessage = ReglesFormulaires.AideMotDePasse)]
    [StringLength(100, MinimumLength = 8, ErrorMessage = "Utilisez entre 8 et 100 caractères.")]
    public string? MotDePasse { get; set; }

    [DataType(DataType.Password), Display(Name = "Confirmer le mot de passe")]
    [Compare(nameof(MotDePasse), ErrorMessage = "Les mots de passe doivent être identiques.")]
    public string? Confirmation { get; set; }

    [StringLength(100, ErrorMessage = "Limitez ce champ à 100 caractères.")] public string? Nom { get; set; }
    [Display(Name = "Prénom"), StringLength(100, ErrorMessage = "Limitez ce champ à 100 caractères.")] public string? Prenom { get; set; }
    [Display(Name = "Spécialité")] public int? SpecialiteId { get; set; }
    [Display(Name = "Tarif de séance (DH)"), StringLength(12, ErrorMessage = "Limitez ce champ à 12 caractères.")] public string? Tarif { get; set; }
    [Display(Name = "Téléphone"), DataType(DataType.PhoneNumber), RegularExpression(ReglesFormulaires.Telephone, ErrorMessage = ReglesFormulaires.AideTelephone), StringLength(20, ErrorMessage = "Limitez ce champ à 20 caractères.")]
    public string? Telephone { get; set; }
    [StringLength(300, ErrorMessage = "Limitez ce champ à 300 caractères.")] public string? Horaires { get; set; }
    public bool RetirerFiche { get; set; }
}

public record SuppressionUtilisateur(string Id, string Nom, string Email, string? Version, bool AvecFiche);
