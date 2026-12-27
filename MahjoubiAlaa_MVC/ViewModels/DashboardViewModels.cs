using MahjoubiAlaa_MVC.Models;

namespace MahjoubiAlaa_MVC.ViewModels;

public record ActiviteMois(DateTime Mois, int Seances, decimal Recettes);
public record FacturesOuvertes(int Impayees, int Partielles)
{
    public int Nombre => Impayees + Partielles;
}

public record EvenementAccueil(DateTime Date, string Action, string? Rubrique, string? Compte);

public record TableauAdministration(DateTime Jour, IReadOnlyList<ActiviteMois> Activite,
    FacturesOuvertes Factures, PlanningDuJour Planning, int ComptesActifs,
    IReadOnlyList<EvenementAccueil> Evenements)
{
    public ActiviteMois MoisCourant => Activite[^1];
}

public record RendezVousDuJour(int Id, DateTime Heure, string Patient, string Praticien,
    StatutRendezVous Statut, int? ConsultationId, TypeSeance Type, int DureeMinutes)
{
    public bool AVenir(DateTime maintenant) =>
        Heure >= maintenant && Statut is StatutRendezVous.Planifie or StatutRendezVous.Confirme;
}

public record PlanningDuJour(DateTime Jour, IReadOnlyList<RendezVousDuJour> Lignes, bool Clinique)
{
    public DateTime Maintenant { get; } = DateTime.Now;
    public int AConfirmer => Lignes.Count(r => r.Statut == StatutRendezVous.Planifie);
}

public record PatientASuivre(int Id, string Nom, DateTime DerniereSeance);
public record SuiviPrioritaire(IReadOnlyList<PatientASuivre> Patients, int Nombre, int Page, int Pages, string? Recherche);
public record TableauPsychiatre(PlanningDuJour Planning, int PatientsActifs, SuiviPrioritaire Suivi);
public record TableauAccueil(PlanningDuJour Planning, FacturesOuvertes Factures);
