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

    private static (ReinitialiserMotDePasseHandler handler, Utilisateur cible, Mock<IUnitOfWork> uow, Mock<IJournalAuditRepository> journalAudit) Creer()
    {
        var etab = Guid.NewGuid();
        var cible = new Utilisateur(etab, "b.cible", "hash-ancien", "Cible");

        var repo = new Mock<IUtilisateurRepository>();
        repo.Setup(r => r.ObtenirParIdAsync(cible.Id, etab, It.IsAny<CancellationToken>())).ReturnsAsync(cible);

        var hasher = new Mock<IPasswordHasher>();
        hasher.Setup(h => h.Hacher(Genere)).Returns("hash-temporaire");
        var generateur = new Mock<IGenerateurMotDePasse>();
        generateur.Setup(g => g.Generer()).Returns(Genere);
        var horloge = new Mock<IDateTimeProvider>();
        horloge.Setup(h => h.Maintenant).Returns(Maintenant);
        var journalAudit = new Mock<IJournalAuditRepository>();
        var uow = new Mock<IUnitOfWork>();

        return (new ReinitialiserMotDePasseHandler(repo.Object, hasher.Object, generateur.Object, horloge.Object, journalAudit.Object, uow.Object), cible, uow, journalAudit);
    }

    [Fact]
    public async Task Handle_pose_le_hash_temporaire_exige_un_changement_et_leve_le_verrou()
    {
        var (handler, cible, uow, journalAudit) = Creer();
        var administrateurId = Guid.NewGuid();
        for (var i = 0; i < 5; i++) cible.EnregistrerEchecConnexion(Maintenant, 5, TimeSpan.FromMinutes(15));

        var resultat = await handler.Handle(new ReinitialiserMotDePasseCommand(cible.EtablissementId, cible.Id, administrateurId), CancellationToken.None);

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
        var (handler, cible, uow, _) = Creer();

        await Assert.ThrowsAsync<RessourceReferenceeIntrouvableException>(() =>
            handler.Handle(new ReinitialiserMotDePasseCommand(Guid.NewGuid(), cible.Id, Guid.NewGuid()), CancellationToken.None));
        await Assert.ThrowsAsync<RessourceReferenceeIntrouvableException>(() =>
            handler.Handle(new ReinitialiserMotDePasseCommand(cible.EtablissementId, Guid.NewGuid(), Guid.NewGuid()), CancellationToken.None));

        uow.Verify(x => x.EnregistrerAsync(It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task Handle_ladministrateur_peut_reinitialiser_son_propre_compte()
    {
        var (handler, cible, _, _) = Creer();

        await handler.Handle(new ReinitialiserMotDePasseCommand(cible.EtablissementId, cible.Id, cible.Id), CancellationToken.None);

        Assert.True(cible.DoitChangerMotDePasse);
    }

    [Fact]
    public void Validateur_refuse_les_identifiants_vides()
    {
        var v = new ReinitialiserMotDePasseValidator();
        var id = Guid.NewGuid();

        Assert.False(v.Validate(new ReinitialiserMotDePasseCommand(Guid.Empty, id, id)).IsValid);
        Assert.False(v.Validate(new ReinitialiserMotDePasseCommand(id, Guid.Empty, id)).IsValid);
        Assert.False(v.Validate(new ReinitialiserMotDePasseCommand(id, id, Guid.Empty)).IsValid);
        Assert.True(v.Validate(new ReinitialiserMotDePasseCommand(id, id, id)).IsValid);
    }
}
