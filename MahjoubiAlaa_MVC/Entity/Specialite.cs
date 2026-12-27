using System.ComponentModel.DataAnnotations;

namespace MahjoubiAlaa_MVC.Entity;

public class Specialite
{
    public int SpecialiteId { get; set; }

    [Required(ErrorMessage = "Indiquez le nom de la spécialité."), StringLength(100, ErrorMessage = "Limitez ce champ à 100 caractères.")]
    public string Nom { get; set; } = string.Empty;

    [StringLength(300, ErrorMessage = "Limitez ce champ à 300 caractères.")]
    public string? Description { get; set; }
}
