using System.ComponentModel.DataAnnotations;

namespace MahjoubiAlaa_MVC.Entity;

public class Psychiatre
{
    public int PsychiatreId { get; set; }

    [Required, StringLength(100)]
    public string Nom { get; set; } = string.Empty;

    [Required, StringLength(100)]
    public string Prenom { get; set; } = string.Empty;

    [Phone, StringLength(20)]
    public string? Telephone { get; set; }

    [Range(0, 10000)]
    public decimal TarifSeance { get; set; }

    [StringLength(300)]
    public string? Horaires { get; set; }

    public int SpecialiteId { get; set; }
    public Specialite Specialite { get; set; } = null!;

    public string? UserId { get; set; }

    public ICollection<Patient> Patients { get; set; } = new List<Patient>();
}