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
    private static CreerUtilisateurHandler CreerHandler(
        Mock<IUtilisateurRepository> utilisateurs, Mock<IPasswordHasher>? hasher = null, Mock<IGenerateurMotDePasse>? generateur = null,
        Mock<IJournalAuditRepository>? journalAudit = null, Mock<IUnitOfWork>? uow = null)
    {
        hasher ??= new Mock<IPasswordHasher>();
        hasher.Setup(h => h.Hacher(It.IsAny<string>())).Returns("hash-fictif");
        generateur ??= new Mock<IGenerateurMotDePasse>();
        generateur.Setup(g => g.Generer()).Returns("MotDePasseGenere123!");
        journalAudit ??= new Mock<IJournalAuditRepository>();
        uow ??= new Mock<IUnitOfWork>();

        return new CreerUtilisateurHandler(utilisateurs.Object, hasher.Object, generateur.Object, journalAudit.Object, uow.Object);
    }

    [Fact]
    public async Task Handle_cree_lutilisateur_si_le_nom_dutilisateur_est_disponible()
    {
        var etablissementId = Guid.NewGuid();
        var utilisateurs = new Mock<IUtilisateurRepository>();
        utilisateurs.Setup(r => r.ObtenirParNomUtilisateurAsync("m.issoufou", etablissementId, It.IsAny<CancellationToken>()))
            .ReturnsAsync((Utilisateur?)null);

        var journalAudit = new Mock<IJournalAuditRepository>();
        var uow = new Mock<IUnitOfWork>();
        var handler = CreerHandler(utilisateurs, journalAudit: journalAudit, uow: uow);

        var resultat = await handler.Handle(
            new CreerUtilisateurCommand(etablissementId, "m.issoufou", "Moussa Issoufou", null, null),
            CancellationToken.None);

        Assert.NotEqual(Guid.Empty, resultat.Id);
        Assert.Equal("MotDePasseGenere123!", resultat.MotDePasseTemporaire);
        utilisateurs.Verify(r => r.Ajouter(It.IsAny<Utilisateur>()), Times.Once);
        uow.Verify(u => u.EnregistrerAsync(It.IsAny<CancellationToken>()), Times.Once);
        journalAudit.Verify(j => j.Ajouter(It.IsAny<GenieSoft.Domain.Entities.JournalAudit>()), Times.Never);
    }

    [Fact]
    public async Task Handle_genere_un_mot_de_passe_et_pose_DoitChangerMotDePasse()
    {
        var etablissementId = Guid.NewGuid();
        var utilisateurs = new Mock<IUtilisateurRepository>();
        utilisateurs.Setup(r => r.ObtenirParNomUtilisateurAsync("m.issoufou", etablissementId, It.IsAny<CancellationToken>()))
            .ReturnsAsync((Utilisateur?)null);

        Utilisateur? cree = null;
        utilisateurs.Setup(r => r.Ajouter(It.IsAny<Utilisateur>())).Callback<Utilisateur>(u => cree = u);

        var handler = CreerHandler(utilisateurs);

        await handler.Handle(new CreerUtilisateurCommand(etablissementId, "m.issoufou", "Moussa Issoufou", "+227 90000000", "m.issoufou@ecole.ne"), CancellationToken.None);

        Assert.NotNull(cree);
        Assert.True(cree!.DoitChangerMotDePasse);
        Assert.Equal("+227 90000000", cree.Telephone);
        Assert.Equal("m.issoufou@ecole.ne", cree.Email);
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
        var generateur = new Mock<IGenerateurMotDePasse>();
        generateur.Setup(g => g.Generer()).Returns("MotDePasseGenereSecret1!");

        var journalAudit = new Mock<IJournalAuditRepository>();
        var handler = CreerHandler(utilisateurs, hasher, generateur, journalAudit);

        var resultat = await handler.Handle(
            new CreerUtilisateurCommand(etablissementId, "m.issoufou", "Moussa Issoufou", null, null, creePar),
            CancellationToken.None);

        journalAudit.Verify(j => j.Ajouter(It.Is<GenieSoft.Domain.Entities.JournalAudit>(a =>
            a.UtilisateurId == creePar
            && a.Module == ModulesAudit.Utilisateur
            && a.Action == ActionsAudit.Creation
            && a.TypeEntite == nameof(Utilisateur)
            && a.EntiteId == resultat.Id
            && !a.NouvellesValeurs!.Contains("hash-fictif-secret")
            && !a.NouvellesValeurs!.Contains("MotDePasseGenereSecret1!"))), Times.Once);
    }

    [Fact]
    public async Task Handle_refuse_un_nom_dutilisateur_deja_pris_dans_letablissement()
    {
        var etablissementId = Guid.NewGuid();
        var utilisateurExistant = new Utilisateur(etablissementId, "m.issoufou", "hash", "Moussa Issoufou");

        var utilisateurs = new Mock<IUtilisateurRepository>();
        utilisateurs.Setup(r => r.ObtenirParNomUtilisateurAsync("m.issoufou", etablissementId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(utilisateurExistant);

        var handler = CreerHandler(utilisateurs);

        await Assert.ThrowsAsync<NomUtilisateurDejaPrisException>(() => handler.Handle(
            new CreerUtilisateurCommand(etablissementId, "m.issoufou", "Un Autre Nom", null, null),
            CancellationToken.None));

        utilisateurs.Verify(r => r.Ajouter(It.IsAny<Utilisateur>()), Times.Never);
    }
}
