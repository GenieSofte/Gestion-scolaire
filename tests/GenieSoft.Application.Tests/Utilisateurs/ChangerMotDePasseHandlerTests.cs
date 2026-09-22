using GenieSoft.Application.Common.Exceptions;
using GenieSoft.Application.Common.Interfaces;
using GenieSoft.Application.Utilisateurs.Commands.ChangerMotDePasse;
using GenieSoft.Domain.Entities;
using GenieSoft.Domain.Interfaces;
using Moq;
using Xunit;

namespace GenieSoft.Application.Tests.Utilisateurs;

public class ChangerMotDePasseHandlerTests
{
    private static readonly DateTime Maintenant = new(2026, 9, 21, 10, 0, 0, DateTimeKind.Utc);

    [Fact]
    public async Task Handle_change_le_mot_de_passe_si_lactuel_est_correct()
    {
        var etablissementId = Guid.NewGuid();
        var utilisateur = new Utilisateur(etablissementId, "a.souley", "ancien-hash", "Aminata Souleymane");

        var utilisateurs = new Mock<IUtilisateurRepository>();
        utilisateurs.Setup(r => r.ObtenirParIdAsync(utilisateur.Id, etablissementId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(utilisateur);

        var hasher = new Mock<IPasswordHasher>();
        hasher.Setup(h => h.Verifier("ancien-mdp", "ancien-hash")).Returns(true);
        hasher.Setup(h => h.Hacher("NouveauMotDePasseSolide123!")).Returns("nouveau-hash");

        var horloge = new Mock<IDateTimeProvider>();
        horloge.Setup(h => h.Maintenant).Returns(Maintenant);

        var uow = new Mock<IUnitOfWork>();
        var handler = new ChangerMotDePasseHandler(utilisateurs.Object, hasher.Object, horloge.Object, uow.Object);

        await handler.Handle(
            new ChangerMotDePasseCommand(etablissementId, utilisateur.Id, "ancien-mdp", "NouveauMotDePasseSolide123!"),
            CancellationToken.None);

        Assert.Equal("nouveau-hash", utilisateur.MotDePasseHash);
        uow.Verify(u => u.EnregistrerAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task Handle_refuse_si_le_mot_de_passe_actuel_est_incorrect()
    {
        var etablissementId = Guid.NewGuid();
        var utilisateur = new Utilisateur(etablissementId, "a.souley", "ancien-hash", "Aminata Souleymane");

        var utilisateurs = new Mock<IUtilisateurRepository>();
        utilisateurs.Setup(r => r.ObtenirParIdAsync(utilisateur.Id, etablissementId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(utilisateur);

        var hasher = new Mock<IPasswordHasher>();
        hasher.Setup(h => h.Verifier(It.IsAny<string>(), It.IsAny<string>())).Returns(false);

        var horloge = new Mock<IDateTimeProvider>();
        var uow = new Mock<IUnitOfWork>();
        var handler = new ChangerMotDePasseHandler(utilisateurs.Object, hasher.Object, horloge.Object, uow.Object);

        await Assert.ThrowsAsync<MotDePasseActuelIncorrectException>(() => handler.Handle(
            new ChangerMotDePasseCommand(etablissementId, utilisateur.Id, "mauvais-mdp", "NouveauMotDePasseSolide123!"),
            CancellationToken.None));

        uow.Verify(u => u.EnregistrerAsync(It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task Handle_refuse_un_utilisateur_introuvable()
    {
        var etablissementId = Guid.NewGuid();
        var utilisateurId = Guid.NewGuid();

        var utilisateurs = new Mock<IUtilisateurRepository>();
        utilisateurs.Setup(r => r.ObtenirParIdAsync(utilisateurId, etablissementId, It.IsAny<CancellationToken>()))
            .ReturnsAsync((Utilisateur?)null);

        var handler = new ChangerMotDePasseHandler(utilisateurs.Object, Mock.Of<IPasswordHasher>(), Mock.Of<IDateTimeProvider>(), Mock.Of<IUnitOfWork>());

        await Assert.ThrowsAsync<RessourceReferenceeIntrouvableException>(() => handler.Handle(
            new ChangerMotDePasseCommand(etablissementId, utilisateurId, "ancien-mdp", "NouveauMotDePasseSolide123!"),
            CancellationToken.None));
    }
}
