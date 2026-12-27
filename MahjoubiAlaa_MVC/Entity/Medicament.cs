using System.ComponentModel.DataAnnotations;

namespace MahjoubiAlaa_MVC.Entity;

public class Medicament
{
    public int MedicamentId { get; set; }

    [Required, StringLength(100)]
    public string Nom { get; set; } = string.Empty;

    [Required, StringLength(100)]
    public string ClasseTherapeutique { get; set; } = string.Empty;

    [StringLength(50)]
    public string? Forme { get; set; }

    [StringLength(50)]
    public string? Dosage { get; set; }
}