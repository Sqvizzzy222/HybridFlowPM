using Microsoft.EntityFrameworkCore;
using HybridFlowPM.Models;

namespace HybridFlowPM.Data;

public class AppDbContext : DbContext
{
    public DbSet<Project> Projects { get; set; }
    public DbSet<Phase> Phases { get; set; }
    public DbSet<ProjectTask> Tasks { get; set; }
    public DbSet<Sprint> Sprints { get; set; }

    protected override void OnConfiguring(DbContextOptionsBuilder optionsBuilder)
    {
        optionsBuilder.UseSqlite("Data Source=hybridpm.db");
    }
}