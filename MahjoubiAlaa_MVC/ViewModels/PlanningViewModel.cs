using MahjoubiAlaa_MVC.Entity;

namespace MahjoubiAlaa_MVC.ViewModels;

public class PlanningViewModel
{
    public DateTime Date { get; set; }
    public int? PsychiatreId { get; set; }
    public List<RendezVous> RendezVous { get; set; } = new();
    public HashSet<int> AvecSeance { get; set; } = new();
}
