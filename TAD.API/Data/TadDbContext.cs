using Microsoft.EntityFrameworkCore; // CHANGED FOR .NET CORE: was System.Data.Entity (EF6)
using TAD.API.Models;

namespace TAD.API.Data
{
    // Code-First-to-existing-database context: the schema is created and
    // owned by Database/CreateDatabase.sql, so no EF Core migrations are
    // used. This keeps the database as the single source of truth, which
    // matters here because the schema must stay faithful to the
    // TMTFOCUS wireframe rather than whatever EF would generate by default.
    //
    // CHANGED FOR .NET CORE: the constructor now takes DbContextOptions
    // and is registered with the built-in dependency injection container
    // in Program.cs (builder.Services.AddDbContext<TadDbContext>(...)),
    // instead of the EF6 version's parameterless constructor that read a
    // connection string by name from Web.config. Controllers now receive
    // this class through constructor injection rather than calling `new
    // TadDbContext()` themselves - see Controllers/BaseApiController.cs.
    public class TadDbContext : DbContext
    {
        public TadDbContext(DbContextOptions<TadDbContext> options) : base(options)
        {
        }

        public DbSet<Camera> Cameras { get; set; }
        public DbSet<ICamSerialComponents> ICamSerialComponents { get; set; }
        public DbSet<User> Users { get; set; }
        public DbSet<Location> Locations { get; set; }
        public DbSet<Software> Software { get; set; }
        public DbSet<SoftwareHistory> SoftwareHistory { get; set; }
        public DbSet<LocationHistory> LocationHistory { get; set; }
        public DbSet<Connectivity> Connectivity { get; set; }
        public DbSet<ServiceHistory> ServiceHistory { get; set; }
        public DbSet<AuditLog> AuditLogs { get; set; }

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            // One-to-one: a Camera has exactly one row of component serials.
            // CHANGED FOR .NET CORE: EF Core's fluent API for one-to-one
            // relationships is HasOne/WithOne/HasForeignKey instead of EF6's
            // HasOptional/WithRequired.
            modelBuilder.Entity<Camera>()
                .HasOne(c => c.SerialComponents)
                .WithOne(s => s.Camera)
                .HasForeignKey<ICamSerialComponents>(s => s.ICamSerialNumber);

            // NOTE: unlike EF6, EF Core does not pluralize table names by
            // convention, so the PluralizingTableNameConvention removal
            // that the EF6 version needed is simply not required here -
            // the [Table("...")] attribute on each model is all that's
            // needed to match the wireframe's table names exactly.

            base.OnModelCreating(modelBuilder);
        }
    }
}
