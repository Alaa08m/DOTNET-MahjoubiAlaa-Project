using MahjoubiAlaa_MVC.Models;

namespace MahjoubiAlaa_MVC.ViewModels;

public enum RubriqueDossier { Chronologie, Seances, RendezVous, Evaluations, Ordonnances, Diagnostics, Fiche }

public record IdentitePatient(int PatientId, string Nom, DateTime Naissance, string Cin, string? Sexe,
    string? Telephone, string? Adresse, string? Contact, bool Consentement, bool Archive, string Referent);

public record ReperesPatient(string? Personnels, string? Familiaux, string? Allergies,
    string? DernierDiagnostic, int? DerniereOrdonnanceId, DateTime? DateOrdonnance);

public record RendezVousPatient(DateTime Date, int Duree, TypeSeance Type, StatutRendezVous Statut,
    int PsychiatreId, string Psychiatre);

public record EvenementPatient(DateTime Date, RubriqueDossier Type, int SeanceId, string Titre,
    string Resume, string? Detail = null, string? Suite = null, int? OrdonnanceId = null);

public class DossierPatientViewModel
{
    public required IdentitePatient Patient { get; init; }
    public required RubriqueDossier Onglet { get; init; }
    public ReperesPatient? Clinique { get; init; }
    public string[] DerniersMedicaments { get; set; } = [];
    public RendezVousPatient? Prochain { get; set; }
    public bool Passes { get; set; }
    public List<RendezVousPatient> RendezVous { get; set; } = [];
    public List<EvenementPatient> Evenements { get; set; } = [];
    public int Total { get; private set; }
    public int Page { get; private set; } = 1;
    public int Pages { get; private set; } = 1;
    public const int TaillePage = 8;

    public int Paginer(int total, int page)
    {
        Total = total;
        Pages = Math.Max(1, (int)Math.Ceiling(total / (double)TaillePage));
        Page = Math.Clamp(page, 1, Pages);
        return (Page - 1) * TaillePage;
    }
}
