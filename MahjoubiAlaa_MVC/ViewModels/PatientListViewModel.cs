using MahjoubiAlaa_MVC.Entity;

namespace MahjoubiAlaa_MVC.ViewModels;

public class PatientListViewModel
{
    public List<Patient> Patients { get; set; } = new();
    public string? Recherche { get; set; }
    public bool AfficherArchives { get; set; }
    public int Page { get; set; } = 1;
    public int TotalPages { get; set; } = 1;
    public int TotalPatients { get; set; }
}