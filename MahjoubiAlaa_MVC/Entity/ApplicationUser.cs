using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Identity;

namespace MahjoubiAlaa_MVC.Entity;

public class ApplicationUser : IdentityUser
{
    [StringLength(150)]
    public string NomComplet { get; set; } = string.Empty;

    public bool Actif { get; set; } = true;
}