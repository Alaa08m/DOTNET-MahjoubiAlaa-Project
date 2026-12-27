using System.ComponentModel.DataAnnotations;
using MahjoubiAlaa_MVC.Models;

namespace MahjoubiAlaa_MVC.Entity;

public class Consultation
{
    public int ConsultationId { get; set; }

    [DataType(DataType.DateTime)]
    public DateTime Date { get; set; }

    [StringLength(300)]
    public string? Motif { get; set; }

    public string? Observations { get; set; }

    [StringLength(100)]
    public string? Humeur { get; set; }

    public NiveauRisque NiveauRisque { get; set; } = NiveauRisque.Faible;

    public string? PlanSuite { get; set; }

    public string? NotesPrivees { get; set; }

    public int RendezVousId { get; set; }
    public RendezVous RendezVous { get; set; } = null!;
}