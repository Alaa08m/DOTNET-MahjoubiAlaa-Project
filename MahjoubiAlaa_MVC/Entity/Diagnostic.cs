using System.ComponentModel.DataAnnotations;

namespace MahjoubiAlaa_MVC.Entity;

public class Diagnostic
{
    public int DiagnosticId { get; set; }

    [Required(ErrorMessage = "Saisissez le code de classification."), StringLength(20, ErrorMessage = "Limitez ce champ à 20 caractères.")]
    public string Code { get; set; } = string.Empty;

    [Required(ErrorMessage = "Indiquez le libellé du diagnostic."), StringLength(200, ErrorMessage = "Limitez ce champ à 200 caractères.")]
    public string Libelle { get; set; } = string.Empty;

    [StringLength(100, ErrorMessage = "Limitez ce champ à 100 caractères.")]
    public string? Categorie { get; set; }
}
