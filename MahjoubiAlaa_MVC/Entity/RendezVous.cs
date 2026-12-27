using System.ComponentModel.DataAnnotations;
using MahjoubiAlaa_MVC.Models;

namespace MahjoubiAlaa_MVC.Entity;

public class RendezVous
{
    public int RendezVousId { get; set; }

    [DataType(DataType.DateTime)]
    public DateTime DateHeure { get; set; }

    [Range(5, 240)]
    public int DureeMinutes { get; set; } = 30;

    public TypeSeance TypeSeance { get; set; }

    [StringLength(300)]
    public string? Motif { get; set; }

    public StatutRendezVous Statut { get; set; } = StatutRendezVous.Planifie;

    public int PatientId { get; set; }
    public Patient Patient { get; set; } = null!;

    public int PsychiatreId { get; set; }
    public Psychiatre Psychiatre { get; set; } = null!;

    public Consultation? Consultation { get; set; }
}