using System.ComponentModel.DataAnnotations;

namespace MahjoubiAlaa_MVC.Entity;

// Table d'association N-N : Ordonnance <-> Medicament
public class OrdonnanceMedicament
{
    public int OrdonnanceId { get; set; }
    public Ordonnance Ordonnance { get; set; } = null!;

    public int MedicamentId { get; set; }
    public Medicament Medicament { get; set; } = null!;

    [StringLength(200)]
    public string? Posologie { get; set; }

    [StringLength(100)]
    public string? Duree { get; set; }

    [StringLength(300)]
    public string? Instructions { get; set; }
}