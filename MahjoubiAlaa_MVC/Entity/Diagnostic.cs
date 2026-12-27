using System.ComponentModel.DataAnnotations;

namespace MahjoubiAlaa_MVC.Entity;

public class Diagnostic
{
    public int DiagnosticId { get; set; }

    [Required, StringLength(20)]
    public string Code { get; set; } = string.Empty;

    [Required, StringLength(200)]
    public string Libelle { get; set; } = string.Empty;

    [StringLength(100)]
    public string? Categorie { get; set; }
}