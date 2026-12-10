using GiveAid.Web.Models;
using Microsoft.EntityFrameworkCore;

namespace GiveAid.Web.Data;

// Connects the Models to the SQL Server database
public class AppDbContext : DbContext
{
    public AppDbContext(DbContextOptions<AppDbContext> options) : base(options) { }

    public DbSet<Member> Members => Set<Member>();
    public DbSet<Cause> Causes => Set<Cause>();
    public DbSet<AmountRange> AmountRanges => Set<AmountRange>();
    public DbSet<Donation> Donations => Set<Donation>();
    public DbSet<Partner> Partners => Set<Partner>();
    public DbSet<Ngo> Ngos => Set<Ngo>();
    public DbSet<NgoApplication> NgoApplications => Set<NgoApplication>();
    public DbSet<WelfareProgram> Programs => Set<WelfareProgram>();
    public DbSet<City> Cities => Set<City>();
    public DbSet<GalleryImage> GalleryImages => Set<GalleryImage>();
    public DbSet<AboutPage> AboutPages => Set<AboutPage>();
    public DbSet<UserQuery> UserQueries => Set<UserQuery>();
    public DbSet<ProgramInterest> ProgramInterests => Set<ProgramInterest>();
    public DbSet<ContactMessage> ContactMessages => Set<ContactMessage>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        // Requests are looked up by status (tabs) and by email (duplicate check)
        modelBuilder.Entity<NgoApplication>().HasIndex(a => a.Status);
        modelBuilder.Entity<NgoApplication>().HasIndex(a => a.Email);

        // Each email can register only once
        modelBuilder.Entity<Member>()
            .HasIndex(m => m.Email)
            .IsUnique();

        // Each member has a unique personal quick-donate QR code
        modelBuilder.Entity<Member>()
            .HasIndex(m => m.DonorCode)
            .IsUnique();

        // Each About page has a unique slug
        modelBuilder.Entity<AboutPage>()
            .HasIndex(a => a.Slug)
            .IsUnique();

        // Each city name can exist only once
        modelBuilder.Entity<City>()
            .HasIndex(c => c.Name)
            .IsUnique();

        // Money columns: 18 digits, 2 after the decimal point
        modelBuilder.Entity<Donation>()
            .Property(d => d.Amount).HasPrecision(18, 2);
        modelBuilder.Entity<AmountRange>()
            .Property(a => a.MinAmount).HasPrecision(18, 2);
        modelBuilder.Entity<AmountRange>()
            .Property(a => a.MaxAmount).HasPrecision(18, 2);
        modelBuilder.Entity<Cause>()
            .Property(c => c.GoalAmount).HasPrecision(18, 2);
        modelBuilder.Entity<Cause>()
            .Property(c => c.GoalAmount).HasPrecision(18, 2);   // <-- NEW

        // Deleting a member or cause must not silently delete donation history
        modelBuilder.Entity<Donation>()
            .HasOne(d => d.Member).WithMany(m => m.Donations)
            .HasForeignKey(d => d.MemberId).OnDelete(DeleteBehavior.Restrict);
        modelBuilder.Entity<Donation>()
            .HasOne(d => d.Cause).WithMany(c => c.Donations)
            .HasForeignKey(d => d.CauseId).OnDelete(DeleteBehavior.Restrict);

        // Computed property, not a database column
        modelBuilder.Entity<WelfareProgram>().Ignore(p => p.IsUpcoming);
    }
}