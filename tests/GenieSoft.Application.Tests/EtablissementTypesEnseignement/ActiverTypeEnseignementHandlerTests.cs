using GenieSoft.Application.Common.Exceptions;
using GenieSoft.Application.EtablissementTypesEnseignement.Commands.ActiverTypeEnseignement;
using GenieSoft.Domain.Entities;
using GenieSoft.Domain.Enums;
using GenieSoft.Domain.Interfaces;
using Moq;
using Xunit;

namespace GenieSoft.Application.Tests.EtablissementTypesEnseignement;

public class ActiverTypeEnseignementHandlerTests
{
    private static readonly DateTime Maintenant = new(2026, 9, 5, 10, 0, 0, DateTimeKind.Utc);

    private static (ActiverTypeEnseignementHandler handler, Mock<IEtablissementTypeEnseignementActifRepository> repo, Mock<IUnitOfWork> uow) CreerHandler(
        EtablissementTypeEnseignementActif? existant)
    {
        var repo = new Mock<IEtablissementTypeEnseignementActifRepository>();
        repo.Setup(r => r.ObtenirTousAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(existant is null ? [] : [existant]);

        var horloge = new Mock<IDateTimeProvider>();
        horloge.Setup(h => h.Maintenant).Returns(Maintenant);

        var uow = new Mock<IUnitOfWork>();
        var handler = new ActiverTypeEnseignementHandler(repo.Object, horloge.Object, uow.Object);

        return (handler, repo, uow);
    }

    [Fact]
    public async Task Handle_active_un_type_enseignement_non_encore_actif()
    {
        var (handler, repo, uow) = CreerHandler(existant: null);

        var id = await handler.Handle(new ActiverTypeEnseignementCommand(Guid.NewGuid(), TypeEnseignement.Professionnel), CancellationToken.None);

        Assert.NotEqual(Guid.Empty, id);
        repo.Verify(r => r.Ajouter(It.IsAny<EtablissementTypeEnseignementActif>()), Times.Once);
        uow.Verify(u => u.EnregistrerAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task Handle_leve_TypeEnseignementDejaActifException_si_deja_actif()
    {
        var existant = new EtablissementTypeEnseignementActif(Guid.NewGuid(), TypeEnseignement.General);
        var (handler, repo, _) = CreerHandler(existant);

        await Assert.ThrowsAsync<TypeEnseignementDejaActifException>(() =>
            handler.Handle(new ActiverTypeEnseignementCommand(Guid.NewGuid(), TypeEnseignement.General), CancellationToken.None));

        repo.Verify(r => r.Ajouter(It.IsAny<EtablissementTypeEnseignementActif>()), Times.Never);
    }

    [Fact]
    public async Task Travail8_une_ecole_generale_ne_peut_pas_devenir_aussi_professionnelle()
    {
        var existant = new EtablissementTypeEnseignementActif(Guid.NewGuid(), TypeEnseignement.General);
        var (handler, repo, _) = CreerHandler(existant);

        var ex = await Assert.ThrowsAsync<TypeEnseignementDejaActifException>(() =>
            handler.Handle(new ActiverTypeEnseignementCommand(Guid.NewGuid(), TypeEnseignement.Professionnel), CancellationToken.None));

        Assert.Contains("jamais les deux", ex.Message);
        repo.Verify(r => r.Ajouter(It.IsAny<EtablissementTypeEnseignementActif>()), Times.Never);
    }

    [Fact]
    public void Travail8_un_type_retire_ne_bloque_plus_le_choix()
    {
        var retire = new EtablissementTypeEnseignementActif(Guid.NewGuid(), TypeEnseignement.General);
        retire.MarquerSupprime(null, Maintenant);

        Assert.Null(EtablissementTypeEnseignementActif.MotifRefus([retire], TypeEnseignement.Professionnel));
    }
}
