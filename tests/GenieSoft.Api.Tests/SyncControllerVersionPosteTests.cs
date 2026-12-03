using GenieSoft.Api.Controllers;
using GenieSoft.Contracts.Synchronisation;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Configuration;
using Xunit;

namespace GenieSoft.Api.Tests;

/// <summary>Finances, Travail 6d : à la bascule, un poste resté à l'ancienne version (qui a encore « Assigner des frais ») est refusé
/// avant tout traitement ; rien n'est écrit et ses saisies restent sur le poste.</summary>
public class SyncControllerVersionPosteTests
{
    private static SyncController Controleur(string? minimum) => new(null!, null!,
        new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?> { ["Synchronisation:VersionProtocoleMinimale"] = minimum }).Build());

    [Fact]
    public async Task Un_poste_trop_ancien_est_refuse_avec_un_message_clair()
    {
        var reponse = await Controleur("3").Pousser(new PousserChangementsRequeteDto(Guid.NewGuid(), [], VersionProtocole: 2), CancellationToken.None);

        var refus = Assert.IsType<ObjectResult>(reponse.Result);
        Assert.Equal(426, refus.StatusCode);
        Assert.Contains("Ses saisies sont conservées", refus.Value!.ToString());
    }
}
