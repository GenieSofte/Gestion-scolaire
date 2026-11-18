using GenieSoft.Application.Common.Exceptions;
using GenieSoft.Application.Common.Interfaces;
using GenieSoft.Application.Utilisateurs;
using GenieSoft.Application.Utilisateurs.Commands.AssignerRoleUtilisateur;
using GenieSoft.Application.Utilisateurs.Commands.ChangerStatutActifUtilisateur;
using GenieSoft.Application.Utilisateurs.Commands.TransmettreAdministrationPrincipale;
using GenieSoft.Domain.Common;
using GenieSoft.Domain.Entities;
using GenieSoft.Domain.Interfaces;
using Moq;
using Xunit;

namespace GenieSoft.Application.Tests.Utilisateurs;

/// <summary>RAPPORT.md §154 : l'administrateur principal ne se perd jamais.</summary>
public class AdministrateurPrincipalTests
{
    private static readonly Guid Ecole = Guid.NewGuid();
    private static readonly DateTime Maintenant = new(2026, 11, 18, 10, 0, 0, DateTimeKind.Utc);

    private static Utilisateur Compte(string nom, bool principal = false)
    {
        var u = new Utilisateur(Ecole, nom, "hash-" + nom, nom);
        if (principal) u.DefinirAdministrateurPrincipal(true, Maintenant);
        return u;
    }

    private static Mock<IUtilisateurRepository> Depot(params Utilisateur[] comptes)
    {
        var depot = new Mock<IUtilisateurRepository>();
        foreach (var c in comptes)
            depot.Setup(r => r.ObtenirParIdAsync(c.Id, Ecole, It.IsAny<CancellationToken>())).ReturnsAsync(c);
        return depot;
    }

    private static Mock<IDateTimeProvider> Horloge()
    {
        var h = new Mock<IDateTimeProvider>();
        h.Setup(x => x.Maintenant).Returns(Maintenant);
        return h;
    }

    [Fact]
    public async Task Un_autre_administrateur_ne_peut_pas_changer_le_role_du_principal()
    {
        var principal = Compte("directeur", principal: true);
        var autre = Compte("adjoint");
        var roles = new Mock<IRoleRepository>();
        roles.Setup(r => r.ObtenirParIdAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>())).ReturnsAsync(new Role("COMPTABLE", "Comptable", true, null));
        var uow = new Mock<IUnitOfWork>();
        var handler = new AssignerRoleUtilisateurHandler(Depot(principal).Object, roles.Object, new Mock<IUtilisateurRoleRepository>().Object,
            Horloge().Object, uow.Object, new Mock<IEnseignantRepository>().Object);

        var ex = await Assert.ThrowsAsync<AdministrateurPrincipalProtegeException>(() =>
            handler.Handle(new AssignerRoleUtilisateurCommand(Ecole, principal.Id, Guid.NewGuid(), autre.Id), CancellationToken.None));

        Assert.Equal(ProtectionAdministrateurPrincipal.MessageAutreCompte, ex.Message);
        uow.Verify(u => u.EnregistrerAsync(It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task Le_principal_ne_peut_pas_se_retrograder_lui_meme()
    {
        var principal = Compte("directeur", principal: true);
        var roles = new Mock<IRoleRepository>();
        roles.Setup(r => r.ObtenirParIdAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>())).ReturnsAsync(new Role("COMPTABLE", "Comptable", true, null));
        var handler = new AssignerRoleUtilisateurHandler(Depot(principal).Object, roles.Object, new Mock<IUtilisateurRoleRepository>().Object,
            Horloge().Object, new Mock<IUnitOfWork>().Object, new Mock<IEnseignantRepository>().Object);

        var ex = await Assert.ThrowsAsync<AdministrateurPrincipalProtegeException>(() =>
            handler.Handle(new AssignerRoleUtilisateurCommand(Ecole, principal.Id, Guid.NewGuid(), principal.Id), CancellationToken.None));

        Assert.Equal(ProtectionAdministrateurPrincipal.MessageLuiMeme, ex.Message);
    }

    [Fact]
    public async Task Le_principal_ne_peut_pas_etre_desactive_mais_peut_etre_reactive()
    {
        var principal = Compte("directeur", principal: true);
        var handler = new ChangerStatutActifUtilisateurHandler(Depot(principal).Object, Horloge().Object, new Mock<IUnitOfWork>().Object);

        await Assert.ThrowsAsync<AdministrateurPrincipalProtegeException>(() =>
            handler.Handle(new ChangerStatutActifUtilisateurCommand(Ecole, principal.Id, false, Guid.NewGuid()), CancellationToken.None));
        Assert.True(principal.Actif);

        await handler.Handle(new ChangerStatutActifUtilisateurCommand(Ecole, principal.Id, true, Guid.NewGuid()), CancellationToken.None);
    }

    [Fact]
    public void Seul_le_principal_reinitialise_son_propre_mot_de_passe()
    {
        var principal = Compte("directeur", principal: true);

        Assert.Throws<AdministrateurPrincipalProtegeException>(() => ProtectionAdministrateurPrincipal.VerifierReinitialisation(principal, Guid.NewGuid()));
        ProtectionAdministrateurPrincipal.VerifierReinitialisation(principal, principal.Id);
        ProtectionAdministrateurPrincipal.VerifierReinitialisation(Compte("adjoint"), Guid.NewGuid());
    }

    private static (TransmettreAdministrationPrincipaleHandler, Mock<IUnitOfWork>, Mock<IJournalAuditRepository>) Transmission(
        Role roleSuccesseur, bool motDePasseCorrect, params Utilisateur[] comptes)
    {
        var utilisateurRoles = new Mock<IUtilisateurRoleRepository>();
        utilisateurRoles.Setup(r => r.ObtenirParUtilisateurAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((Guid id, CancellationToken _) => [new UtilisateurRole(Ecole, id, roleSuccesseur.Id, true, null)]);
        var roles = new Mock<IRoleRepository>();
        roles.Setup(r => r.ObtenirParIdAsync(roleSuccesseur.Id, It.IsAny<CancellationToken>())).ReturnsAsync(roleSuccesseur);
        var hasher = new Mock<IPasswordHasher>();
        hasher.Setup(h => h.Verifier(It.IsAny<string>(), It.IsAny<string>())).Returns(motDePasseCorrect);
        var uow = new Mock<IUnitOfWork>();
        var journal = new Mock<IJournalAuditRepository>();
        return (new TransmettreAdministrationPrincipaleHandler(Depot(comptes).Object, utilisateurRoles.Object, roles.Object, hasher.Object,
            Horloge().Object, journal.Object, uow.Object), uow, journal);
    }

    private static Role Administrateur() => new("ADMINISTRATEUR", "Administrateur", true, null);

    [Fact]
    public async Task La_transmission_deplace_le_titre_en_une_seule_fois_et_laisse_une_trace()
    {
        var principal = Compte("directeur", principal: true);
        var adjoint = Compte("adjoint");
        var (handler, uow, journal) = Transmission(Administrateur(), true, principal, adjoint);

        await handler.Handle(new TransmettreAdministrationPrincipaleCommand(Ecole, principal.Id, adjoint.Id, "secret"), CancellationToken.None);

        Assert.False(principal.EstAdministrateurPrincipal);
        Assert.True(adjoint.EstAdministrateurPrincipal);
        journal.Verify(j => j.Ajouter(It.Is<GenieSoft.Domain.Entities.JournalAudit>(a => a.Action == ActionsAudit.TransmissionAdministrationPrincipale)), Times.Once);
        uow.Verify(u => u.EnregistrerAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task Un_mot_de_passe_faux_ne_transmet_rien()
    {
        var principal = Compte("directeur", principal: true);
        var adjoint = Compte("adjoint");
        var (handler, _, _) = Transmission(Administrateur(), false, principal, adjoint);

        await Assert.ThrowsAsync<MotDePasseActuelIncorrectException>(() =>
            handler.Handle(new TransmettreAdministrationPrincipaleCommand(Ecole, principal.Id, adjoint.Id, "faux"), CancellationToken.None));

        Assert.True(principal.EstAdministrateurPrincipal);
        Assert.False(adjoint.EstAdministrateurPrincipal);
    }

    [Fact]
    public async Task Un_administrateur_ordinaire_ne_peut_pas_s_attribuer_le_titre()
    {
        var principal = Compte("directeur", principal: true);
        var adjoint = Compte("adjoint");
        var (handler, _, _) = Transmission(Administrateur(), true, principal, adjoint);

        await Assert.ThrowsAsync<AdministrateurPrincipalProtegeException>(() =>
            handler.Handle(new TransmettreAdministrationPrincipaleCommand(Ecole, adjoint.Id, adjoint.Id, "secret"), CancellationToken.None));

        Assert.True(principal.EstAdministrateurPrincipal);
    }

    [Fact]
    public async Task Le_titre_ne_va_pas_a_un_compte_qui_n_est_pas_administrateur()
    {
        var principal = Compte("directeur", principal: true);
        var comptable = Compte("comptable");
        var (handler, _, _) = Transmission(new Role("COMPTABLE", "Comptable", true, null), true, principal, comptable);

        await Assert.ThrowsAsync<AdministrateurPrincipalProtegeException>(() =>
            handler.Handle(new TransmettreAdministrationPrincipaleCommand(Ecole, principal.Id, comptable.Id, "secret"), CancellationToken.None));

        Assert.True(principal.EstAdministrateurPrincipal);
        Assert.False(comptable.EstAdministrateurPrincipal);
    }
}
