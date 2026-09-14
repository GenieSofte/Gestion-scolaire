using GenieSoft.Application.Amorcage.Commands.AmorcerEtablissement;
using GenieSoft.Application.Common.Interfaces;
using GenieSoft.Domain.Entities;
using GenieSoft.Domain.Enums;
using GenieSoft.Domain.Exceptions;
using GenieSoft.Domain.Interfaces;
using Moq;
using Xunit;

namespace GenieSoft.Application.Tests.Amorcage;

public class AmorcerEtablissementHandlerTests
{
    private static AmorcerEtablissementHandler CreerHandler(
        Pays? pays,
        Role? roleAdministrateur,
        out Mock<IEtablissementRepository> etablissements,
        out Mock<IUtilisateurRepository> utilisateurs,
        out Mock<IUtilisateurRoleRepository> utilisateurRoles,
        out Mock<IUnitOfWork> uow)
    {
        var paysRepo = new Mock<IPaysRepository>();
        paysRepo.Setup(r => r.ObtenirParCodeAsync("NE", It.IsAny<CancellationToken>())).ReturnsAsync(pays);

        etablissements = new Mock<IEtablissementRepository>();
        utilisateurs = new Mock<IUtilisateurRepository>();
        utilisateurRoles = new Mock<IUtilisateurRoleRepository>();
        uow = new Mock<IUnitOfWork>();

        var roles = new Mock<IRoleRepository>();
        roles.Setup(r => r.ObtenirParCodeSystemeAsync("ADMINISTRATEUR", It.IsAny<CancellationToken>())).ReturnsAsync(roleAdministrateur);

        var hasher = new Mock<IPasswordHasher>();
        hasher.Setup(h => h.Hacher(It.IsAny<string>())).Returns("hash-fictif");

        return new AmorcerEtablissementHandler(
            etablissements.Object, paysRepo.Object, utilisateurs.Object, roles.Object,
            utilisateurRoles.Object, hasher.Object, uow.Object);
    }

    [Fact]
    public async Task Handle_cree_letablissement_lutilisateur_admin_et_leur_liaison_de_role()
    {
        var pays = new Pays("NE", "Niger", "Ministère de l'Éducation Nationale", "XOF", "Français");
        var roleAdministrateur = new Role("ADMINISTRATEUR", "Administrateur", systeme: true, etablissementId: null);
        var handler = CreerHandler(pays, roleAdministrateur, out var etablissements, out var utilisateurs, out var utilisateurRoles, out var uow);

        var commande = new AmorcerEtablissementCommand("NE", "Complexe Scolaire Le Sahel", Secteur.Prive, "admin.sahel", "MotDePasseSolide123!", "Aminata Souleymane");

        var resultat = await handler.Handle(commande, CancellationToken.None);

        Assert.NotEqual(Guid.Empty, resultat.EtablissementId);
        Assert.NotEqual(Guid.Empty, resultat.UtilisateurId);
        etablissements.Verify(r => r.Ajouter(It.IsAny<Etablissement>()), Times.Once);
        utilisateurs.Verify(r => r.Ajouter(It.IsAny<Utilisateur>()), Times.Once);
        utilisateurRoles.Verify(r => r.Ajouter(It.IsAny<UtilisateurRole>()), Times.Once);
        uow.Verify(u => u.EnregistrerAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task Handle_leve_une_exception_si_le_pays_est_inconnu()
    {
        var handler = CreerHandler(pays: null, roleAdministrateur: null, out _, out _, out _, out _);
        var commande = new AmorcerEtablissementCommand("XX", "École Fictive", Secteur.Public, "admin", "MotDePasseSolide123!", "Nom Complet");

        await Assert.ThrowsAsync<DomainException>(() => handler.Handle(commande, CancellationToken.None));
    }

    [Fact]
    public async Task Handle_leve_une_exception_si_le_role_administrateur_systeme_nest_pas_seede()
    {
        var pays = new Pays("NE", "Niger", "Ministère de l'Éducation Nationale", "XOF", "Français");
        var handler = CreerHandler(pays, roleAdministrateur: null, out _, out _, out _, out _);
        var commande = new AmorcerEtablissementCommand("NE", "Complexe Scolaire Le Sahel", Secteur.Prive, "admin.sahel", "MotDePasseSolide123!", "Aminata Souleymane");

        await Assert.ThrowsAsync<DomainException>(() => handler.Handle(commande, CancellationToken.None));
    }
}
