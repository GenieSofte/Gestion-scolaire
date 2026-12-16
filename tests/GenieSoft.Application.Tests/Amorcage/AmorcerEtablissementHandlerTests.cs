using GenieSoft.Application.Amorcage.Commands.AmorcerEtablissement;
using GenieSoft.Domain.Common;
using GenieSoft.Domain.Entities;
using GenieSoft.Domain.Enums;
using GenieSoft.Domain.Exceptions;
using GenieSoft.Domain.Interfaces;
using Moq;
using Xunit;

namespace GenieSoft.Application.Tests.Amorcage;

public class AmorcerEtablissementHandlerTests
{
    private readonly Mock<ICodeRattachementRepository> _codesRattachement = new();

    private AmorcerEtablissementHandler CreerHandler(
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
            utilisateurRoles.Object, _codesRattachement.Object, hasher.Object, uow.Object);
    }

    private static Pays Niger() =>
        new("NE", new FichePays("Niger", "République du Niger", "Fraternité – Travail – Progrès", "#E05206;#FFFFFF;#0DB02B",
            "Ministère de l'Éducation Nationale", "Ministère de l'Enseignement Professionnel et Technique", "D.R.E.S",
            ["Maradi", "Niamey"], "XOF", "Français", "OBEECS"));

    [Fact]
    public async Task Handle_copie_la_fiche_du_pays_et_preremplit_les_mentions_officielles()
    {
        var roleAdministrateur = new Role("ADMINISTRATEUR", "Administrateur", systeme: true, etablissementId: null);
        var handler = CreerHandler(Niger(), roleAdministrateur, out var etablissements, out _, out _, out _);
        Etablissement? cree = null;
        etablissements.Setup(r => r.Ajouter(It.IsAny<Etablissement>())).Callback<Etablissement>(e => cree = e);

        await handler.Handle(new AmorcerEtablissementCommand("NE", "Complexe Scolaire Le Sahel", Secteur.Prive, "admin.sahel",
            "MotDePasseSolide123!", "Aminata Souleymane"), CancellationToken.None);

        Assert.NotNull(cree);
        Assert.Equal("Niger", cree.NomPays);
        Assert.Equal(["Maradi", "Niamey"], cree.ListeRegionsPays);
        Assert.Equal("République du Niger", cree.IntituleEtat);
        Assert.Equal("Ministère de l'Éducation Nationale", cree.MinistereGeneral);
        Assert.Equal("Ministère de l'Enseignement Professionnel et Technique", cree.MinistereProfessionnel);
        Assert.Equal("D.R.E.S", cree.DirectionRegionale);
    }

    /// <summary>RAPPORT.md §154 : le compte créé avec l'école en est l'administrateur principal.</summary>
    [Fact]
    public async Task Handle_fait_du_premier_compte_l_administrateur_principal()
    {
        var roleAdministrateur = new Role("ADMINISTRATEUR", "Administrateur", systeme: true, etablissementId: null);
        var handler = CreerHandler(Niger(), roleAdministrateur, out _, out var utilisateurs, out _, out _);
        Utilisateur? cree = null;
        utilisateurs.Setup(r => r.Ajouter(It.IsAny<Utilisateur>())).Callback<Utilisateur>(u => cree = u);

        await handler.Handle(new AmorcerEtablissementCommand("NE", "Complexe Scolaire Le Sahel", Secteur.Prive, "admin.sahel",
            "MotDePasseSolide123!", "Aminata Souleymane"), CancellationToken.None);

        Assert.True(cree?.EstAdministrateurPrincipal);
    }

    /// <summary>Le code que le tableau de bord affiche, et que le poste neuf demande au premier lancement (2026-10-28).</summary>
    [Fact]
    public async Task Handle_donne_a_l_ecole_son_code_de_rattachement_des_postes()
    {
        var roleAdministrateur = new Role("ADMINISTRATEUR", "Administrateur", systeme: true, etablissementId: null);
        var handler = CreerHandler(Niger(), roleAdministrateur, out _, out _, out _, out _);
        CodeRattachementEtablissement? code = null;
        _codesRattachement.Setup(r => r.Ajouter(It.IsAny<CodeRattachementEtablissement>())).Callback<CodeRattachementEtablissement>(c => code = c);

        var resultat = await handler.Handle(new AmorcerEtablissementCommand("NE", "Complexe Scolaire Le Sahel", Secteur.Prive, "admin.sahel",
            "MotDePasseSolide123!", "Aminata Souleymane"), CancellationToken.None);

        Assert.NotNull(code);
        Assert.Equal(resultat.EtablissementId, code.EtablissementId);
        Assert.Equal(code.Code, resultat.CodeRattachement);
    }

    /// <summary>RAPPORT.md §231 : le code d'école du lien imprimé sur les cartes, unique, tiré de nouveau s'il est pris.</summary>
    [Fact]
    public async Task Handle_donne_a_l_ecole_un_code_de_carte_libre()
    {
        var roleAdministrateur = new Role("ADMINISTRATEUR", "Administrateur", systeme: true, etablissementId: null);
        var handler = CreerHandler(Niger(), roleAdministrateur, out var etablissements, out _, out _, out _);
        Etablissement? cree = null;
        etablissements.Setup(r => r.Ajouter(It.IsAny<Etablissement>())).Callback<Etablissement>(e => cree = e);
        var essais = new List<string>();
        etablissements.Setup(r => r.ExisteCodeEcoleCarteAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .Callback<string, CancellationToken>((code, _) => essais.Add(code))
            .ReturnsAsync(() => essais.Count == 1);

        await handler.Handle(new AmorcerEtablissementCommand("NE", "Complexe Scolaire Le Sahel", Secteur.Prive, "admin.sahel",
            "MotDePasseSolide123!", "Aminata Souleymane"), CancellationToken.None);

        Assert.Equal(2, essais.Count);
        Assert.Equal(essais[1], cree?.CodeEcoleCarte);
        Assert.True(CodeVerificationCarte.EstCode(essais[1], CodeVerificationCarte.LongueurCodeEcole));
    }

    [Fact]
    public async Task Handle_cree_letablissement_lutilisateur_admin_et_leur_liaison_de_role()
    {
        var pays = Niger();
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
        var pays = Niger();
        var handler = CreerHandler(pays, roleAdministrateur: null, out _, out _, out _, out _);
        var commande = new AmorcerEtablissementCommand("NE", "Complexe Scolaire Le Sahel", Secteur.Prive, "admin.sahel", "MotDePasseSolide123!", "Aminata Souleymane");

        await Assert.ThrowsAsync<DomainException>(() => handler.Handle(commande, CancellationToken.None));
    }
}
