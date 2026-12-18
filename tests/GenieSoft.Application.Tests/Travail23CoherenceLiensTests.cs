using System.Text.Json;
using GenieSoft.Application.AffectationsEnseignants.Commands.CreerAffectationEnseignant;
using GenieSoft.Application.Common.Exceptions;
using GenieSoft.Application.CreneauxEdt.Commands.CreerCreneau;
using GenieSoft.Application.Evaluations.Commands.CreerEvaluation;
using GenieSoft.Application.Inscriptions.Commands.CreerInscription;
using GenieSoft.Application.Synchronisation.Commands.PousserChangements;
using GenieSoft.Contracts.Synchronisation;
using GenieSoft.Domain.Common;
using GenieSoft.Domain.Entities;
using GenieSoft.Domain.Enums;
using GenieSoft.Domain.Interfaces;
using Moq;
using Xunit;

namespace GenieSoft.Application.Tests;

/// <summary>Travail 23 : le serveur refuse une combinaison que les écrans ne proposent plus, même envoyée par un autre moyen ;
/// une donnée ancienne (déjà enregistrée) n'est jamais rejetée à la synchronisation.</summary>
public class Travail23CoherenceLiensTests
{
    private readonly Guid _etab = Guid.NewGuid();
    private readonly Guid _annee = Guid.NewGuid();
    private readonly Classe _classe;
    private readonly Matiere _maths;
    private readonly Enseignant _awa;

    public Travail23CoherenceLiensTests()
    {
        _classe = new Classe(_etab, "6e A", Guid.NewGuid(), _annee, Cycle.College, TypeEnseignement.General);
        _maths = new Matiere(_etab, "Mathématiques");
        _awa = new Enseignant(_etab, "Awa", "Diallo", Guid.NewGuid());
    }

    // ── Les règles (domaine) ──

    [Fact]
    public void Les_regles_disent_clairement_ce_qui_ne_va_pas()
    {
        Assert.Null(CoherenceLiens.Affectation(_annee, _annee, "6e A", true, "Awa Diallo", "Maths"));
        Assert.Equal("Awa Diallo n'enseigne pas « Maths ». Ajoutez la matière dans sa fiche enseignant, ou choisissez un autre enseignant.",
            CoherenceLiens.Affectation(_annee, _annee, "6e A", false, "Awa Diallo", "Maths"));
        Assert.Contains("n'appartient pas à l'année scolaire choisie", CoherenceLiens.Affectation(_annee, Guid.NewGuid(), "6e A", true, "Awa", "Maths"));
        Assert.Contains("n'est pas affecté à « Maths » dans la classe « 6e A »", CoherenceLiens.Creneau(false, "la classe « 6e A »", "Maths", "Awa"));
        Assert.Contains("Cette période ne fait pas partie", CoherenceLiens.Evaluation(_annee, Guid.NewGuid(), "6e A", true, "Maths"));
        Assert.Contains("« Maths » n'est pas enseignée en 6e A", CoherenceLiens.Evaluation(_annee, _annee, "6e A", false, "Maths"));
        Assert.Contains("n'appartient pas à l'année scolaire de l'inscription", CoherenceLiens.Inscription(_annee, Guid.NewGuid(), "6e A"));
        Assert.Null(CoherenceLiens.Classe(Cycle.College, Cycle.College, "3e"));
        Assert.Equal("Le niveau « 3e » appartient au cycle Collège : la classe doit être dans ce cycle, pas dans le cycle Primaire.",
            CoherenceLiens.Classe(Cycle.Primaire, Cycle.College, "3e"));
        Assert.Contains("appartient au cycle Jardin d'enfants", CoherenceLiens.Classe(Cycle.Primaire, Cycle.Prescolaire, "Petite section"));
    }

    // ── Les commandes de l'Api ──

    private CreerAffectationEnseignantHandler HandlerAffectation(bool aLaMatiere, Classe? classe = null)
    {
        var enseignants = new Mock<IEnseignantRepository>();
        enseignants.Setup(r => r.ObtenirParIdAsync(_awa.Id, _etab, It.IsAny<CancellationToken>())).ReturnsAsync(_awa);
        var classes = new Mock<IClasseRepository>();
        classes.Setup(r => r.ObtenirParIdAsync(It.IsAny<Guid>(), _etab, It.IsAny<CancellationToken>())).ReturnsAsync(classe ?? _classe);
        var matieres = new Mock<IMatiereRepository>();
        matieres.Setup(r => r.ObtenirParIdAsync(_maths.Id, _etab, It.IsAny<CancellationToken>())).ReturnsAsync(_maths);
        var annees = new Mock<IAnneeScolaireRepository>();
        annees.Setup(r => r.ObtenirParIdAsync(_annee, _etab, It.IsAny<CancellationToken>())).ReturnsAsync(new AnneeScolaire(_etab, "2026-2027", DateTime.UtcNow, DateTime.UtcNow.AddMonths(9)));
        var fiche = new Mock<IEnseignantMatiereRepository>();
        fiche.Setup(r => r.ObtenirParEnseignantAsync(_awa.Id, _etab, It.IsAny<CancellationToken>()))
            .ReturnsAsync(aLaMatiere ? [new EnseignantMatiere(_etab, _awa.Id, _maths.Id)] : []);
        return new CreerAffectationEnseignantHandler(new Mock<IAffectationEnseignantRepository>().Object, enseignants.Object, classes.Object,
            matieres.Object, annees.Object, new Mock<IUnitOfWork>().Object, fiche.Object);
    }

    private CreerAffectationEnseignantCommand CommandeAffectation() => new(_etab, _awa.Id, _classe.Id, _maths.Id, _annee, null, null, false);

    [Fact]
    public async Task Une_affectation_a_un_enseignant_qui_n_a_pas_la_matiere_est_refusee()
    {
        var ex = await Assert.ThrowsAsync<ErreurValidationException>(() => HandlerAffectation(aLaMatiere: false).Handle(CommandeAffectation(), CancellationToken.None));
        Assert.Contains("Awa Diallo n'enseigne pas « Mathématiques »", string.Join(" ", ex.Erreurs));
    }

    [Fact]
    public async Task Une_affectation_dans_une_classe_d_une_autre_annee_est_refusee()
    {
        var autreAnnee = new Classe(_etab, "6e A", Guid.NewGuid(), Guid.NewGuid(), Cycle.College, TypeEnseignement.General);

        await Assert.ThrowsAsync<ErreurValidationException>(() => HandlerAffectation(aLaMatiere: true, autreAnnee).Handle(CommandeAffectation(), CancellationToken.None));
    }

    [Fact]
    public async Task Une_affectation_coherente_est_acceptee()
    {
        Assert.NotEqual(Guid.Empty, await HandlerAffectation(aLaMatiere: true).Handle(CommandeAffectation(), CancellationToken.None));
    }

    private CreerCreneauHandler HandlerCreneau(params AffectationEnseignant[] affectations)
    {
        var classes = new Mock<IClasseRepository>();
        classes.Setup(r => r.ObtenirParIdAsync(_classe.Id, _etab, It.IsAny<CancellationToken>())).ReturnsAsync(_classe);
        var matieres = new Mock<IMatiereRepository>();
        matieres.Setup(r => r.ObtenirParIdAsync(_maths.Id, _etab, It.IsAny<CancellationToken>())).ReturnsAsync(_maths);
        var enseignants = new Mock<IEnseignantRepository>();
        enseignants.Setup(r => r.ObtenirParIdAsync(_awa.Id, _etab, It.IsAny<CancellationToken>())).ReturnsAsync(_awa);
        var annee = new AnneeScolaire(_etab, "2026-2027", DateTime.UtcNow, DateTime.UtcNow.AddMonths(9));
        typeof(EntiteBase).GetProperty(nameof(EntiteBase.Id))!.SetValue(annee, _annee);
        var annees = new Mock<IAnneeScolaireRepository>();
        annees.Setup(r => r.ObtenirParIdAsync(_annee, _etab, It.IsAny<CancellationToken>())).ReturnsAsync(annee);
        var creneaux = new Mock<ICreneauEdtRepository>();
        creneaux.Setup(r => r.ObtenirTousAsync(_etab, It.IsAny<CancellationToken>())).ReturnsAsync([]);
        var depot = new Mock<IAffectationEnseignantRepository>();
        depot.Setup(r => r.ObtenirToutesAsync(_etab, It.IsAny<CancellationToken>())).ReturnsAsync(affectations);
        return new CreerCreneauHandler(creneaux.Object, classes.Object, matieres.Object, enseignants.Object, annees.Object,
            new Mock<IJournalAuditRepository>().Object, new Mock<IUnitOfWork>().Object, depot.Object);
    }

    private CreerCreneauCommand CommandeCreneau() =>
        new(_etab, _classe.Id, _maths.Id, _awa.Id, _annee, 1, TimeSpan.FromHours(8), TimeSpan.FromHours(9), null);

    [Fact]
    public async Task Un_creneau_sans_affectation_est_refuse()
    {
        var ex = await Assert.ThrowsAsync<ErreurValidationException>(() => HandlerCreneau().Handle(CommandeCreneau(), CancellationToken.None));
        Assert.Contains("n'est pas affecté à « Mathématiques » dans la classe « 6e A »", string.Join(" ", ex.Erreurs));
    }

    [Fact]
    public async Task Un_creneau_affecte_est_accepte()
    {
        var affectation = new AffectationEnseignant(_etab, _awa.Id, _classe.Id, _maths.Id, _annee, null, null, false);

        Assert.NotEqual(Guid.Empty, await HandlerCreneau(affectation).Handle(CommandeCreneau(), CancellationToken.None));
    }

    private CreerEvaluationHandler HandlerEvaluation(Guid anneePeriode, params AffectationEnseignant[] affectations)
    {
        var periode = new PeriodeNotation(_etab, anneePeriode, "1er trimestre", new DateTime(2026, 9, 1, 0, 0, 0, DateTimeKind.Utc), new DateTime(2026, 12, 15, 0, 0, 0, DateTimeKind.Utc));
        var periodes = new Mock<IPeriodeNotationRepository>();
        periodes.Setup(r => r.ObtenirParIdAsync(It.IsAny<Guid>(), _etab, It.IsAny<CancellationToken>())).ReturnsAsync(periode);
        var classes = new Mock<IClasseRepository>();
        classes.Setup(r => r.ObtenirParIdAsync(_classe.Id, _etab, It.IsAny<CancellationToken>())).ReturnsAsync(_classe);
        var matieres = new Mock<IMatiereRepository>();
        matieres.Setup(r => r.ObtenirParIdAsync(_maths.Id, _etab, It.IsAny<CancellationToken>())).ReturnsAsync(_maths);
        var enseignants = new Mock<IEnseignantRepository>();
        enseignants.Setup(r => r.ObtenirParIdAsync(_awa.Id, _etab, It.IsAny<CancellationToken>())).ReturnsAsync(_awa);
        var depot = new Mock<IAffectationEnseignantRepository>();
        depot.Setup(r => r.ObtenirToutesAsync(_etab, It.IsAny<CancellationToken>())).ReturnsAsync(affectations);
        return new CreerEvaluationHandler(new Mock<IEvaluationRepository>().Object, periodes.Object, classes.Object, matieres.Object,
            enseignants.Object, new Mock<ITypeEvaluationRepository>().Object, new Mock<IUnitOfWork>().Object, depot.Object);
    }

    private CreerEvaluationCommand CommandeEvaluation() =>
        new(_etab, Guid.NewGuid(), _classe.Id, _maths.Id, _awa.Id, Guid.NewGuid(), "Devoir 1", new DateTime(2026, 10, 1, 0, 0, 0, DateTimeKind.Utc), null, null);

    [Fact]
    public async Task Une_evaluation_sur_une_periode_d_une_autre_annee_est_refusee()
    {
        var ex = await Assert.ThrowsAsync<ErreurValidationException>(() =>
            HandlerEvaluation(Guid.NewGuid(), new AffectationEnseignant(_etab, _awa.Id, _classe.Id, _maths.Id, _annee, null, null, false)).Handle(CommandeEvaluation(), CancellationToken.None));
        Assert.Contains("Cette période ne fait pas partie", string.Join(" ", ex.Erreurs));
    }

    [Fact]
    public async Task Une_evaluation_dans_une_matiere_non_enseignee_dans_la_classe_est_refusee()
    {
        var ex = await Assert.ThrowsAsync<ErreurValidationException>(() => HandlerEvaluation(_annee).Handle(CommandeEvaluation(), CancellationToken.None));
        Assert.Contains("n'est pas enseignée en 6e A", string.Join(" ", ex.Erreurs));
    }

    [Fact]
    public async Task Une_inscription_dans_une_classe_d_une_autre_annee_est_refusee()
    {
        var eleves = new Mock<IEleveRepository>();
        eleves.Setup(r => r.ObtenirParIdAsync(It.IsAny<Guid>(), _etab, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new Eleve(_etab, "MAT-1", "Moussa", "Abdou", new DateTime(2014, 1, 1, 0, 0, 0, DateTimeKind.Utc), Guid.NewGuid()));
        var annees = new Mock<IAnneeScolaireRepository>();
        annees.Setup(r => r.ObtenirParIdAsync(It.IsAny<Guid>(), _etab, It.IsAny<CancellationToken>())).ReturnsAsync(new AnneeScolaire(_etab, "2027-2028", DateTime.UtcNow, DateTime.UtcNow.AddMonths(9)));
        var classes = new Mock<IClasseRepository>();
        classes.Setup(r => r.ObtenirParIdAsync(_classe.Id, _etab, It.IsAny<CancellationToken>())).ReturnsAsync(_classe);
        var handler = new CreerInscriptionHandler(new Mock<IInscriptionRepository>().Object, eleves.Object, annees.Object, classes.Object, new Mock<IUnitOfWork>().Object);

        var ex = await Assert.ThrowsAsync<ErreurValidationException>(() =>
            handler.Handle(new CreerInscriptionCommand(_etab, Guid.NewGuid(), Guid.NewGuid(), _classe.Id, TypeInscription.Nouvelle), CancellationToken.None));
        Assert.Contains("n'appartient pas à l'année scolaire de l'inscription", string.Join(" ", ex.Erreurs));
    }

    // ── La synchronisation : refus à la création, tolérance de l'existant ──

    private readonly Mock<IRegistreEntitesSynchronisables> _registre = new();

    private static ChangementEntrantDto Changement(string table, Guid id, string operation, Dictionary<string, object?> champs) =>
        new(Guid.NewGuid(), table, id, operation,
            champs.ToDictionary(c => c.Key, c => JsonSerializer.SerializeToElement(c.Value)),
            champs.ToDictionary(c => c.Key, _ => DateTime.UtcNow.AddMinutes(1)));

    private readonly List<Classe> _classesServeur = [];

    private async Task<ResultatChangementDto> PousserAsync(ChangementEntrantDto changement, params AffectationEnseignant[] affectations) =>
        (await PousserPlusieursAsync([changement], affectations)).Single();

    private async Task<IReadOnlyList<ResultatChangementDto>> PousserPlusieursAsync(ChangementEntrantDto[] changements, params AffectationEnseignant[] affectations)
    {
        _registre.Setup(r => r.ObtenirParIdAsync("classe", _classe.Id, It.IsAny<CancellationToken>())).ReturnsAsync(_classe);
        _registre.Setup(r => r.ObtenirParIdAsync("matiere", _maths.Id, It.IsAny<CancellationToken>())).ReturnsAsync(_maths);
        _registre.Setup(r => r.ObtenirParIdAsync("enseignant", _awa.Id, It.IsAny<CancellationToken>())).ReturnsAsync(_awa);
        var depot = new Mock<IAffectationEnseignantRepository>();
        depot.Setup(r => r.ObtenirToutesAsync(_etab, It.IsAny<CancellationToken>())).ReturnsAsync(affectations);
        var fiche = new Mock<IEnseignantMatiereRepository>();
        fiche.Setup(r => r.ObtenirParEnseignantAsync(It.IsAny<Guid>(), _etab, It.IsAny<CancellationToken>())).ReturnsAsync([]);
        var horloge = new Mock<IDateTimeProvider>();
        horloge.Setup(h => h.Maintenant).Returns(DateTime.UtcNow);
        var uow = new Mock<IUnitOfWork>();
        uow.Setup(u => u.EntitesSynchroniseesEnCours).Returns(new HashSet<EntiteBase>());
        var classes = new Mock<IClasseRepository>();
        classes.Setup(r => r.ObtenirToutesAsync(_etab, It.IsAny<CancellationToken>())).ReturnsAsync(_classesServeur);
        var handler = new PousserChangementsHandler(
            _registre.Object, new Mock<IChangementServeurRepository>().Object, new Mock<IJournalConflitRepository>().Object,
            new Mock<IJournalAuditRepository>().Object, uow.Object, horloge.Object, affectations: depot.Object, enseignantsMatieres: fiche.Object,
            classes: classes.Object);
        return await handler.Handle(
            new PousserChangementsCommand(_etab, Guid.NewGuid(), changements, VersionProtocole: 2, UtilisateurId: Guid.NewGuid(),
                Permissions: ["creneau_edt.creer", "creneau_edt.modifier", "affectation_enseignant.creer", "classe.creer", "classe.modifier"]),
            CancellationToken.None);
    }

    private Dictionary<string, object?> ChampsCreneau() => new()
    {
        [nameof(CreneauEdt.ClasseId)] = _classe.Id, [nameof(CreneauEdt.MatiereId)] = _maths.Id, [nameof(CreneauEdt.EnseignantId)] = _awa.Id,
        [nameof(CreneauEdt.AnneeScolaireId)] = _annee, [nameof(CreneauEdt.JourSemaine)] = 1,
        [nameof(CreneauEdt.HeureDebut)] = TimeSpan.FromHours(8), [nameof(CreneauEdt.HeureFin)] = TimeSpan.FromHours(9),
    };

    [Fact]
    public async Task Un_creneau_sans_affectation_pousse_par_un_poste_est_rejete_avec_un_message_clair()
    {
        var resultat = await PousserAsync(Changement("creneauedt", Guid.NewGuid(), "Creation", ChampsCreneau()));

        Assert.Equal("Rejete", resultat.Statut);
        Assert.Contains("n'est pas affecté à « Mathématiques »", resultat.Motif);
    }

    [Fact]
    public async Task Un_creneau_affecte_pousse_par_un_poste_est_applique()
    {
        var resultat = await PousserAsync(Changement("creneauedt", Guid.NewGuid(), "Creation", ChampsCreneau()),
            new AffectationEnseignant(_etab, _awa.Id, _classe.Id, _maths.Id, _annee, null, null, false));

        Assert.Equal("Applique", resultat.Statut);
    }

    [Fact]
    public async Task Un_creneau_ancien_sans_affectation_reste_modifiable_a_la_synchronisation()
    {
        var ancien = new CreneauEdt(_etab, _classe.Id, _maths.Id, _awa.Id, _annee, 1, TimeSpan.FromHours(8), TimeSpan.FromHours(9), null);
        _registre.Setup(r => r.ObtenirParIdAsync("creneauedt", ancien.Id, It.IsAny<CancellationToken>())).ReturnsAsync(ancien);

        var resultat = await PousserAsync(Changement("creneauedt", ancien.Id, "Modification", new() { [nameof(CreneauEdt.Salle)] = "B12" }));

        Assert.NotEqual("Rejete", resultat.Statut); // appliqué ou fusionné : jamais rejeté
    }

    [Fact]
    public async Task Une_affectation_poussee_pour_un_enseignant_sans_la_matiere_est_rejetee()
    {
        var resultat = await PousserAsync(Changement("affectationenseignant", Guid.NewGuid(), "Creation", new()
        {
            [nameof(AffectationEnseignant.EnseignantId)] = _awa.Id, [nameof(AffectationEnseignant.ClasseId)] = _classe.Id,
            [nameof(AffectationEnseignant.MatiereId)] = _maths.Id, [nameof(AffectationEnseignant.AnneeScolaireId)] = _annee,
        }));

        Assert.Equal("Rejete", resultat.Statut);
        Assert.Contains("Awa Diallo n'enseigne pas « Mathématiques »", resultat.Motif);
    }

    private NiveauClasse NiveauTroisieme()
    {
        var niveau = new NiveauClasse(_etab, "3e", Cycle.College);
        _registre.Setup(r => r.ObtenirParIdAsync("niveauclasse", niveau.Id, It.IsAny<CancellationToken>())).ReturnsAsync(niveau);
        return niveau;
    }

    private Dictionary<string, object?> ChampsClasse(Guid niveauId, Cycle cycle, string nom = "3e B") => new()
    {
        [nameof(Classe.Nom)] = nom, [nameof(Classe.NiveauClasseId)] = niveauId, [nameof(Classe.AnneeScolaireId)] = _annee,
        [nameof(Classe.Cycle)] = cycle, [nameof(Classe.TypeEnseignement)] = TypeEnseignement.General,
    };

    [Fact]
    public async Task Une_classe_poussee_dans_un_autre_cycle_que_son_niveau_est_rejetee()
    {
        var resultat = await PousserAsync(Changement("classe", Guid.NewGuid(), "Creation", ChampsClasse(NiveauTroisieme().Id, Cycle.Primaire)));

        Assert.Equal("Rejete", resultat.Statut);
        Assert.Contains("Le niveau « 3e » appartient au cycle Collège", resultat.Motif);
    }

    [Fact]
    public async Task Une_classe_poussee_dans_le_cycle_de_son_niveau_est_appliquee()
    {
        var resultat = await PousserAsync(Changement("classe", Guid.NewGuid(), "Creation", ChampsClasse(NiveauTroisieme().Id, Cycle.College)));

        Assert.Equal("Applique", resultat.Statut);
    }

    [Fact]
    public async Task Une_classe_ancienne_mal_rangee_reste_modifiable_et_se_corrige_mais_ne_change_pas_de_cycle_a_tort()
    {
        var ancienne = new Classe(_etab, "3e B", NiveauTroisieme().Id, _annee, Cycle.Primaire, TypeEnseignement.General);
        _registre.Setup(r => r.ObtenirParIdAsync("classe", ancienne.Id, It.IsAny<CancellationToken>())).ReturnsAsync(ancienne);

        Assert.NotEqual("Rejete", (await PousserAsync(Changement("classe", ancienne.Id, "Modification", new() { [nameof(Classe.Salle)] = "B12" }))).Statut);
        Assert.NotEqual("Rejete", (await PousserAsync(Changement("classe", ancienne.Id, "Modification", new() { [nameof(Classe.Cycle)] = Cycle.College }))).Statut);
        Assert.Equal(Cycle.College, ancienne.Cycle);

        var deplacee = await PousserAsync(Changement("classe", ancienne.Id, "Modification", new() { [nameof(Classe.Cycle)] = Cycle.Lycee }));
        Assert.Equal("Rejete", deplacee.Statut);
        Assert.Contains("appartient au cycle Collège", deplacee.Motif);
    }

    // ── §237 : un nom de classe est unique dans son année, toutes écritures confondues ──

    [Fact]
    public async Task Une_classe_poussee_avec_un_nom_deja_pris_dans_l_annee_est_rejetee()
    {
        var niveau = NiveauTroisieme();
        _classesServeur.Add(new Classe(_etab, "3ème A", niveau.Id, _annee, Cycle.College, TypeEnseignement.General));

        var resultat = await PousserAsync(Changement("classe", Guid.NewGuid(), "Creation", ChampsClasse(niveau.Id, Cycle.College, "3e A")));

        Assert.Equal("Rejete", resultat.Statut);
        Assert.Contains("Une classe « 3ème A » existe déjà dans cette année scolaire : « 3e A » est le même nom écrit autrement", resultat.Motif);
    }

    [Fact]
    public async Task Deux_classes_du_meme_nom_poussees_ensemble_la_seconde_est_rejetee()
    {
        var niveau = NiveauTroisieme();

        var resultats = await PousserPlusieursAsync([
            Changement("classe", Guid.NewGuid(), "Creation", ChampsClasse(niveau.Id, Cycle.College, "3ème A")),
            Changement("classe", Guid.NewGuid(), "Creation", ChampsClasse(niveau.Id, Cycle.College, "3 ème A")),
        ]);

        Assert.Equal("Applique", resultats[0].Statut);
        Assert.Equal("Rejete", resultats[1].Statut);
        Assert.Contains("Une classe « 3ème A » existe déjà", resultats[1].Motif);
    }

    [Fact]
    public async Task D_anciennes_classes_en_double_restent_modifiables_mais_un_renommage_ou_une_reactivation_vers_un_nom_pris_est_rejete()
    {
        var niveau = NiveauTroisieme();
        var premiere = new Classe(_etab, "3ème A", niveau.Id, _annee, Cycle.College, TypeEnseignement.General);
        var seconde = new Classe(_etab, "3ème A", niveau.Id, _annee, Cycle.College, TypeEnseignement.General);
        var archivee = new Classe(_etab, "3e A", niveau.Id, _annee, Cycle.College, TypeEnseignement.General);
        archivee.MarquerSupprime(null, DateTime.UtcNow);
        var autre = new Classe(_etab, "3ème C", niveau.Id, _annee, Cycle.College, TypeEnseignement.General);
        _classesServeur.AddRange([premiere, seconde, archivee, autre]);
        foreach (var c in _classesServeur)
            _registre.Setup(r => r.ObtenirParIdAsync("classe", c.Id, It.IsAny<CancellationToken>())).ReturnsAsync(c);

        Assert.NotEqual("Rejete", (await PousserAsync(Changement("classe", seconde.Id, "Modification", new() { [nameof(Classe.Salle)] = "B12" }))).Statut);

        var reactivee = await PousserAsync(Changement("classe", archivee.Id, "Modification", new() { [nameof(Classe.EstSupprime)] = false }));
        Assert.Equal("Rejete", reactivee.Statut);
        Assert.Contains("Une classe « 3ème A » existe déjà", reactivee.Motif);

        var renommee = await PousserAsync(Changement("classe", autre.Id, "Modification", new() { [nameof(Classe.Nom)] = "Troisième A" }));
        Assert.Equal("Rejete", renommee.Statut);
        Assert.Contains("« Troisième A » est le même nom écrit autrement", renommee.Motif);
    }
}
