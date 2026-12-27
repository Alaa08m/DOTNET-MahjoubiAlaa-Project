using System.ComponentModel.DataAnnotations;

namespace MahjoubiAlaa_MVC.ViewModels;

public class PatientFormViewModel
{
    public int PatientId { get; set; }

    [Required(ErrorMessage = "Le nom est obligatoire."), StringLength(100)]
    public string Nom { get; set; } = string.Empty;

    [Required(ErrorMessage = "Le prénom est obligatoire."), StringLength(100)]
    [Display(Name = "Prénom")]
    public string Prenom { get; set; } = string.Empty;

    [Required(ErrorMessage = "Le CIN est obligatoire."), StringLength(20)]
    public string Cin { get; set; } = string.Empty;

    [Required(ErrorMessage = "La date de naissance est obligatoire.")]
    [DataType(DataType.Date)]
    [DisplayFormat(DataFormatString = "{0:yyyy-MM-dd}", ApplyFormatInEditMode = true)]
    [Display(Name = "Date de naissance")]
    public DateTime? DateNaissance { get; set; }

    [StringLength(10)]
    public string? Sexe { get; set; }

    [Phone(ErrorMessage = "Numéro de téléphone invalide."), StringLength(20)]
    [Display(Name = "Téléphone")]
    public string? Telephone { get; set; }

    [StringLength(250)]
    public string? Adresse { get; set; }

    [StringLength(200)]
    [Display(Name = "Personne à contacter")]
    public string? PersonneAContacter { get; set; }

    [Required(ErrorMessage = "Choisissez le psychiatre référent.")]
    [Display(Name = "Psychiatre référent")]
    public int? PsychiatreId { get; set; }

    [Display(Name = "Consentement au traitement des données")]
    public bool ConsentementDonnees { get; set; }

    // Partie clinique : réservée au psychiatre
    [Display(Name = "Antécédents personnels")]
    public string? AntecedentsPersonnels { get; set; }

    [Display(Name = "Antécédents familiaux")]
    public string? AntecedentsFamiliaux { get; set; }

    public string? Allergies { get; set; }
}