using MahjoubiAlaa_MVC.Data;
using MahjoubiAlaa_MVC.Entity;
using MahjoubiAlaa_MVC.ViewModels;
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

    public static readonly System.Linq.Expressions.Expression<Func<Evaluation, LigneEvaluation>> Ligne =
        e => new LigneEvaluation(e.ConsultationId, e.Date, e.EchelleId,
                e.Echelle.Nom, e.Score, e.Echelle.ScoreMin, e.Echelle.ScoreMax, e.Interpretation);
}
