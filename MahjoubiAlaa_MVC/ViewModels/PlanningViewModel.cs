using MahjoubiAlaa_MVC.Models;

namespace MahjoubiAlaa_MVC.ViewModels;

// Le planning ne transporte ni le dossier clinique du patient ni ses coordonnées.
public record RendezVousPlanning(int RendezVousId, DateTime DateHeure, int DureeMinutes,
    TypeSeance TypeSeance, StatutRendezVous Statut, string Patient, string Psychiatre, string? Motif);

public class PlanningViewModel
{
    public DateTime Date { get; set; }
    public bool CreationPossible { get; set; }
    public Models.StatutRendezVous? Filtre { get; set; }
    public DateTime Lundi => Date.AddDays(-(((int)Date.DayOfWeek + 6) % 7));
    public DateTime FinSemaineExclusive => Lundi.AddDays(Math.Min(7, (DateTime.MaxValue.Date - Lundi).Days));
    public GrilleSemaine Grille { get; set; } = null!;
    public int? PsychiatreId { get; set; }
    public List<RendezVousPlanning> RendezVous { get; set; } = new();

    // La présence d'une clé indique une séance. Seul le psychiatre reçoit son identifiant.
    public Dictionary<int, int?> SeancesParRendezVous { get; set; } = new();
}
