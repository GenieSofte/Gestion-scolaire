using GenieSoft.Application.Common.Exceptions;
using GenieSoft.Application.Common.Interfaces;
using GenieSoft.Application.Utilisateurs.Commands.ReinitialiserMotDePasse;
using GenieSoft.Domain.Common;
using GenieSoft.Domain.Entities;
using GenieSoft.Domain.Interfaces;
using Moq;
using Xunit;

namespace GenieSoft.Application.Tests.Utilisateurs;

public class ReinitialiserMotDePasseHandlerTests
{
    private static readonly DateTime Maintenant = new(2026, 9, 5, 10, 0, 0, DateTimeKind.Utc);
    private const string Genere = "MotDePasseGenereTemp1!";
    private const string MotDePasseAdmin = "MotDePasseAdmin-2026";

    private static (ReinitialiserMotDePasseHandler handler, Utilisateur cible, Mock<IUnitOfWork> uow, Mock<IJournalAuditRepository> journalAudit) Creer()
    {
        var (handler, cible, _, uow, journalAudit) = CreerAvecAdministrateur();
        return (handler, cible, uow, journalAudit);
    }

    private static (ReinitialiserMotDePasseHandler handler, Utilisateur cible, Utilisateur administrateur, Mock<IUnitOfWork> uow, Mock<IJournalAuditRepository> journalAudit) CreerAvecAdministrateur()
    {
        var etab = Guid.NewGuid();
        var cible = new Utilisateur(etab, "b.cible", "hash-ancien", "Cible");
        var administrateur = new Utilisateur(etab, "a.admin", "hash-admin", "Administrateur");

        var repo = new Mock<IUtilisateurRepository>();
        repo.Setup(r => r.ObtenirParIdAsync(cible.Id, etab, It.IsAny<CancellationToken>())).ReturnsAsync(cible);
        repo.Setup(r => r.ObtenirParIdAsync(administrateur.Id, etab, It.IsAny<CancellationToken>())).ReturnsAsync(administrateur);

        var hasher = new Mock<IPasswordHasher>();
        hasher.Setup(h => h.Hacher(Genere)).Returns("hash-temporaire");
        hasher.Setup(h => h.Verifier(It.IsAny<string>(), It.IsAny<string>())).Returns(false);
        hasher.Setup(h => h.Verifier(MotDePasseAdmin, "hash-admin")).Returns(true);
        hasher.Setup(h => h.Verifier(MotDePasseAdmin, "hash-ancien")).Returns(true);
        var generateur = new Mock<IGenerateurMotDePasse>();
        generateur.Setup(g => g.Generer()).Returns(Genere);
        var horloge = new Mock<IDateTimeProvider>();
        horloge.Setup(h => h.Maintenant).Returns(Maintenant);
        var journalAudit = new Mock<IJournalAuditRepository>();
        var uow = new Mock<IUnitOfWork>();

        return (new ReinitialiserMotDePasseHandler(repo.Object, hasher.Object, generateur.Object, horloge.Object, journalAudit.Object, uow.Object), cible, administrateur, uow, journalAudit);
    }

    [Fact]
    public async Task Handle_pose_le_hash_temporaire_exige_un_changement_et_leve_le_verrou()
    {
        var (handler, cible, administrateur, uow, journalAudit) = CreerAvecAdministrateur();
        var administrateurId = administrateur.Id;
        for (var i = 0; i < 5; i++) cible.EnregistrerEchecConnexion(Maintenant, 5, TimeSpan.FromMinutes(15));

        var resultat = await handler.Handle(new ReinitialiserMotDePasseCommand(cible.EtablissementId, cible.Id, administrateurId, MotDePasseAdmin), CancellationToken.None);

        Assert.Equal(Genere, resultat.MotDePasseTemporaire);
        Assert.Equal("hash-temporaire", cible.MotDePasseHash);
        Assert.True(cible.DoitChangerMotDePasse);
        Assert.False(cible.EstVerrouille(Maintenant));
        Assert.Equal(0, cible.TentativesEchec);
        uow.Verify(x => x.EnregistrerAsync(It.IsAny<CancellationToken>()), Times.Once);

        journalAudit.Verify(j => j.Ajouter(It.Is<GenieSoft.Domain.Entities.JournalAudit>(a =>
            a.UtilisateurId == administrateurId
            && a.Module == ModulesAudit.Utilisateur
            && a.Action == ActionsAudit.ReinitialisationMotDePasse
            && a.TypeEntite == nameof(Utilisateur)
            && a.EntiteId == cible.Id
            && !a.NouvellesValeurs!.Contains("hash-temporaire")
            && !a.NouvellesValeurs!.Contains(Genere))), Times.Once);
    }

    [Fact]
    public async Task Handle_cible_dun_autre_etablissement_ou_inconnue_leve_RessourceIntrouvable()
    {
        var (handler, cible, administrateur, uow, _) = CreerAvecAdministrateur();

        await Assert.ThrowsAsync<RessourceReferenceeIntrouvableException>(() =>
            handler.Handle(new ReinitialiserMotDePasseCommand(Guid.NewGuid(), cible.Id, administrateur.Id, MotDePasseAdmin), CancellationToken.None));
        await Assert.ThrowsAsync<RessourceReferenceeIntrouvableException>(() =>
            handler.Handle(new ReinitialiserMotDePasseCommand(cible.EtablissementId, Guid.NewGuid(), administrateur.Id, MotDePasseAdmin), CancellationToken.None));

        uow.Verify(x => x.EnregistrerAsync(It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task Handle_ladministrateur_peut_reinitialiser_son_propre_compte()
    {
        var (handler, cible, _, _) = Creer();

        await handler.Handle(new ReinitialiserMotDePasseCommand(cible.EtablissementId, cible.Id, cible.Id, MotDePasseAdmin), CancellationToken.None);

        Assert.True(cible.DoitChangerMotDePasse);
    }

    /// <summary>Une session d'administrateur laissée ouverte ne suffit plus : sans son mot de passe, rien n'est réinitialisé, et
    /// l'essai compte comme un échec de connexion (même verrouillage), sans quoi on pourrait le deviner ici sans limite.</summary>
    [Fact]
    public async Task Handle_refuse_sans_le_bon_mot_de_passe_de_l_administrateur_et_compte_l_echec()
    {
        var (handler, cible, administrateur, uow, journalAudit) = CreerAvecAdministrateur();

        var erreur = await Assert.ThrowsAsync<MotDePasseActuelIncorrectException>(() =>
            handler.Handle(new ReinitialiserMotDePasseCommand(cible.EtablissementId, cible.Id, administrateur.Id, "mauvais-mot-de-passe"), CancellationToken.None));

        Assert.Contains("réinitialisation n'a pas été faite", erreur.Message);
        Assert.Equal("hash-ancien", cible.MotDePasseHash);
        Assert.False(cible.DoitChangerMotDePasse);
        Assert.Equal(1, administrateur.TentativesEchec);
        uow.Verify(x => x.EnregistrerAsync(It.IsAny<CancellationToken>()), Times.Once);
        journalAudit.Verify(j => j.Ajouter(It.IsAny<GenieSoft.Domain.Entities.JournalAudit>()), Times.Never);
    }

    [Fact]
    public async Task Handle_refuse_un_administrateur_verrouille_meme_avec_le_bon_mot_de_passe()
    {
        var (handler, cible, administrateur, _, _) = CreerAvecAdministrateur();
        for (var i = 0; i < 5; i++) administrateur.EnregistrerEchecConnexion(Maintenant, 5, TimeSpan.FromMinutes(15));

        await Assert.ThrowsAsync<CompteVerrouilleException>(() =>
            handler.Handle(new ReinitialiserMotDePasseCommand(cible.EtablissementId, cible.Id, administrateur.Id, MotDePasseAdmin), CancellationToken.None));
        Assert.False(cible.DoitChangerMotDePasse);
    }

    [Fact]
    public void Validateur_refuse_les_identifiants_vides()
    {
        var v = new ReinitialiserMotDePasseValidator();
        var id = Guid.NewGuid();

        Assert.False(v.Validate(new ReinitialiserMotDePasseCommand(Guid.Empty, id, id, MotDePasseAdmin)).IsValid);
        Assert.False(v.Validate(new ReinitialiserMotDePasseCommand(id, Guid.Empty, id, MotDePasseAdmin)).IsValid);
        Assert.False(v.Validate(new ReinitialiserMotDePasseCommand(id, id, Guid.Empty, MotDePasseAdmin)).IsValid);
        Assert.False(v.Validate(new ReinitialiserMotDePasseCommand(id, id, id, " ")).IsValid);
        Assert.True(v.Validate(new ReinitialiserMotDePasseCommand(id, id, id, MotDePasseAdmin)).IsValid);
    }
}
