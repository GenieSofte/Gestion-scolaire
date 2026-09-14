using GenieSoft.Application.CreneauxEdt.Queries.ObtenirCreneaux;
using GenieSoft.Domain.Entities;
using GenieSoft.Domain.Interfaces;
using Moq;
using Xunit;

namespace GenieSoft.Application.Tests.CreneauxEdt;

public class ObtenirCreneauxHandlerTests
{
    [Fact]
    public async Task Handle_retourne_tous_les_creneaux_sans_filtre()
    {
        var etablissementId = Guid.NewGuid();
        var creneau1 = new CreneauEdt(etablissementId, Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), 1, TimeSpan.FromHours(8), TimeSpan.FromHours(9));
        var creneau2 = new CreneauEdt(etablissementId, Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), 2, TimeSpan.FromHours(10), TimeSpan.FromHours(11));
        var creneaux = new Mock<ICreneauEdtRepository>();
        creneaux.Setup(r => r.ObtenirTousAsync(etablissementId, It.IsAny<CancellationToken>())).ReturnsAsync(new[] { creneau1, creneau2 });
        var handler = new ObtenirCreneauxHandler(creneaux.Object);

        var resultat = await handler.Handle(new ObtenirCreneauxQuery(etablissementId, null, null, null), CancellationToken.None);

        Assert.Equal(2, resultat.Count);
    }

    [Fact]
    public async Task Handle_filtre_par_classe_quand_precise()
    {
        var etablissementId = Guid.NewGuid();
        var classeId = Guid.NewGuid();
        var creneauCible = new CreneauEdt(etablissementId, classeId, Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), 1, TimeSpan.FromHours(8), TimeSpan.FromHours(9));
        var creneauAutre = new CreneauEdt(etablissementId, Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), 1, TimeSpan.FromHours(8), TimeSpan.FromHours(9));
        var creneaux = new Mock<ICreneauEdtRepository>();
        creneaux.Setup(r => r.ObtenirTousAsync(etablissementId, It.IsAny<CancellationToken>())).ReturnsAsync(new[] { creneauCible, creneauAutre });
        var handler = new ObtenirCreneauxHandler(creneaux.Object);

        var resultat = await handler.Handle(new ObtenirCreneauxQuery(etablissementId, classeId, null, null), CancellationToken.None);

        Assert.Single(resultat);
        Assert.Equal(creneauCible.Id, resultat[0].Id);
    }
}
