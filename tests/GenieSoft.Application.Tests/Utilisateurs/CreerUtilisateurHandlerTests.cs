using GenieSoft.Application.Common.Exceptions;
using GenieSoft.Application.Common.Interfaces;
using GenieSoft.Application.Utilisateurs.Commands.CreerUtilisateur;
using GenieSoft.Domain.Entities;
using GenieSoft.Domain.Interfaces;
using Moq;
using Xunit;

namespace GenieSoft.Application.Tests.Utilisateurs;

public class CreerUtilisateurHandlerTests
{
    [Fact]
    public async Task Handle_cree_lutilisateur_si_le_nom_dutilisateur_est_disponible()
    {
        var etablissementId = Guid.NewGuid();
        var utilisateurs = new Mock<IUtilisateurRepository>();
        utilisateurs.Setup(r => r.ObtenirParNomUtilisateurAsync("m.issoufou", etablissementId, It.IsAny<CancellationToken>()))
            .ReturnsAsync((Utilisateur?)null);

        var hasher = new Mock<IPasswordHasher>();
        hasher.Setup(h => h.Hacher(It.IsAny<string>())).Returns("hash-fictif");

        var uow = new Mock<IUnitOfWork>();
        var handler = new CreerUtilisateurHandler(utilisateurs.Object, hasher.Object, uow.Object);

        var id = await handler.Handle(
            new CreerUtilisateurCommand(etablissementId, "m.issoufou", "MotDePasseSolide123!", "Moussa Issoufou"),
            CancellationToken.None);

        Assert.NotEqual(Guid.Empty, id);
        utilisateurs.Verify(r => r.Ajouter(It.IsAny<Utilisateur>()), Times.Once);
        uow.Verify(u => u.EnregistrerAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task Handle_refuse_un_nom_dutilisateur_deja_pris_dans_letablissement()
    {
        var etablissementId = Guid.NewGuid();
        var utilisateurExistant = new Utilisateur(etablissementId, "m.issoufou", "hash", "Moussa Issoufou");

        var utilisateurs = new Mock<IUtilisateurRepository>();
        utilisateurs.Setup(r => r.ObtenirParNomUtilisateurAsync("m.issoufou", etablissementId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(utilisateurExistant);

        var hasher = new Mock<IPasswordHasher>();
        var uow = new Mock<IUnitOfWork>();
        var handler = new CreerUtilisateurHandler(utilisateurs.Object, hasher.Object, uow.Object);

        await Assert.ThrowsAsync<NomUtilisateurDejaPrisException>(() => handler.Handle(
            new CreerUtilisateurCommand(etablissementId, "m.issoufou", "MotDePasseSolide123!", "Un Autre Nom"),
            CancellationToken.None));

        utilisateurs.Verify(r => r.Ajouter(It.IsAny<Utilisateur>()), Times.Never);
    }
}
