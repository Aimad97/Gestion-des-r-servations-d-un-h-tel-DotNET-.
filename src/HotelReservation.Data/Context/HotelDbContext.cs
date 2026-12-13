using HotelReservation.Data.Entities;
using Microsoft.EntityFrameworkCore;

namespace HotelReservation.Data.Context;

public class HotelDbContext(DbContextOptions<HotelDbContext> options) : DbContext(options)
{
    public DbSet<Utilisateur> Utilisateurs => Set<Utilisateur>();
    public DbSet<Client> Clients => Set<Client>();
    public DbSet<TypeChambre> TypesChambre => Set<TypeChambre>();
    public DbSet<Chambre> Chambres => Set<Chambre>();
    public DbSet<Reservation> Reservations => Set<Reservation>();
    public DbSet<Paiement> Paiements => Set<Paiement>();
    public DbSet<Alerte> Alertes => Set<Alerte>();

    protected override void ConfigureConventions(ModelConfigurationBuilder configurationBuilder)
    {
        // Tous les montants en decimal(18,2), toutes les énumérations stockées en texte lisible.
        configurationBuilder.Properties<decimal>().HavePrecision(18, 2);
        configurationBuilder.Properties<Enum>().HaveConversion<string>().HaveMaxLength(30);
    }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Utilisateur>(e =>
        {
            e.HasIndex(u => u.Email).IsUnique();
        });

        modelBuilder.Entity<Client>(e =>
        {
            e.HasIndex(c => c.Email).IsUnique();
        });

        modelBuilder.Entity<TypeChambre>(e =>
        {
            e.HasIndex(t => t.Nom).IsUnique();
            e.ToTable(t =>
            {
                t.HasCheckConstraint("CK_TypeChambre_PrixParNuit", "PrixParNuit >= 0");
                t.HasCheckConstraint("CK_TypeChambre_Capacite", "Capacite > 0");
            });
        });

        // TypeChambre 1 — 0..* Chambre
        modelBuilder.Entity<Chambre>(e =>
        {
            e.HasIndex(c => c.Numero).IsUnique();
            e.HasOne(c => c.TypeChambre)
                .WithMany(t => t.Chambres)
                .HasForeignKey(c => c.TypeChambreId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<Reservation>(e =>
        {
            // Client 1 — 0..* Reservation
            e.HasOne(r => r.Client)
                .WithMany(c => c.Reservations)
                .HasForeignKey(r => r.ClientId)
                .OnDelete(DeleteBehavior.Restrict);

            // Chambre 1 — 0..* Reservation
            e.HasOne(r => r.Chambre)
                .WithMany(c => c.Reservations)
                .HasForeignKey(r => r.ChambreId)
                .OnDelete(DeleteBehavior.Restrict);

            // Utilisateur 0..1 — 0..* Reservation (crée / suit)
            e.HasOne(r => r.Employe)
                .WithMany(u => u.ReservationsSuivies)
                .HasForeignKey(r => r.EmployeId)
                .OnDelete(DeleteBehavior.SetNull);

            // Accélère la vérification de chevauchement des dates pour une chambre.
            e.HasIndex(r => new { r.ChambreId, r.DateDebut, r.DateFin });

            e.ToTable(t =>
            {
                t.HasCheckConstraint("CK_Reservation_Dates", "DateFin > DateDebut");
                t.HasCheckConstraint("CK_Reservation_PrixParNuit", "PrixParNuit >= 0");
            });
        });

        // Reservation 1 — 1..* Paiement
        modelBuilder.Entity<Paiement>(e =>
        {
            e.HasOne(p => p.Reservation)
                .WithMany(r => r.Paiements)
                .HasForeignKey(p => p.ReservationId)
                .OnDelete(DeleteBehavior.Cascade);

            e.ToTable(t => t.HasCheckConstraint("CK_Paiement_Montant", "Montant > 0"));
        });

        modelBuilder.Entity<Alerte>(e =>
        {
            e.HasIndex(a => new { a.EstLue, a.Date });
        });
    }
}
