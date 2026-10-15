using GenieSoft.Application.PeriodesNotation.Queries.ObtenirPeriodesNotation;
using GenieSoft.Domain.Entities;
using GenieSoft.Domain.Interfaces;
using Moq;
using Xunit;

namespace GenieSoft.Application.Tests.PeriodesNotation;

public class ObtenirPeriodesNotationHandlerTests
{
    /// <summary>RAPPORT.md §96 : le drapeau « en cours » n'a jamais pu être positionné par aucun code, si bien que la carte « bulletins »
    /// du tableau de bord affichait en permanence « Aucune période active ». L'état est désormais CALCULÉ d'après les dates du jour.</summary>
    [Fact]
    public async Task Handle_calcule_l_etat_en_cours_d_apres_les_dates_du_jour()
    {
        var etablissementId = Guid.NewGuid();
        var anneeId = Guid.NewGuid();
        var passee = new PeriodeNotation(etablissementId, anneeId, "Trimestre 1",
            new DateTime(2026, 9, 1, 0, 0, 0, DateTimeKind.Utc), new DateTime(2026, 11, 30, 0, 0, 0, DateTimeKind.Utc));
        var actuelle = new PeriodeNotation(etablissementId, anneeId, "Trimestre 2",
            new DateTime(2026, 12, 1, 0, 0, 0, DateTimeKind.Utc), new DateTime(2027, 3, 15, 0, 0, 0, DateTimeKind.Utc));
        var repo = new Mock<IPeriodeNotationRepository>();
        repo.Setup(r => r.ObtenirToutesAsync(etablissementId, It.IsAny<CancellationToken>())).ReturnsAsync([passee, actuelle]);
        var horloge = new Mock<IDateTimeProvider>();
        horloge.SetupGet(h => h.Maintenant).Returns(new DateTime(2027, 1, 20, 9, 30, 0, DateTimeKind.Utc));
        var handler = new ObtenirPeriodesNotationHandler(repo.Object, horloge.Object);

        var periodes = await handler.Handle(new ObtenirPeriodesNotationQuery(etablissementId), CancellationToken.None);

        Assert.False(periodes.Single(p => p.Nom == "Trimestre 1").EnCours);
        Assert.True(periodes.Single(p => p.Nom == "Trimestre 2").EnCours);
    }

    [Fact]
    public async Task Handle_ne_donne_aucune_periode_en_cours_hors_de_toute_periode()
    {
        var etablissementId = Guid.NewGuid();
        var periode = new PeriodeNotation(etablissementId, Guid.NewGuid(), "Trimestre 1",
            new DateTime(2026, 9, 1, 0, 0, 0, DateTimeKind.Utc), new DateTime(2026, 11, 30, 0, 0, 0, DateTimeKind.Utc));
        var repo = new Mock<IPeriodeNotationRepository>();
        repo.Setup(r => r.ObtenirToutesAsync(etablissementId, It.IsAny<CancellationToken>())).ReturnsAsync([periode]);
        var horloge = new Mock<IDateTimeProvider>();
        horloge.SetupGet(h => h.Maintenant).Returns(new DateTime(2027, 7, 15, 0, 0, 0, DateTimeKind.Utc));
        var handler = new ObtenirPeriodesNotationHandler(repo.Object, horloge.Object);

        var periodes = await handler.Handle(new ObtenirPeriodesNotationQuery(etablissementId), CancellationToken.None);

        Assert.All(periodes, p => Assert.False(p.EnCours));
    }
}
