using System.ComponentModel.DataAnnotations;
using MahjoubiAlaa_MVC.Models;

namespace MahjoubiAlaa_MVC.Entity;

public class Paiement
{
    public int PaiementId { get; set; }

    [DataType(DataType.Date)]
    public DateTime Date { get; set; }

    [Range(0.01, 1000000)]
    public decimal Montant { get; set; }

    public ModePaiement ModePaiement { get; set; }

    // Clé étrangère (1-N)
    public int FactureId { get; set; }
    public Facture Facture { get; set; } = null!;
}