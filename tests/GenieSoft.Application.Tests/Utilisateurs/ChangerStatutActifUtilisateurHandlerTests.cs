using GenieSoft.Application.Common.Exceptions;
using GenieSoft.Application.Utilisateurs.Commands.ChangerStatutActifUtilisateur;
using GenieSoft.Domain.Entities;
using GenieSoft.Domain.Interfaces;
using Moq;
using Xunit;

namespace GenieSoft.Application.Tests.Utilisateurs;

public class ChangerStatutActifUtilisateurHandlerTests
{
    private static readonly DateTime Maintenant = new(2026, 10, 6, 10, 0, 0, DateTimeKind.Utc);

    private static (ChangerStatutActifUtilisateurHandler handler, Utilisateur cible, Mock<IUnitOfWork> uow) Creer()
    {
        var etab = Guid.NewGuid();
        var cible = new Utilisateur(etab, "b.cible", "hash", "Cible");

        var repo = new Mock<IUtilisateurRepository>();
        repo.Setup(r => r.ObtenirParIdAsync(cible.Id, etab, It.IsAny<CancellationToken>())).ReturnsAsync(cible);

        var horloge = new Mock<IDateTimeProvider>();
        horloge.Setup(h => h.Maintenant).Returns(Maintenant);
        var uow = new Mock<IUnitOfWork>();

        return (new ChangerStatutActifUtilisateurHandler(repo.Object, horloge.Object, uow.Object), cible, uow);
    }

    [Fact]
    public async Task Handle_desactive_un_compte_actif()
    {
        var (handler, cible, uow) = Creer();

        await handler.Handle(new ChangerStatutActifUtilisateurCommand(cible.EtablissementId, cible.Id, false), CancellationToken.None);

        Assert.False(cible.Actif);
        uow.Verify(x => x.EnregistrerAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task Handle_reactive_un_compte_desactive()
    {
        var (handler, cible, _) = Creer();
        cible.Desactiver(Maintenant);

        await handler.Handle(new ChangerStatutActifUtilisateurCommand(cible.EtablissementId, cible.Id, true), CancellationToken.None);

        Assert.True(cible.Actif);
    }

    [Fact]
    public async Task Handle_cible_introuvable_leve_RessourceIntrouvable()
    {
        var (handler, cible, uow) = Creer();

        await Assert.ThrowsAsync<RessourceReferenceeIntrouvableException>(() =>
            handler.Handle(new ChangerStatutActifUtilisateurCommand(cible.EtablissementId, Guid.NewGuid(), false), CancellationToken.None));

        uow.Verify(x => x.EnregistrerAsync(It.IsAny<CancellationToken>()), Times.Never);
    }
}
