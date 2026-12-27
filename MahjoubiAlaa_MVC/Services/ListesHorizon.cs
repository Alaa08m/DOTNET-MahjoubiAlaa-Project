using MahjoubiAlaa_MVC.ViewModels;
using Microsoft.EntityFrameworkCore;

namespace MahjoubiAlaa_MVC.Services;

public static class ListesHorizon
{
    // SQL Server : ignorer les accents et la casse sans modifier les données.
    public const string Collation = "French_100_CI_AI";

    public static IEnumerable<string> Mots(string? texte) =>
        (texte ?? "").Split((char[]?)null, 10, StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries)
            .Distinct(StringComparer.OrdinalIgnoreCase);

    // La requête reçue est déjà limitée au rôle, filtrée et triée avec une clé unique.
    public static async Task<ListeHorizon<T>> PaginerAsync<T>(this IQueryable<T> source,
        int numero, int taille, RechercheHorizon recherche)
    {
        int total = await source.CountAsync();
        int pages = Math.Max(1, (int)Math.Ceiling(total / (double)taille));
        int page = Math.Clamp(numero, 1, pages);
        var lignes = await source.Skip((page - 1) * taille).Take(taille).ToListAsync();
        return new ListeHorizon<T>(lignes, recherche, new PaginationHorizon(page, pages, total));
    }
}
