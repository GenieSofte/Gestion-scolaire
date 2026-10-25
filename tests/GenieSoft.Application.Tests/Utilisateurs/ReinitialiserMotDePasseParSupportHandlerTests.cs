using GenieSoft.Application.Common.Exceptions;
using GenieSoft.Application.Common.Interfaces;
using GenieSoft.Application.Utilisateurs.Commands.ReinitialiserMotDePasseParSupport;
using GenieSoft.Domain.Common;
using GenieSoft.Domain.Entities;
using GenieSoft.Domain.Interfaces;
using Moq;
using Xunit;

namespace GenieSoft.Application.Tests.Utilisateurs;

/// <summary>Récupération assistée par le support GénieSchool (lot 4).</summary>
public class ReinitialiserMotDePasseParSupportHandlerTests
{
    private static readonly DateTime Maintenant = new(2026, 10, 25, 9, 0, 0, DateTimeKind.Utc);
    private const string Motif = "Rappel au numéro officiel de l'école, directeur identifié, courrier tamponné reçu.";

    private static (ReinitialiserMotDePasseParSupportHandler handler, Utilisateur cible, Mock<IJournalAuditRepository> journal, Mock<IUnitOfWork> uow) Creer(string codeRole)
    {
        var etablissementId = Guid.NewGuid();
        var cible = new Utilisateur(etablissementId, "d.issa", "hash-oublie", "Directeur Issa");
        var role = new Role(codeRole, codeRole, true, null);

        var utilisateurs = new Mock<IUtilisateurRepository>();
        utilisateurs.Setup(r => r.ObtenirParIdAsync(cible.Id, etablissementId, It.IsAny<CancellationToken>())).ReturnsAsync(cible);
        var attributions = new Mock<IUtilisateurRoleRepository>();
        attributions.Setup(r => r.ObtenirParUtilisateurAsync(cible.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync([new UtilisateurRole(etablissementId, cible.Id, role.Id, true, null)]);
        var roles = new Mock<IRoleRepository>();
        roles.Setup(r => r.ObtenirParIdAsync(role.Id, It.IsAny<CancellationToken>())).ReturnsAsync(role);
        var hasher = new Mock<IPasswordHasher>();
        hasher.Setup(h => h.Hacher("Temporaire-Support-1")).Returns("hash-temporaire");
        var generateur = new Mock<IGenerateurMotDePasse>();
        generateur.Setup(g => g.Generer()).Returns("Temporaire-Support-1");
        var horloge = new Mock<IDateTimeProvider>();
        horloge.Setup(h => h.Maintenant).Returns(Maintenant);
        var journal = new Mock<IJournalAuditRepository>();
        var uow = new Mock<IUnitOfWork>();

        return (new ReinitialiserMotDePasseParSupportHandler(utilisateurs.Object, attributions.Object, roles.Object, hasher.Object, generateur.Object,
            horloge.Object, journal.Object, uow.Object), cible, journal, uow);
    }

    [Fact]
    public async Task Un_administrateur_recoit_un_mot_de_passe_de_24_heures_et_l_intervention_est_ecrite_au_journal()
    {
        var (handler, cible, journal, uow) = Creer("ADMINISTRATEUR");

        var resultat = await handler.Handle(new ReinitialiserMotDePasseParSupportCommand(cible.EtablissementId, cible.Id, Motif, "operateur"), CancellationToken.None);

        Assert.Equal("Temporaire-Support-1", resultat.MotDePasseTemporaire);
        Assert.Equal(Maintenant.AddHours(24), resultat.ExpireLe);
        Assert.Equal("d.issa", resultat.NomUtilisateur);
        Assert.Equal("hash-temporaire", cible.MotDePasseHash);
        Assert.True(cible.DoitChangerMotDePasse);
        Assert.Equal(Maintenant, cible.ReinitialiseParSupportLe);
        GenieSoft.Domain.Entities.JournalAudit? entree = null;
        journal.Verify(j => j.Ajouter(It.IsAny<GenieSoft.Domain.Entities.JournalAudit>()), Times.Once);
        journal.Invocations.Select(i => i.Arguments[0]).OfType<GenieSoft.Domain.Entities.JournalAudit>().ToList().ForEach(a => entree = a);
        Assert.Equal(ActionsAudit.ReinitialisationParSupport, entree!.Action);
        Assert.Equal(cible.Id, entree.EntiteId);
        var valeurs = System.Text.Json.JsonSerializer.Deserialize<Dictionary<string, string>>(entree.NouvellesValeurs!)!;
        Assert.Equal("Support GénieSchool (operateur)", valeurs["Par"]);
        Assert.Equal(Motif, valeurs["Motif"]);
        Assert.DoesNotContain("Temporaire-Support-1", entree.NouvellesValeurs);
        uow.Verify(u => u.EnregistrerAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task Un_compte_qui_n_est_pas_administrateur_est_refuse()
    {
        var (handler, cible, _, uow) = Creer("ENSEIGNANT");

        await Assert.ThrowsAsync<ErreurValidationException>(() =>
            handler.Handle(new ReinitialiserMotDePasseParSupportCommand(cible.EtablissementId, cible.Id, Motif, "operateur"), CancellationToken.None));

        Assert.Equal("hash-oublie", cible.MotDePasseHash);
        uow.Verify(u => u.EnregistrerAsync(It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task Un_compte_d_un_autre_etablissement_est_introuvable()
    {
        var (handler, cible, _, _) = Creer("ADMINISTRATEUR");

        await Assert.ThrowsAsync<RessourceReferenceeIntrouvableException>(() =>
            handler.Handle(new ReinitialiserMotDePasseParSupportCommand(Guid.NewGuid(), cible.Id, Motif, "operateur"), CancellationToken.None));
    }

    [Theory]
    [InlineData("")]
    [InlineData("   trop   ")]
    public void Le_motif_est_obligatoire_et_explicite(string motif)
    {
        var resultat = new ReinitialiserMotDePasseParSupportValidator().Validate(
            new ReinitialiserMotDePasseParSupportCommand(Guid.NewGuid(), Guid.NewGuid(), motif, "operateur"));

        Assert.False(resultat.IsValid);
    }
}
