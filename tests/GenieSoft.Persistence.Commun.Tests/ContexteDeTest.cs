using GenieSoft.Domain.Common;
using Microsoft.EntityFrameworkCore;

namespace GenieSoft.Persistence.Commun.Tests;

public sealed class EntiteDeTestPersistance : EntiteBase
{
    public string Nom { get; private set; } = string.Empty;

    private EntiteDeTestPersistance()
    {
    }

    public EntiteDeTestPersistance(string nom)
    {
        Id = Guid.NewGuid();
        Nom = nom;
        DateCreation = DateTime.UtcNow;
    }

    public void DefinirNom(string nom) => Nom = nom;
}

public sealed class ContexteDeTest : DbContext
{
    public DbSet<EntiteDeTestPersistance> Entites => Set<EntiteDeTestPersistance>();

    public ContexteDeTest(DbContextOptions<ContexteDeTest> options) : base(options)
    {
    }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<EntiteDeTestPersistance>(builder =>
        {
            builder.HasKey(e => e.Id);
            builder.Property(e => e.Nom);
        });
    }
}
