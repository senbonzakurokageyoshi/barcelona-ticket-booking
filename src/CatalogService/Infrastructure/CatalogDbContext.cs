using CatalogService.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace CatalogService.Infrastructure;

/// <summary>EF Core DbContext for the Catalog Service (Venue and Event entities).</summary>
public class CatalogDbContext : DbContext
{
    public CatalogDbContext(DbContextOptions<CatalogDbContext> options) : base(options) { }

    public DbSet<Venue> Venues => Set<Venue>();
    public DbSet<Event> Events => Set<Event>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.Entity<Venue>(entity =>
        {
            entity.HasKey(v => v.Id);
            entity.Property(v => v.Name).IsRequired().HasMaxLength(200);
            entity.Property(v => v.Address).IsRequired().HasMaxLength(500);
            entity.Property(v => v.City).IsRequired().HasMaxLength(100);
        });

        modelBuilder.Entity<Event>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.Property(e => e.Title).IsRequired().HasMaxLength(200);
            entity.Property(e => e.Description).HasMaxLength(2000);
            entity.Property(e => e.Category).IsRequired().HasMaxLength(100);
            entity.Property(e => e.TicketPrice).HasColumnType("decimal(18,2)");

            entity.HasOne(e => e.Venue)
                  .WithMany(v => v.Events)
                  .HasForeignKey(e => e.VenueId)
                  .OnDelete(DeleteBehavior.Restrict);
        });

        // ── Seed: FC Barcelona ────────────────────────────────────────────────
        var campNouId = new Guid("a1b2c3d4-e5f6-7890-abcd-ef1234567890");

        modelBuilder.Entity<Venue>().HasData(new Venue
        {
            Id = campNouId,
            Name = "Camp Nou",
            Address = "C. d'Aristides Maillol, 12",
            City = "Barcelona",
            TotalCapacity = 99354
        });

        modelBuilder.Entity<Event>().HasData(
            new Event
            {
                Id = new Guid("11111111-0000-0000-0000-000000000001"),
                Title = "FC Barcelona vs Real Madrid — El Clásico",
                Description = "La Liga matchday — the biggest rivalry in world football.",
                Category = "LaLiga",
                StartDate = new DateTime(2026, 10, 26, 20, 0, 0, DateTimeKind.Utc),
                EndDate   = new DateTime(2026, 10, 26, 22, 0, 0, DateTimeKind.Utc),
                TicketPrice = 150m,
                TotalSeats = 99354,
                AvailableSeats = 99354,
                IsSoldOut = false,
                VenueId = campNouId
            },
            new Event
            {
                Id = new Guid("11111111-0000-0000-0000-000000000002"),
                Title = "FC Barcelona vs Atletico Madrid",
                Description = "La Liga top-of-the-table clash at Camp Nou.",
                Category = "LaLiga",
                StartDate = new DateTime(2026, 11, 8, 18, 30, 0, DateTimeKind.Utc),
                EndDate   = new DateTime(2026, 11, 8, 20, 30, 0, DateTimeKind.Utc),
                TicketPrice = 95m,
                TotalSeats = 99354,
                AvailableSeats = 99354,
                IsSoldOut = false,
                VenueId = campNouId
            },
            new Event
            {
                Id = new Guid("11111111-0000-0000-0000-000000000003"),
                Title = "FC Barcelona vs Bayern Munich — UEFA Champions League",
                Description = "UEFA Champions League group stage match.",
                Category = "ChampionsLeague",
                StartDate = new DateTime(2026, 11, 25, 21, 0, 0, DateTimeKind.Utc),
                EndDate   = new DateTime(2026, 11, 25, 23, 0, 0, DateTimeKind.Utc),
                TicketPrice = 200m,
                TotalSeats = 99354,
                AvailableSeats = 99354,
                IsSoldOut = false,
                VenueId = campNouId
            },
            new Event
            {
                Id = new Guid("11111111-0000-0000-0000-000000000004"),
                Title = "FC Barcelona vs Sevilla — Copa del Rey",
                Description = "Copa del Rey round of 16 at Camp Nou.",
                Category = "CopaDelRey",
                StartDate = new DateTime(2026, 12, 10, 19, 0, 0, DateTimeKind.Utc),
                EndDate   = new DateTime(2026, 12, 10, 21, 0, 0, DateTimeKind.Utc),
                TicketPrice = 75m,
                TotalSeats = 99354,
                AvailableSeats = 99354,
                IsSoldOut = false,
                VenueId = campNouId
            },
            new Event
            {
                Id = new Guid("11111111-0000-0000-0000-000000000005"),
                Title = "FC Barcelona vs Inter Milan — UEFA Champions League",
                Description = "UEFA Champions League knockout stage.",
                Category = "ChampionsLeague",
                StartDate = new DateTime(2027, 2, 18, 21, 0, 0, DateTimeKind.Utc),
                EndDate   = new DateTime(2027, 2, 18, 23, 0, 0, DateTimeKind.Utc),
                TicketPrice = 220m,
                TotalSeats = 99354,
                AvailableSeats = 99354,
                IsSoldOut = false,
                VenueId = campNouId
            }
        );
    }
}
