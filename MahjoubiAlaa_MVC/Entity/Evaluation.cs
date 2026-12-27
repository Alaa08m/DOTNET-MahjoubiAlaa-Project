using System.ComponentModel.DataAnnotations;

namespace MahjoubiAlaa_MVC.Entity;

public class Evaluation
{
    public int EvaluationId { get; set; }

    [DataType(DataType.Date)]
    public DateTime Date { get; set; }

    public int Score { get; set; }

    [StringLength(300)]
    public string? Interpretation { get; set; }

    // Clés étrangères (1-N)
    public int ConsultationId { get; set; }
    public Consultation Consultation { get; set; } = null!;

    public int EchelleId { get; set; }
    public Echelle Echelle { get; set; } = null!;
}