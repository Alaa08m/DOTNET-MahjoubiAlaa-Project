using MahjoubiAlaa_MVC.Entity;
using System.ComponentModel.DataAnnotations;

namespace MahjoubiAlaa_MVC.ViewModels;

public record LigneDiagnostic(bool Principal, string Code, string Libelle, string? Remarque);
public record ResumeDiagnostics(int ConsultationId, IReadOnlyList<LigneDiagnostic> Lignes);

public class DiagnosticsSeanceViewModel
{
    public int ConsultationId { get; set; }
    public string? Patient { get; set; }
    public DateTime Date { get; set; }
    public int? PrincipalId { get; set; }
    public List<ChoixDiagnostic> Choix { get; set; } = new();
    public IReadOnlyList<Diagnostic> Catalogue { get; set; } = Array.Empty<Diagnostic>();
}

public class ChoixDiagnostic
{
    public int DiagnosticId { get; set; }
    public bool Retenu { get; set; }

    [StringLength(300, ErrorMessage = "La remarque est limitée à 300 caractères.")]
    public string? Remarque { get; set; }
}
