using MahjoubiAlaa_MVC.Models;

namespace MahjoubiAlaa_MVC.ViewModels;

// Les notes privées ne font pas partie de la réponse HTML de la fiche.
public record DetailSeance(int ConsultationId, int PatientId, string Patient, DateTime Date,
    TypeSeance TypeSeance, string? Motif, string? Humeur, NiveauRisque NiveauRisque,
    string? Observations, string? PlanSuite);
