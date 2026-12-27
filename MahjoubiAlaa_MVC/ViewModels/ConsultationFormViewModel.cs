using System.ComponentModel.DataAnnotations;
using MahjoubiAlaa_MVC.Models;

namespace MahjoubiAlaa_MVC.ViewModels;

public class ConsultationFormViewModel
{
    public int ConsultationId { get; set; }
    public int RendezVousId { get; set; }
    public int PatientId { get; set; }

    [StringLength(300)]
    public string? Motif { get; set; }

    [Required(ErrorMessage = "Les observations cliniques sont obligatoires.")]
    [Display(Name = "Observations cliniques")]
    public string Observations { get; set; } = string.Empty;

    [StringLength(100)]
    public string? Humeur { get; set; }

    [Display(Name = "Niveau de risque")]
    public NiveauRisque NiveauRisque { get; set; } = NiveauRisque.Faible;

    [Display(Name = "Plan de suite")]
    public string? PlanSuite { get; set; }

    [Display(Name = "Notes privées")]
    public string? NotesPrivees { get; set; }
}
