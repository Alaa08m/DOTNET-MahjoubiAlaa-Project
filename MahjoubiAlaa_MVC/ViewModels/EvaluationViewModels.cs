using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace MahjoubiAlaa_MVC.ViewModels;

public class EvaluationFormViewModel
{
    public int ConsultationId { get; set; }
    public int EchelleId { get; set; }
    public int? EvaluationId { get; set; }

    [Required(ErrorMessage = "Saisissez un score entier.")]
    public int? Score { get; set; }

    [Display(Name = "Interprétation du psychiatre")]
    [StringLength(300, ErrorMessage = "Limitez l’interprétation à 300 caractères.")]
    public string? Interpretation { get; set; }

    [BindNever] public string Patient { get; set; } = "";
    [BindNever] public DateTime Date { get; set; }
    [BindNever] public string Nom { get; set; } = "";
    [BindNever] public int Minimum { get; set; }
    [BindNever] public int Maximum { get; set; }
    [BindNever] public bool Automatique { get; set; }
}

public record LigneEvaluation(int ConsultationId, DateTime Date, int EchelleId, string Nom,
    int Score, int Minimum, int Maximum, string? Interpretation);

public record EvaluationsSeance(int ConsultationId, int PatientId, bool EstReferent,
    List<LigneEvaluation> Lignes, List<SelectListItem> Disponibles);

public record HistoriqueEvaluations(int PatientId, string Patient, int? EchelleId,
    List<SelectListItem> Echelles, List<LigneEvaluation> Lignes, int Page, int Pages, int Total);

public record PointEvolution(int ConsultationId, DateTime Date, int Score, string Seance);
public record SerieEvolution(int Id, string Nom, int Minimum, int Maximum, List<PointEvolution> Points);
public record EvolutionScores(int PatientId, string Patient, int? EchelleId, List<SerieEvolution> Series);
