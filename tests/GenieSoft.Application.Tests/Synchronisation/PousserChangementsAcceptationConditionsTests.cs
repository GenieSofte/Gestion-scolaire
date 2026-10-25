using System.Text.Json;
using GenieSoft.Application.Synchronisation.Commands.PousserChangements;
using GenieSoft.Contracts.Synchronisation;
using GenieSoft.Domain.Common;
using GenieSoft.Domain.Entities;
using GenieSoft.Domain.Exceptions;
using GenieSoft.Domain.Interfaces;
using Moq;

namespace GenieSoft.Application.Tests.Synchronisation;

/// <summary>Acceptation des conditions d'utilisation poussée par un poste : chacun n'enregistre que la sienne, une seule fois, et
/// elle est inscrite au journal d'audit de l'établissement.</summary>
public class PousserChangementsAcceptationConditionsTests
{
    private static readonly DateTime Maintenant = new(2026, 10, 25, 9, 0, 0, DateTimeKind.Utc);

    private readonly Guid _etablissementId = Guid.NewGuid();
    private readonly Guid _utilisateurId = Guid.NewGuid();
    private readonly Mock<IRegistreEntitesSynchronisables> _registre = new();
    private readonly Mock<IChangementServeurRepository> _changementsServeur = new();
    private readonly Mock<IJournalAuditRepository> _journalAudit = new();

    private PousserChangementsHandler Handler()
    {
        var uow = new Mock<IUnitOfWork>();
        uow.Setup(u => u.EntitesSynchroniseesEnCours).Returns(new HashSet<EntiteBase>());
        var horloge = new Mock<IDateTimeProvider>();
        horloge.Setup(h => h.Maintenant).Returns(Maintenant);
        _registre.Setup(r => r.ObtenirParIdAsync("acceptationconditions", It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((EntiteBase?)null);
        return new PousserChangementsHandler(_registre.Object, _changementsServeur.Object, new Mock<IJournalConflitRepository>().Object,
            _journalAudit.Object, uow.Object, horloge.Object);
    }

    private ChangementEntrantDto Acceptation(Guid utilisateurId, string typeOperation = "Creation", string document = "conditions_utilisation",
        string version = "2026-10-25")
    {
        var champs = new Dictionary<string, JsonElement>
        {
            [nameof(AcceptationConditions.UtilisateurId)] = JsonSerializer.SerializeToElement(utilisateurId),
            [nameof(AcceptationConditions.Document)] = JsonSerializer.SerializeToElement(document),
            [nameof(AcceptationConditions.Version)] = JsonSerializer.SerializeToElement(version),
            [nameof(AcceptationConditions.AccepteeLe)] = JsonSerializer.SerializeToElement(Maintenant),
        };
        return new ChangementEntrantDto(Guid.NewGuid(), "acceptationconditions", Guid.NewGuid(), typeOperation, champs,
            champs.Keys.ToDictionary(k => k, _ => Maintenant));
    }

    private PousserChangementsCommand Commande(ChangementEntrantDto changement, Guid? utilisateurQuiPousse) =>
        new(_etablissementId, Guid.NewGuid(), [changement], UtilisateurId: utilisateurQuiPousse, Permissions: ["synchronisation.pousser"]);

    [Fact]
    public async Task Sa_propre_acceptation_est_enregistree_et_journalisee()
    {
        var resultats = await Handler().Handle(Commande(Acceptation(_utilisateurId), _utilisateurId), CancellationToken.None);

        Assert.Equal("Applique", Assert.Single(resultats).Statut);
        _registre.Verify(r => r.Ajouter(It.Is<EntiteBase>(e => e is AcceptationConditions && ((AcceptationConditions)e).UtilisateurId == _utilisateurId)), Times.Once);
        _journalAudit.Verify(j => j.Ajouter(It.Is<GenieSoft.Domain.Entities.JournalAudit>(a =>
            a.Action == ActionsAudit.AcceptationConditions && a.UtilisateurId == _utilisateurId && a.Module == ModulesAudit.Utilisateur
            && a.NouvellesValeurs!.Contains("2026-10-25"))), Times.Once);
    }

    [Fact]
    public async Task L_acceptation_d_un_autre_utilisateur_est_refusee()
    {
        await Assert.ThrowsAsync<DomainException>(() =>
            Handler().Handle(Commande(Acceptation(Guid.NewGuid()), _utilisateurId), CancellationToken.None));

        _registre.Verify(r => r.Ajouter(It.IsAny<EntiteBase>()), Times.Never);
    }

    [Fact]
    public async Task Sans_utilisateur_identifie_rien_n_est_enregistre()
    {
        await Assert.ThrowsAsync<DomainException>(() =>
            Handler().Handle(Commande(Acceptation(_utilisateurId), utilisateurQuiPousse: null), CancellationToken.None));
    }

    [Fact]
    public async Task Une_acceptation_ne_se_modifie_jamais()
    {
        await Assert.ThrowsAsync<DomainException>(() =>
            Handler().Handle(Commande(Acceptation(_utilisateurId, typeOperation: "Modification"), _utilisateurId), CancellationToken.None));

        _registre.Verify(r => r.ObtenirParIdAsync("acceptationconditions", It.IsAny<Guid>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Theory]
    [InlineData("document_inconnu", "2026-10-25")]
    [InlineData("conditions_utilisation", "")]
    public async Task Un_document_inconnu_ou_une_version_vide_est_refuse(string document, string version)
    {
        await Assert.ThrowsAsync<DomainException>(() =>
            Handler().Handle(Commande(Acceptation(_utilisateurId, document: document, version: version), _utilisateurId), CancellationToken.None));
    }
}
