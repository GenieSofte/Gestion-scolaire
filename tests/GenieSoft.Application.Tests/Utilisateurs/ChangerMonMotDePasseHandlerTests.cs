using GenieSoft.Application.Common.Exceptions;
using GenieSoft.Application.Common.Interfaces;
using GenieSoft.Application.Utilisateurs.Commands.ChangerMonMotDePasse;
using GenieSoft.Domain.Common;
using GenieSoft.Domain.Entities;
using GenieSoft.Domain.Interfaces;
using Moq;
using Xunit;

namespace GenieSoft.Application.Tests.Utilisateurs;

public class ChangerMonMotDePasseHandlerTests
{
    private static readonly DateTime Maintenant = new(2026, 9, 5, 10, 0, 0, DateTimeKind.Utc);
    private const string Ancien = "AncienMotDePasse123!";
    private const string Nouveau = "NouveauMotDePasse456!";

    private static (ChangerMonMotDePasseHandler handler, Utilisateur? utilisateur, Mock<IUnitOfWork> uow, Mock<IPasswordHasher> hasher, Mock<IJournalAuditRepository> journalAudit) Creer(
        bool ancienValide = true, bool actif = true, Guid? etablissementDeLutilisateur = null)
    {
        var etab = etablissementDeLutilisateur ?? Guid.NewGuid();
        var utilisateur = new Utilisateur(etab, "a.souley", "hash-ancien", "Aminata Souleymane");
        if (!actif) utilisateur.Desactiver(Maintenant);

        var repo = new Mock<IUtilisateurRepository>();
        repo.Setup(r => r.ObtenirParIdAsync(utilisateur.Id, etab, It.IsAny<CancellationToken>())).ReturnsAsync(utilisateur);

        var hasher = new Mock<IPasswordHasher>();
        hasher.Setup(h => h.Verifier(Ancien, "hash-ancien")).Returns(ancienValide);
        hasher.Setup(h => h.Hacher(Nouveau)).Returns("hash-nouveau");

        var horloge = new Mock<IDateTimeProvider>();
        horloge.Setup(h => h.Maintenant).Returns(Maintenant);
        var journalAudit = new Mock<IJournalAuditRepository>();
        var uow = new Mock<IUnitOfWork>();

        var utilisateurRoles = new Mock<IUtilisateurRoleRepository>();
        utilisateurRoles.Setup(r => r.ObtenirParUtilisateurAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>())).ReturnsAsync(Array.Empty<UtilisateurRole>());
        var permissions = new Mock<IPermissionRepository>();
        permissions.Setup(r => r.ObtenirParRolesAsync(It.IsAny<IEnumerable<Guid>>(), It.IsAny<CancellationToken>())).ReturnsAsync(new List<Permission>());
        var jwt = new Mock<IJwtTokenGenerator>();
        jwt.Setup(j => j.GenererToken(It.IsAny<Utilisateur>(), It.IsAny<IReadOnlyList<string>>()))
            .Returns((Utilisateur u, IReadOnlyList<string> _) => $"jeton-{u.TamponSecurite}");

        return (new ChangerMonMotDePasseHandler(repo.Object, hasher.Object, horloge.Object, journalAudit.Object, utilisateurRoles.Object, permissions.Object, jwt.Object, uow.Object, new Mock<IRoleRepository>().Object),
            utilisateur, uow, hasher, journalAudit);
    }

    /// <summary>Le jeton renvoyé porte le NOUVEAU tampon : la session qui vient de changer le mot de passe continue, les autres sont coupées.</summary>
    [Fact]
    public async Task Handle_renvoie_un_jeton_qui_porte_le_nouveau_tampon_de_securite()
    {
        var (handler, u, _, _, _) = Creer();
        var tamponAvant = u!.TamponSecurite;

        var resultat = await handler.Handle(new ChangerMonMotDePasseCommand(u.EtablissementId, u.Id, Ancien, Nouveau), CancellationToken.None);

        Assert.NotEqual(tamponAvant, u.TamponSecurite);
        Assert.Equal($"jeton-{u.TamponSecurite}", resultat.Token);
    }

    [Fact]
    public async Task Handle_remplace_le_hash_et_efface_lexigence_de_changement()
    {
        var (handler, u, uow, _, journalAudit) = Creer();
        u!.ReinitialiserMotDePasse("hash-ancien", Maintenant);
        Assert.True(u.DoitChangerMotDePasse);

        await handler.Handle(new ChangerMonMotDePasseCommand(u.EtablissementId, u.Id, Ancien, Nouveau), CancellationToken.None);

        Assert.Equal("hash-nouveau", u.MotDePasseHash);
        Assert.False(u.DoitChangerMotDePasse);
        uow.Verify(x => x.EnregistrerAsync(It.IsAny<CancellationToken>()), Times.Once);

        journalAudit.Verify(j => j.Ajouter(It.Is<GenieSoft.Domain.Entities.JournalAudit>(a =>
            a.UtilisateurId == u.Id
            && a.Module == ModulesAudit.Utilisateur
            && a.Action == ActionsAudit.ChangementMotDePasse
            && a.TypeEntite == nameof(Utilisateur)
            && a.EntiteId == u.Id
            && (a.NouvellesValeurs == null || (!a.NouvellesValeurs.Contains("hash-nouveau") && !a.NouvellesValeurs.Contains(Nouveau) && !a.NouvellesValeurs.Contains(Ancien)))
            && (a.AnciennesValeurs == null || (!a.AnciennesValeurs.Contains("hash-ancien") && !a.AnciennesValeurs.Contains(Ancien))))), Times.Once);
    }

    [Fact]
    public async Task Handle_reussite_remet_a_zero_les_echecs_precedents()
    {
        var (handler, u, _, _, _) = Creer();
        for (var i = 0; i < 4; i++) u!.EnregistrerEchecConnexion(Maintenant, 5, TimeSpan.FromMinutes(15));

        await handler.Handle(new ChangerMonMotDePasseCommand(u!.EtablissementId, u.Id, Ancien, Nouveau), CancellationToken.None);

        Assert.Equal(0, u.TentativesEchec);
        Assert.Null(u.VerrouilleJusquA);
    }

    [Fact]
    public async Task Handle_ancien_incorrect_compte_un_echec_sauvegarde_puis_leve_IdentifiantsInvalides()
    {
        var (handler, u, uow, _, _) = Creer(ancienValide: false);

        await Assert.ThrowsAsync<MotDePasseActuelIncorrectException>(() =>
            handler.Handle(new ChangerMonMotDePasseCommand(u!.EtablissementId, u.Id, Ancien, Nouveau), CancellationToken.None));

        Assert.Equal(1, u!.TentativesEchec);
        Assert.Equal("hash-ancien", u.MotDePasseHash);
        uow.Verify(x => x.EnregistrerAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task Handle_cinq_echecs_verrouillent_le_compte_pour_15_minutes()
    {
        var (handler, u, _, _, _) = Creer(ancienValide: false);

        for (var i = 0; i < 5; i++)
            await Assert.ThrowsAsync<MotDePasseActuelIncorrectException>(() =>
                handler.Handle(new ChangerMonMotDePasseCommand(u!.EtablissementId, u.Id, Ancien, Nouveau), CancellationToken.None));

        Assert.Equal(Maintenant.AddMinutes(15), u!.VerrouilleJusquA);
    }

    [Fact]
    public async Task Handle_compte_verrouille_leve_CompteVerrouille_sans_verifier_le_mot_de_passe()
    {
        var (handler, u, _, hasher, _) = Creer();
        for (var i = 0; i < 5; i++) u!.EnregistrerEchecConnexion(Maintenant, 5, TimeSpan.FromMinutes(15));

        await Assert.ThrowsAsync<CompteVerrouilleException>(() =>
            handler.Handle(new ChangerMonMotDePasseCommand(u!.EtablissementId, u.Id, Ancien, Nouveau), CancellationToken.None));

        hasher.Verify(h => h.Verifier(It.IsAny<string>(), It.IsAny<string>()), Times.Never);
    }

    [Fact]
    public async Task Handle_compte_desactive_leve_CompteDesactive()
    {
        var (handler, u, _, _, _) = Creer(actif: false);

        await Assert.ThrowsAsync<CompteDesactiveException>(() =>
            handler.Handle(new ChangerMonMotDePasseCommand(u!.EtablissementId, u.Id, Ancien, Nouveau), CancellationToken.None));
    }

    [Fact]
    public async Task Handle_nouveau_identique_a_lancien_leve_ErreurValidation()
    {
        var (handler, u, uow, _, _) = Creer();

        await Assert.ThrowsAsync<ErreurValidationException>(() =>
            handler.Handle(new ChangerMonMotDePasseCommand(u!.EtablissementId, u.Id, Ancien, Ancien), CancellationToken.None));

        uow.Verify(x => x.EnregistrerAsync(It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task Handle_autre_etablissement_ou_inconnu_leve_RessourceIntrouvable()
    {
        var (handler, u, _, _, _) = Creer();

        await Assert.ThrowsAsync<RessourceReferenceeIntrouvableException>(() =>
            handler.Handle(new ChangerMonMotDePasseCommand(Guid.NewGuid(), u!.Id, Ancien, Nouveau), CancellationToken.None));
        await Assert.ThrowsAsync<RessourceReferenceeIntrouvableException>(() =>
            handler.Handle(new ChangerMonMotDePasseCommand(u!.EtablissementId, Guid.NewGuid(), Ancien, Nouveau), CancellationToken.None));
    }

    [Fact]
    public void Validateur_refuse_un_nouveau_trop_court_et_un_ancien_vide()
    {
        var v = new ChangerMonMotDePasseValidator();
        var id = Guid.NewGuid();

        Assert.False(v.Validate(new ChangerMonMotDePasseCommand(id, id, Ancien, "court")).IsValid);
        Assert.False(v.Validate(new ChangerMonMotDePasseCommand(id, id, "", Nouveau)).IsValid);
        Assert.True(v.Validate(new ChangerMonMotDePasseCommand(id, id, Ancien, Nouveau)).IsValid);
    }
}
