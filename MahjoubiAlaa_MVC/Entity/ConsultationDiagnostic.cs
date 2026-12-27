using System.ComponentModel.DataAnnotations;

namespace MahjoubiAlaa_MVC.Entity;

// Table d'association N-N : Consultation <-> Diagnostic
public class ConsultationDiagnostic
{
    public int ConsultationId { get; set; }
    public Consultation Consultation { get; set; } = null!;

    public int DiagnosticId { get; set; }
    public Diagnostic Diagnostic { get; set; } = null!;

    [StringLength(300)]
    public string? Remarque { get; set; }

    public bool Principal { get; set; }
}