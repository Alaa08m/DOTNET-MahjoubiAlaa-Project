using Microsoft.AspNetCore.Mvc.Rendering;

namespace MahjoubiAlaa_MVC.ViewModels;

public record PatientAnnuaire(int PatientId, string Nom, string Prenom, string Cin,
    DateTime DateNaissance, string? Telephone, bool Archive, string Referent);

public class PatientListViewModel
{
    public List<PatientAnnuaire> Patients { get; set; } = new();
    public string? Recherche { get; set; }
    public int? PsychiatreId { get; set; }
    public List<SelectListItem> Referents { get; set; } = new();
    public bool AfficherArchives { get; set; }
    public int Page { get; set; } = 1;
    public int TotalPages { get; set; } = 1;
    public int TotalPatients { get; set; }
}
