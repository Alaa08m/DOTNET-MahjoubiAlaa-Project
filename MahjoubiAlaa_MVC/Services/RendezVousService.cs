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
        var jour = debut.Date;
        var lendemain = jour.AddDays(1);

        var rdvsDuJour = await _context.RendezVous
            .Where(r => r.PsychiatreId == psychiatreId
                     && r.Statut != StatutRendezVous.Annule
                     && r.DateHeure >= jour && r.DateHeure < lendemain
                     && (ignorerId == null || r.RendezVousId != ignorerId))
            .ToListAsync();

        // Deux créneaux se chevauchent si chacun commence avant la fin de l'autre
        return rdvsDuJour.FirstOrDefault(r =>
            debut < r.DateHeure.AddMinutes(r.DureeMinutes) && fin > r.DateHeure);
    }
}