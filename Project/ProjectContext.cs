using System.Diagnostics;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.Extensions.Logging;
public class ProjectContext : DbContext
{
    public DbSet<Trail> Trails {get; set;}
    public DbSet<Activity> Activities { get; set; }
    public ProjectContext()
    {
        
    }

    public ProjectContext(DbContextOptions<ProjectContext> options) 
        : base(options)
    {
        
    }

    protected override void OnConfiguring(DbContextOptionsBuilder options)
    {
        if (options.IsConfigured)
        {
            return;
        }

        IConfiguration config = new ConfigurationBuilder()
            .AddUserSecrets<ProjectContext>()
            .Build();

        options.UseSqlServer(config["ConnectionStrings:Project"]);
    }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.Entity<Trail>()
            .HasMany(t => t.Activities)
            .WithOne(a => a.Trail)
            .HasForeignKey(a => a.TrailId);
    }
}