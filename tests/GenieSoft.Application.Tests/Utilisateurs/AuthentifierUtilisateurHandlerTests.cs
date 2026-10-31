using GenieSoft.Application.Common.Exceptions;
using GenieSoft.Application.Common.Interfaces;
using GenieSoft.Application.Utilisateurs.Commands.AuthentifierUtilisateur;
using GenieSoft.Domain.Entities;
using GenieSoft.Domain.Enums;
using GenieSoft.Domain.Interfaces;
using Moq;
using Xunit;

namespace GenieSoft.Application.Tests.Utilisateurs;

public class AuthentifierUtilisateurHandlerTests
{
    private static readonly DateTime Maintenant = new(2026, 9, 5, 10, 0, 0, DateTimeKind.Utc);
    private const string MotDePasseClair = "MotDePasseSolide123!";
    private const string HashValide = "hash-valide";

    private static Utilisateur CreerUtilisateurActif(Guid etablissementId) =>
        new(etablissementId, "a.souley", HashValide, "Aminata Souleymane");

    private static (AuthentifierUtilisateurHandler handler, Mock<IUtilisateurRepository> utilisateurs, Mock<IUnitOfWork> uow) CreerHandler(
        Utilisateur? utilisateur, bool motDePasseValide, IReadOnlyList<string>? permissions = null,
        IReadOnlyList<UtilisateurRole>? rolesUtilisateur = null, Role? rolePrincipal = null, Etablissement? etablissement = null,
        Mock<IPasswordHasher>? hasher = null, Mock<IJournalAuditRepository>? journal = null)
    {
        var utilisateurs = new Mock<IUtilisateurRepository>();
        utilisateurs.Setup(r => r.ObtenirParNomUtilisateurAsync(It.IsAny<string>(), It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(utilisateur);

        var utilisateurRoles = new Mock<IUtilisateurRoleRepository>();
        utilisateurRoles.Setup(r => r.ObtenirParUtilisateurAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(rolesUtilisateur ?? Array.Empty<UtilisateurRole>());

        var permissionsRepo = new Mock<IPermissionRepository>();
        permissionsRepo.Setup(r => r.ObtenirParRolesAsync(It.IsAny<IEnumerable<Guid>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((permissions ?? Array.Empty<string>()).Select(c =>
            {
                var parties = c.Split('.');
                return new Permission(parties[0], parties[1]);
            }).ToList());

        var roles = new Mock<IRoleRepository>();
        roles.Setup(r => r.ObtenirParIdAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(rolePrincipal);

        hasher ??= new Mock<IPasswordHasher>();
        hasher.Setup(h => h.Verifier(MotDePasseClair, HashValide)).Returns(motDePasseValide);

        var jwt = new Mock<IJwtTokenGenerator>();
        jwt.Setup(j => j.GenererToken(It.IsAny<Utilisateur>(), It.IsAny<IReadOnlyList<string>>())).Returns("jeton-fictif");

        var horloge = new Mock<IDateTimeProvider>();
        horloge.Setup(h => h.Maintenant).Returns(Maintenant);

        var uow = new Mock<IUnitOfWork>();

        var etablissements = new Mock<IEtablissementRepository>();
        etablissements.Setup(e => e.ObtenirParIdAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(etablissement);

        var handler = new AuthentifierUtilisateurHandler(
            utilisateurs.Object, utilisateurRoles.Object, permissionsRepo.Object, roles.Object,
            hasher.Object, jwt.Object, horloge.Object, uow.Object, etablissements.Object, journalAudit: journal?.Object);

        return (handler, utilisateurs, uow);
    }

    [Fact]
    public async Task Handle_retourne_un_jeton_si_les_identifiants_sont_corrects()
    {
        var utilisateur = CreerUtilisateurActif(Guid.NewGuid());
        var (handler, _, uow) = CreerHandler(utilisateur, motDePasseValide: true, permissions: new[] { "utilisateur.consulter" });

        var resultat = await handler.Handle(new AuthentifierUtilisateurCommand("a.souley", MotDePasseClair, utilisateur.EtablissementId), CancellationToken.None);

        Assert.Equal("jeton-fictif", resultat.Token);
        Assert.Contains("utilisateur.consulter", resultat.Permissions);
        uow.Verify(u => u.EnregistrerAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task Handle_leve_IdentifiantsInvalidesException_si_lutilisateur_nexiste_pas()
    {
        var (handler, _, _) = CreerHandler(utilisateur: null, motDePasseValide: false);

        await Assert.ThrowsAsync<IdentifiantsInvalidesException>(() =>
            handler.Handle(new AuthentifierUtilisateurCommand("inconnu", MotDePasseClair, Guid.NewGuid()), CancellationToken.None));
    }

    [Fact]
    public async Task Handle_leve_IdentifiantsInvalidesException_si_le_mot_de_passe_est_faux_et_incremente_les_tentatives()
    {
        var utilisateur = CreerUtilisateurActif(Guid.NewGuid());
        var (handler, _, uow) = CreerHandler(utilisateur, motDePasseValide: false);

        await Assert.ThrowsAsync<IdentifiantsInvalidesException>(() =>
            handler.Handle(new AuthentifierUtilisateurCommand("a.souley", "mauvais-mot-de-passe", utilisateur.EtablissementId), CancellationToken.None));

        Assert.Equal(1, utilisateur.TentativesEchec);
        uow.Verify(u => u.EnregistrerAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    /// <summary>Un compte verrouillé répond EXACTEMENT comme un mauvais mot de passe, même avec le bon : une réponse
    /// distincte ferait du verrouillage un oracle (« ce mot de passe est le bon ») et révélerait que le compte existe.</summary>
    [Fact]
    public async Task Handle_verrouille_le_compte_apres_cinq_echecs_puis_refuse_meme_avec_le_bon_mot_de_passe_sans_le_reveler()
    {
        var utilisateur = CreerUtilisateurActif(Guid.NewGuid());
        for (var i = 0; i < 5; i++)
            utilisateur.EnregistrerEchecConnexion(Maintenant, seuilTentatives: 5, dureeVerrouillage: TimeSpan.FromMinutes(15));

        var (handler, _, _) = CreerHandler(utilisateur, motDePasseValide: true);

        await Assert.ThrowsAsync<IdentifiantsInvalidesException>(() =>
            handler.Handle(new AuthentifierUtilisateurCommand("a.souley", MotDePasseClair, utilisateur.EtablissementId), CancellationToken.None));
    }

    /// <summary>Un identifiant inconnu coûte le même calcul de hachage qu'un identifiant connu : sans cela, la durée de la réponse
    /// suffirait à savoir quels comptes existent.</summary>
    [Fact]
    public async Task Handle_un_identifiant_inconnu_calcule_quand_meme_un_hachage()
    {
        var hasher = new Mock<IPasswordHasher>();
        var (handler, _, _) = CreerHandler(utilisateur: null, motDePasseValide: false, hasher: hasher);

        await Assert.ThrowsAsync<IdentifiantsInvalidesException>(() =>
            handler.Handle(new AuthentifierUtilisateurCommand("inconnu", MotDePasseClair, Guid.NewGuid()), CancellationToken.None));

        hasher.Verify(h => h.Hacher(MotDePasseClair), Times.Once);
    }

    [Fact]
    public async Task Handle_un_compte_desactive_avec_un_mauvais_mot_de_passe_repond_comme_un_mauvais_mot_de_passe()
    {
        var utilisateur = CreerUtilisateurActif(Guid.NewGuid());
        utilisateur.Desactiver(Maintenant);
        var (handler, _, _) = CreerHandler(utilisateur, motDePasseValide: false);

        await Assert.ThrowsAsync<IdentifiantsInvalidesException>(() =>
            handler.Handle(new AuthentifierUtilisateurCommand("a.souley", "mauvais-mot-de-passe", utilisateur.EtablissementId), CancellationToken.None));
        Assert.Equal(1, utilisateur.TentativesEchec);
    }

    [Fact]
    public async Task Handle_le_resultat_reflete_DoitChangerMotDePasse()
    {
        var normal = CreerUtilisateurActif(Guid.NewGuid());
        var (h1, _, _) = CreerHandler(normal, motDePasseValide: true);
        var r1 = await h1.Handle(new AuthentifierUtilisateurCommand("a.souley", MotDePasseClair, normal.EtablissementId), CancellationToken.None);
        Assert.False(r1.DoitChangerMotDePasse);

        var reinitialise = CreerUtilisateurActif(Guid.NewGuid());
        reinitialise.ReinitialiserMotDePasse(HashValide, Maintenant);
        var (h2, _, _) = CreerHandler(reinitialise, motDePasseValide: true);
        var r2 = await h2.Handle(new AuthentifierUtilisateurCommand("a.souley", MotDePasseClair, reinitialise.EtablissementId), CancellationToken.None);
        Assert.True(r2.DoitChangerMotDePasse);
    }

    [Fact]
    public async Task Handle_refuse_un_mot_de_passe_temporaire_expire_et_l_accepte_avant_l_echeance()
    {
        var expire = CreerUtilisateurActif(Guid.NewGuid());
        expire.ReinitialiserMotDePasse(HashValide, Maintenant.AddHours(-73));
        var (h1, _, _) = CreerHandler(expire, motDePasseValide: true);
        await Assert.ThrowsAsync<MotDePasseTemporaireExpireException>(() =>
            h1.Handle(new AuthentifierUtilisateurCommand("a.souley", MotDePasseClair, expire.EtablissementId), CancellationToken.None));

        var valide = CreerUtilisateurActif(Guid.NewGuid());
        valide.ReinitialiserMotDePasse(HashValide, Maintenant.AddHours(-71));
        var (h2, _, _) = CreerHandler(valide, motDePasseValide: true);
        var resultat = await h2.Handle(new AuthentifierUtilisateurCommand("a.souley", MotDePasseClair, valide.EtablissementId), CancellationToken.None);
        Assert.True(resultat.DoitChangerMotDePasse);
    }

    [Fact]
    public async Task Handle_annonce_une_reinitialisation_par_le_support()
    {
        var utilisateur = CreerUtilisateurActif(Guid.NewGuid());
        utilisateur.ReinitialiserMotDePasseParSupport(HashValide, Maintenant.AddHours(-1));
        var (handler, _, _) = CreerHandler(utilisateur, motDePasseValide: true);

        var resultat = await handler.Handle(new AuthentifierUtilisateurCommand("a.souley", MotDePasseClair, utilisateur.EtablissementId), CancellationToken.None);

        Assert.Equal(Maintenant.AddHours(-1), resultat.ReinitialiseParSupportLe);
        Assert.True(resultat.DoitChangerMotDePasse);
    }

    [Fact]
    public async Task Handle_leve_CompteDesactiveException_si_le_compte_est_desactive()
    {
        var utilisateur = CreerUtilisateurActif(Guid.NewGuid());
        utilisateur.Desactiver(Maintenant);
        var (handler, _, _) = CreerHandler(utilisateur, motDePasseValide: true);

        await Assert.ThrowsAsync<CompteDesactiveException>(() =>
            handler.Handle(new AuthentifierUtilisateurCommand("a.souley", MotDePasseClair, utilisateur.EtablissementId), CancellationToken.None));
    }

    [Fact]
    public async Task Handle_leve_EtablissementSuspenduException_si_etablissement_suspendu()
    {
        var etablissement = new Etablissement(Guid.NewGuid(), "École Test", Secteur.Prive);
        etablissement.Suspendre("Impayé", Maintenant);
        var utilisateur = CreerUtilisateurActif(etablissement.Id);

        var (handler, _, _) = CreerHandler(utilisateur, motDePasseValide: true, etablissement: etablissement);

        await Assert.ThrowsAsync<EtablissementSuspenduException>(() =>
            handler.Handle(new AuthentifierUtilisateurCommand("a.souley", MotDePasseClair, etablissement.Id), CancellationToken.None));
    }

    /// <summary>La suspension (et son motif) n'est révélée qu'au détenteur du bon mot de passe : avec un mauvais, la réponse est celle
    /// d'un mauvais mot de passe — sinon n'importe qui connaissant un identifiant lirait le motif et saurait que le compte existe.</summary>
    [Fact]
    public async Task Handle_un_mauvais_mot_de_passe_sur_un_etablissement_suspendu_ne_revele_pas_la_suspension()
    {
        var etablissement = new Etablissement(Guid.NewGuid(), "École Test", Secteur.Prive);
        etablissement.Suspendre("Impayé", Maintenant);
        var utilisateur = CreerUtilisateurActif(etablissement.Id);

        var (handler, _, _) = CreerHandler(utilisateur, motDePasseValide: false, etablissement: etablissement);

        await Assert.ThrowsAsync<IdentifiantsInvalidesException>(() =>
            handler.Handle(new AuthentifierUtilisateurCommand("a.souley", "mauvais-mot-de-passe", etablissement.Id), CancellationToken.None));
    }

    [Fact]
    public async Task Handle_le_resultat_porte_le_nom_du_role_principal()
    {
        var etablissementId = Guid.NewGuid();
        var utilisateur = CreerUtilisateurActif(etablissementId);
        var roleId = Guid.NewGuid();
        var roleSecondaire = new UtilisateurRole(etablissementId, utilisateur.Id, Guid.NewGuid(), rolePrincipal: false, attribuePar: null);
        var rolePrincipalLien = new UtilisateurRole(etablissementId, utilisateur.Id, roleId, rolePrincipal: true, attribuePar: null);
        var role = new Role("SECRETARIAT", "Secrétariat", systeme: true, etablissementId: null);

        var (handler, _, _) = CreerHandler(
            utilisateur, motDePasseValide: true,
            rolesUtilisateur: [roleSecondaire, rolePrincipalLien], rolePrincipal: role);

        var resultat = await handler.Handle(new AuthentifierUtilisateurCommand("a.souley", MotDePasseClair, etablissementId), CancellationToken.None);

        Assert.Equal("Secrétariat", resultat.RoleNom);
    }

    [Fact]
    public async Task Handle_le_resultat_na_aucun_role_si_lutilisateur_nen_a_aucun()
    {
        var utilisateur = CreerUtilisateurActif(Guid.NewGuid());
        var (handler, _, _) = CreerHandler(utilisateur, motDePasseValide: true);

        var resultat = await handler.Handle(new AuthentifierUtilisateurCommand("a.souley", MotDePasseClair, utilisateur.EtablissementId), CancellationToken.None);

        Assert.Null(resultat.RoleNom);
    }

    [Fact]
    public async Task Une_connexion_et_un_echec_sont_traces_dans_le_journal()
    {
        // AUDIT Z5.
        var utilisateur = CreerUtilisateurActif(Guid.NewGuid());
        var journal = new Mock<IJournalAuditRepository>();
        var (reussie, _, _) = CreerHandler(utilisateur, motDePasseValide: true, journal: journal);
        await reussie.Handle(new AuthentifierUtilisateurCommand("a.souley", MotDePasseClair, utilisateur.EtablissementId), CancellationToken.None);

        var (ratee, _, _) = CreerHandler(utilisateur, motDePasseValide: false, journal: journal);
        await Assert.ThrowsAsync<IdentifiantsInvalidesException>(() =>
            ratee.Handle(new AuthentifierUtilisateurCommand("a.souley", MotDePasseClair, utilisateur.EtablissementId), CancellationToken.None));

        journal.Verify(j => j.Ajouter(It.Is<GenieSoft.Domain.Entities.JournalAudit>(a => a.Action == "connexion" && a.UtilisateurId == utilisateur.Id)), Times.Once);
        journal.Verify(j => j.Ajouter(It.Is<GenieSoft.Domain.Entities.JournalAudit>(a => a.Action == "echec_connexion")), Times.Once);
    }

    [Fact]
    public async Task Un_compte_verrouille_verifie_quand_meme_le_mot_de_passe()
    {
        // AUDIT Z14 : même coût de calcul, pour que le temps de réponse ne révèle pas le verrouillage.
        var utilisateur = CreerUtilisateurActif(Guid.NewGuid());
        for (var i = 0; i < 10; i++) utilisateur.EnregistrerEchecConnexion(Maintenant, 5, TimeSpan.FromMinutes(15));
        var hasher = new Mock<IPasswordHasher>();
        var (handler, _, _) = CreerHandler(utilisateur, motDePasseValide: true, hasher: hasher);

        await Assert.ThrowsAsync<IdentifiantsInvalidesException>(() =>
            handler.Handle(new AuthentifierUtilisateurCommand("a.souley", MotDePasseClair, utilisateur.EtablissementId), CancellationToken.None));

        hasher.Verify(h => h.Verifier(MotDePasseClair, HashValide), Times.Once);
    }
}
