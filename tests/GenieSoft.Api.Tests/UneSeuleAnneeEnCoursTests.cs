using GenieSoft.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace GenieSoft.Api.Tests;

/// <summary>Travail 17b : la base refuse deux années « en cours » dans une même école (index posé par la migration UneSeuleAnneeEnCours).</summary>
[Collection("Api")]
public sealed class UneSeuleAnneeEnCoursTests(GenieSoftApiFactory fabrique)
{
    [Fact]
    public async Task L_index_une_annee_en_cours_existe_apres_migration()
    {
        using var portee = fabrique.Services.CreateScope();
        var contexte = portee.ServiceProvider.GetRequiredService<GenieSoftDbContext>();
        var nombre = await contexte.Database
            .SqlQueryRaw<int>("SELECT COUNT(*)::int AS \"Value\" FROM pg_indexes WHERE indexname = 'ux_annee_scolaire_une_en_cours'")
            .SingleAsync();
        Assert.Equal(1, nombre);
    }
}
