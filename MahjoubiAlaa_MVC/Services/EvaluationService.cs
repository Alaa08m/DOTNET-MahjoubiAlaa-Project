using MahjoubiAlaa_MVC.Data;
using MahjoubiAlaa_MVC.Entity;
using MahjoubiAlaa_MVC.ViewModels;
using MahjoubiAlaa_MVC.Models;
using Microsoft.EntityFrameworkCore;

namespace MahjoubiAlaa_MVC.Services;

public class EvaluationService(ApplicationDbContext db)
{
    // Source des seuils indicatifs PHQ-9 et GAD-7
    // https://www.ncbi.nlm.nih.gov/books/NBK576399/table/article-131527.table24/
    public static int? MaximumStandard(string nom) => nom.Trim().ToUpperInvariant() switch
    {
        "PHQ-9" => 27,
        "GAD-7" => 21,
        _ => null
    };

    public static bool AvecBareme(Echelle e) =>
        e.ScoreMin == 0 && MaximumStandard(e.Nom) == e.ScoreMax;

    public static string? Interpreter(Echelle e, int score, string? texte)
    {
        if (score < e.ScoreMin || score > e.ScoreMax)
            throw new ArgumentOutOfRangeException(nameof(score));

        if (!AvecBareme(e)) return string.IsNullOrWhiteSpace(texte) ? null : texte.Trim();

        bool phq = e.Nom.Trim().Equals("PHQ-9", StringComparison.OrdinalIgnoreCase);
        var niveau = score switch
        {
            < 5 => "minimes",
            < 10 => "légers",
            < 15 => "modérés",
            < 20 when phq => "modérément sévères",
            _ => "sévères"
        };
        return phq ? $"Symptômes dépressifs {niveau}" : $"Symptômes anxieux {niveau}";
    }

    // Une séance et ses évaluations restent réservées au praticien qui l'a menée.
    public IQueryable<Consultation> Seances(string userId) =>
        db.Consultations.Where(c => c.RendezVous.Psychiatre.UserId == userId);

    public IQueryable<Evaluation> Evaluations(string userId) =>
        db.Evaluations.AsNoTracking()
            .Where(e => e.Consultation.RendezVous.Psychiatre.UserId == userId);

    public async Task<EvolutionScores?> EvolutionAsync(string userId, int patientId, int? echelleId)
    {
        var patient = await db.Patients.AsNoTracking()
            .Where(p => p.PatientId == patientId && p.Psychiatre.UserId == userId)
            .Select(p => p.Prenom + " " + p.Nom).SingleOrDefaultAsync();
        if (patient == null) return null;

        var catalogue = await db.Echelles.AsNoTracking().OrderBy(e => e.Nom).ThenBy(e => e.EchelleId)
            .Select(e => new { e.EchelleId, e.Nom, e.ScoreMin, e.ScoreMax }).ToListAsync();

        // Les points couvrent tout le suivi autorisé, indépendamment de la pagination de l’historique.
        var mesures = await Evaluations(userId)
            .Where(e => e.Consultation.RendezVous.PatientId == patientId
                && e.Consultation.RendezVous.Patient.Psychiatre.UserId == userId)
            .OrderBy(e => e.Date).ThenBy(e => e.EvaluationId)
            .Select(e => new { e.EchelleId, e.ConsultationId, e.Date, e.Score,
                e.Consultation.RendezVous.TypeSeance }).ToListAsync();
        var parEchelle = mesures.ToLookup(e => e.EchelleId);
        var series = catalogue.Select(e => new SerieEvolution(e.EchelleId, e.Nom, e.ScoreMin, e.ScoreMax,
            parEchelle[e.EchelleId].Select(m => new PointEvolution(m.ConsultationId, m.Date,
                m.Score, m.TypeSeance.Libelle())).ToList())).ToList();

        if (!series.Any(s => s.Id == echelleId))
            echelleId = mesures.LastOrDefault()?.EchelleId ?? series.FirstOrDefault()?.Id;
        return new EvolutionScores(patientId, patient, echelleId, series);
    }

    public static readonly System.Linq.Expressions.Expression<Func<Evaluation, LigneEvaluation>> Ligne =
        e => new LigneEvaluation(e.ConsultationId, e.Date, e.EchelleId,
                e.Echelle.Nom, e.Score, e.Echelle.ScoreMin, e.Echelle.ScoreMax, e.Interpretation);
}
