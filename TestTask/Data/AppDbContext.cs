using Microsoft.EntityFrameworkCore;
using TestTask.Models;

namespace TestTask.Data
{
    public class AppDbContext : DbContext
    {
        public AppDbContext(DbContextOptions<AppDbContext> options) : base(options)
        {

        }

        public DbSet<Currency> Currencies { get; set; }
        public DbSet<Rate> Rates { get; set; }

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            modelBuilder.Entity<Currency>(entity =>
            {
                entity.ToTable("Currency");
                entity.HasKey(e => e.CurrencyID);
                entity.Property(e => e.ID).HasColumnType("varchar(50)").IsRequired();
                entity.Property(e => e.NumCode).HasColumnType("varchar(50)").IsRequired();
                entity.Property(e => e.CharCode).HasColumnType("varchar(50)").IsRequired();
            });

            modelBuilder.Entity<Rate>(entity =>
            {
                entity.ToTable("Rate");
                entity.HasKey(e => e.RateID);
                entity.Property(e => e.Date).HasColumnType("date").IsRequired();
                entity.Property(e => e.Nominal).IsRequired();
                entity.Property(e => e.Value).HasColumnType("numeric(18,4)").IsRequired();

                entity.HasOne<Currency>()
                    .WithMany()
                    .HasForeignKey(e => e.CurrencyID);
            });
        }
    }
}