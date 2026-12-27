using System.ComponentModel.DataAnnotations;

namespace MahjoubiAlaa_MVC.Entity;

public class Facture
{
    public int FactureId { get; set; }

    [DataType(DataType.Date)]
    public DateTime Date { get; set; }

    [Range(0, 1000000)]
    public decimal Montant { get; set; }

    [Range(0, 1000000)]
    public decimal Remise { get; set; }

    [Range(0, 1000000)]
    public decimal Total { get; set; }

    [StringLength(20)]
    public string Statut { get; set; } = "Impayee";   // Payee, Partielle, Impayee

    // Clés étrangères
    public int ConsultationId { get; set; }
    public Consultation Consultation { get; set; } = null!;

    public int PatientId { get; set; }
    public Patient Patient { get; set; } = null!;

    // Une facture peut être réglée en plusieurs paiements (1-N)
    public ICollection<Paiement> Paiements { get; set; } = new List<Paiement>();
}