using System.Linq.Expressions;
using System.Security.Claims;
using MahjoubiAlaa_MVC.Data;
using MahjoubiAlaa_MVC.Entity;
using MahjoubiAlaa_MVC.ViewModels;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace MahjoubiAlaa_MVC.Services;

public class OrdonnanceService(ApplicationDbContext db, UserManager<ApplicationUser> users)
{
    public IQueryable<Consultation> SeancesDuPraticien(ClaimsPrincipal user)
    {
        var userId = users.GetUserId(user);
        if (!user.IsInRole("Psychiatre") || string.IsNullOrEmpty(userId))
            return db.Consultations.Where(c => false);
        return db.Consultations.Where(c => c.RendezVous.Psychiatre.UserId == userId);
    }

    public IQueryable<Ordonnance> Accessibles(ClaimsPrincipal user)
    {
        if (user.IsInRole("Psychiatre"))
        {
            var seances = SeancesDuPraticien(user).Select(c => c.ConsultationId);
            return db.Ordonnances.Where(o => seances.Contains(o.ConsultationId));
        }

        if (user.IsInRole("Secretaire")) return db.Ordonnances.AsNoTracking();
        return db.Ordonnances.Where(o => false);
    }

    public static readonly Expression<Func<Ordonnance, LigneOrdonnanceListe>> Resume =
        o => new LigneOrdonnanceListe(o.OrdonnanceId, o.Date,
            o.Consultation.RendezVous.Patient.Prenom + " " + o.Consultation.RendezVous.Patient.Nom,
            o.Consultation.RendezVous.Psychiatre.Prenom + " " + o.Consultation.RendezVous.Psychiatre.Nom,
            o.OrdonnanceMedicaments.Count);

    public async Task<bool> ChargerFormulaireAsync(ClaimsPrincipal user, OrdonnanceFormViewModel model)
    {
        var seance = await SeancesDuPraticien(user)
            .Where(c => c.ConsultationId == model.ConsultationId)
            .Select(c => new { c.Date, c.RendezVous.Patient.Nom, c.RendezVous.Patient.Prenom })
            .SingleOrDefaultAsync();
        if (seance == null) return false;

        model.Patient = $"{seance.Prenom} {seance.Nom}";
        model.DateSeance = seance.Date;
        var catalogue = await db.Medicaments.AsNoTracking().OrderBy(m => m.Nom)
            .ThenBy(m => m.Dosage).ThenBy(m => m.Forme).ToListAsync();
        model.Catalogue = catalogue.Select(m => new ChoixMedicament(m.MedicamentId,
            string.Join(" · ", new[] { m.Nom, m.Dosage, m.Forme }.Where(s => !string.IsNullOrWhiteSpace(s))),
            m.ClasseTherapeutique)).ToList();
        return true;
    }

    // L'alerte compare les classes enregistrées au catalogue. Elle ne calcule pas les interactions.
    public static void DetecterClassesCommunes(OrdonnanceFormViewModel model)
    {
        var ids = model.Lignes.Select(l => l.MedicamentId!.Value).ToHashSet();
        var groupes = model.Catalogue.Where(m => ids.Contains(m.Id))
            .GroupBy(m => m.Classe.Trim(), StringComparer.OrdinalIgnoreCase)
            .Where(g => g.Count() > 1);
        foreach (var groupe in groupes)
            model.Alertes.Add($"{groupe.Key} — {string.Join(", ", groupe.Select(m => m.Libelle))}");

        if (model.Alertes.Count > 0)
            model.SelectionAConfirmer = string.Join(",", ids.OrderBy(id => id));
    }

    public void Appliquer(Ordonnance ordonnance, OrdonnanceFormViewModel model)
    {
        ordonnance.Remarques = model.Remarques?.Trim();
        var existantes = ordonnance.OrdonnanceMedicaments.ToDictionary(l => l.MedicamentId);
        foreach (var saisie in model.Lignes)
        {
            int id = saisie.MedicamentId!.Value;
            if (!existantes.Remove(id, out var ligne))
            {
                ligne = new OrdonnanceMedicament { MedicamentId = id };
                ordonnance.OrdonnanceMedicaments.Add(ligne);
            }
            ligne.Posologie = saisie.Posologie.Trim();
            ligne.Duree = saisie.Duree.Trim();
            ligne.Instructions = saisie.Instructions?.Trim();
        }
        // Les clés composées des lignes conservées restent inchangées.
        db.OrdonnanceMedicaments.RemoveRange(existantes.Values);
    }
}
