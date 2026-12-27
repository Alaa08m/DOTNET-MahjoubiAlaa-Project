using System.ComponentModel.DataAnnotations;
using System.Reflection;

namespace MahjoubiAlaa_MVC.Models;

public static class EnumExtensions
{
    // Retourne le libellé [Display(Name)] d'une valeur d'énumération
    public static string Libelle(this Enum valeur)
    {
        var membre = valeur.GetType().GetMember(valeur.ToString()).FirstOrDefault();
        return membre?.GetCustomAttribute<DisplayAttribute>()?.GetName() ?? valeur.ToString();
    }
}