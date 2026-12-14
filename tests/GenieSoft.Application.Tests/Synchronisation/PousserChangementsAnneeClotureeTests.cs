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

    /// <summary>RAPPORT §218 : le statut se calcule à partir des dates. Clôturée = une année passée, avec une année en cours après elle.</summary>
    private static readonly AnneeScolaire EnCours = new(EtablissementId, "En cours", DateTime.UtcNow.Date.AddMonths(-2), DateTime.UtcNow.Date.AddMonths(8));

    private static AnneeScolaire Annee(bool cloturee) => cloturee
        ? new AnneeScolaire(EtablissementId, "2025-2026", DateTime.UtcNow.Date.AddMonths(-14), DateTime.UtcNow.Date.AddMonths(-4))
        : new AnneeScolaire(EtablissementId, "2025-2026", DateTime.UtcNow.Date.AddMonths(-2), DateTime.UtcNow.Date.AddMonths(8));

    private static async Task<ResultatChangementDto> Pousser(AnneeScolaire annee, ChangementEntrantDto changement, params string[] permissions)
    {
        var registre = new Mock<IRegistreEntitesSynchronisables>();
        registre.Setup(r => r.ObtenirParIdAsync("anneescolaire", annee.Id, It.IsAny<CancellationToken>())).ReturnsAsync(annee);
        var uow = new Mock<IUnitOfWork>();
        uow.Setup(u => u.EntitesSynchroniseesEnCours).Returns(new HashSet<EntiteBase>());
        var horloge = new Mock<IDateTimeProvider>();
        horloge.Setup(h => h.Maintenant).Returns(DateTime.UtcNow);
        var annees = new Mock<IAnneeScolaireRepository>();
        annees.Setup(a => a.ObtenirToutesAsync(EtablissementId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(annee.DateFin < DateTime.UtcNow ? [annee, EnCours] : [annee]);
        var handler = new PousserChangementsHandler(registre.Object, new Mock<IChangementServeurRepository>().Object,
            new Mock<IJournalConflitRepository>().Object, new Mock<IJournalAuditRepository>().Object, uow.Object, horloge.Object,
            anneesScolaires: annees.Object);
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
        var statutAvant = annee.Statut;
        await Pousser(annee, Changement("anneescolaire", annee.Id, "Modification", new()
        {
            [nameof(AnneeScolaire.Statut)] = StatutAnneeScolaire.Cloturee,
            [nameof(AnneeScolaire.RouverteLe)] = DateTime.UtcNow,
        }), "annee_scolaire.modifier");

        Assert.Equal(statutAvant, annee.Statut);
        Assert.Null(annee.RouverteLe);
    }
}
