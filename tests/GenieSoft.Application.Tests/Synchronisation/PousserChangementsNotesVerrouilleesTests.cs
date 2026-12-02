using System.Text.Json;
using GenieSoft.Application.Synchronisation.Commands.PousserChangements;
using GenieSoft.Contracts.Synchronisation;
using GenieSoft.Domain.Common;
using GenieSoft.Domain.Entities;
using GenieSoft.Domain.Enums;
using GenieSoft.Domain.Interfaces;
using GenieSoft.Domain.Regles;
using Moq;

namespace GenieSoft.Application.Tests.Synchronisation;

/// <summary>
/// Revue du lot Enseignant (2026-10-30). Un poste trafiqué pousse ce que ses écrans refusent. Deux cas sont couverts :
/// <list type="bullet">
/// <item>le cycle de vie d'une évaluation (brouillon, soumise, validée), que seule la direction (evaluation.valider) fait avancer jusqu'à la
/// validation ou modifie ensuite, avec les notes d'une évaluation verrouillée ou annulée ;</item>
/// <item>le périmètre d'un enseignant, étendu aux appréciations, à l'historique des présences et au journal des notes.</item>
/// </list>
/// </summary>
public class PousserChangementsNotesVerrouilleesTests
{
    private static readonly string[] DroitsEnseignant = ["evaluation.creer", "evaluation.modifier", "evaluation.soumettre", "note.creer", "note.modifier"];
    private static readonly string[] DroitsDirection = [.. DroitsEnseignant, "evaluation.valider"];

    private readonly Guid _etablissementId = Guid.NewGuid();
    private readonly Mock<IRegistreEntitesSynchronisables> _registre = new();
    private readonly Mock<IJournalAuditRepository> _journal = new();

    private static JsonElement Json(object? valeur) => JsonSerializer.SerializeToElement(valeur);

    private Evaluation NouvelleEvaluation(StatutEvaluation statut = StatutEvaluation.Brouillon, Guid? classeId = null, Guid? matiereId = null)
    {
        var evaluation = new Evaluation(
            _etablissementId, Guid.NewGuid(), classeId ?? Guid.NewGuid(), matiereId ?? Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(),
            "Devoir 1", DateTime.UtcNow.Date);
        if (statut >= StatutEvaluation.Soumise) evaluation.Soumettre(Guid.NewGuid(), DateTime.UtcNow);
        if (statut == StatutEvaluation.Validee) evaluation.Valider(Guid.NewGuid(), DateTime.UtcNow);
        _registre.Setup(r => r.ObtenirParIdAsync("evaluation", evaluation.Id, It.IsAny<CancellationToken>())).ReturnsAsync(evaluation);
        return evaluation;
    }

    private static ChangementEntrantDto Changement(string table, Guid id, string operation, Dictionary<string, object?> champs) =>
        new(Guid.NewGuid(), table, id, operation,
            champs.ToDictionary(c => c.Key, c => Json(c.Value)),
            champs.ToDictionary(c => c.Key, _ => DateTime.UtcNow.AddMinutes(1)));

    private PousserChangementsHandler Handler(Perimetre? perimetre = null)
    {
        var horloge = new Mock<IDateTimeProvider>();
        horloge.Setup(h => h.Maintenant).Returns(DateTime.UtcNow);
        var uow = new Mock<IUnitOfWork>();
        uow.Setup(u => u.EntitesSynchroniseesEnCours).Returns(new HashSet<EntiteBase>());
        return new PousserChangementsHandler(
            _registre.Object, new Mock<IChangementServeurRepository>().Object, new Mock<IJournalConflitRepository>().Object,
            _journal.Object, uow.Object, horloge.Object,
            utilisateurRoles: perimetre?.UtilisateurRoles, roles: perimetre?.Roles, enseignants: perimetre?.Enseignants,
            affectations: perimetre?.Affectations, inscriptions: perimetre?.Inscriptions);
    }

    private async Task<ResultatChangementDto> PousserAsync(ChangementEntrantDto changement, string[] permissions, Perimetre? perimetre = null)
    {
        var resultats = await Handler(perimetre).Handle(
            new PousserChangementsCommand(_etablissementId, Guid.NewGuid(), [changement], VersionProtocole: 2,
                UtilisateurId: perimetre?.UtilisateurId ?? Guid.NewGuid(), Permissions: permissions),
            CancellationToken.None);
        return resultats.Single();
    }

    // --- Cycle de vie d'une évaluation ---

    [Fact]
    public async Task Un_enseignant_ne_valide_pas_lui_meme_une_evaluation_soumise()
    {
        var evaluation = NouvelleEvaluation(StatutEvaluation.Soumise);

        var resultat = await PousserAsync(
            Changement("evaluation", evaluation.Id, "Modification", new() { [nameof(Evaluation.Statut)] = (int)StatutEvaluation.Validee }),
            DroitsEnseignant);

        Assert.Equal("Rejete", resultat.Statut);
        Assert.Contains("direction", resultat.Motif);
    }

    [Fact]
    public async Task Un_enseignant_ne_cree_pas_une_evaluation_deja_validee()
    {
        var id = Guid.NewGuid();

        var resultat = await PousserAsync(Changement("evaluation", id, "Creation", new()
        {
            [nameof(Evaluation.PeriodeId)] = Guid.NewGuid(), [nameof(Evaluation.ClasseId)] = Guid.NewGuid(),
            [nameof(Evaluation.MatiereId)] = Guid.NewGuid(), [nameof(Evaluation.EnseignantId)] = Guid.NewGuid(),
            [nameof(Evaluation.TypeEvaluationId)] = Guid.NewGuid(), [nameof(Evaluation.Nom)] = "Devoir",
            [nameof(Evaluation.DateEvaluation)] = DateTime.UtcNow.Date, [nameof(Evaluation.Statut)] = (int)StatutEvaluation.Validee,
        }), DroitsEnseignant);

        Assert.Equal("Rejete", resultat.Statut);
        _registre.Verify(r => r.Ajouter(It.IsAny<EntiteBase>()), Times.Never);
    }

    [Fact]
    public async Task Un_enseignant_ne_modifie_plus_une_evaluation_soumise()
    {
        var evaluation = NouvelleEvaluation(StatutEvaluation.Soumise);

        var resultat = await PousserAsync(
            Changement("evaluation", evaluation.Id, "Modification", new() { [nameof(Evaluation.Coefficient)] = 5m }), DroitsEnseignant);

        Assert.Equal("Rejete", resultat.Statut);
    }

    /// <summary>RAPPORT.md §164 : la direction rouvre ou annule une évaluation verrouillée → le serveur écrit LUI-MÊME la trace, au nom du
    /// compte qui pousse (le journal poussé par le poste est déclaratif, un poste modifié pourrait l'omettre).</summary>
    [Theory]
    [InlineData(nameof(Evaluation.Statut), (int)StatutEvaluation.Brouillon, ActionsAudit.Reouverture)]
    [InlineData(nameof(Evaluation.Annulee), true, ActionsAudit.Annulation)]
    public async Task Un_geste_de_la_direction_sur_une_evaluation_verrouillee_est_trace_par_le_serveur(string champ, object valeur, string action)
    {
        var evaluation = NouvelleEvaluation(StatutEvaluation.Validee);
        var champs = new Dictionary<string, object?> { [champ] = valeur };
        if (champ == nameof(Evaluation.Annulee)) champs[nameof(Evaluation.MotifAnnulation)] = "Sujet diffusé";

        var resultat = await PousserAsync(Changement("evaluation", evaluation.Id, "Modification", champs), DroitsDirection);

        Assert.NotEqual("Rejete", resultat.Statut);
        _journal.Verify(j => j.Ajouter(It.Is<GenieSoft.Domain.Entities.JournalAudit>(e => e.Action == action && e.EntiteId == evaluation.Id && e.Module == ModulesAudit.Notes)), Times.Once);
    }

    [Fact]
    public async Task Une_modification_d_une_evaluation_en_brouillon_n_ajoute_pas_de_trace_serveur()
    {
        var evaluation = NouvelleEvaluation(StatutEvaluation.Brouillon);
        await PousserAsync(Changement("evaluation", evaluation.Id, "Modification", new() { [nameof(Evaluation.Coefficient)] = 2m }), DroitsDirection);
        _journal.Verify(j => j.Ajouter(It.Is<GenieSoft.Domain.Entities.JournalAudit>(e => e.TypeEntite == nameof(Evaluation))), Times.Never);
    }

    [Fact]
    public async Task Un_enseignant_ne_remet_pas_en_brouillon_une_evaluation_validee()
    {
        var evaluation = NouvelleEvaluation(StatutEvaluation.Validee);

        var resultat = await PousserAsync(
            Changement("evaluation", evaluation.Id, "Modification", new() { [nameof(Evaluation.Statut)] = (int)StatutEvaluation.Brouillon }),
            DroitsEnseignant);

        // Refus après la fusion : c'est AbandonnerChangements (EfUnitOfWork) qui rend la ligne intacte en base, pas l'objet en mémoire.
        Assert.Equal("Rejete", resultat.Statut);
    }

    [Fact]
    public async Task Un_enseignant_soumet_son_brouillon()
    {
        var evaluation = NouvelleEvaluation();

        var resultat = await PousserAsync(
            Changement("evaluation", evaluation.Id, "Modification", new() { [nameof(Evaluation.Statut)] = (int)StatutEvaluation.Soumise }),
            DroitsEnseignant);

        Assert.Equal("Fusionne", resultat.Statut);
        Assert.Equal(StatutEvaluation.Soumise, evaluation.Statut);
    }

    [Fact]
    public async Task Sans_le_droit_de_soumettre_un_brouillon_n_est_pas_soumis()
    {
        var evaluation = NouvelleEvaluation();

        var resultat = await PousserAsync(
            Changement("evaluation", evaluation.Id, "Modification", new() { [nameof(Evaluation.Statut)] = (int)StatutEvaluation.Soumise }),
            ["evaluation.modifier"]);

        Assert.Equal("Rejete", resultat.Statut);
    }

    [Fact]
    public async Task La_direction_valide_une_evaluation_soumise()
    {
        var evaluation = NouvelleEvaluation(StatutEvaluation.Soumise);

        var resultat = await PousserAsync(
            Changement("evaluation", evaluation.Id, "Modification", new() { [nameof(Evaluation.Statut)] = (int)StatutEvaluation.Validee }),
            DroitsDirection);

        Assert.Equal("Fusionne", resultat.Statut);
        Assert.Equal(StatutEvaluation.Validee, evaluation.Statut);
    }

    // --- Notes d'une évaluation verrouillée ou annulée ---

    [Theory]
    [InlineData(false, "Rejete")]
    [InlineData(true, "Fusionne")]
    public async Task Une_note_d_une_evaluation_validee_ne_change_que_par_la_direction(bool direction, string statutAttendu)
    {
        var evaluation = NouvelleEvaluation(StatutEvaluation.Validee);
        var note = new Note(_etablissementId, evaluation.Id, Guid.NewGuid(), 8m);
        _registre.Setup(r => r.ObtenirParIdAsync("note", note.Id, It.IsAny<CancellationToken>())).ReturnsAsync(note);

        var resultat = await PousserAsync(
            Changement("note", note.Id, "Modification", new() { [nameof(Note.Valeur)] = 18m }), direction ? DroitsDirection : DroitsEnseignant);

        Assert.Equal(statutAttendu, resultat.Statut);
        Assert.Equal(direction ? 18m : 8m, note.Valeur);
    }

    [Fact]
    public async Task Une_note_ne_s_ajoute_pas_a_une_evaluation_annulee()
    {
        var evaluation = NouvelleEvaluation();
        evaluation.Annuler("Sujet divulgué avant l'épreuve", Guid.NewGuid(), DateTime.UtcNow);
        var id = Guid.NewGuid();

        var resultat = await PousserAsync(Changement("note", id, "Creation", new()
        {
            [nameof(Note.EvaluationId)] = evaluation.Id, [nameof(Note.EleveId)] = Guid.NewGuid(), [nameof(Note.Valeur)] = 20m,
        }), DroitsEnseignant);

        Assert.Equal("Rejete", resultat.Statut);
    }

    [Fact]
    public async Task Une_note_ne_se_deplace_pas_vers_une_evaluation_validee()
    {
        var ouverte = NouvelleEvaluation();
        var validee = NouvelleEvaluation(StatutEvaluation.Validee);
        var note = new Note(_etablissementId, ouverte.Id, Guid.NewGuid(), 12m);
        _registre.Setup(r => r.ObtenirParIdAsync("note", note.Id, It.IsAny<CancellationToken>())).ReturnsAsync(note);

        var resultat = await PousserAsync(
            Changement("note", note.Id, "Modification", new() { [nameof(Note.EvaluationId)] = validee.Id }), DroitsEnseignant);

        Assert.Equal("Rejete", resultat.Statut);
    }

    // --- Périmètre d'un enseignant : appréciations, historique des présences, journal des notes ---

    /// <summary>Un compte Enseignant lié à sa fiche, qui enseigne une matière dans une classe.</summary>
    private sealed class Perimetre
    {
        public Guid UtilisateurId { get; } = Guid.NewGuid();
        public Guid Classe { get; } = Guid.NewGuid();
        public Guid Matiere { get; } = Guid.NewGuid();
        public List<Inscription> ListeInscriptions { get; } = [];
        public IUtilisateurRoleRepository UtilisateurRoles { get; }
        public IRoleRepository Roles { get; }
        public IEnseignantRepository Enseignants { get; }
        public IAffectationEnseignantRepository Affectations { get; }
        public IInscriptionRepository Inscriptions { get; }

        public Perimetre(Guid etablissementId)
        {
            var role = new Role(PerimetreEnseignant.CodeRole, "Enseignant", true, null);
            var fiche = new Enseignant(etablissementId, "Awa", "Diallo", Guid.NewGuid());

            var utilisateurRoles = new Mock<IUtilisateurRoleRepository>();
            utilisateurRoles.Setup(r => r.ObtenirParUtilisateurAsync(UtilisateurId, It.IsAny<CancellationToken>()))
                .ReturnsAsync([new UtilisateurRole(etablissementId, UtilisateurId, role.Id, true, null)]);
            var roles = new Mock<IRoleRepository>();
            roles.Setup(r => r.ObtenirParIdAsync(role.Id, It.IsAny<CancellationToken>())).ReturnsAsync(role);
            var enseignants = new Mock<IEnseignantRepository>();
            enseignants.Setup(r => r.ObtenirParUtilisateurAsync(UtilisateurId, etablissementId, It.IsAny<CancellationToken>())).ReturnsAsync(fiche);
            var affectations = new Mock<IAffectationEnseignantRepository>();
            affectations.Setup(r => r.ObtenirToutesAsync(etablissementId, It.IsAny<CancellationToken>()))
                .ReturnsAsync([new AffectationEnseignant(etablissementId, fiche.Id, Classe, Matiere, Guid.NewGuid())]);
            var inscriptions = new Mock<IInscriptionRepository>();
            inscriptions.Setup(r => r.ObtenirToutesAsync(etablissementId, It.IsAny<CancellationToken>())).ReturnsAsync(() => ListeInscriptions);

            UtilisateurRoles = utilisateurRoles.Object;
            Roles = roles.Object;
            Enseignants = enseignants.Object;
            Affectations = affectations.Object;
            Inscriptions = inscriptions.Object;
        }
    }

    [Theory]
    [InlineData(true, true, "Applique")]
    [InlineData(false, true, "Rejete")]
    [InlineData(true, false, "Rejete")]
    public async Task Une_appreciation_n_est_ecrite_que_dans_ses_cours(bool saClasse, bool saMatiere, string statutAttendu)
    {
        var perimetre = new Perimetre(_etablissementId);
        var periode = new PeriodeNotation(_etablissementId, Guid.NewGuid(), "Trimestre 1", DateTime.UtcNow.AddDays(-30), DateTime.UtcNow.AddDays(30));
        _registre.Setup(r => r.ObtenirParIdAsync("periodenotation", periode.Id, It.IsAny<CancellationToken>())).ReturnsAsync(periode);
        var eleveId = Guid.NewGuid();
        perimetre.ListeInscriptions.Add(
            new Inscription(_etablissementId, eleveId, periode.AnneeScolaireId, saClasse ? perimetre.Classe : Guid.NewGuid(), TypeInscription.Nouvelle));

        var resultat = await PousserAsync(Changement("appreciationmatiere", Guid.NewGuid(), "Creation", new()
        {
            [nameof(AppreciationMatiere.EleveId)] = eleveId, [nameof(AppreciationMatiere.MatiereId)] = saMatiere ? perimetre.Matiere : Guid.NewGuid(),
            [nameof(AppreciationMatiere.PeriodeId)] = periode.Id, [nameof(AppreciationMatiere.Texte)] = "Peut mieux faire",
        }), ["note.creer"], perimetre);

        Assert.Equal(statutAttendu, resultat.Statut);
        if (statutAttendu == "Rejete") Assert.Equal(PerimetreEnseignant.MessageHorsCours, resultat.Motif);
    }

    [Fact]
    public async Task Une_appreciation_existante_ne_se_reecrit_pas_hors_de_ses_cours()
    {
        var perimetre = new Perimetre(_etablissementId);
        var periode = new PeriodeNotation(_etablissementId, Guid.NewGuid(), "Trimestre 1", DateTime.UtcNow.AddDays(-30), DateTime.UtcNow.AddDays(30));
        _registre.Setup(r => r.ObtenirParIdAsync("periodenotation", periode.Id, It.IsAny<CancellationToken>())).ReturnsAsync(periode);
        var appreciation = new AppreciationMatiere(_etablissementId, Guid.NewGuid(), Guid.NewGuid(), periode.Id, "Très bon trimestre", null);
        _registre.Setup(r => r.ObtenirParIdAsync("appreciationmatiere", appreciation.Id, It.IsAny<CancellationToken>())).ReturnsAsync(appreciation);

        var resultat = await PousserAsync(
            Changement("appreciationmatiere", appreciation.Id, "Modification", new() { [nameof(AppreciationMatiere.Texte)] = "Insuffisant" }),
            ["note.creer"], perimetre);

        Assert.Equal("Rejete", resultat.Statut);
        Assert.Equal("Très bon trimestre", appreciation.Texte);
    }

    [Theory]
    [InlineData(true, "Applique")]
    [InlineData(false, "Rejete")]
    public async Task L_historique_d_une_presence_reste_dans_ses_classes(bool saClasse, string statutAttendu)
    {
        var perimetre = new Perimetre(_etablissementId);
        var presence = new Presence(_etablissementId, Guid.NewGuid(), saClasse ? perimetre.Classe : Guid.NewGuid(), DateTime.UtcNow.Date, StatutPresence.Absent);
        _registre.Setup(r => r.ObtenirParIdAsync("presence", presence.Id, It.IsAny<CancellationToken>())).ReturnsAsync(presence);

        var resultat = await PousserAsync(Changement("historiquepresence", Guid.NewGuid(), "Creation", new()
        {
            [nameof(HistoriquePresence.PresenceId)] = presence.Id, [nameof(HistoriquePresence.TypeAction)] = (int)TypeActionHistoriquePresence.Modification,
            [nameof(HistoriquePresence.DateAction)] = DateTime.UtcNow,
        }), ["presence.modifier"], perimetre);

        Assert.Equal(statutAttendu, resultat.Statut);
    }

    [Theory]
    [InlineData(true, "Applique")]
    [InlineData(false, "Rejete")]
    public async Task Le_journal_d_une_note_reste_dans_ses_cours(bool sonCours, string statutAttendu)
    {
        var perimetre = new Perimetre(_etablissementId);
        var evaluation = NouvelleEvaluation(classeId: perimetre.Classe, matiereId: sonCours ? perimetre.Matiere : Guid.NewGuid());
        var note = new Note(_etablissementId, evaluation.Id, Guid.NewGuid(), 10m);
        _registre.Setup(r => r.ObtenirParIdAsync("note", note.Id, It.IsAny<CancellationToken>())).ReturnsAsync(note);

        var resultat = await PousserAsync(Changement("journalauditnotes", Guid.NewGuid(), "Creation", new()
        {
            [nameof(JournalAuditNotes.NoteId)] = note.Id, [nameof(JournalAuditNotes.Action)] = "Modification",
            [nameof(JournalAuditNotes.EffectuePar)] = perimetre.UtilisateurId, [nameof(JournalAuditNotes.DateCreation)] = DateTime.UtcNow,
        }), ["note.modifier"], perimetre);

        Assert.Equal(statutAttendu, resultat.Statut);
    }
}
