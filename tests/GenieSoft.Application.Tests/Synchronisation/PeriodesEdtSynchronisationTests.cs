using System.Text.Json;
using GenieSoft.Application.Synchronisation.Commands.PousserChangements;
using GenieSoft.Application.Synchronisation.Queries.TirerChangements;
using GenieSoft.Contracts.Synchronisation;
using GenieSoft.Domain.Common;
using GenieSoft.Domain.Entities;
using GenieSoft.Domain.Interfaces;
using GenieSoft.Domain.Regles;
using Moq;
using Xunit;

namespace GenieSoft.Application.Tests.Synchronisation;

/// <summary>Périodes d'emploi du temps : règles rejouées au push, périmètre enseignant au tirage.</summary>
public class PeriodesEdtSynchronisationTests
{
    private static readonly Guid Ecole = Guid.NewGuid();
    private static readonly Guid Classe = Guid.NewGuid();
    private static readonly AnneeScolaire Annee = new(Ecole, "2026-2027", new DateTime(2026, 10, 1), new DateTime(2027, 6, 30));
    private static readonly string[] Droits = ["creneau_edt.creer", "creneau_edt.modifier"];

    private static PousserChangementsHandler Handler(Mock<IRegistreEntitesSynchronisables> registre, IReadOnlyList<PeriodeEdt> existantes,
        IControleReferencesEtablissement? references = null)
    {
        var uow = new Mock<IUnitOfWork>();
        uow.Setup(u => u.EntitesSynchroniseesEnCours).Returns(new HashSet<EntiteBase>());
        var horloge = new Mock<IDateTimeProvider>();
        horloge.Setup(h => h.Maintenant).Returns(DateTime.UtcNow);
        registre.Setup(r => r.ObtenirParIdAsync("anneescolaire", Annee.Id, It.IsAny<CancellationToken>())).ReturnsAsync(Annee);
        var periodes = new Mock<IPeriodeEdtRepository>();
        periodes.Setup(p => p.ObtenirParClasseAsync(Classe, Ecole, It.IsAny<CancellationToken>())).ReturnsAsync(existantes);
        return new PousserChangementsHandler(registre.Object, new Mock<IChangementServeurRepository>().Object,
            new Mock<IJournalConflitRepository>().Object, new Mock<IJournalAuditRepository>().Object, uow.Object, horloge.Object,
            references: references, periodesEdt: periodes.Object);
    }

    private static ChangementEntrantDto Creation(string table, Guid id, Dictionary<string, object?> valeurs) => new(
        Guid.NewGuid(), table, id, "Creation",
        valeurs.ToDictionary(v => v.Key, v => JsonSerializer.SerializeToElement(v.Value)),
        valeurs.ToDictionary(v => v.Key, _ => DateTime.UtcNow));

    private static Dictionary<string, object?> Periode(DateTime debut, DateTime fin) => new()
    {
        [nameof(PeriodeEdt.ClasseId)] = Classe,
        [nameof(PeriodeEdt.AnneeScolaireId)] = Annee.Id,
        [nameof(PeriodeEdt.DateDebut)] = debut,
        [nameof(PeriodeEdt.DateFin)] = fin,
    };

    private static async Task<ResultatChangementDto> Pousser(PousserChangementsHandler handler, ChangementEntrantDto changement) =>
        Assert.Single(await handler.Handle(
            new PousserChangementsCommand(Ecole, Guid.NewGuid(), [changement], Permissions: Droits, VersionProtocole: 2), CancellationToken.None));

    private static readonly DateTime Lundi = new(2026, 11, 9, 0, 0, 0, DateTimeKind.Utc);

    [Fact]
    public async Task Une_semaine_libre_est_appliquee() =>
        Assert.Equal("Applique", (await Pousser(Handler(new(), []), Creation("periodeedt", Guid.NewGuid(), Periode(Lundi, Lundi.AddDays(4))))).Statut);

    [Fact]
    public async Task Une_periode_qui_chevauche_une_autre_de_la_classe_est_rejetee()
    {
        var existante = new PeriodeEdt(Ecole, Classe, Annee.Id, Lundi, Lundi.AddDays(4), "Semaine 1");

        var resultat = await Pousser(Handler(new(), [existante]), Creation("periodeedt", Guid.NewGuid(), Periode(Lundi.AddDays(4), Lundi.AddDays(8))));

        Assert.Equal("Rejete", resultat.Statut);
        Assert.Contains("chevauche", resultat.Motif);
    }

    [Fact]
    public async Task Une_periode_hors_de_l_annee_scolaire_est_rejetee() =>
        Assert.Equal("Rejete", (await Pousser(Handler(new(), []),
            Creation("periodeedt", Guid.NewGuid(), Periode(new DateTime(2027, 6, 28), new DateTime(2027, 7, 2))))).Statut);

    [Fact]
    public async Task Une_periode_vers_la_classe_d_une_autre_ecole_est_rejetee()
    {
        var references = new Mock<IControleReferencesEtablissement>();
        references.Setup(r => r.TrouverLienVersUneAutreEcoleAsync(It.IsAny<EntiteBase>(), Ecole, It.IsAny<CancellationToken>())).ReturnsAsync("Classe");

        Assert.Equal("Rejete", (await Pousser(Handler(new(), [], references.Object),
            Creation("periodeedt", Guid.NewGuid(), Periode(Lundi, Lundi.AddDays(4))))).Statut);
    }

    [Fact]
    public async Task Un_creneau_rattache_a_la_periode_d_une_autre_classe_est_rejete()
    {
        var periode = new PeriodeEdt(Ecole, Guid.NewGuid(), Annee.Id, Lundi, Lundi.AddDays(4), null);
        var registre = new Mock<IRegistreEntitesSynchronisables>();
        registre.Setup(r => r.ObtenirParIdAsync("periodeedt", periode.Id, It.IsAny<CancellationToken>())).ReturnsAsync(periode);
        var creneau = new Dictionary<string, object?>
        {
            [nameof(CreneauEdt.ClasseId)] = Classe, [nameof(CreneauEdt.MatiereId)] = Guid.NewGuid(), [nameof(CreneauEdt.EnseignantId)] = Guid.NewGuid(),
            [nameof(CreneauEdt.AnneeScolaireId)] = Annee.Id, [nameof(CreneauEdt.JourSemaine)] = 1,
            [nameof(CreneauEdt.HeureDebut)] = TimeSpan.FromHours(8), [nameof(CreneauEdt.HeureFin)] = TimeSpan.FromHours(9),
            [nameof(CreneauEdt.PeriodeEdtId)] = periode.Id,
        };

        Assert.Equal("Rejete", (await Pousser(Handler(registre, []), Creation("creneauedt", Guid.NewGuid(), creneau))).Statut);
    }

    [Fact]
    public async Task Un_enseignant_ne_recoit_que_les_periodes_de_ses_classes()
    {
        var utilisateurId = Guid.NewGuid();
        var role = new Role(PerimetreEnseignant.CodeRole, "Enseignant", true, null);
        var fiche = new Enseignant(Ecole, "Amadou", "Ibrahim", Guid.NewGuid());
        var affectation = new AffectationEnseignant(Ecole, fiche.Id, Classe, Guid.NewGuid(), Guid.NewGuid());
        var chezMoi = new PeriodeEdt(Ecole, Classe, Annee.Id, Lundi, Lundi.AddDays(4), null);
        var ailleurs = new PeriodeEdt(Ecole, Guid.NewGuid(), Annee.Id, Lundi, Lundi.AddDays(4), null);
        var lot = new List<ChangementServeur>
        {
            new(Ecole, "periodeedt", chezMoi.Id, "Creation", Guid.NewGuid(), DateTime.UtcNow),
            new(Ecole, "periodeedt", ailleurs.Id, "Creation", Guid.NewGuid(), DateTime.UtcNow),
        };
        var changements = new Mock<IChangementServeurRepository>();
        changements.Setup(r => r.ObtenirDepuisAsync(Ecole, 0, It.IsAny<int>(), It.IsAny<CancellationToken>())).ReturnsAsync(lot);
        var registre = new Mock<IRegistreEntitesSynchronisables>();
        registre.Setup(r => r.ObtenirParIdAsync("periodeedt", chezMoi.Id, It.IsAny<CancellationToken>())).ReturnsAsync(chezMoi);
        registre.Setup(r => r.ObtenirParIdAsync("periodeedt", ailleurs.Id, It.IsAny<CancellationToken>())).ReturnsAsync(ailleurs);
        var utilisateurRoles = new Mock<IUtilisateurRoleRepository>();
        utilisateurRoles.Setup(r => r.ObtenirParUtilisateurAsync(utilisateurId, It.IsAny<CancellationToken>()))
            .ReturnsAsync([new UtilisateurRole(Ecole, utilisateurId, role.Id, true, null)]);
        var roles = new Mock<IRoleRepository>();
        roles.Setup(r => r.ObtenirParIdAsync(role.Id, It.IsAny<CancellationToken>())).ReturnsAsync(role);
        var enseignants = new Mock<IEnseignantRepository>();
        enseignants.Setup(r => r.ObtenirParUtilisateurAsync(utilisateurId, Ecole, It.IsAny<CancellationToken>())).ReturnsAsync(fiche);
        var affectations = new Mock<IAffectationEnseignantRepository>();
        affectations.Setup(r => r.ObtenirToutesAsync(Ecole, It.IsAny<CancellationToken>())).ReturnsAsync([affectation]);
        var handler = new TirerChangementsHandler(changements.Object, registre.Object, utilisateurRoles.Object, roles.Object, enseignants.Object, affectations.Object);

        var resultat = await handler.Handle(new TirerChangementsQuery(Ecole, 0, ["creneau_edt.consulter"], utilisateurId), CancellationToken.None);

        Assert.Equal(chezMoi.Id, Assert.Single(resultat.Changements).EnregistrementId);
    }
}
