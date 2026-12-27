using MahjoubiAlaa_MVC.Entity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace MahjoubiAlaa_MVC.Data;

public class ApplicationDbContext : IdentityDbContext<ApplicationUser>
{
    public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options)
        : base(options)
    {
    }

    // Une propriété DbSet = une table dans la base
    public DbSet<Specialite> Specialites { get; set; }
    public DbSet<Psychiatre> Psychiatres { get; set; }
    public DbSet<Patient> Patients { get; set; }
    public DbSet<RendezVous> RendezVous { get; set; }
    public DbSet<Consultation> Consultations { get; set; }
    public DbSet<Diagnostic> Diagnostics { get; set; }
    public DbSet<ConsultationDiagnostic> ConsultationDiagnostics { get; set; }
    public DbSet<Echelle> Echelles { get; set; }
    public DbSet<Evaluation> Evaluations { get; set; }
    public DbSet<Ordonnance> Ordonnances { get; set; }
    public DbSet<Medicament> Medicaments { get; set; }
    public DbSet<OrdonnanceMedicament> OrdonnanceMedicaments { get; set; }
    public DbSet<Facture> Factures { get; set; }
    public DbSet<Paiement> Paiements { get; set; }
    public DbSet<AuditLog> AuditLogs { get; set; }

    // Appeler dans une transaction. Les écritures d'une séance et de son rendez-vous
    // prennent le même verrou SQL Server avant de lire l'affectation courante.
    public Task VerrouillerRendezVousAsync(int id) =>
        Database.ExecuteSqlInterpolatedAsync(
            $"SELECT RendezVousId FROM [RendezVous] WITH (UPDLOCK) WHERE RendezVousId = {id}");

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);   // configure les tables Identity

        // Relations N-N : clés primaires composées des tables d'association
        modelBuilder.Entity<ConsultationDiagnostic>()
            .HasKey(cd => new { cd.ConsultationId, cd.DiagnosticId });

        modelBuilder.Entity<OrdonnanceMedicament>()
            .HasKey(om => new { om.OrdonnanceId, om.MedicamentId });

        // Relation 1-1 : un rendez-vous donne lieu à une seule séance
        modelBuilder.Entity<RendezVous>()
            .HasOne(r => r.Consultation)
            .WithOne(c => c.RendezVous)
            .HasForeignKey<Consultation>(c => c.RendezVousId);

        // Liens vers les comptes Identity
        modelBuilder.Entity<Psychiatre>()
            .HasOne<ApplicationUser>()
            .WithMany()
            .HasForeignKey(p => p.UserId);

        modelBuilder.Entity<AuditLog>()
            .HasOne<ApplicationUser>()
            .WithMany()
            .HasForeignKey(a => a.UserId);

        // Précision des montants (10 chiffres, 2 décimales)
        modelBuilder.Entity<Psychiatre>().Property(p => p.TarifSeance).HasPrecision(10, 2);
        modelBuilder.Entity<Facture>().Property(f => f.Montant).HasPrecision(10, 2);
        modelBuilder.Entity<Facture>().Property(f => f.Remise).HasPrecision(10, 2);
        modelBuilder.Entity<Facture>().Property(f => f.Total).HasPrecision(10, 2);
        modelBuilder.Entity<Paiement>().Property(p => p.Montant).HasPrecision(10, 2);

        // Un CIN ne peut exister qu'une fois
        modelBuilder.Entity<Patient>()
            .HasIndex(p => p.Cin)
            .IsUnique();

        // Index simple : le contrôle des chevauchements est fait par RendezVousService
        modelBuilder.Entity<RendezVous>()
            .HasIndex(r => new { r.PsychiatreId, r.DateHeure });

        // Pas de suppression en cascade sur nos tables (archivage logique à la place).
        // Cela évite aussi l'erreur SQL Server « plusieurs chemins de cascade ».
        foreach (var fk in modelBuilder.Model.GetEntityTypes()
                     .Where(e => e.ClrType.Namespace == "MahjoubiAlaa_MVC.Entity")
                     .SelectMany(e => e.GetForeignKeys()))
        {
            fk.DeleteBehavior = DeleteBehavior.Restrict;
        }
    }
}
