using System.ComponentModel.DataAnnotations;

namespace MahjoubiAlaa_MVC.ViewModels;

public class EchelleFormViewModel : IValidatableObject
{
    public int EchelleId { get; set; }

    [Required(ErrorMessage = "Le nom est obligatoire.")]
    [StringLength(50, ErrorMessage = "Le nom est limité à 50 caractères.")]
    public string Nom { get; set; } = string.Empty;

    [StringLength(300, ErrorMessage = "La description est limitée à 300 caractères.")]
    public string? Description { get; set; }

    [Display(Name = "Score minimum")]
    [Required(ErrorMessage = "Indiquez le minimum.")]
    public int? ScoreMin { get; set; }

    [Display(Name = "Score maximum")]
    [Required(ErrorMessage = "Indiquez le maximum.")]
    public int? ScoreMax { get; set; }

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (ScoreMin >= ScoreMax)
            yield return new ValidationResult("Le maximum doit être supérieur au minimum.", [nameof(ScoreMax)]);
    }
}

public record LigneEchelle(int Id, string Nom, string? Description, int Minimum, int Maximum, bool Utilisee);
