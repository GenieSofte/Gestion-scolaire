using GenieSoft.Application.Echeanciers.Queries.ObtenirEcheanciers;
using GenieSoft.Domain.Entities;
using GenieSoft.Domain.Enums;
using GenieSoft.Domain.Interfaces;
using Moq;
using Xunit;

namespace GenieSoft.Application.Tests.Echeanciers;

public class ObtenirEcheanciersHandlerTests
{
    [Fact]
    public async Task Handle_retourne_EnRetard_quand_echeance_depassee_et_solde_positif_sans_jamais_persister()
    {
        var etablissementId = Guid.NewGuid();
        var echeancier = new Echeancier(etablissementId, Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), Guid.Parse("20262027-0000-0000-0000-000000000001"), 10000m, DateTime.UtcNow.AddDays(-30));
        var repo = new Mock<IEcheancierRepository>();
        repo.Setup(r => r.ObtenirTousAsync(etablissementId, It.IsAny<CancellationToken>())).ReturnsAsync(new List<Echeancier> { echeancier });
        var handler = new ObtenirEcheanciersHandler(repo.Object);

        var resultat = await handler.Handle(new ObtenirEcheanciersQuery(etablissementId), CancellationToken.None);

        Assert.Equal(StatutEcheancier.EnRetard, resultat.Single().Statut);
        Assert.Equal(StatutEcheancier.Actif, echeancier.Statut);
    }

    [Fact]
    public async Task Handle_retourne_Actif_quand_echeance_future()
    {
        var etablissementId = Guid.NewGuid();
        var echeancier = new Echeancier(etablissementId, Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), Guid.Parse("20262027-0000-0000-0000-000000000001"), 10000m, DateTime.UtcNow.AddDays(30));
        var repo = new Mock<IEcheancierRepository>();
        repo.Setup(r => r.ObtenirTousAsync(etablissementId, It.IsAny<CancellationToken>())).ReturnsAsync(new List<Echeancier> { echeancier });
        var handler = new ObtenirEcheanciersHandler(repo.Object);

        var resultat = await handler.Handle(new ObtenirEcheanciersQuery(etablissementId), CancellationToken.None);

        Assert.Equal(StatutEcheancier.Actif, resultat.Single().Statut);
    }

    [Fact]
    public async Task Handle_retourne_Solde_meme_avec_echeance_depassee()
    {
        var etablissementId = Guid.NewGuid();
        var echeancier = new Echeancier(etablissementId, Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), Guid.Parse("20262027-0000-0000-0000-000000000001"), 10000m, DateTime.UtcNow.AddDays(-30));
        echeancier.AppliquerPaiement(10000m, DateTime.UtcNow);
        var repo = new Mock<IEcheancierRepository>();
        repo.Setup(r => r.ObtenirTousAsync(etablissementId, It.IsAny<CancellationToken>())).ReturnsAsync(new List<Echeancier> { echeancier });
        var handler = new ObtenirEcheanciersHandler(repo.Object);

        var resultat = await handler.Handle(new ObtenirEcheanciersQuery(etablissementId), CancellationToken.None);

        Assert.Equal(StatutEcheancier.Solde, resultat.Single().Statut);
    }

    [Fact]
    public async Task Handle_renvoie_l_etat_exonere()
    {
        var etablissementId = Guid.NewGuid();
        var echeancier = new Echeancier(etablissementId, Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), Guid.Parse("20262027-0000-0000-0000-000000000001"), 10000m, DateTime.UtcNow.AddDays(30));
        echeancier.Exonerer("Orphelin", Guid.NewGuid(), DateTime.UtcNow);
        var repo = new Mock<IEcheancierRepository>();
        repo.Setup(r => r.ObtenirTousAsync(etablissementId, It.IsAny<CancellationToken>())).ReturnsAsync(new List<Echeancier> { echeancier });

        var resultat = await new ObtenirEcheanciersHandler(repo.Object).Handle(new ObtenirEcheanciersQuery(etablissementId), CancellationToken.None);

        Assert.Equal(EtatEcheancier.Exonere, resultat.Single().Etat);
    }
}
