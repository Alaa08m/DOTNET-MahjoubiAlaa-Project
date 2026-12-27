using System.ComponentModel.DataAnnotations;

namespace MahjoubiAlaa_MVC.ViewModels;

public class PatientFormViewModel
{
    public int PatientId { get; set; }

    [Required(ErrorMessage = "Le nom est obligatoire."), StringLength(100, ErrorMessage = "Limitez ce champ à 100 caractères.")]
    public string Nom { get; set; } = string.Empty;

    [Required(ErrorMessage = "Le prénom est obligatoire."), StringLength(100, ErrorMessage = "Limitez ce champ à 100 caractères.")]
    [Display(Name = "Prénom")]
    public string Prenom { get; set; } = string.Empty;

    [Required(ErrorMessage = "Le CIN est obligatoire."), StringLength(20, ErrorMessage = "Limitez ce champ à 20 caractères.")]
    [Display(Name = "CIN")]
    public string Cin { get; set; } = string.Empty;

    [Required(ErrorMessage = "La date de naissance est obligatoire.")]
    [DataType(DataType.Date)]
    [DisplayFormat(DataFormatString = "{0:yyyy-MM-dd}", ApplyFormatInEditMode = true)]
    [Display(Name = "Date de naissance")]
    public DateTime? DateNaissance { get; set; }

    [StringLength(10, ErrorMessage = "Limitez ce champ à 10 caractères.")]
    [RegularExpression("^(Homme|Femme)$", ErrorMessage = "Choisissez une valeur dans la liste.")]
    public string? Sexe { get; set; }

    [DataType(DataType.PhoneNumber), RegularExpression(ReglesFormulaires.Telephone, ErrorMessage = ReglesFormulaires.AideTelephone), StringLength(20, ErrorMessage = "Limitez ce champ à 20 caractères.")]
    [Display(Name = "Téléphone")]
    public string? Telephone { get; set; }

    [StringLength(250, ErrorMessage = "Limitez ce champ à 250 caractères.")]
    public string? Adresse { get; set; }

    [StringLength(200, ErrorMessage = "Limitez ce champ à 200 caractères.")]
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
