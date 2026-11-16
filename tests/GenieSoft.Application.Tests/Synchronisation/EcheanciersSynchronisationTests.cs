using System.Text.Json;
using GenieSoft.Application.Synchronisation.Commands.PousserChangements;
using GenieSoft.Contracts.Synchronisation;
using GenieSoft.Domain.Common;
using GenieSoft.Domain.Entities;
using GenieSoft.Domain.Interfaces;
using Moq;
using Xunit;

namespace GenieSoft.Application.Tests.Synchronisation;

/// <summary>RAPPORT.md §153 : année scolaire des échéanciers poussés (ancien poste complété) et doublons par année rejoués au push.</summary>
public class EcheanciersSynchronisationTests
{
    private static readonly Guid Ecole = Guid.NewGuid(), Eleve = Guid.NewGuid(), Type = Guid.NewGuid(), Periode = Guid.NewGuid();
    private static readonly AnneeScolaire Active = new(Ecole, "2026-2027", DateTime.UtcNow.AddMonths(-2), DateTime.UtcNow.AddMonths(8));
    private static readonly AnneeScolaire Precedente = new(Ecole, "2025-2026", DateTime.UtcNow.AddMonths(-14), DateTime.UtcNow.AddMonths(-4));

    private static (PousserChangementsHandler Handler, List<EntiteBase> Ajoutees) Handler(IReadOnlyList<Echeancier> existants)
    {
        var uow = new Mock<IUnitOfWork>();
        uow.Setup(u => u.EntitesSynchroniseesEnCours).Returns(new HashSet<EntiteBase>());
        var horloge = new Mock<IDateTimeProvider>();
        horloge.Setup(h => h.Maintenant).Returns(DateTime.UtcNow);
        var registre = new Mock<IRegistreEntitesSynchronisables>();
        var ajoutees = new List<EntiteBase>();
        registre.Setup(r => r.Ajouter(It.IsAny<EntiteBase>())).Callback<EntiteBase>(ajoutees.Add);
        var annees = new Mock<IAnneeScolaireRepository>();
        annees.Setup(a => a.ObtenirToutesAsync(Ecole, It.IsAny<CancellationToken>())).ReturnsAsync([Precedente, Active]);
        var echeanciers = new Mock<IEcheancierRepository>();
        echeanciers.Setup(e => e.ObtenirParEleveAsync(Eleve, Ecole, It.IsAny<CancellationToken>())).ReturnsAsync(existants);
        var handler = new PousserChangementsHandler(registre.Object, new Mock<IChangementServeurRepository>().Object,
            new Mock<IJournalConflitRepository>().Object, new Mock<IJournalAuditRepository>().Object, uow.Object, horloge.Object,
            anneesScolaires: annees.Object, echeanciers: echeanciers.Object);
        return (handler, ajoutees);
    }

    private static ChangementEntrantDto Creation(Guid? annee)
    {
        var valeurs = new Dictionary<string, object?>
        {
            [nameof(Echeancier.EleveId)] = Eleve, [nameof(Echeancier.TypeFraisId)] = Type, [nameof(Echeancier.PeriodeFraisId)] = Periode,
            [nameof(Echeancier.MontantTotal)] = 1000m, [nameof(Echeancier.Solde)] = 1000m,
        };
        if (annee is not null) valeurs[nameof(Echeancier.AnneeScolaireId)] = annee;
        return new(Guid.NewGuid(), "echeancier", Guid.NewGuid(), "Creation",
            valeurs.ToDictionary(v => v.Key, v => JsonSerializer.SerializeToElement(v.Value)), valeurs.ToDictionary(v => v.Key, _ => DateTime.UtcNow));
    }

    private static async Task<ResultatChangementDto> Pousser(PousserChangementsHandler handler, ChangementEntrantDto changement) =>
        Assert.Single(await handler.Handle(
            new PousserChangementsCommand(Ecole, Guid.NewGuid(), [changement], Permissions: ["echeancier.creer"], VersionProtocole: 2), CancellationToken.None));

    [Fact]
    public async Task Un_ancien_poste_sans_annee_est_accepte_et_complete_avec_l_annee_active()
    {
        var (handler, ajoutees) = Handler([]);

        Assert.Equal("Applique", (await Pousser(handler, Creation(null))).Statut);

        var cree = Assert.IsType<Echeancier>(Assert.Single(ajoutees));
        Assert.Equal(Active.Id, cree.AnneeScolaireId);
        Assert.Contains(nameof(Echeancier.AnneeScolaireId), cree.ObtenirHorodatagesChamps().Keys);
    }

    [Fact]
    public async Task Un_doublon_de_la_meme_annee_est_rejete_l_annee_suivante_acceptee()
    {
        var existant = new Echeancier(Ecole, Eleve, Type, Periode, Precedente.Id, 1000m, null);

        Assert.Equal("Rejete", (await Pousser(Handler([existant]).Handler, Creation(Precedente.Id))).Statut);
        Assert.Equal("Applique", (await Pousser(Handler([existant]).Handler, Creation(Active.Id))).Statut);
    }
}
