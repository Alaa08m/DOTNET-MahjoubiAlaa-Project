using System.Linq.Expressions;
using System.Security.Claims;
using MahjoubiAlaa_MVC.Data;
using MahjoubiAlaa_MVC.Entity;
using MahjoubiAlaa_MVC.Models;
using MahjoubiAlaa_MVC.ViewModels;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using static MahjoubiAlaa_MVC.ViewModels.RubriqueDossier;

namespace MahjoubiAlaa_MVC.Services;

public class DossierPatientService(ApplicationDbContext db, UserManager<ApplicationUser> comptes)
{
    private static readonly Expression<Func<Entity.RendezVous, RendezVousPatient>> ResumeRdv =
        r => new RendezVousPatient(r.DateHeure, r.DureeMinutes, r.TypeSeance, r.Statut,
            r.PsychiatreId, r.Psychiatre.Prenom + " " + r.Psychiatre.Nom);

    public async Task<DossierPatientViewModel?> ChargerAsync(ClaimsPrincipal user, int id,
        RubriqueDossier onglet, int numero, bool? passes)
    {
        var psy = user.IsInRole(RolesCabinet.Psy);
        var userId = comptes.GetUserId(user);
        if (string.IsNullOrEmpty(userId)) return null;
        if (!psy && (!user.IsInRole(RolesCabinet.Admin) && !user.IsInRole(RolesCabinet.Accueil)
            || onglet is not (Fiche or RubriqueDossier.RendezVous))) return null;

        var patients = db.Patients.AsNoTracking().Where(p => p.PatientId == id);
        var rdv = db.RendezVous.AsNoTracking().Where(r => r.PatientId == id);
        if (psy)
        {
            patients = patients.Where(p => p.Psychiatre.UserId == userId);
            rdv = rdv.Where(r => r.Psychiatre.UserId == userId && r.Patient.Psychiatre.UserId == userId);
        }

        var patient = await patients.Select(p => new IdentitePatient(p.PatientId, p.Prenom + " " + p.Nom,
            p.DateNaissance, p.Cin, p.Sexe, p.Telephone, p.Adresse, p.PersonneAContacter,
            p.ConsentementDonnees, p.Archive, p.Psychiatre.Prenom + " " + p.Psychiatre.Nom)).SingleOrDefaultAsync();
        if (patient == null) return null;

        var maintenant = DateTime.Now;
        var prochain = await rdv.Where(r => r.DateHeure >= maintenant &&
                (r.Statut == StatutRendezVous.Planifie || r.Statut == StatutRendezVous.Confirme))
            .OrderBy(r => r.DateHeure).ThenBy(r => r.RendezVousId).Select(ResumeRdv).FirstOrDefaultAsync();

        // Le périmètre des séances est celui des rendez-vous du psychiatre connecté.
        var rdvIds = rdv.Select(r => r.RendezVousId);
        var seances = db.Consultations.AsNoTracking().Where(c => rdvIds.Contains(c.RendezVousId));
        var ids = seances.Select(c => c.ConsultationId);
        var diagnostics = db.ConsultationDiagnostics.AsNoTracking().Where(d => ids.Contains(d.ConsultationId));
        var ordonnances = db.Ordonnances.AsNoTracking().Where(o => ids.Contains(o.ConsultationId));

        ReperesPatient? clinique = null;
        if (psy)
        {
            var antecedents = await patients.Select(p => new { p.AntecedentsPersonnels,
                p.AntecedentsFamiliaux, p.Allergies }).SingleOrDefaultAsync();
            if (antecedents == null) return null;
            var diagnostic = await diagnostics.OrderByDescending(d => d.Consultation.Date)
                .ThenByDescending(d => d.ConsultationId).ThenByDescending(d => d.Principal)
                .ThenBy(d => d.DiagnosticId)
                .Select(d => d.Diagnostic.Code + " · " + d.Diagnostic.Libelle).FirstOrDefaultAsync();
            var ordonnance = await ordonnances.OrderByDescending(o => o.Date).ThenByDescending(o => o.OrdonnanceId)
                .Select(o => new { o.OrdonnanceId, o.Date }).FirstOrDefaultAsync();
            clinique = new ReperesPatient(antecedents.AntecedentsPersonnels, antecedents.AntecedentsFamiliaux,
                antecedents.Allergies, diagnostic, ordonnance?.OrdonnanceId, ordonnance?.Date);
        }

        var dossier = new DossierPatientViewModel
        {
            Patient = patient, Onglet = onglet, Clinique = clinique, Prochain = prochain
        };
        if (clinique?.DerniereOrdonnanceId is int derniere)
            dossier.DerniersMedicaments = await ordonnances.Where(o => o.OrdonnanceId == derniere)
                .SelectMany(o => o.OrdonnanceMedicaments).OrderBy(m => m.Medicament.Nom)
                .Select(m => m.Medicament.Nom).ToArrayAsync();

        if (onglet == RubriqueDossier.RendezVous)
        {
            dossier.Passes = passes ?? (prochain == null && await rdv.AnyAsync(r => r.DateHeure < maintenant));
            var plage = dossier.Passes ? rdv.Where(r => r.DateHeure < maintenant) : rdv.Where(r => r.DateHeure >= maintenant);
            var debut = dossier.Paginer(await plage.CountAsync(), numero);
            var tri = dossier.Passes ? plage.OrderByDescending(r => r.DateHeure) : plage.OrderBy(r => r.DateHeure);
            dossier.RendezVous = await tri.ThenBy(r => r.RendezVousId).Skip(debut)
                .Take(DossierPatientViewModel.TaillePage).Select(ResumeRdv).ToListAsync();
        }
        else if (psy && onglet != Fiche)
        {
            var evaluations = db.Evaluations.AsNoTracking().Where(e => ids.Contains(e.ConsultationId));
            await ChargerChronologieAsync(dossier, numero, seances, evaluations, diagnostics, ordonnances);
        }
        return dossier;
    }

    private static async Task ChargerChronologieAsync(DossierPatientViewModel dossier, int numero,
        IQueryable<Consultation> seances, IQueryable<Evaluation> evaluations,
        IQueryable<ConsultationDiagnostic> diagnostics, IQueryable<Ordonnance> ordonnances)
    {
        // UNION ALL des clés avant pagination. Les diagnostics sont datés par leur séance.
        var lignes = seances.Select(c => new { c.Date, Type = Seances, c.ConsultationId, Id = c.ConsultationId })
            .Concat(evaluations.Select(e => new { e.Date, Type = Evaluations, e.ConsultationId, Id = e.EvaluationId }))
            .Concat(ordonnances.Select(o => new { o.Date, Type = Ordonnances, o.ConsultationId, Id = o.OrdonnanceId }))
            .Concat(diagnostics.Select(d => new { d.Consultation.Date, Type = Diagnostics, d.ConsultationId, Id = d.DiagnosticId }));
        if (dossier.Onglet != Chronologie) lignes = lignes.Where(l => l.Type == dossier.Onglet);

        var debut = dossier.Paginer(await lignes.CountAsync(), numero);
        var page = await lignes.OrderByDescending(l => l.Date).ThenByDescending(l => l.ConsultationId)
            .ThenBy(l => l.Type).ThenByDescending(l => l.Id)
            .Skip(debut).Take(DossierPatientViewModel.TaillePage).ToListAsync();
        if (page.Count == 0) return;

        int[] Cles(RubriqueDossier type) => page.Where(l => l.Type == type).Select(l => l.Id).ToArray();
        var contenu = new Dictionary<(RubriqueDossier, int, int), EvenementPatient>();
        // Projections limitées à la page demandée, sans les notes privées.
        var consultations = Cles(Seances);
        if (consultations.Length > 0)
        {
            var liste = await seances.Where(c => consultations.Contains(c.ConsultationId))
                .Select(c => new { c.ConsultationId, c.Date, c.RendezVous.TypeSeance,
                    c.RendezVous.DureeMinutes, c.Observations, c.PlanSuite, c.Motif }).ToListAsync();
            foreach (var c in liste)
                contenu[(Seances, c.ConsultationId, c.ConsultationId)] = new(c.Date, Seances, c.ConsultationId,
                    c.TypeSeance == TypeSeance.Suivi ? "Consultation de suivi" : c.TypeSeance.Libelle(),
                    $"{c.Date:HH:mm} · {c.DureeMinutes} min" + (string.IsNullOrWhiteSpace(c.Motif) ? "" : $" · {c.Motif}"),
                    c.Observations, c.PlanSuite);
        }

        var scores = Cles(Evaluations);
        if (scores.Length > 0)
        {
            var liste = await evaluations.Where(e => scores.Contains(e.EvaluationId))
                .Select(e => new { e.EvaluationId, e.Date, e.ConsultationId, e.Echelle.Nom,
                    e.Score, e.Echelle.ScoreMin, e.Echelle.ScoreMax, e.Interpretation }).ToListAsync();
            foreach (var e in liste)
                contenu[(Evaluations, e.ConsultationId, e.EvaluationId)] = new(e.Date, Evaluations, e.ConsultationId,
                    "Évaluation · " + e.Nom, $"Score de {e.Score} · Échelle de {e.ScoreMin} à {e.ScoreMax}", e.Interpretation);
        }

        var prescriptions = Cles(Ordonnances);
        if (prescriptions.Length > 0)
        {
            var liste = await ordonnances.Where(o => prescriptions.Contains(o.OrdonnanceId))
                .Select(o => new { o.Date, o.ConsultationId, o.OrdonnanceId, o.Remarques,
                    Medicaments = o.OrdonnanceMedicaments.OrderBy(m => m.Medicament.Nom)
                        .Select(m => m.Medicament.Nom).ToList() }).ToListAsync();
            foreach (var o in liste)
                contenu[(Ordonnances, o.ConsultationId, o.OrdonnanceId)] = new(o.Date, Ordonnances, o.ConsultationId,
                    $"Ordonnance · ORD-{o.OrdonnanceId:D4}", string.Join(", ", o.Medicaments),
                    o.Remarques, OrdonnanceId: o.OrdonnanceId);
        }

        var diagnosticsIds = Cles(Diagnostics);
        if (diagnosticsIds.Length > 0)
        {
            var seancesIds = page.Where(l => l.Type == Diagnostics).Select(l => l.ConsultationId).ToArray();
            var liste = await diagnostics.Where(d => seancesIds.Contains(d.ConsultationId) && diagnosticsIds.Contains(d.DiagnosticId))
                .Select(d => new { d.Consultation.Date, d.ConsultationId, d.DiagnosticId, d.Principal,
                    d.Diagnostic.Code, d.Diagnostic.Libelle, d.Remarque }).ToListAsync();
            foreach (var d in liste)
                contenu[(Diagnostics, d.ConsultationId, d.DiagnosticId)] = new(d.Date, Diagnostics, d.ConsultationId,
                    d.Principal ? "Diagnostic principal" : "Diagnostic", d.Code + " · " + d.Libelle, d.Remarque);
        }
        foreach (var ligne in page)
            if (contenu.TryGetValue((ligne.Type, ligne.ConsultationId, ligne.Id), out var evenement))
                dossier.Evenements.Add(evenement);
    }
}
