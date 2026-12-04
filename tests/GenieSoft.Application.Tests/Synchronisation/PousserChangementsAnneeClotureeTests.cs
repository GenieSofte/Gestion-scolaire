using System.Text.Json;
using GenieSoft.Application.Synchronisation.Commands.PousserChangements;
using GenieSoft.Contracts.Synchronisation;
using GenieSoft.Domain.Common;
using GenieSoft.Domain.Entities;
using GenieSoft.Domain.Enums;
using GenieSoft.Domain.Interfaces;
using Moq;
using Xunit;

namespace GenieSoft.Application.Tests.Synchronisation;

/// <summary>Travail 12a : une année clôturée ne reçoit plus de changements par la synchronisation.</summary>
public class PousserChangementsAnneeClotureeTests
{
    private static readonly Guid EtablissementId = Guid.NewGuid();

    private static AnneeScolaire Annee(bool cloturee)
    {
        var a = new AnneeScolaire(EtablissementId, "2025-2026", new DateTime(2025, 9, 1), new DateTime(2026, 7, 31));
        a.Ouvrir(autreEnCours: false, DateTime.UtcNow);
        if (cloturee) a.Cloturer(DateTime.UtcNow);
        return a;
    }

    private static async Task<ResultatChangementDto> Pousser(AnneeScolaire annee, ChangementEntrantDto changement, params string[] permissions)
    {
        var registre = new Mock<IRegistreEntitesSynchronisables>();
        registre.Setup(r => r.ObtenirParIdAsync("anneescolaire", annee.Id, It.IsAny<CancellationToken>())).ReturnsAsync(annee);
        var uow = new Mock<IUnitOfWork>();
        uow.Setup(u => u.EntitesSynchroniseesEnCours).Returns(new HashSet<EntiteBase>());
        var horloge = new Mock<IDateTimeProvider>();
        horloge.Setup(h => h.Maintenant).Returns(DateTime.UtcNow);
        var handler = new PousserChangementsHandler(registre.Object, new Mock<IChangementServeurRepository>().Object,
            new Mock<IJournalConflitRepository>().Object, new Mock<IJournalAuditRepository>().Object, uow.Object, horloge.Object);
        return Assert.Single(await handler.Handle(
            new PousserChangementsCommand(EtablissementId, Guid.NewGuid(), [changement], Permissions: permissions, VersionProtocole: 2), CancellationToken.None));
    }

    private static ChangementEntrantDto Changement(string table, Guid id, string operation, Dictionary<string, object?> valeurs) => new(
        Guid.NewGuid(), table, id, operation,
        valeurs.ToDictionary(v => v.Key, v => JsonSerializer.SerializeToElement(v.Value)),
        valeurs.ToDictionary(v => v.Key, _ => DateTime.UtcNow));

    private static Dictionary<string, object?> Periode(Guid anneeId) => new()
    {
        [nameof(PeriodeNotation.AnneeScolaireId)] = anneeId,
        [nameof(PeriodeNotation.Nom)] = "Trimestre 1",
        [nameof(PeriodeNotation.DateDebut)] = new DateTime(2025, 9, 1, 0, 0, 0, DateTimeKind.Utc),
        [nameof(PeriodeNotation.DateFin)] = new DateTime(2025, 12, 20, 0, 0, 0, DateTimeKind.Utc),
    };

    [Fact]
    public async Task Une_periode_creee_dans_une_annee_cloturee_est_refusee_avec_un_message_clair()
    {
        var annee = Annee(cloturee: true);
        var resultat = await Pousser(annee, Changement("periodenotation", Guid.NewGuid(), "Creation", Periode(annee.Id)), "periode_notation.creer");

        Assert.Equal("Rejete", resultat.Statut);
        Assert.Equal(AnneeScolaire.MessageAnneeCloturee, resultat.Motif);
    }

    [Fact]
    public async Task Modifier_le_libelle_d_une_annee_cloturee_est_refuse()
    {
        var annee = Annee(cloturee: true);
        var resultat = await Pousser(annee, Changement("anneescolaire", annee.Id, "Modification", new() { [nameof(AnneeScolaire.Libelle)] = "Autre" }), "annee_scolaire.modifier");

        Assert.Equal("Rejete", resultat.Statut);
        Assert.Equal("2025-2026", annee.Libelle);
    }

    [Fact]
    public async Task Un_poste_ne_peut_pas_rouvrir_une_annee_en_poussant_son_statut()
    {
        var annee = Annee(cloturee: false);
        await Pousser(annee, Changement("anneescolaire", annee.Id, "Modification", new() { [nameof(AnneeScolaire.Statut)] = StatutAnneeScolaire.Cloturee }), "annee_scolaire.modifier");

        Assert.Equal(StatutAnneeScolaire.EnCours, annee.Statut);
    }
}
