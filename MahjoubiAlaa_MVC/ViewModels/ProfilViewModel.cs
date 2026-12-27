using System.ComponentModel.DataAnnotations;
using MahjoubiAlaa_MVC.Entity;

namespace MahjoubiAlaa_MVC.ViewModels;

public class ProfilViewModel
{
    public const string ClaimAvatar = "synapse:avatar";
    public static readonly IReadOnlyDictionary<string, string> Avatars = new Dictionary<string, string>
    {
        ["turquoise"] = "Initiales turquoise",
        ["indigo"] = "Initiales indigo",
        ["mauve"] = "Initiales mauves",
        ["portrait"] = "Portrait aux cheveux longs",
        ["portrait2"] = "Portrait à lunettes"
    };

    public required string Nom { get; init; }
    public required string Email { get; init; }
    public required string Role { get; init; }
    public Psychiatre? Praticien { get; init; }
    public string? Telephone { get; init; }
    public string Onglet { get; init; } = "coordonnees";
    public string? Dialogue { get; init; }
    public CoordonneesProfil Contact { get; init; } = new();
    public MotDePasseProfil Securite { get; init; } = new();
}

public class CoordonneesProfil
{
    [Display(Name = "Téléphone professionnel")]
    [StringLength(20, ErrorMessage = "Le numéro est limité à 20 caractères.")]
    [DataType(DataType.PhoneNumber), RegularExpression(ReglesFormulaires.Telephone, ErrorMessage = ReglesFormulaires.AideTelephone)]
    public string? Telephone { get; set; }
}

public class MotDePasseProfil
{
    [Display(Name = "Mot de passe actuel"), DataType(DataType.Password)]
    [Required(ErrorMessage = "Saisissez votre mot de passe actuel.")]
    public string Actuel { get; set; } = "";

    [Display(Name = "Nouveau mot de passe"), DataType(DataType.Password)]
    [Required(ErrorMessage = "Saisissez un nouveau mot de passe.")]
    [RegularExpression(ReglesFormulaires.MotDePasse, ErrorMessage = ReglesFormulaires.AideMotDePasse)]
    [StringLength(128, MinimumLength = 8, ErrorMessage = "Utilisez entre 8 et 128 caractères.")]
    public string Nouveau { get; set; } = "";

    [Display(Name = "Confirmer le nouveau mot de passe"), DataType(DataType.Password)]
    [Required(ErrorMessage = "Confirmez votre nouveau mot de passe.")]
    [Compare(nameof(Nouveau), ErrorMessage = "Les deux mots de passe ne correspondent pas.")]
    public string Confirmation { get; set; } = "";
}
