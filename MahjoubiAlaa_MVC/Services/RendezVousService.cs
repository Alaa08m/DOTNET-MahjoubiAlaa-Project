using MahjoubiAlaa_MVC.Data;
using MahjoubiAlaa_MVC.Entity;
using MahjoubiAlaa_MVC.Models;
using Microsoft.EntityFrameworkCore;

namespace MahjoubiAlaa_MVC.Services;

public class RendezVousService
{
    private readonly ApplicationDbContext _context;

    public RendezVousService(ApplicationDbContext context)
    {
        _context = context;
    }

    // Durée du rendez-vous selon le type de séance (en minutes)
    public static int DureePourType(TypeSeance type) => type switch
    {
        TypeSeance.PremiereConsultation => 60,
        TypeSeance.Psychotherapie => 45,
        TypeSeance.Urgence => 30,
        _ => 30   // Suivi
    };

    // Statuts vers lesquels on peut passer depuis un statut donné
    public static StatutRendezVous[] StatutsSuivants(StatutRendezVous statut) => statut switch
    {
        StatutRendezVous.Planifie => new[] { StatutRendezVous.Confirme, StatutRendezVous.Termine,
                                             StatutRendezVous.Absent, StatutRendezVous.Annule },
        StatutRendezVous.Confirme => new[] { StatutRendezVous.Termine, StatutRendezVous.Absent,
                                             StatutRendezVous.Annule },
        _ => Array.Empty<StatutRendezVous>()
    };

    // Cherche un rendez-vous du même psychiatre qui chevauche le créneau demandé.
    // Les rendez-vous annulés ne bloquent pas le créneau.
    public async Task<RendezVous?> TrouverConflitAsync(int psychiatreId, DateTime debut, int dureeMinutes, int? ignorerId = null)
    {
        var fin = debut.AddMinutes(dureeMinutes);

        // Une séance peut commencer la veille ou se terminer après minuit.
        return await _context.RendezVous.AsNoTracking()
            .Where(r => r.PsychiatreId == psychiatreId
                     && r.Statut != StatutRendezVous.Annule
                     && r.DateHeure < fin && r.DateHeure.AddMinutes(r.DureeMinutes) > debut
                     && (ignorerId == null || r.RendezVousId != ignorerId))
            .OrderBy(r => r.DateHeure)
            .FirstOrDefaultAsync();
    }
}
