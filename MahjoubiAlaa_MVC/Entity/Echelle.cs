using System.ComponentModel.DataAnnotations;

namespace MahjoubiAlaa_MVC.Entity;

public class Echelle
{
    public int EchelleId { get; set; }

    [Required, StringLength(50)]
    public string Nom { get; set; } = string.Empty;

    [StringLength(300)]
    public string? Description { get; set; }

    public int ScoreMin { get; set; }
    public int ScoreMax { get; set; }
}