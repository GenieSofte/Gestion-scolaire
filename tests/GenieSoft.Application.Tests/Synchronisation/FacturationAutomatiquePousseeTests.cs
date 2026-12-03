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

/// <summary>Finances, Travail 2a : le secrétariat (inscription.creer, sans echeancier.creer) ne pousse que le frais exact du moteur.</summary>
public class FacturationAutomatiquePousseeTests
{
    private static readonly Guid Ecole = Guid.NewGuid(), Eleve = Guid.NewGuid(), Periode = Guid.NewGuid(), Niveau = Guid.NewGuid();
    private static readonly AnneeScolaire Annee = new(Ecole, "2026-2027", DateTime.UtcNow.AddMonths(-2), DateTime.UtcNow.AddMonths(8));
    private static readonly Classe Classe6eA = new(Ecole, "6e A", Niveau, Annee.Id, Cycle.College, TypeEnseignement.General);
    private static readonly TypeFrais Scolarite = new("Scolarité", null, true, true, null, false, Ecole);
    private static readonly TypeFrais Cantine = new("Cantine", null, false, true, null, false, Ecole);

    private static PousserChangementsHandler Handler()
    {
        var uow = new Mock<IUnitOfWork>();
        uow.Setup(u => u.EntitesSynchroniseesEnCours).Returns(new HashSet<EntiteBase>());
        var horloge = new Mock<IDateTimeProvider>();
        horloge.Setup(h => h.Maintenant).Returns(DateTime.UtcNow);
        var registre = new Mock<IRegistreEntitesSynchronisables>();
        registre.Setup(r => r.ObtenirParIdAsync("typefrais", Scolarite.Id, It.IsAny<CancellationToken>())).ReturnsAsync(Scolarite);
        registre.Setup(r => r.ObtenirParIdAsync("typefrais", Cantine.Id, It.IsAny<CancellationToken>())).ReturnsAsync(Cantine);
        registre.Setup(r => r.ObtenirParIdAsync("classe", Classe6eA.Id, It.IsAny<CancellationToken>())).ReturnsAsync(Classe6eA);
        var inscriptions = new Mock<IInscriptionRepository>();
        inscriptions.Setup(i => i.ObtenirToutesAsync(Ecole, It.IsAny<CancellationToken>()))
            .ReturnsAsync([new Inscription(Ecole, Eleve, Annee.Id, Classe6eA.Id, TypeInscription.Nouvelle)]);
        var etablissements = new Mock<IEtablissementRepository>();
        etablissements.Setup(e => e.ObtenirParIdAsync(Ecole, It.IsAny<CancellationToken>())).ReturnsAsync(new Etablissement(Guid.NewGuid(), "École", Secteur.Prive));
        var grilles = new Mock<IGrilleTarifaireRepository>();
        foreach (var type in new[] { Scolarite, Cantine })
            grilles.Setup(g => g.ObtenirParCombinaisonAsync(Ecole, type.Id, Periode, Secteur.Prive, TypeEnseignement.General, Niveau, It.IsAny<CancellationToken>()))
                .ReturnsAsync(new GrilleTarifaire(Ecole, type.Id, Periode, Secteur.Prive, TypeEnseignement.General, 75_000m, Niveau));
        var echeanciers = new Mock<IEcheancierRepository>();
        echeanciers.Setup(e => e.ObtenirParEleveAsync(Eleve, Ecole, It.IsAny<CancellationToken>())).ReturnsAsync([]);
        return new PousserChangementsHandler(registre.Object, new Mock<IChangementServeurRepository>().Object,
            new Mock<IJournalConflitRepository>().Object, new Mock<IJournalAuditRepository>().Object, uow.Object, horloge.Object,
            inscriptions: inscriptions.Object, etablissements: etablissements.Object, echeanciers: echeanciers.Object, grilles: grilles.Object);
    }

    private static async Task<ResultatChangementDto> PousserAsync(TypeFrais type, decimal montant, Guid? id = null, decimal reduction = 0m)
    {
        var valeurs = new Dictionary<string, object?>
        {
            [nameof(Echeancier.EleveId)] = Eleve, [nameof(Echeancier.TypeFraisId)] = type.Id, [nameof(Echeancier.PeriodeFraisId)] = Periode,
            [nameof(Echeancier.AnneeScolaireId)] = Annee.Id, [nameof(Echeancier.MontantTotal)] = montant,
            [nameof(Echeancier.MontantReduction)] = reduction, [nameof(Echeancier.MotifReduction)] = reduction > 0 ? "Bourse" : null,
        };
        var changement = new ChangementEntrantDto(Guid.NewGuid(), "echeancier",
            id ?? Echeancier.IdentifiantPour(Ecole, Eleve, type.Id, Periode, Annee.Id), "Creation",
            valeurs.ToDictionary(v => v.Key, v => JsonSerializer.SerializeToElement(v.Value)), valeurs.ToDictionary(v => v.Key, _ => DateTime.UtcNow));
        return Assert.Single(await Handler().Handle(
            new PousserChangementsCommand(Ecole, Guid.NewGuid(), [changement], Permissions: ["inscription.creer"], VersionProtocole: 2), CancellationToken.None));
    }

    [Fact]
    public async Task Le_frais_exact_du_moteur_est_accepte()
    {
        var r = await PousserAsync(Scolarite, 75_000m);
        Assert.True(r.Statut == "Applique", r.Motif);
    }

    [Theory]
    [InlineData("montant")]
    [InlineData("facultatif")]
    [InlineData("identifiant")]
    [InlineData("reduction")]
    public async Task Un_frais_different_du_moteur_est_refuse(string ecart)
    {
        var r = ecart switch
        {
            "montant" => await PousserAsync(Scolarite, 10_000m),
            "facultatif" => await PousserAsync(Cantine, 75_000m),
            "identifiant" => await PousserAsync(Scolarite, 75_000m, id: Guid.NewGuid()),
            _ => await PousserAsync(Scolarite, 75_000m, reduction: 5_000m),
        };
        Assert.Equal("Rejete", r.Statut);
    }
}
