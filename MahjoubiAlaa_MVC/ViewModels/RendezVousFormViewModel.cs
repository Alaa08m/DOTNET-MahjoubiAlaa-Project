using System.ComponentModel.DataAnnotations;
using MahjoubiAlaa_MVC.Models;

namespace MahjoubiAlaa_MVC.ViewModels;

public class RendezVousFormViewModel
{
    // Contexte du planning, distinct des valeurs modifiables du rendez-vous.
    public DateTime? DatePlanning { get; set; }
    public int? Praticien { get; set; }
    public StatutRendezVous? Filtre { get; set; }

    public object RetourAuPlanning() => new
    {
        date = DatePlanning?.ToString("yyyy-MM-dd"),
        psychiatreId = Praticien,
        filtre = Filtre
    };

    public int RendezVousId { get; set; }

    [Required(ErrorMessage = "Choisissez un patient.")]
    [Display(Name = "Patient")]
    public int? PatientId { get; set; }

    [Required(ErrorMessage = "Choisissez un psychiatre.")]
    [Display(Name = "Psychiatre")]
    public int? PsychiatreId { get; set; }

    [Required(ErrorMessage = "La date et l'heure sont obligatoires.")]
    [DataType(DataType.DateTime)]
    [DisplayFormat(DataFormatString = "{0:yyyy-MM-ddTHH:mm}", ApplyFormatInEditMode = true)]
    [Display(Name = "Date et heure")]
    public DateTime? DateHeure { get; set; }

    [Display(Name = "Type de séance")]
    [EnumDataType(typeof(TypeSeance), ErrorMessage = "Sélectionnez un type de séance valide.")]
    public TypeSeance TypeSeance { get; set; }

    [StringLength(300, ErrorMessage = "Limitez ce champ à 300 caractères.")]
    public string? Motif { get; set; }
}
