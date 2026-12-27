using System.Globalization;
using System.Linq.Expressions;
using System.Security.Claims;
using System.Text.RegularExpressions;
using MahjoubiAlaa_MVC.Data;
using MahjoubiAlaa_MVC.Entity;
using MahjoubiAlaa_MVC.Models;
using MahjoubiAlaa_MVC.ViewModels;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace MahjoubiAlaa_MVC.Services;

public class FactureService(ApplicationDbContext db, UserManager<ApplicationUser> users, AuditService audit)
{
    private const int TaillePage = 15;

    // Ne pas charger les observations, diagnostics ou notes privées dans le module de facturation.
    private static readonly Expression<Func<Consultation, SeanceFacturable>> Seance =
        c => new SeanceFacturable(c.ConsultationId, c.Date, c.RendezVous.PatientId,
            c.RendezVous.Patient.Prenom + " " + c.RendezVous.Patient.Nom,
            c.RendezVous.Psychiatre.Prenom + " " + c.RendezVous.Psychiatre.Nom,
            c.RendezVous.Psychiatre.TarifSeance);

    private static readonly Expression<Func<Facture, ResumeFacture>> Resume =
        f => new ResumeFacture(f.FactureId, f.Date, f.Consultation.Date,
            f.Patient.Prenom + " " + f.Patient.Nom,
            f.Consultation.RendezVous.Psychiatre.Prenom + " " + f.Consultation.RendezVous.Psychiatre.Nom,
            f.Montant, f.Remise, f.Total, f.Paiements.Sum(p => (decimal?)p.Montant) ?? 0m, f.Statut) { PatientId = f.PatientId };

    private IQueryable<Facture> Accessibles(ClaimsPrincipal user)
    {
        var query = db.Factures.AsNoTracking();
        if (user.IsInRole("Administrateur") || user.IsInRole("Secretaire")) return query;
        var userId = users.GetUserId(user);
        if (!user.IsInRole("Psychiatre") || string.IsNullOrEmpty(userId)) return query.Where(f => false);
        return query.Where(f => f.Consultation.RendezVous.Psychiatre.UserId == userId);
    }

    private IQueryable<Consultation> Terminees() =>
        db.Consultations.AsNoTracking().Where(c => c.RendezVous.Statut == StatutRendezVous.Termine);

    public Task<int?> SeanceDuRendezVousAsync(int rendezVousId) =>
        Terminees().Where(c => c.RendezVousId == rendezVousId)
            .Select(c => (int?)c.ConsultationId).SingleOrDefaultAsync();

    public Task<SeanceFacturable?> ChargerSeanceAsync(int id) =>
        Terminees().Where(c => c.ConsultationId == id).Select(Seance).SingleOrDefaultAsync();

    public Task<int?> FactureExistanteAsync(int id) =>
        db.Factures.Where(f => f.ConsultationId == id).OrderBy(f => f.FactureId)
            .Select(f => (int?)f.FactureId).FirstOrDefaultAsync();

    private IQueryable<Patient> PatientsDuFiltre(FiltreFactures filtre)
    {
        var patients = db.Patients.AsNoTracking();
        if (filtre.PatientId.HasValue) patients = patients.Where(p => p.PatientId == filtre.PatientId.Value);
        foreach (var mot in ListesHorizon.Mots(filtre.Recherche))
            patients = patients.Where(p => EF.Functions.Collate(p.Prenom + " " + p.Nom + " " + p.Cin,
                ListesHorizon.Collation).Contains(mot));
        return patients;
    }

    public async Task<JournalFactures> JournalAsync(ClaimsPrincipal user, FiltreFactures filtre, bool aFacturer)
    {
        var patients = PatientsDuFiltre(filtre).Select(p => p.PatientId);
        var debut = filtre.Debut?.Date;
        var fin = filtre.Fin?.Date;
        var borne = fin.HasValue && fin.Value < DateTime.MaxValue.Date ? fin.Value.AddDays(1) : (DateTime?)null;

        if (aFacturer)
        {
            if (!user.IsInRole("Administrateur") && !user.IsInRole("Secretaire"))
                return new JournalFactures(filtre, true, 1, 0, [], []);
            var query = Terminees().Where(c => patients.Contains(c.RendezVous.PatientId)
                && !db.Factures.Any(f => f.ConsultationId == c.ConsultationId));
            if (debut.HasValue) query = query.Where(c => c.Date >= debut.Value);
            if (borne.HasValue) query = query.Where(c => c.Date < borne.Value);

            int nombre = await query.CountAsync();
            int pages = Paginer(filtre, nombre);
            var seances = await query.OrderByDescending(c => c.Date).ThenByDescending(c => c.ConsultationId)
                .Skip((filtre.Numero - 1) * TaillePage).Take(TaillePage).Select(Seance).ToListAsync();
            if (filtre.PatientId.HasValue && seances.Count > 0)
                await audit.LireAsync(filtre.PatientId.Value, "Facturation");
            return new JournalFactures(filtre, true, pages, nombre, [], seances);
        }
        else
        {
            var reference = filtre.Recherche?.Trim();
            var query = Accessibles(user);
            if (reference != null
                && reference.StartsWith("FAC-", StringComparison.OrdinalIgnoreCase)
                && int.TryParse(reference[4..], out var id))
            {
                query = query.Where(f => f.FactureId == id);
                if (filtre.PatientId.HasValue) query = query.Where(f => f.PatientId == filtre.PatientId.Value);
            }
            else
            {
                query = query.Where(f => patients.Contains(f.PatientId));
            }
            if (debut.HasValue) query = query.Where(f => f.Date >= debut.Value);
            if (borne.HasValue) query = query.Where(f => f.Date < borne.Value);
            if (!string.IsNullOrEmpty(filtre.Statut)) query = query.Where(f => f.Statut == filtre.Statut);

            int nombre = await query.CountAsync();
            int pages = Paginer(filtre, nombre);
            var factures = await query.OrderByDescending(f => f.Date).ThenByDescending(f => f.FactureId)
                .Skip((filtre.Numero - 1) * TaillePage).Take(TaillePage).Select(Resume).ToListAsync();
            if (filtre.PatientId.HasValue && factures.Count > 0)
                await audit.LireAsync(filtre.PatientId.Value, "Facturation");
            return new JournalFactures(filtre, false, pages, nombre, factures, []);
        }
    }

    private static int Paginer(FiltreFactures filtre, int nombre)
    {
        var pages = Math.Max(1, (int)Math.Ceiling(nombre / (double)TaillePage));
        filtre.Numero = Math.Clamp(filtre.Numero, 1, pages);
        return pages;
    }

    public async Task<DetailFacture?> DetailsAsync(ClaimsPrincipal user, int id, SaisiePaiement? saisie = null)
    {
        var facture = await Accessibles(user).Where(f => f.FactureId == id).Select(Resume).SingleOrDefaultAsync();
        if (facture == null) return null;
        var lignes = await db.Paiements.AsNoTracking().Where(p => p.FactureId == id)
            .OrderBy(p => p.Date).ThenBy(p => p.PaiementId)
            .Select(p => new LignePaiement(p.PaiementId, p.Date, p.ModePaiement, p.Montant)).ToListAsync();
        var recu = lignes.Sum(p => p.Montant);
        facture = facture with { Verse = recu, Statut = Statut(facture.Total, recu) };
        saisie ??= new SaisiePaiement { NombrePaiements = lignes.Count };
        return new DetailFacture(facture, lignes, saisie);
    }

    // Les deux séparateurs décimaux sont acceptés. Refuser les milliers et les arrondis implicites.
    public static bool LireMontant(string? texte, out decimal montant)
    {
        montant = 0m;
        var valeur = texte?.Trim().Replace(',', '.');
        return valeur != null && Regex.IsMatch(valeur, @"^[0-9]{1,7}(\.[0-9]{1,2})?$")
            && decimal.TryParse(valeur, NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out montant)
            && montant <= 1000000m;
    }

    private static string Statut(decimal total, decimal verse) =>
        verse >= total ? "Payee" : verse > 0m ? "Partielle" : "Impayee";

    public async Task<(int? Id, string? Erreur)> EmettreAsync(int consultationId, decimal tarifAffiche, decimal remise)
    {
        await using var transaction = await db.Database.BeginTransactionAsync(System.Data.IsolationLevel.RepeatableRead);
        // Deux demandes pour la même séance doivent aboutir à la même facture.
        await db.Database.ExecuteSqlInterpolatedAsync(
            $"SELECT ConsultationId FROM [Consultations] WITH (UPDLOCK) WHERE ConsultationId = {consultationId}");

        var seance = await ChargerSeanceAsync(consultationId);
        if (seance == null) return (null, "La séance n’est plus disponible.");
        var existante = await FactureExistanteAsync(consultationId);
        if (existante.HasValue) return (existante, "Cette séance est déjà facturée.");
        if (seance.Tarif != tarifAffiche) return (null, "Le tarif a changé. Actualisez la page avant de confirmer.");
        if (seance.Tarif <= 0m) return (null, "Renseignez un tarif positif dans la fiche du psychiatre.");
        if (remise < 0m || remise > seance.Tarif) return (null, "La remise doit être comprise entre zéro et le tarif.");

        var facture = new Facture
        {
            ConsultationId = seance.Id, PatientId = seance.PatientId, Date = DateTime.Now,
            Montant = seance.Tarif, Remise = remise, Total = seance.Tarif - remise,
            Statut = Statut(seance.Tarif - remise, 0m)
        };
        db.Factures.Add(facture);
        audit.Ajouter(facture.PatientId, "Création", "Facture");
        await db.SaveChangesAsync();
        await transaction.CommitAsync();
        return (facture.FactureId, null);
    }

    public async Task<string?> EncaisserAsync(int id, decimal montant, ModePaiement mode, int nombrePaiements)
    {
        await using var transaction = await db.Database.BeginTransactionAsync();
        // Sérialiser les encaissements de la même facture avant de relire son solde.
        var facture = await db.Factures
            .FromSqlInterpolated($"SELECT * FROM [Factures] WITH (UPDLOCK) WHERE FactureId = {id}")
            .SingleOrDefaultAsync();
        if (facture == null) return "Facture introuvable.";
        var montants = await db.Paiements.Where(p => p.FactureId == id).Select(p => p.Montant).ToListAsync();
        if (montants.Count != nombrePaiements)
            return "Un règlement a déjà été enregistré entre-temps. Vérifiez le solde avant de continuer.";

        var verse = montants.Sum();
        var solde = facture.Total - verse;
        if (solde <= 0m) return "Cette facture est déjà soldée.";
        if (montant <= 0m || montant > solde)
            return $"Le montant doit être positif et ne pas dépasser {AffichageFacture.Dh(solde)}.";
        if (!Enum.IsDefined(mode)) return "Mode de paiement inconnu.";

        db.Paiements.Add(new Paiement { FactureId = id, Date = DateTime.Now, Montant = montant, ModePaiement = mode });
        facture.Statut = Statut(facture.Total, verse + montant);
        audit.Ajouter(facture.PatientId, "Création", "Paiement");
        await db.SaveChangesAsync();
        await transaction.CommitAsync();
        return null;
    }
}
