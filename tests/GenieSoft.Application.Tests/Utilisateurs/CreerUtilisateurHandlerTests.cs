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
    private static readonly Guid RoleId = Guid.NewGuid();
    private static readonly Role RoleEnseignant = new("SECRETARIAT", "Secrétariat", true, null);
    private static readonly Guid IdRoleEnseignantReel = Guid.NewGuid();
    private static readonly Role RoleEnseignantReel = new("ENSEIGNANT", "Enseignant", true, null);
    private static readonly Mock<IEnseignantRepository> Enseignants = new();

    private static CreerUtilisateurHandler CreerHandler(
        Mock<IUtilisateurRepository> utilisateurs, Mock<IRoleRepository>? roles = null, Mock<IUtilisateurRoleRepository>? utilisateurRoles = null,
        Mock<IPasswordHasher>? hasher = null, Mock<IGenerateurMotDePasse>? generateur = null,
        Mock<IJournalAuditRepository>? journalAudit = null, Mock<IUnitOfWork>? uow = null)
    {
        roles ??= new Mock<IRoleRepository>();
        roles.Setup(r => r.ObtenirParIdAsync(RoleId, It.IsAny<CancellationToken>())).ReturnsAsync(RoleEnseignant);
        roles.Setup(r => r.ObtenirParIdAsync(IdRoleEnseignantReel, It.IsAny<CancellationToken>())).ReturnsAsync(RoleEnseignantReel);
        utilisateurRoles ??= new Mock<IUtilisateurRoleRepository>();
        hasher ??= new Mock<IPasswordHasher>();
        hasher.Setup(h => h.Hacher(It.IsAny<string>())).Returns("hash-fictif");
        generateur ??= new Mock<IGenerateurMotDePasse>();
        generateur.Setup(g => g.Generer()).Returns("MotDePasseGenere123!");
        journalAudit ??= new Mock<IJournalAuditRepository>();
        uow ??= new Mock<IUnitOfWork>();

        return new CreerUtilisateurHandler(utilisateurs.Object, roles.Object, utilisateurRoles.Object, hasher.Object, generateur.Object, journalAudit.Object, uow.Object, Enseignants.Object);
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
        var utilisateurRoles = new Mock<IUtilisateurRoleRepository>();
        var handler = CreerHandler(utilisateurs, utilisateurRoles: utilisateurRoles, journalAudit: journalAudit, uow: uow);

        var resultat = await handler.Handle(
            new CreerUtilisateurCommand(etablissementId, "m.issoufou", "Moussa Issoufou", RoleId, null, null),
            CancellationToken.None);

        Assert.NotEqual(Guid.Empty, resultat.Id);
        Assert.Equal("MotDePasseGenere123!", resultat.MotDePasseTemporaire);
        utilisateurs.Verify(r => r.Ajouter(It.IsAny<Utilisateur>()), Times.Once);
        utilisateurRoles.Verify(r => r.Ajouter(It.Is<UtilisateurRole>(ur => ur.RoleId == RoleId && ur.RolePrincipal)), Times.Once);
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

        await handler.Handle(new CreerUtilisateurCommand(etablissementId, "m.issoufou", "Moussa Issoufou", RoleId, "+227 90000000", "m.issoufou@ecole.ne"), CancellationToken.None);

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
        var handler = CreerHandler(utilisateurs, hasher: hasher, generateur: generateur, journalAudit: journalAudit);

        var resultat = await handler.Handle(
            new CreerUtilisateurCommand(etablissementId, "m.issoufou", "Moussa Issoufou", RoleId, null, null, creePar),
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
            new CreerUtilisateurCommand(etablissementId, "m.issoufou", "Un Autre Nom", RoleId, null, null),
            CancellationToken.None));

        utilisateurs.Verify(r => r.Ajouter(It.IsAny<Utilisateur>()), Times.Never);
    }

    [Fact]
    public async Task Handle_refuse_un_role_inexistant()
    {
        var etablissementId = Guid.NewGuid();
        var utilisateurs = new Mock<IUtilisateurRepository>();
        utilisateurs.Setup(r => r.ObtenirParNomUtilisateurAsync("m.issoufou", etablissementId, It.IsAny<CancellationToken>()))
            .ReturnsAsync((Utilisateur?)null);

        var roles = new Mock<IRoleRepository>();
        roles.Setup(r => r.ObtenirParIdAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>())).ReturnsAsync((Role?)null);
        var handler = CreerHandler(utilisateurs, roles: roles);

        await Assert.ThrowsAsync<RessourceReferenceeIntrouvableException>(() => handler.Handle(
            new CreerUtilisateurCommand(etablissementId, "m.issoufou", "Moussa Issoufou", Guid.NewGuid(), null, null),
            CancellationToken.None));

        utilisateurs.Verify(r => r.Ajouter(It.IsAny<Utilisateur>()), Times.Never);
    }

    // ----- Compte Enseignant lié à sa fiche (RAPPORT.md §143) -----

    [Fact]
    public async Task Un_compte_Enseignant_sans_fiche_est_refuse()
    {
        var utilisateurs = new Mock<IUtilisateurRepository>();
        var handler = CreerHandler(utilisateurs);

        var ex = await Assert.ThrowsAsync<GenieSoft.Domain.Exceptions.DomainException>(() => handler.Handle(
            new CreerUtilisateurCommand(Guid.NewGuid(), "a.garba", "Amadou Garba", IdRoleEnseignantReel, null, null), CancellationToken.None));

        Assert.StartsWith("Choisissez l'enseignant", ex.Message);
        utilisateurs.Verify(r => r.Ajouter(It.IsAny<Utilisateur>()), Times.Never);
    }

    [Fact]
    public async Task Un_compte_Enseignant_est_lie_a_sa_fiche_et_une_fiche_n_a_qu_un_compte()
    {
        var etablissementId = Guid.NewGuid();
        var enseignant = new Enseignant(etablissementId, "Amadou", "Garba", Guid.NewGuid());
        Enseignants.Setup(r => r.ObtenirParIdAsync(enseignant.Id, etablissementId, It.IsAny<CancellationToken>())).ReturnsAsync(enseignant);
        var handler = CreerHandler(new Mock<IUtilisateurRepository>());

        var resultat = await handler.Handle(new CreerUtilisateurCommand(
            etablissementId, "a.garba", "Amadou Garba", IdRoleEnseignantReel, null, null, EnseignantId: enseignant.Id), CancellationToken.None);
        Assert.Equal(resultat.Id, enseignant.UtilisateurId);

        await Assert.ThrowsAsync<GenieSoft.Domain.Exceptions.DomainException>(() => handler.Handle(new CreerUtilisateurCommand(
            etablissementId, "a.garba2", "Amadou Garba", IdRoleEnseignantReel, null, null, EnseignantId: enseignant.Id), CancellationToken.None));
    }

    [Fact]
    public async Task Une_fiche_enseignant_ne_peut_etre_liee_qu_a_un_compte_Enseignant()
    {
        var handler = CreerHandler(new Mock<IUtilisateurRepository>());

        await Assert.ThrowsAsync<GenieSoft.Domain.Exceptions.DomainException>(() => handler.Handle(new CreerUtilisateurCommand(
            Guid.NewGuid(), "s.issa", "Safi Issa", RoleId, null, null, EnseignantId: Guid.NewGuid()), CancellationToken.None));
    }
}
