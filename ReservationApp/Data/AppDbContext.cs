using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using ReservationApp.Models;

namespace ReservationApp.Data;

public class AppDbContext : IdentityDbContext<IdentityUser>
{
    public AppDbContext(DbContextOptions<AppDbContext> options) : base(options)
    {
    }

    public DbSet<Ressource> Ressources => Set<Ressource>();
    public DbSet<Creneau> Creneaux => Set<Creneau>();
    public DbSet<Reservation> Reservations => Set<Reservation>();
    public DbSet<InvitationAdmin> Invitations => Set<InvitationAdmin>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        
        modelBuilder.Entity<Ressource>().HasIndex(r => r.Nom).IsUnique();

        
       
        modelBuilder.Entity<Reservation>()
            .HasIndex(r => r.CreneauId)
            .IsUnique()
            .HasFilter("\"Statut\" <> 2");

        
        modelBuilder.Entity<InvitationAdmin>().HasIndex(i => i.CodeHash).IsUnique();
    }
}