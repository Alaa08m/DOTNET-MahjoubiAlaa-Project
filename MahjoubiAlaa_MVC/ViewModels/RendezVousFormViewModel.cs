using System.ComponentModel.DataAnnotations;
using MahjoubiAlaa_MVC.Models;

namespace MahjoubiAlaa_MVC.ViewModels;

public class RendezVousFormViewModel
{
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
    public TypeSeance TypeSeance { get; set; }

    [StringLength(300)]
    public string? Motif { get; set; }

    public StatutRendezVous Statut { get; set; } = StatutRendezVous.Planifie;
}