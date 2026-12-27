using System.ComponentModel.DataAnnotations;

namespace MahjoubiAlaa_MVC.Entity;

public class Specialite
{
    public int SpecialiteId { get; set; }

    [Required, StringLength(100)]
    public string Nom { get; set; } = string.Empty;

    [StringLength(300)]
    public string? Description { get; set; }
}