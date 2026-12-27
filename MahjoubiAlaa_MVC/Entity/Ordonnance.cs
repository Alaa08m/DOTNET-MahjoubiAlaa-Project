using System.ComponentModel.DataAnnotations;

namespace MahjoubiAlaa_MVC.Entity;

public class Ordonnance
{
    public int OrdonnanceId { get; set; }

    [DataType(DataType.Date)]
    public DateTime Date { get; set; }

    [StringLength(500)]
    public string? Remarques { get; set; }

    // Clé étrangère (1-N)
    public int ConsultationId { get; set; }
    public Consultation Consultation { get; set; } = null!;

    // Médicaments de l'ordonnance (N-N via OrdonnanceMedicament)
    public ICollection<OrdonnanceMedicament> OrdonnanceMedicaments { get; set; } = new List<OrdonnanceMedicament>();
}