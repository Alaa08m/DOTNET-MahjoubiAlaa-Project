using Microsoft.AspNetCore.Mvc.Rendering;

namespace MahjoubiAlaa_MVC.ViewModels;

public record PaginationHorizon(int Page, int Pages, int? Total = null, string Parametre = "numero");

public record RechercheHorizon(string? Texte, string Indice, string? Filtre = null,
    string? LibelleFiltre = null, IEnumerable<SelectListItem>? Choix = null, int? PatientId = null);

public record ListeHorizon<T>(IReadOnlyList<T> Lignes, RechercheHorizon Recherche, PaginationHorizon Pagination);

public record SeanceListe(int Id, string Patient, DateTime Date, Models.TypeSeance Type,
    string? Motif, Models.NiveauRisque Risque);
