using System.ComponentModel.DataAnnotations;

namespace MahjoubiAlaa_MVC.Entity;

[Microsoft.EntityFrameworkCore.Index(nameof(Date), nameof(AuditLogId))]
public class AuditLog
{
    public int AuditLogId { get; set; }

    public DateTime Date { get; set; } = DateTime.Now;

    [Required, StringLength(100)]
    public string Action { get; set; } = string.Empty;       // ex : Consultation, Modification

    [StringLength(100)]
    public string? Entite { get; set; }                      // ex : Patient, Consultation

    [StringLength(50)]
    public string? AdresseIp { get; set; }

    // Qui a fait l'action (compte Identity)
    public string? UserId { get; set; }

    // Conserver l'identité affichée et le rôle au moment de l'action.
    [StringLength(256)]
    public string? Compte { get; set; }

    [StringLength(32)]
    public string? RoleUtilisateur { get; set; }

    // Quel dossier patient est concerné (facultatif)
    public int? PatientId { get; set; }
    public Patient? Patient { get; set; }
}
