using GenieSoft.Application.Synchronisation.Commands.PousserChangements;
using GenieSoft.Domain.Common;
using GenieSoft.Domain.Entities;
using GenieSoft.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Metadata;
using Xunit;

namespace GenieSoft.Infrastructure.Tests;

/// <summary>Chaque droit cité par <see cref="DroitsPoussee"/> existe parmi les permissions semées : une faute de frappe rendrait la table
/// refusée à tous les comptes, sans autre symptôme qu'une anomalie de synchronisation.</summary>
public class DroitsPousseeCodesTests
{
    [Fact]
    public void Chaque_droit_exige_a_la_poussee_existe_parmi_les_permissions()
    {
        var options = new DbContextOptionsBuilder<GenieSoftDbContext>().UseNpgsql("Host=localhost").Options;
        using var contexte = new GenieSoftDbContext(options);
        var semees = contexte.GetService<IDesignTimeModel>().Model.FindEntityType(typeof(Permission))!.GetSeedData()
            .Select(p => $"{p[nameof(Permission.Module)]}.{p[nameof(Permission.Action)]}")
            .ToHashSet();

        var inconnus = EntitesSynchronisables.NomsDeTables
            .SelectMany(table => new[] { "Creation", "Modification" }.SelectMany(op => DroitsPoussee.Decision(table, op).Droits))
            .Distinct().Where(droit => !semees.Contains(droit)).Order().ToArray();

        Assert.True(semees.Count > 100, $"Permissions semées introuvables ({semees.Count}).");
        Assert.True(inconnus.Length == 0, $"Droits inconnus : {string.Join(", ", inconnus)}");
    }
}
