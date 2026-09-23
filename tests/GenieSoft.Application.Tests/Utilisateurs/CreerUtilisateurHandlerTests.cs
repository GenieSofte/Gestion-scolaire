using GenieSoft.Application.Common.Exceptions;
using GenieSoft.Application.Utilisateurs.Commands.CreerUtilisateur;
using GenieSoft.Domain.Common;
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

        var journalAudit = new Mock<IJournalAuditRepository>();
        var uow = new Mock<IUnitOfWork>();
        var handler = new CreerUtilisateurHandler(utilisateurs.Object, hasher.Object, journalAudit.Object, uow.Object);

        var id = await handler.Handle(
            new CreerUtilisateurCommand(etablissementId, "m.issoufou", "MotDePasseSolide123!", "Moussa Issoufou"),
            CancellationToken.None);

        Assert.NotEqual(Guid.Empty, id);
        utilisateurs.Verify(r => r.Ajouter(It.IsAny<Utilisateur>()), Times.Once);
        uow.Verify(u => u.EnregistrerAsync(It.IsAny<CancellationToken>()), Times.Once);
        journalAudit.Verify(j => j.Ajouter(It.IsAny<GenieSoft.Domain.Entities.JournalAudit>()), Times.Never);
    }

    [Fact]
    public async Task Handle_avec_CreePar_journalise_la_creation_sans_hash_ni_mot_de_passe()
    {
        var etablissementId = Guid.NewGuid();
        var creePar = Guid.NewGuid();
        var utilisateurs = new Mock<IUtilisateurRepository>();
        utilisateurs.Setup(r => r.ObtenirParNomUtilisateurAsync("m.issoufou", etablissementId, It.IsAny<CancellationToken>()))
            .ReturnsAsync((Utilisateur?)null);

        var hasher = new Mock<IPasswordHasher>();
        hasher.Setup(h => h.Hacher(It.IsAny<string>())).Returns("hash-fictif-secret");

        var journalAudit = new Mock<IJournalAuditRepository>();
        var uow = new Mock<IUnitOfWork>();
        var handler = new CreerUtilisateurHandler(utilisateurs.Object, hasher.Object, journalAudit.Object, uow.Object);

        var id = await handler.Handle(
            new CreerUtilisateurCommand(etablissementId, "m.issoufou", "MotDePasseSolide123!", "Moussa Issoufou", creePar),
            CancellationToken.None);

        journalAudit.Verify(j => j.Ajouter(It.Is<GenieSoft.Domain.Entities.JournalAudit>(a =>
            a.UtilisateurId == creePar
            && a.Module == ModulesAudit.Utilisateur
            && a.Action == ActionsAudit.Creation
            && a.TypeEntite == nameof(Utilisateur)
            && a.EntiteId == id
            && !a.NouvellesValeurs!.Contains("hash-fictif-secret")
            && !a.NouvellesValeurs!.Contains("MotDePasseSolide123!"))), Times.Once);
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
        var journalAudit = new Mock<IJournalAuditRepository>();
        var uow = new Mock<IUnitOfWork>();
        var handler = new CreerUtilisateurHandler(utilisateurs.Object, hasher.Object, journalAudit.Object, uow.Object);

        await Assert.ThrowsAsync<NomUtilisateurDejaPrisException>(() => handler.Handle(
            new CreerUtilisateurCommand(etablissementId, "m.issoufou", "MotDePasseSolide123!", "Un Autre Nom"),
            CancellationToken.None));

        utilisateurs.Verify(r => r.Ajouter(It.IsAny<Utilisateur>()), Times.Never);
    }
}
