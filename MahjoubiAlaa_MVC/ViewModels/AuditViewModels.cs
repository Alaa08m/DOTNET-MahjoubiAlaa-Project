using System.ComponentModel.DataAnnotations;

namespace MahjoubiAlaa_MVC.ViewModels;

public class FiltreAudit
{
    [StringLength(256)]
    public string? Recherche { get; set; }
    public string? Role { get; set; }
    public string? Operation { get; set; }
    public string? Rubrique { get; set; }
    public DateTime? Debut { get; set; }
    public DateTime? Fin { get; set; }
    public int Numero { get; set; } = 1;
}

public record LigneAudit(DateTime Date, string? Compte, string? Role, string Action,
    string? Entite, int? PatientId, string? Patient, string? AdresseIp);

public record ListeAudit(FiltreAudit Filtre, List<LigneAudit> Lignes, List<string> Rubriques,
    int Total, int Pages);
