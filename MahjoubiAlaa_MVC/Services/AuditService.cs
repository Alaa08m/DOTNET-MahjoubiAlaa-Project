using System.Security.Claims;
using MahjoubiAlaa_MVC.Data;
using MahjoubiAlaa_MVC.Entity;
using Microsoft.EntityFrameworkCore;

namespace MahjoubiAlaa_MVC.Services;

public class AuditService(ApplicationDbContext db, IHttpContextAccessor accessor)
{
    // Uniquement des libellés internes. Aucun champ médical ni contenu de formulaire.
    private AuditLog Evenement(string action, string entite)
    {
        var http = accessor.HttpContext ?? throw new InvalidOperationException("Requête absente.");
        var user = http.User;
        var ip = http.Connection.RemoteIpAddress;
        return new AuditLog
        {
            Date = DateTime.Now,
            UserId = user.FindFirstValue(ClaimTypes.NameIdentifier)
                ?? throw new InvalidOperationException("Compte non identifié."),
            Compte = user.Identity?.Name,
            RoleUtilisateur = user.FindFirstValue(ClaimTypes.Role),
            AdresseIp = ip?.IsIPv4MappedToIPv6 == true ? ip.MapToIPv4().ToString() : ip?.ToString(),
            Action = action,
            Entite = entite
        };
    }

    // EF attribue le nouvel identifiant au patient et à son événement dans la même transaction.
    public void CreationPatient(Patient patient)
    {
        var ligne = Evenement("Création", "Dossier patient");
        ligne.Patient = patient;
        db.AuditLogs.Add(ligne);
    }

    // L'appelant enregistre ensemble le changement et sa trace.
    public void Ajouter(int patientId, string action, string entite)
    {
        var ligne = Evenement(action, entite);
        ligne.PatientId = patientId;
        db.AuditLogs.Add(ligne);
    }

    // Appelé après avoir contrôlé les droits d'accès et trouvé la fiche.
    public async Task LireAsync(int patientId, string entite)
    {
        Ajouter(patientId, "Consultation", entite);
        await db.SaveChangesAsync();
    }

    private Task<int> PatientDeSeanceAsync(int consultationId) =>
        db.Consultations.Where(c => c.ConsultationId == consultationId)
            .Select(c => c.RendezVous.PatientId).SingleAsync();

    public async Task LireSeanceAsync(int consultationId, string entite) =>
        await LireAsync(await PatientDeSeanceAsync(consultationId), entite);

    public async Task AjouterPourSeanceAsync(int consultationId, string action, string entite) =>
        Ajouter(await PatientDeSeanceAsync(consultationId), action, entite);
}
