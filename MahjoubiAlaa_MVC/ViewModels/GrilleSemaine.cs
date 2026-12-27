namespace MahjoubiAlaa_MVC.ViewModels;

// Les positions sont exprimées en minutes depuis minuit, indépendamment de la taille de l'écran.
public class GrilleSemaine
{
    public List<JourPlanning> Jours { get; } = new();
    public int HeureDebut { get; private set; } = 9;
    public int HeureFin { get; private set; } = 17;

    public GrilleSemaine(DateTime lundi, DateTime finExclusive, IEnumerable<RendezVousPlanning> rendezVous)
    {
        for (var date = lundi; date < finExclusive; date = date.AddDays(1))
            Jours.Add(new JourPlanning(date));

        foreach (var rdv in rendezVous)
        {
            var fin = rdv.DateHeure.AddMinutes(rdv.DureeMinutes);
            var date = rdv.DateHeure < lundi ? lundi : rdv.DateHeure.Date;
            for (; date < fin && date < finExclusive; date = date.AddDays(1))
            {
                var debutMinute = Math.Max(0, (int)(rdv.DateHeure - date).TotalMinutes);
                var finMinute = Math.Min(1440, (int)Math.Ceiling((fin - date).TotalMinutes));
                var jour = Jours[(date - lundi).Days];
                jour.Creneaux.Add(new CreneauPlanning(rdv, debutMinute, finMinute));
                HeureDebut = Math.Min(HeureDebut, debutMinute / 60);
                HeureFin = Math.Max(HeureFin, (finMinute + 59) / 60);
            }
        }
        foreach (var jour in Jours) jour.Repartir();
    }

    // Les intervalles masqués ne contiennent aucune information sur le patient.
    public void Reserver(DateTime debut, int duree)
    {
        var fin = debut.AddMinutes(duree);
        foreach (var jour in Jours)
        {
            if (debut >= jour.Date.AddDays(1) || fin <= jour.Date) continue;
            int de = Math.Max(HeureDebut * 60, (int)(debut - jour.Date).TotalMinutes);
            int a = Math.Min(HeureFin * 60, (int)Math.Ceiling((fin - jour.Date).TotalMinutes));
            if (de < a) jour.Masques.Add(new PlageHoraire(de, a));
        }
    }

    public void ProposerDeparts(DateTime maintenant)
    {
        int duree = Services.RendezVousService.DureePourType(Models.TypeSeance.Suivi);
        foreach (var jour in Jours)
        {
            if (jour.Date < maintenant.Date) continue;
            int debut = HeureDebut * 60;
            if (jour.Date == maintenant.Date)
                debut = Math.Max(debut, (int)Math.Ceiling(maintenant.TimeOfDay.TotalMinutes / duree) * duree);

            var occupations = jour.Creneaux.Select(c => new PlageHoraire(c.Debut, c.Fin))
                .Concat(jour.Masques).OrderBy(p => p.Debut);
            foreach (var plage in occupations)
            {
                jour.AjouterDeparts(debut, Math.Min(plage.Debut, HeureFin * 60), duree);
                debut = Math.Max(debut, plage.Fin);
            }
            jour.AjouterDeparts(debut, HeureFin * 60, duree);
        }
    }
}

public readonly record struct PlageHoraire(int Debut, int Fin);

public class JourPlanning(DateTime date)
{
    public DateTime Date { get; } = date;
    public List<CreneauPlanning> Creneaux { get; } = new();
    public int Colonnes { get; private set; } = 1;

    public List<PlageHoraire> Masques { get; } = new();
    public List<PlageHoraire> Departs { get; } = new();

    internal void AjouterDeparts(int debut, int fin, int duree)
    {
        // Après une séance de 45 min, proposer aussi son heure de fin exacte.
        while (debut + duree <= fin)
        {
            int suivant = debut + duree;
            int borne = (debut / duree + 1) * duree;
            if (borne - debut >= 15 && borne + duree <= fin) suivant = borne;
            Departs.Add(new PlageHoraire(debut, suivant));
            debut = suivant;
        }
    }

    // Un groupe se termine lorsqu'aucune consultation précédente ne chevauche la suivante.
    // Les rendez-vous isolés retrouvent ainsi toute la largeur du jour.
    public void Repartir()
    {
        var fins = new List<int>();
        int premier = 0, finGroupe = 0;
        for (int i = 0; i < Creneaux.Count; i++)
        {
            var c = Creneaux[i];
            if (c.Debut >= finGroupe)
            {
                for (int j = premier; j < i; j++) Creneaux[j].LargeurGroupe = fins.Count;
                premier = i;
                fins.Clear();
            }
            int libre = fins.FindIndex(fin => fin <= c.Debut);
            c.Colonne = libre < 0 ? fins.Count : libre;
            if (libre < 0) fins.Add(c.Fin);
            else fins[libre] = c.Fin;
            finGroupe = Math.Max(finGroupe, c.Fin);
            Colonnes = Math.Max(Colonnes, fins.Count);
        }
        for (int j = premier; j < Creneaux.Count; j++) Creneaux[j].LargeurGroupe = fins.Count;
    }
}

public record CreneauPlanning(RendezVousPlanning RendezVous, int Debut, int Fin)
{
    public int Colonne { get; set; }
    public int LargeurGroupe { get; set; } = 1;
}
