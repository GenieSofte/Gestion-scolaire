using GenieSoft.Application.Common.Exceptions;
using GenieSoft.Application.PeriodesNotation.Commands.CreerPeriodeNotation;
using GenieSoft.Domain.Entities;
using GenieSoft.Domain.Interfaces;
using Moq;
using Xunit;

namespace GenieSoft.Application.Tests.PeriodesNotation;

public class CreerPeriodeNotationHandlerTests
{
    private static (CreerPeriodeNotationHandler handler, Mock<IPeriodeNotationRepository> periodes) CreerHandler(
        Guid etablissementId, Guid anneeScolaireId, bool anneeScolaireTrouvee = true)
    {
        var periodes = new Mock<IPeriodeNotationRepository>();

        var anneesScolaires = new Mock<IAnneeScolaireRepository>();
        anneesScolaires.Setup(r => r.ObtenirParIdAsync(anneeScolaireId, etablissementId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(anneeScolaireTrouvee
                ? new AnneeScolaire(etablissementId, "2026-2027", DateTime.UtcNow, DateTime.UtcNow.AddMonths(9))
                : null);

        var uow = new Mock<IUnitOfWork>();
        var handler = new CreerPeriodeNotationHandler(periodes.Object, anneesScolaires.Object, uow.Object);

        return (handler, periodes);
    }

    [Fact]
    public async Task Handle_cree_une_periode_de_notation_et_retourne_son_identifiant()
    {
        var etablissementId = Guid.NewGuid();
        var anneeScolaireId = Guid.NewGuid();
        var (handler, periodes) = CreerHandler(etablissementId, anneeScolaireId);
        var debut = new DateTime(2026, 9, 1, 0, 0, 0, DateTimeKind.Utc);
        var fin = new DateTime(2026, 12, 20, 0, 0, 0, DateTimeKind.Utc);

        var id = await handler.Handle(
            new CreerPeriodeNotationCommand(etablissementId, anneeScolaireId, "1er trimestre", debut, fin),
            CancellationToken.None);

        Assert.NotEqual(Guid.Empty, id);
        periodes.Verify(r => r.Ajouter(It.IsAny<PeriodeNotation>()), Times.Once);
    }

    [Fact]
    public async Task Handle_leve_RessourceReferenceeIntrouvableException_si_lannee_scolaire_nappartient_pas_a_letablissement()
    {
        var etablissementId = Guid.NewGuid();
        var anneeScolaireId = Guid.NewGuid();
        var (handler, periodes) = CreerHandler(etablissementId, anneeScolaireId, anneeScolaireTrouvee: false);
        var debut = new DateTime(2026, 9, 1, 0, 0, 0, DateTimeKind.Utc);
        var fin = new DateTime(2026, 12, 20, 0, 0, 0, DateTimeKind.Utc);

        await Assert.ThrowsAsync<RessourceReferenceeIntrouvableException>(() => handler.Handle(
            new CreerPeriodeNotationCommand(etablissementId, anneeScolaireId, "1er trimestre", debut, fin),
            CancellationToken.None));

        periodes.Verify(r => r.Ajouter(It.IsAny<PeriodeNotation>()), Times.Never);
    }
}
