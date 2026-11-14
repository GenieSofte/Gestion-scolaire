using System.Text.Json;
using GenieSoft.Application.Synchronisation.Commands.PousserChangements;
using GenieSoft.Contracts.Synchronisation;
using GenieSoft.Domain.Common;
using GenieSoft.Domain.Entities;
using GenieSoft.Domain.Interfaces;
using Moq;
using Xunit;

namespace GenieSoft.Application.Tests.Synchronisation;

/// <summary>Salaires poussés par un poste : la fusion contourne le constructeur, le serveur rejoue les règles (spec 2026-11-03).</summary>
public class PousserChangementsSalairesTests
{
    private static readonly Guid EtablissementId = Guid.NewGuid();
    private static readonly DateTime Novembre = new(2026, 11, 1, 0, 0, 0, DateTimeKind.Utc);

    private static PousserChangementsHandler Handler(IRegistreEntitesSynchronisables? registre = null, IDepenseRepository? depenses = null)
    {
        var uow = new Mock<IUnitOfWork>();
        uow.Setup(u => u.EntitesSynchroniseesEnCours).Returns(new HashSet<EntiteBase>());
        var horloge = new Mock<IDateTimeProvider>();
        horloge.Setup(h => h.Maintenant).Returns(DateTime.UtcNow);
        return new PousserChangementsHandler(registre ?? new Mock<IRegistreEntitesSynchronisables>().Object, new Mock<IChangementServeurRepository>().Object,
            new Mock<IJournalConflitRepository>().Object, new Mock<IJournalAuditRepository>().Object, uow.Object, horloge.Object, depenses: depenses);
    }

    private static ChangementEntrantDto Creation(string table, Guid id, Dictionary<string, object?> valeurs) => new(
        Guid.NewGuid(), table, id, "Creation",
        valeurs.ToDictionary(v => v.Key, v => JsonSerializer.SerializeToElement(v.Value)),
        valeurs.ToDictionary(v => v.Key, _ => DateTime.UtcNow));

    private static Task<string> Pousser(ChangementEntrantDto changement, params string[] permissions) =>
        PousserAvec(Handler(), changement, permissions);

    private static async Task<string> PousserAvec(PousserChangementsHandler handler, ChangementEntrantDto changement, params string[] permissions) =>
        Assert.Single(await handler.Handle(
            new PousserChangementsCommand(EtablissementId, Guid.NewGuid(), [changement], Permissions: permissions, VersionProtocole: 2),
            CancellationToken.None)).Statut;

    private static Dictionary<string, object?> Remuneration(Guid enseignantId, decimal montant, int mode = 1) => new()
    {
        [nameof(RemunerationEnseignant.EnseignantId)] = enseignantId,
        [nameof(RemunerationEnseignant.Mode)] = mode,
        [nameof(RemunerationEnseignant.Montant)] = montant,
    };

    [Fact]
    public async Task Un_salaire_prevu_valide_est_applique_avec_depense_creer()
    {
        var enseignantId = Guid.NewGuid();

        Assert.Equal("Applique", await Pousser(Creation("remunerationenseignant", enseignantId, Remuneration(enseignantId, 150_000m)), "depense.creer"));
    }

    [Fact]
    public async Task Un_salaire_prevu_sans_depense_creer_est_rejete()
    {
        var enseignantId = Guid.NewGuid();

        Assert.Equal("Rejete", await Pousser(Creation("remunerationenseignant", enseignantId, Remuneration(enseignantId, 150_000m)), "depense.consulter"));
    }

    [Theory]
    [InlineData(0, 1)]
    [InlineData(-500, 1)]
    [InlineData(1000, 7)]
    public async Task Un_salaire_prevu_hors_regles_est_rejete(decimal montant, int mode)
    {
        var enseignantId = Guid.NewGuid();

        Assert.Equal("Rejete", await Pousser(Creation("remunerationenseignant", enseignantId, Remuneration(enseignantId, montant, mode)), "depense.creer"));
    }

    [Fact]
    public async Task Un_salaire_prevu_dont_l_identifiant_n_est_pas_l_enseignant_est_rejete() =>
        Assert.Equal("Rejete", await Pousser(Creation("remunerationenseignant", Guid.NewGuid(), Remuneration(Guid.NewGuid(), 1000m)), "depense.creer"));

    private static Dictionary<string, object?> Depense(Guid categorieId, Guid? enseignantId, DateTime? mois, decimal? heures = null) => new()
    {
        [nameof(GenieSoft.Domain.Entities.Depense.CategorieDepenseId)] = categorieId,
        [nameof(GenieSoft.Domain.Entities.Depense.ModePaiementId)] = Guid.NewGuid(),
        [nameof(GenieSoft.Domain.Entities.Depense.Montant)] = 50_000m,
        [nameof(GenieSoft.Domain.Entities.Depense.DateDepense)] = DateTime.UtcNow,
        [nameof(GenieSoft.Domain.Entities.Depense.Fournisseur)] = "Amadou Ibrahim",
        [nameof(GenieSoft.Domain.Entities.Depense.EnseignantId)] = enseignantId,
        [nameof(GenieSoft.Domain.Entities.Depense.MoisPaye)] = mois,
        [nameof(GenieSoft.Domain.Entities.Depense.NombreHeures)] = heures,
    };

    [Fact]
    public async Task Un_paiement_de_salaire_coherent_est_applique() =>
        Assert.Equal("Applique", await Pousser(
            Creation("depense", Guid.NewGuid(), Depense(CategorieDepense.IdSalairesEnseignants, Guid.NewGuid(), Novembre, 12m)), "depense.creer"));

    [Fact]
    public async Task Un_salaire_sans_enseignant_est_rejete() =>
        Assert.Equal("Rejete", await Pousser(
            Creation("depense", Guid.NewGuid(), Depense(CategorieDepense.IdSalairesEnseignants, null, Novembre)), "depense.creer"));

    [Fact]
    public async Task Un_enseignant_sur_une_autre_categorie_est_rejete() =>
        Assert.Equal("Rejete", await Pousser(
            Creation("depense", Guid.NewGuid(), Depense(Guid.NewGuid(), Guid.NewGuid(), Novembre)), "depense.creer"));

    [Fact]
    public async Task Des_heures_hors_bornes_sont_rejetees() =>
        Assert.Equal("Rejete", await Pousser(
            Creation("depense", Guid.NewGuid(), Depense(CategorieDepense.IdSalairesEnseignants, Guid.NewGuid(), Novembre, 401m)), "depense.creer"));

    [Fact]
    public async Task Un_mois_paye_qui_n_est_pas_le_premier_du_mois_est_rejete() =>
        Assert.Equal("Rejete", await Pousser(
            Creation("depense", Guid.NewGuid(), Depense(CategorieDepense.IdSalairesEnseignants, Guid.NewGuid(), Novembre.AddDays(9))), "depense.creer"));

    [Theory]
    [InlineData(100_000, "Applique")]
    [InlineData(150_000, "Rejete")]
    public async Task Un_salaire_mensuel_qui_depasse_le_salaire_prevu_du_mois_est_rejete(decimal dejaPaye, string attendu)
    {
        var enseignantId = Guid.NewGuid();
        var registre = new Mock<IRegistreEntitesSynchronisables>();
        registre.Setup(r => r.ObtenirParIdAsync("remunerationenseignant", enseignantId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new RemunerationEnseignant(EtablissementId, enseignantId, GenieSoft.Domain.Enums.ModeRemuneration.Mensuel, 150_000m));
        var depenses = new Mock<IDepenseRepository>();
        depenses.Setup(d => d.ObtenirTousAsync(EtablissementId, It.IsAny<CancellationToken>())).ReturnsAsync(
        [
            new GenieSoft.Domain.Entities.Depense(EtablissementId, CategorieDepense.IdSalairesEnseignants, Guid.NewGuid(), dejaPaye, DateTime.UtcNow,
                "Amadou Ibrahim", null, null, null, Guid.NewGuid(), enseignantId, Novembre, null),
        ]);

        Assert.Equal(attendu, await PousserAvec(Handler(registre.Object, depenses.Object),
            Creation("depense", Guid.NewGuid(), Depense(CategorieDepense.IdSalairesEnseignants, enseignantId, Novembre)), "depense.creer"));
    }
}
