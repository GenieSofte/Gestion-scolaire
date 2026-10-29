using GenieSoft.Application.Common.Exceptions;
using GenieSoft.Application.Utilisateurs.Commands.AssignerRoleUtilisateur;
using GenieSoft.Domain.Common;
using GenieSoft.Domain.Entities;
using GenieSoft.Domain.Interfaces;
using Moq;
using Xunit;

namespace GenieSoft.Application.Tests.Utilisateurs;

public class AssignerRoleUtilisateurHandlerTests
{
    private static (AssignerRoleUtilisateurHandler handler, Mock<IUtilisateurRoleRepository> utilisateurRoles, Mock<IUnitOfWork> uow) CreerHandler(
        Guid etablissementId, Utilisateur? utilisateurTrouve, Role? roleTrouve, IReadOnlyList<UtilisateurRole>? rolesExistants = null)
    {
        var utilisateurs = new Mock<IUtilisateurRepository>();
        utilisateurs.Setup(r => r.ObtenirParIdAsync(It.IsAny<Guid>(), etablissementId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(utilisateurTrouve);

        var roles = new Mock<IRoleRepository>();
        roles.Setup(r => r.ObtenirParIdAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>())).ReturnsAsync(roleTrouve);

        var utilisateurRoles = new Mock<IUtilisateurRoleRepository>();
        utilisateurRoles.Setup(r => r.ObtenirParUtilisateurAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(rolesExistants ?? []);

        var uow = new Mock<IUnitOfWork>();
        var horloge = new Mock<IDateTimeProvider>();
        horloge.Setup(h => h.Maintenant).Returns(new DateTime(2026, 10, 24, 10, 0, 0, DateTimeKind.Utc));
        var handler = new AssignerRoleUtilisateurHandler(utilisateurs.Object, roles.Object, utilisateurRoles.Object, horloge.Object, uow.Object, new Mock<IEnseignantRepository>().Object);

        return (handler, utilisateurRoles, uow);
    }

    [Fact]
    public async Task Handle_renouvelle_le_tampon_de_securite_pour_invalider_les_jetons_porteurs_de_l_ancien_role()
    {
        var etablissementId = Guid.NewGuid();
        var utilisateur = new Utilisateur(etablissementId, "m.issoufou", "hash", "Moussa Issoufou");
        var avant = utilisateur.TamponSecurite;
        var nouveauRole = new Role("COMPTABLE", "Comptable", true, null);
        var (handler, _, _) = CreerHandler(etablissementId, utilisateur, nouveauRole);

        await handler.Handle(new AssignerRoleUtilisateurCommand(etablissementId, utilisateur.Id, nouveauRole.Id, null), CancellationToken.None);

        Assert.NotEqual(avant, utilisateur.TamponSecurite);
    }

    [Fact]
    public async Task Handle_remplace_le_role_existant_par_le_nouveau()
    {
        var etablissementId = Guid.NewGuid();
        var utilisateur = new Utilisateur(etablissementId, "m.issoufou", "hash", "Moussa Issoufou");
        var roleActuel = new Role("ENSEIGNANT", "Enseignant", true, null);
        var nouveauRole = new Role("COMPTABLE", "Comptable", true, null);
        var attributionExistante = new UtilisateurRole(etablissementId, utilisateur.Id, roleActuel.Id, true, null);

        var (handler, utilisateurRoles, uow) = CreerHandler(etablissementId, utilisateur, nouveauRole, [attributionExistante]);

        await handler.Handle(new AssignerRoleUtilisateurCommand(etablissementId, utilisateur.Id, nouveauRole.Id, null), CancellationToken.None);

        utilisateurRoles.Verify(r => r.Retirer(attributionExistante), Times.Once);
        utilisateurRoles.Verify(r => r.Ajouter(It.Is<UtilisateurRole>(ur => ur.RoleId == nouveauRole.Id && ur.RolePrincipal)), Times.Once);
        uow.Verify(u => u.EnregistrerAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task Handle_leve_RessourceReferenceeIntrouvableException_si_lutilisateur_nappartient_pas_a_letablissement()
    {
        var etablissementId = Guid.NewGuid();
        var role = new Role("ENSEIGNANT", "Enseignant", true, null);
        var (handler, utilisateurRoles, uow) = CreerHandler(etablissementId, null, role);

        await Assert.ThrowsAsync<RessourceReferenceeIntrouvableException>(() => handler.Handle(
            new AssignerRoleUtilisateurCommand(etablissementId, Guid.NewGuid(), role.Id, null), CancellationToken.None));

        utilisateurRoles.Verify(r => r.Ajouter(It.IsAny<UtilisateurRole>()), Times.Never);
        uow.Verify(u => u.EnregistrerAsync(It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task Handle_leve_RessourceReferenceeIntrouvableException_si_le_role_est_introuvable()
    {
        var etablissementId = Guid.NewGuid();
        var utilisateur = new Utilisateur(etablissementId, "m.issoufou", "hash", "Moussa Issoufou");
        var (handler, utilisateurRoles, uow) = CreerHandler(etablissementId, utilisateur, null);

        await Assert.ThrowsAsync<RessourceReferenceeIntrouvableException>(() => handler.Handle(
            new AssignerRoleUtilisateurCommand(etablissementId, utilisateur.Id, Guid.NewGuid(), null), CancellationToken.None));

        utilisateurRoles.Verify(r => r.Ajouter(It.IsAny<UtilisateurRole>()), Times.Never);
        uow.Verify(u => u.EnregistrerAsync(It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task Handle_refuse_un_role_personnalise_dun_autre_etablissement()
    {
        var etablissementId = Guid.NewGuid();
        var autreEtablissementId = Guid.NewGuid();
        var utilisateur = new Utilisateur(etablissementId, "m.issoufou", "hash", "Moussa Issoufou");
        var rolePersonnaliseAutreEtablissement = new Role("SPECIAL", "Spécial", false, autreEtablissementId);

        var (handler, utilisateurRoles, uow) = CreerHandler(etablissementId, utilisateur, rolePersonnaliseAutreEtablissement);

        await Assert.ThrowsAsync<RessourceReferenceeIntrouvableException>(() => handler.Handle(
            new AssignerRoleUtilisateurCommand(etablissementId, utilisateur.Id, rolePersonnaliseAutreEtablissement.Id, null), CancellationToken.None));

        utilisateurRoles.Verify(r => r.Ajouter(It.IsAny<UtilisateurRole>()), Times.Never);
        uow.Verify(u => u.EnregistrerAsync(It.IsAny<CancellationToken>()), Times.Never);
    }
}
