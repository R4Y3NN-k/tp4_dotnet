using AspCoreFirstApp.Models;
using Microsoft.EntityFrameworkCore;

namespace AspCoreFirstApp.Data
{
    public class RentalDbContext : DbContext
    {
        public RentalDbContext(DbContextOptions<RentalDbContext> options) : base(options) { }

        public DbSet<Customer> Customers => Set<Customer>();
        public DbSet<Rental> Rentals => Set<Rental>();
        public DbSet<MembershipType> MembershipTypes => Set<MembershipType>();

        protected override void OnModelCreating(ModelBuilder mb)
        {
            mb.HasDefaultSchema("rental");

            // Relation 1-N MembershipType -> Customers.
            // Restrict : un type d'abonnement encore utilisé par des clients ne peut pas être supprimé.
            mb.Entity<Customer>()
                .HasOne(c => c.MembershipType)
                .WithMany()
                .HasForeignKey(c => c.MembershipTypeId)
                .OnDelete(DeleteBehavior.Restrict);

            // Relation 1-N Customer -> Rentals.
            // Restrict : supprimer un client ne doit pas effacer silencieusement son historique de locations.
            mb.Entity<Rental>()
                .HasOne(r => r.Customer)
                .WithMany(c => c.Rentals)
                .HasForeignKey(r => r.CustomerId)
                .OnDelete(DeleteBehavior.Restrict);

            mb.Entity<Rental>().HasIndex(r => r.MovieId);

            // Seed : chaque contexte sème ses propres tables.
            mb.Entity<MembershipType>().HasData(
                new MembershipType { Id = 1, Name = "Standard", DiscountPercent = 0 },
                new MembershipType { Id = 2, Name = "Premium", DiscountPercent = 10 },
                new MembershipType { Id = 3, Name = "Gold", DiscountPercent = 20 });

            mb.Entity<Customer>().HasData(
                new Customer { Id = 1, Name = "Amal Ben Salah", Email = "amal@example.com", MembershipTypeId = 2 },
                new Customer { Id = 2, Name = "Youssef Trabelsi", Email = "youssef@example.com", MembershipTypeId = 1 });
        }
    }
}
