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

/// <summary>Note de conduite poussée par un poste : la fusion contourne le constructeur, le serveur rejoue les bornes avec le défaut de l'école (spec 2026-11-06).</summary>
public class PousserChangementsConduiteTests
{
    private static readonly Guid EtablissementId = Guid.NewGuid();

    private static PousserChangementsHandler Handler(decimal? defaut)
    {
        var uow = new Mock<IUnitOfWork>();
        uow.Setup(u => u.EntitesSynchroniseesEnCours).Returns(new HashSet<EntiteBase>());
        var horloge = new Mock<IDateTimeProvider>();
        horloge.Setup(h => h.Maintenant).Returns(DateTime.UtcNow);
        var etablissement = new Etablissement(Guid.NewGuid(), "EPP test", Secteur.Prive);
        etablissement.ModifierParametresAcademiques(10m, 5, 60, true, false, DateTime.UtcNow, defaut);
        var etablissements = new Mock<IEtablissementRepository>();
        etablissements.Setup(e => e.ObtenirParIdAsync(EtablissementId, It.IsAny<CancellationToken>())).ReturnsAsync(etablissement);
        return new PousserChangementsHandler(new Mock<IRegistreEntitesSynchronisables>().Object, new Mock<IChangementServeurRepository>().Object,
            new Mock<IJournalConflitRepository>().Object, new Mock<IJournalAuditRepository>().Object, uow.Object, horloge.Object,
            etablissements: etablissements.Object);
    }

    private static async Task<string> Pousser(decimal? defaut, decimal? note, string? motif)
    {
        var valeurs = new Dictionary<string, object?>
        {
            [nameof(DecisionConseilClasse.EleveId)] = Guid.NewGuid(),
            [nameof(DecisionConseilClasse.ClasseId)] = Guid.NewGuid(),
            [nameof(DecisionConseilClasse.PeriodeId)] = Guid.NewGuid(),
            [nameof(DecisionConseilClasse.NoteConduite)] = note,
            [nameof(DecisionConseilClasse.MotifConduite)] = motif,
        };
        var changement = new ChangementEntrantDto(Guid.NewGuid(), "decisionconseilclasse", Guid.NewGuid(), "Creation",
            valeurs.ToDictionary(v => v.Key, v => JsonSerializer.SerializeToElement(v.Value)), valeurs.ToDictionary(v => v.Key, _ => DateTime.UtcNow));
        return Assert.Single(await Handler(defaut).Handle(
            new PousserChangementsCommand(EtablissementId, Guid.NewGuid(), [changement], Permissions: ["bulletin.generer"], VersionProtocole: 2),
            CancellationToken.None)).Statut;
    }

    [Fact]
    public async Task Une_baisse_avec_motif_est_appliquee() => Assert.Equal("Applique", await Pousser(18m, 14m, "Exclusion de trois jours"));

    [Fact]
    public async Task Une_note_au_dessus_du_defaut_est_rejetee() => Assert.Equal("Rejete", await Pousser(18m, 19m, "Exemplaire"));

    [Fact]
    public async Task Une_baisse_sans_motif_est_rejetee() => Assert.Equal("Rejete", await Pousser(18m, 14m, null));

    [Fact]
    public async Task Une_note_sans_defaut_d_ecole_est_rejetee() => Assert.Equal("Rejete", await Pousser(null, 14m, "Exclusion"));

    [Fact]
    public async Task Une_decision_sans_note_reste_appliquee() => Assert.Equal("Applique", await Pousser(null, null, null));
}
