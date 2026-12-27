using System.ComponentModel.DataAnnotations;

namespace MahjoubiAlaa_MVC.Entity;

public class Patient
{
    public int PatientId { get; set; }

    [Required, StringLength(100)]
    public string Nom { get; set; } = string.Empty;

    [Required, StringLength(100)]
    public string Prenom { get; set; } = string.Empty;

    [Required, StringLength(20)]
    public string Cin { get; set; } = string.Empty;

    [DataType(DataType.Date)]
    public DateTime DateNaissance { get; set; }

    [StringLength(10)]
    public string? Sexe { get; set; }

    [Phone, StringLength(20)]
    public string? Telephone { get; set; }

    [StringLength(250)]
    public string? Adresse { get; set; }

    [StringLength(200)]
    public string? PersonneAContacter { get; set; }

    public string? AntecedentsPersonnels { get; set; }
    public string? AntecedentsFamiliaux { get; set; }
    public string? Allergies { get; set; }

    public bool ConsentementDonnees { get; set; }
    public bool Archive { get; set; }

    public int PsychiatreId { get; set; }
    public Psychiatre Psychiatre { get; set; } = null!;
}