using MahjoubiAlaa_MVC.Data;
using MahjoubiAlaa_MVC.Models;
using MahjoubiAlaa_MVC.ViewModels;
using Microsoft.EntityFrameworkCore;

namespace MahjoubiAlaa_MVC.Services;

public class DashboardService(ApplicationDbContext db)
{
    public async Task<TableauAdministration> AdministrationAsync(DateTime jour)
    {
        var debut = new DateTime(jour.Year, jour.Month, 1).AddMonths(-5);
        var fin = jour.AddDays(1);

        // Une séance compte à sa date de réalisation. Chaque versement compte au jour de l'encaissement.
        var seances = await db.Consultations.AsNoTracking()
            .Where(c => c.Date >= debut && c.Date < fin)
            .GroupBy(c => new { c.Date.Year, c.Date.Month })
            .Select(g => new { g.Key.Year, g.Key.Month, Nombre = g.Count() })
            .ToListAsync();
        var recettes = await db.Paiements.AsNoTracking()
            .Where(p => p.Date >= debut && p.Date < fin)
            .GroupBy(p => new { p.Date.Year, p.Date.Month })
            .Select(g => new { g.Key.Year, g.Key.Month, Montant = g.Sum(p => p.Montant) })
            .ToListAsync();

        // Conserver les mois sans activité, y compris lors d'un changement d'année.
        var activite = new List<ActiviteMois>();
        for (int i = 0; i < 6; i++)
        {
            var mois = debut.AddMonths(i);
            var nombre = seances.FirstOrDefault(s => s.Year == mois.Year && s.Month == mois.Month)?.Nombre ?? 0;
            var montant = recettes.FirstOrDefault(r => r.Year == mois.Year && r.Month == mois.Month)?.Montant ?? 0m;
            activite.Add(new ActiviteMois(mois, nombre, montant));
        }

        var actifs = await db.Users.AsNoTracking().CountAsync(u => u.Actif);
        // L'accueil ne reprend ni l'identité du patient ni l'adresse IP du journal.
        var derniers = await db.AuditLogs.AsNoTracking()
            .OrderByDescending(a => a.Date).ThenByDescending(a => a.AuditLogId)
            .Take(3)
            .Select(a => new EvenementAccueil(a.Date, a.Action, a.Entite, a.Compte))
            .ToListAsync();

        return new TableauAdministration(jour, activite, await FacturesAsync(),
            await PlanningAsync(jour, null), actifs, derniers);
    }

    // Les statuts sont tenus à jour par FactureService à l'émission puis à chaque paiement.
    private async Task<FacturesOuvertes> FacturesAsync()
    {
        var totaux = await db.Factures.AsNoTracking()
            .Where(f => f.Statut == "Impayee" || f.Statut == "Partielle")
            .GroupBy(f => f.Statut)
            .Select(g => new { Statut = g.Key, Nombre = g.Count() })
            .ToDictionaryAsync(g => g.Statut, g => g.Nombre);
        return new FacturesOuvertes(totaux.GetValueOrDefault("Impayee"), totaux.GetValueOrDefault("Partielle"));
    }

    public async Task<TableauAccueil> AccueilAsync(DateTime jour) =>
        new(await PlanningAsync(jour, null), await FacturesAsync());

    private async Task<PlanningDuJour> PlanningAsync(DateTime jour, string? psychiatreUserId)
    {
        var fin = jour.AddDays(1);
        var query = db.RendezVous.AsNoTracking().Where(r => r.DateHeure >= jour && r.DateHeure < fin
            && r.Statut != StatutRendezVous.Annule && r.Statut != StatutRendezVous.Absent);
        if (psychiatreUserId != null)
            query = query.Where(r => r.Psychiatre.UserId == psychiatreUserId);

        var lignes = await query.OrderBy(r => r.DateHeure).ThenBy(r => r.RendezVousId)
            .Select(r => new RendezVousDuJour(r.RendezVousId, r.DateHeure,
                r.Patient.Prenom + " " + r.Patient.Nom,
                r.Psychiatre.Prenom + " " + r.Psychiatre.Nom, r.Statut,
                psychiatreUserId != null && r.Consultation != null ? (int?)r.Consultation.ConsultationId : null,
                r.TypeSeance, r.DureeMinutes))
            .ToListAsync();
        return new PlanningDuJour(jour, lignes, psychiatreUserId != null);
    }

    public async Task<TableauPsychiatre> PsychiatreAsync(string userId, DateTime jour, int pageSuivi)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(userId);
        var actifs = await db.Patients.AsNoTracking()
            .CountAsync(p => !p.Archive && p.Psychiatre.UserId == userId);

        return new TableauPsychiatre(await PlanningAsync(jour, userId), actifs, await SuiviAsync(userId, pageSuivi));
    }

    public async Task<SuiviPrioritaire> SuiviAsync(string userId, int pageSuivi, string? recherche = null)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(userId);
        const int taille = 6;
        // Uniquement les patients suivis et les séances du praticien connecté.
        // Un risque ancien disparaît dès qu'une séance plus récente indique un autre niveau.
        var seances = db.Consultations.AsNoTracking()
            .Where(c => c.RendezVous.Psychiatre.UserId == userId);
        var suivi = seances.Where(c => !c.RendezVous.Patient.Archive
            && c.RendezVous.Patient.Psychiatre.UserId == userId
            && c.NiveauRisque == NiveauRisque.Eleve
            && !seances.Any(s => s.RendezVous.PatientId == c.RendezVous.PatientId
                && (s.Date > c.Date || (s.Date == c.Date && s.ConsultationId > c.ConsultationId))));

        recherche = recherche?.Trim();
        foreach (var mot in ListesHorizon.Mots(recherche))
        {
            int.TryParse(mot.TrimStart('#'), out var dossier);
            suivi = suivi.Where(c => c.RendezVous.PatientId == dossier
                || EF.Functions.Collate(c.RendezVous.Patient.Prenom + " " + c.RendezVous.Patient.Nom,
                    ListesHorizon.Collation).Contains(mot));
        }

        var nombre = await suivi.CountAsync();
        int pages = Math.Max(1, (int)Math.Ceiling(nombre / (double)taille));
        int page = Math.Clamp(pageSuivi, 1, pages);
        var patients = await suivi.OrderByDescending(c => c.Date).ThenByDescending(c => c.ConsultationId)
            .Skip((page - 1) * taille).Take(taille)
            .Select(c => new PatientASuivre(c.RendezVous.PatientId,
                c.RendezVous.Patient.Prenom + " " + c.RendezVous.Patient.Nom, c.Date))
            .ToListAsync();

        return new SuiviPrioritaire(patients, nombre, page, pages, recherche);
    }
}
