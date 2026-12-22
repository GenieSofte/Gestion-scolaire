using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using GenieSoft.Client.Services;
using GenieSoft.Client.ViewModels.Notes;
using GenieSoft.Domain.Exceptions;

namespace GenieSoft.Client.Tests;

/// <summary>Banc de test de l'écran « Notes &amp; bulletins » (RAPPORT.md §110) : un petit monde (deux années, trois élèves, deux évaluations dont une verrouillée) servi par des faux dépôts AVEC ÉTAT,
/// des pannes injectables, une horloge fixe (vendredi 16 octobre 2026, 10 h 42) et un état de synchronisation maîtrisé. Les tests lisent le ViewModel comme l'écran le lit.</summary>
internal sealed class BancNotes
{
    public static readonly string[] Tous =
    [
        CodesPermission.NoteCreer, CodesPermission.EvaluationCreer, CodesPermission.EvaluationSoumettre, CodesPermission.EvaluationValider,
        CodesPermission.BulletinGenerer, CodesPermission.SynthesePeriodeGenerer,
    ];

    /// <summary>Le rôle Enseignant livré : saisit, crée et SOUMET, mais ne valide pas et ne génère pas les bulletins.</summary>
    public static readonly string[] Enseignant = [CodesPermission.NoteCreer, CodesPermission.EvaluationCreer, CodesPermission.EvaluationSoumettre];

    public static readonly string[] Lecture = [];

    public Guid IdAnnee { get; } = Guid.NewGuid();
    public Guid IdAnneePassee { get; } = Guid.NewGuid();
    public Guid IdAnneePreparee { get; } = Guid.NewGuid();

    /// <summary>Travail 24c : l'année suivante est préparée (copie de la 6ème A, sous le même nom).</summary>
    public bool AvecAnneePreparee { get; set; }

    /// <summary>Entre deux trimestres : aucune période n'est en cours.</summary>
    public bool SansPeriodeEnCours { get; set; }

    public Guid IdClasse { get; } = Guid.NewGuid();
    public Guid IdClassePassee { get; } = Guid.NewGuid();
    public Guid IdMatiere { get; } = Guid.NewGuid();
    public Guid IdMatiereFrancais { get; } = Guid.NewGuid();
    public Guid IdPeriode { get; } = Guid.NewGuid();
    public Guid IdPeriodeSuivante { get; } = Guid.NewGuid();
    public Guid IdPeriodePassee { get; } = Guid.NewGuid();
    public Guid IdEnseignant { get; } = Guid.NewGuid();
    public Guid IdType { get; } = Guid.NewGuid();
    public Guid Aminata { get; } = Guid.NewGuid();
    public Guid Boubacar { get; } = Guid.NewGuid();
    public Guid Zeinabou { get; } = Guid.NewGuid();
    public Guid IdDevoir { get; } = Guid.NewGuid();
    public Guid IdInterro { get; } = Guid.NewGuid();

    public DateTime Maintenant { get; set; } = new(2026, 10, 16, 10, 42, 0);
    public bool? DerniereSynchroReussie { get; set; }

    public CauseEchecSynchro? CauseEchec { get; set; }

    public FauxReferentielsNotes Referentiels { get; }
    public FausseEvaluationsNotes Evaluations { get; }
    public FausseNotesNotes Notes { get; }
    public FauxHistoriqueNotes Historique { get; } = new();
    public FauxChangementsNotes Changements { get; } = new();
    public FauxBulletinsNotes Bulletins { get; }
    public FausseSynthesesNotes Syntheses { get; } = new();
    public FauxChoixNotes Choix { get; private set; } = null!;

    /// <summary>Pages des bulletins d'une classe pour l'export (RAPPORT.md §117) ; null : l'export n'est pas disponible.</summary>
    public IServiceDocumentsBulletin? Documents { get; set; }

    public NotesViewModel Vm { get; private set; } = null!;

    private BancNotes()
    {
        Referentiels = new FauxReferentielsNotes(this);
        Evaluations = new FausseEvaluationsNotes(this);
        Notes = new FausseNotesNotes();
        Bulletins = new FauxBulletinsNotes(this);
        Choix = new FauxChoixNotes(this);

        Evaluations.Liste.AddRange(
        [
            new EvaluationApiDto(IdDevoir, IdPeriode, IdClasse, IdMatiere, IdEnseignant, IdType, "Devoir 1", new DateTime(2026, 9, 20), 20m, 1m, StatutEvaluationApi.Validee),
            new EvaluationApiDto(IdInterro, IdPeriode, IdClasse, IdMatiere, IdEnseignant, IdType, "Interrogation", new DateTime(2026, 10, 10), 10m, 1m, StatutEvaluationApi.Brouillon),
        ]);

        Notes.Liste.AddRange(
        [
            new NoteApiDto(Guid.NewGuid(), IdDevoir, Aminata, 10m, false),
            new NoteApiDto(Guid.NewGuid(), IdDevoir, Boubacar, 16m, false),
            new NoteApiDto(Guid.NewGuid(), IdInterro, Aminata, 7m, false),
        ]);
    }

    /// <summary>Ouvre une session (droits donnés), construit l'écran, attend les référentiels puis, par défaut, choisit la classe : la matière (une seule) et la période en cours sont présélectionnées.</summary>
    public static async Task<BancNotes> CreerAsync(string[]? permissions = null, bool choisirClasse = true, Action<BancNotes>? preparer = null)
    {
        SessionUtilisateur.Fermer();
        ContexteSaisieNotes.Reinitialiser();
        SessionUtilisateur.Ouvrir("jeton-test", Guid.NewGuid(), "Test", permissions ?? Tous);

        var banc = new BancNotes();
        preparer?.Invoke(banc);
        await banc.ConstruireAsync();
        if (choisirClasse)
        {
            banc.Vm.ClasseSelectionnee = banc.Vm.ClassesDisponibles.First(c => c.Id == banc.IdClasse);
            await banc.Vm.ChargementContexte;
        }

        return banc;
    }

    /// <summary>Reconstruit l'écran (comme une nouvelle navigation) : le dernier contexte mémorisé est rappelé.</summary>
    public async Task ConstruireAsync()
    {
        Vm = new NotesViewModel(
            Referentiels, Referentiels, Referentiels, Referentiels, Referentiels, Referentiels, Evaluations, Notes, Referentiels, Referentiels, Bulletins, Syntheses,
            Historique, Changements, new FauxAnneesNotes(this), () => Maintenant, () => DerniereSynchroReussie, Documents, Choix, causeDernierEchec: () => CauseEchec);
        await Vm.Initialisation;
        await Vm.ChargementContexte;
    }

    public NoteSaisieLigne Ligne(Guid eleveId) => Vm.Lignes.Single(l => l.EleveId == eleveId);

    public NoteApiDto? NoteEnregistree(Guid evaluationId, Guid eleveId) => Notes.Liste.FirstOrDefault(n => n.EvaluationId == evaluationId && n.EleveId == eleveId);

    /// <summary>Le statut d'une évaluation tel que le « serveur » le connaît.</summary>
    public StatutEvaluationApi Statut(Guid evaluationId) => Evaluations.Liste.Single(e => e.Id == evaluationId).Statut;

    public void ChangerStatut(Guid evaluationId, StatutEvaluationApi statut)
    {
        var i = Evaluations.Liste.FindIndex(e => e.Id == evaluationId);
        Evaluations.Liste[i] = Evaluations.Liste[i] with { Statut = statut };
    }
}

/// <summary>Un seul faux pour tous les référentiels de lecture (classes, matières, périodes, affectations, inscriptions, élèves, types, enseignants).</summary>
internal sealed class FauxReferentielsNotes :
    IClasseRepository, IMatiereRepository, IPeriodeNotationRepository, IAffectationEnseignantRepository, IInscriptionRepository, IEleveRepository, ITypeEvaluationRepository, IEnseignantRepository
{
    private readonly BancNotes _banc;
    private bool _sansAffectation;

    public FauxReferentielsNotes(BancNotes banc) => _banc = banc;

    /// <summary>Quand elle est posée, toute lecture échoue avec cette exception (message technique volontairement laid).</summary>
    public Exception? Panne { get; set; }

    public void RetirerLesAffectations() => _sansAffectation = true;

    private T Lire<T>(T valeur) => Panne is null ? valeur : throw Panne;

    public Task<IReadOnlyList<ClasseApiDto>> ObtenirClassesAsync(CancellationToken ct) => Task.FromResult(Lire<IReadOnlyList<ClasseApiDto>>(
    [
        new ClasseApiDto(_banc.IdClasse, "6ème A", Guid.NewGuid(), null, _banc.IdAnnee, 40, CycleApi.College, TypeEnseignementApi.General, null),
        new ClasseApiDto(_banc.IdClassePassee, "5ème B", Guid.NewGuid(), null, _banc.IdAnneePassee, 40, CycleApi.College, TypeEnseignementApi.General, null),
        .. _banc.AvecAnneePreparee
            ? new[] { new ClasseApiDto(Guid.NewGuid(), "6ème A", Guid.NewGuid(), null, _banc.IdAnneePreparee, 40, CycleApi.College, TypeEnseignementApi.General, null) }
            : Array.Empty<ClasseApiDto>(),
    ]));

    public Task<IReadOnlyList<MatiereApiDto>> ObtenirMatieresAsync(CancellationToken ct) => Task.FromResult(Lire<IReadOnlyList<MatiereApiDto>>(
    [
        new MatiereApiDto(_banc.IdMatiere, "Mathématiques", "MATH"),
        new MatiereApiDto(_banc.IdMatiereFrancais, "Français", "FR"),
    ]));

    public Task<IReadOnlyList<PeriodeNotationApiDto>> ObtenirPeriodesNotationAsync(CancellationToken ct) => Task.FromResult(Lire<IReadOnlyList<PeriodeNotationApiDto>>(
    [
        new PeriodeNotationApiDto(_banc.IdPeriodePassee, _banc.IdAnneePassee, "Trimestre 3", new DateTime(2026, 3, 1), new DateTime(2026, 6, 30), true, false),
        new PeriodeNotationApiDto(_banc.IdPeriode, _banc.IdAnnee, "Trimestre 1", new DateTime(2026, 9, 1), new DateTime(2026, 12, 15), false, !_banc.SansPeriodeEnCours),
        new PeriodeNotationApiDto(_banc.IdPeriodeSuivante, _banc.IdAnnee, "Trimestre 2", new DateTime(2027, 1, 5), new DateTime(2027, 3, 31), false, false),
    ]));

    // Seule Mathématiques est affectée à la classe : Français doit être exclue des matières proposées.
    public Task<IReadOnlyList<AffectationEnseignantApiDto>> ObtenirAffectationsEnseignantsAsync(CancellationToken ct) => Task.FromResult(Lire<IReadOnlyList<AffectationEnseignantApiDto>>(
        _sansAffectation
            ? []
            :
            [
                new AffectationEnseignantApiDto(Guid.NewGuid(), _banc.IdEnseignant, _banc.IdClasse, _banc.IdMatiere, _banc.IdAnnee, null, null, ProfesseurPrincipal: true),
                new AffectationEnseignantApiDto(Guid.NewGuid(), _banc.IdEnseignant, _banc.IdClassePassee, _banc.IdMatiere, _banc.IdAnneePassee, null, null, ProfesseurPrincipal: false),
            ]));

    public Task<IReadOnlyList<InscriptionApiDto>> ObtenirInscriptionsAsync(CancellationToken ct) => Task.FromResult(Lire<IReadOnlyList<InscriptionApiDto>>(
    [
        new InscriptionApiDto(Guid.NewGuid(), _banc.Aminata, _banc.IdAnnee, _banc.IdClasse, TypeInscriptionApi.Nouvelle, StatutInscriptionApi.Definitive),
        new InscriptionApiDto(Guid.NewGuid(), _banc.Boubacar, _banc.IdAnnee, _banc.IdClasse, TypeInscriptionApi.Nouvelle, StatutInscriptionApi.Definitive),
        new InscriptionApiDto(Guid.NewGuid(), _banc.Zeinabou, _banc.IdAnnee, _banc.IdClasse, TypeInscriptionApi.Nouvelle, StatutInscriptionApi.Definitive),
    ]));

    public Task<IReadOnlyList<EleveApiDto>> ObtenirElevesAsync(CancellationToken ct) => Task.FromResult(Lire<IReadOnlyList<EleveApiDto>>(
    [
        new EleveApiDto(_banc.Aminata, "NE-0001", "Aminata", "Souleymane", Guid.NewGuid(), true),
        new EleveApiDto(_banc.Boubacar, "NE-0002", "Boubacar", "Issa", Guid.NewGuid(), true),
        new EleveApiDto(_banc.Zeinabou, "NE-0003", "Zeinabou", "Moussa", Guid.NewGuid(), true),
    ]));

    public Task<IReadOnlyList<TypeEvaluationApiDto>> ObtenirTypesEvaluationAsync(CancellationToken ct) =>
        Task.FromResult(Lire<IReadOnlyList<TypeEvaluationApiDto>>([new TypeEvaluationApiDto(_banc.IdType, "DEVOIR", "Devoir", true)]));

    public Task<IReadOnlyList<EnseignantApiDto>> ObtenirEnseignantsAsync(CancellationToken ct) =>
        Task.FromResult(Lire<IReadOnlyList<EnseignantApiDto>>([new EnseignantApiDto(_banc.IdEnseignant, "Halima", "Issoufou", Guid.NewGuid(), true, null, null, null, null, null)]));

    public Task<Guid> CreerClasseAsync(CreerClasseApiRequest requete, CancellationToken ct) => throw new NotSupportedException();
    public Task ModifierClasseAsync(Guid classeId, ModifierClasseApiRequest requete, CancellationToken ct) => throw new NotSupportedException();
    public Task ArchiverClasseAsync(Guid classeId, CancellationToken ct) => throw new NotSupportedException("Non utilisé par ce test.");
    public Task ReactiverClasseAsync(Guid classeId, CancellationToken ct) => throw new NotSupportedException("Non utilisé par ce test.");
    public Task<Guid> CreerMatiereAsync(CreerMatiereApiRequest requete, CancellationToken ct) => throw new NotSupportedException();
    public Task ModifierMatiereAsync(Guid matiereId, ModifierMatiereApiRequest requete, CancellationToken ct) => throw new NotSupportedException();
    public Task ArchiverMatiereAsync(Guid matiereId, CancellationToken ct) => throw new NotSupportedException();
    public Task ReactiverMatiereAsync(Guid matiereId, CancellationToken ct) => throw new NotSupportedException();
    public Task<Guid> CreerPeriodeNotationAsync(CreerPeriodeNotationApiRequest requete, CancellationToken ct) => throw new NotSupportedException();
    public Task ModifierPeriodeNotationAsync(Guid periodeNotationId, ModifierPeriodeNotationApiRequest requete, CancellationToken ct) => throw new NotSupportedException();
    public Task ArchiverPeriodeNotationAsync(Guid periodeNotationId, CancellationToken ct) => throw new NotSupportedException();
    public Task<Guid> CreerAffectationEnseignantAsync(CreerAffectationEnseignantApiRequest requete, CancellationToken ct) => throw new NotSupportedException();
    public Task ArchiverAffectationEnseignantAsync(Guid affectationEnseignantId, CancellationToken ct) => Task.CompletedTask;
    public Task<Guid> CreerInscriptionAsync(CreerInscriptionApiRequest requete, CancellationToken ct) => throw new NotSupportedException();
    public Task<Guid> CreerEleveAsync(CreerEleveApiRequest requete, CancellationToken ct) => throw new NotSupportedException();
    public Task ChangerStatutAsync(Guid eleveId, Guid nouveauStatutId, CancellationToken ct) => throw new NotSupportedException();
    public Task ModifierEleveAsync(Guid eleveId, ModifierEleveApiRequest requete, CancellationToken ct) => throw new NotSupportedException();
    public Task<Guid> CreerTypeEvaluationAsync(CreerTypeEvaluationApiRequest requete, CancellationToken ct) => throw new NotSupportedException();
    public Task ModifierTypeEvaluationAsync(Guid typeEvaluationId, ModifierTypeEvaluationApiRequest requete, CancellationToken ct) => throw new NotSupportedException();
    public Task ArchiverTypeEvaluationAsync(Guid typeEvaluationId, CancellationToken ct) => throw new NotSupportedException();
    public Task<Guid> CreerEnseignantAsync(CreerEnseignantApiRequest requete, CancellationToken ct) => throw new NotSupportedException();
    public Task ModifierEnseignantAsync(Guid enseignantId, ModifierEnseignantApiRequest requete, CancellationToken ct) => throw new NotSupportedException();
    public Task ChangerStatutActifEnseignantAsync(Guid enseignantId, bool actif, CancellationToken ct) => throw new NotSupportedException();
}

/// <summary>Évaluations avec état : créer, soumettre et valider changent la liste, comme le service local. Valider refuse une évaluation non soumise, soumettre et valider sont idempotents.</summary>
internal sealed class FausseEvaluationsNotes : IEvaluationRepository
{
    private readonly BancNotes _banc;

    public FausseEvaluationsNotes(BancNotes banc) => _banc = banc;

    public List<EvaluationApiDto> Liste { get; } = [];
    public List<CreerEvaluationApiRequest> Creations { get; } = [];
    public List<string> Appels { get; } = [];

    /// <summary>Une panne posée ici est levée UNE fois par l'appel concerné.</summary>
    public Exception? PanneCreer { get; set; }
    public Exception? PanneSoumettre { get; set; }
    public Exception? PanneValider { get; set; }
    public Exception? PanneLecture { get; set; }

    public Task<IReadOnlyList<EvaluationApiDto>> ObtenirEvaluationsAsync(CancellationToken ct) =>
        PanneLecture is null ? Task.FromResult<IReadOnlyList<EvaluationApiDto>>(Liste.ToList()) : throw PanneLecture;

    public Task<Guid> CreerEvaluationAsync(CreerEvaluationApiRequest requete, CancellationToken ct)
    {
        if (PanneCreer is { } panne)
        {
            PanneCreer = null;
            throw panne;
        }

        Creations.Add(requete);
        var id = Guid.NewGuid();
        Liste.Add(new EvaluationApiDto(id, requete.PeriodeId, requete.ClasseId, requete.MatiereId, requete.EnseignantId, requete.TypeEvaluationId, requete.Nom, requete.DateEvaluation,
            requete.NoteMaximale, requete.Coefficient, StatutEvaluationApi.Brouillon));
        return Task.FromResult(id);
    }

    public List<(Guid Id, ModifierEvaluationApiRequest Requete)> Modifications { get; } = [];

    /// <summary>« Modifier l'évaluation » (RAPPORT.md §114, S8) : enregistre l'appel et met à jour l'évaluation comme le ferait le serveur.</summary>
    public Task ModifierEvaluationAsync(Guid evaluationId, ModifierEvaluationApiRequest requete, CancellationToken ct)
    {
        Modifications.Add((evaluationId, requete));
        var i = Liste.FindIndex(e => e.Id == evaluationId);
        Liste[i] = Liste[i] with { Nom = requete.Nom, DateEvaluation = requete.DateEvaluation, NoteMaximale = requete.NoteMaximale, Coefficient = requete.Coefficient };
        return Task.CompletedTask;
    }

    public Task SoumettreEvaluationAsync(Guid evaluationId, CancellationToken ct)
    {
        Appels.Add("soumettre");
        if (PanneSoumettre is { } panne)
        {
            PanneSoumettre = null;
            throw panne;
        }

        if (_banc.Statut(evaluationId) == StatutEvaluationApi.Brouillon)
        {
            _banc.ChangerStatut(evaluationId, StatutEvaluationApi.Soumise);
        }

        return Task.CompletedTask;
    }

    public Task ValiderEvaluationAsync(Guid evaluationId, CancellationToken ct)
    {
        Appels.Add("valider");
        if (PanneValider is { } panne)
        {
            PanneValider = null;
            throw panne;
        }

        var statut = _banc.Statut(evaluationId);
        if (statut == StatutEvaluationApi.Brouillon)
        {
            throw new DomainException("Seule une évaluation soumise peut être validée.");
        }

        _banc.ChangerStatut(evaluationId, StatutEvaluationApi.Validee);
        return Task.CompletedTask;
    }
}

/// <summary>Notes avec état : le lot crée ou modifie, comme le service local, et enregistre chaque appel pour qu'un test vérifie CE QUI a été envoyé.</summary>
internal sealed class FausseNotesNotes : INoteRepository
{
    public List<NoteApiDto> Liste { get; } = [];
    public List<IReadOnlyList<NoteLotItemApiRequest>> Lots { get; } = [];

    /// <summary>Une panne posée ici est levée par chaque enregistrement tant qu'elle n'est pas retirée.</summary>
    public Exception? PanneEnregistrement { get; set; }
    public Exception? PanneLecture { get; set; }

    /// <summary>Si posée, la PROCHAINE lecture attend cette tâche (simule un chargement lent, pour tester les résultats périmés).</summary>
    public TaskCompletionSource? Barriere { get; set; }

    public async Task<IReadOnlyList<NoteApiDto>> ObtenirNotesAsync(CancellationToken ct)
    {
        if (PanneLecture is not null)
        {
            throw PanneLecture;
        }

        var instantane = Liste.ToList();
        if (Barriere is { } barriere)
        {
            Barriere = null;
            await barriere.Task;
        }

        return instantane;
    }

    public Task EnregistrerNotesLotAsync(IReadOnlyList<NoteLotItemApiRequest> notes, CancellationToken ct)
    {
        if (PanneEnregistrement is not null)
        {
            throw PanneEnregistrement;
        }

        Lots.Add(notes.ToList());
        foreach (var item in notes)
        {
            var i = Liste.FindIndex(n => n.EvaluationId == item.EvaluationId && n.EleveId == item.EleveId);
            if (i >= 0)
            {
                Liste[i] = Liste[i] with { Valeur = item.Valeur, Absent = item.Absent };
            }
            else if (item.Valeur is not null || item.Absent)
            {
                Liste.Add(new NoteApiDto(Guid.NewGuid(), item.EvaluationId, item.EleveId, item.Valeur, item.Absent));
            }
        }

        return Task.CompletedTask;
    }

    public Task<Guid> CreerNoteAsync(CreerNoteApiRequest requete, CancellationToken ct) => throw new NotSupportedException();
    public Task ModifierNoteAsync(Guid id, ModifierNoteApiRequest requete, CancellationToken ct) => throw new NotSupportedException();
}

internal sealed class FauxHistoriqueNotes : IHistoriqueNotesRepository
{
    public List<EntreeHistoriqueNote> Entrees { get; } = [];
    public Exception? Panne { get; set; }
    public List<(Guid EvaluationId, Guid? EleveId, int Limite)> Appels { get; } = [];

    public Task<IReadOnlyList<EntreeHistoriqueNote>> ObtenirHistoriqueAsync(Guid evaluationId, Guid? eleveId, int limite, CancellationToken ct)
    {
        Appels.Add((evaluationId, eleveId, limite));
        if (Panne is not null)
        {
            throw Panne;
        }

        return Task.FromResult<IReadOnlyList<EntreeHistoriqueNote>>(Entrees.Where(e => eleveId is null || e.EleveId == eleveId).Take(limite).ToList());
    }
}

internal sealed class FauxChangementsNotes : IChangementsSortantsRepository
{
    public int EnAttente { get; set; }

    public Task<IReadOnlyList<ElementQuarantaineDto>> ObtenirEnQuarantaineAsync(CancellationToken ct) => Task.FromResult<IReadOnlyList<ElementQuarantaineDto>>([]);

    public Task<int> ObtenirNombreEnAttenteAutresComptesAsync(Guid utilisateurConnecte, CancellationToken ct) => Task.FromResult(0);

    public Task<int> RenvoyerAsync(IReadOnlyCollection<Guid> ids, CancellationToken ct) => Task.FromResult(0);

    public Task<int> ObtenirNombreEnAttenteAsync(CancellationToken ct) => Task.FromResult(EnAttente);
}

internal sealed class FauxBulletinsNotes : IBulletinRepository
{
    private readonly BancNotes _banc;

    public FauxBulletinsNotes(BancNotes banc) => _banc = banc;

    public List<BulletinApiDto> Liste { get; } = [];
    public List<(Guid ClasseId, Guid PeriodeId)> Generations { get; } = [];
    public Exception? PanneGeneration { get; set; }
    public Exception? PanneLecture { get; set; }

    public Task<IReadOnlyList<BulletinApiDto>> ObtenirBulletinsAsync(Guid? classeId, Guid? periodeId, Guid? eleveId, CancellationToken ct) =>
        PanneLecture is null
            ? Task.FromResult<IReadOnlyList<BulletinApiDto>>(Liste.Where(b => (classeId is null || b.ClasseId == classeId) && (periodeId is null || b.PeriodeId == periodeId)).ToList())
            : throw PanneLecture;

    public Task GenererBulletinsAsync(Guid classeId, Guid periodeId, CancellationToken ct)
    {
        if (PanneGeneration is not null)
        {
            throw PanneGeneration;
        }

        Generations.Add((classeId, periodeId));

        // Comme le serveur : une NOUVELLE version de bulletin par élève de la classe.
        foreach (var eleve in new[] { _banc.Aminata, _banc.Boubacar, _banc.Zeinabou })
        {
            Liste.Add(new BulletinApiDto(Guid.NewGuid(), Guid.NewGuid(), periodeId, eleve, classeId, 1, StatutBulletinApi.Genere, [], null));
        }

        return Task.CompletedTask;
    }

    public Task PublierBulletinAsync(Guid bulletinId, string? commentaireDirection, string? decision, CancellationToken ct) => throw new NotSupportedException();
}

internal sealed class FausseSynthesesNotes : ISynthesePeriodeRepository
{
    public List<(Guid ClasseId, Guid PeriodeId)> Appels { get; } = [];

    public Task GenererSynthesesAsync(Guid classeId, Guid periodeId, CancellationToken ct)
    {
        Appels.Add((classeId, periodeId));
        return Task.CompletedTask;
    }
}

/// <summary>Les libellés des années : une classe d'une année qui n'est pas l'année en cours est suffixée de son année dans le sélecteur.</summary>
internal sealed class FauxAnneesNotes : IAnneeScolaireRepository
{
    private readonly BancNotes _banc;

    public FauxAnneesNotes(BancNotes banc) => _banc = banc;

    public Task<IReadOnlyList<AnneeScolaireApiDto>> ObtenirAnneesScolairesAsync(CancellationToken ct) => Task.FromResult<IReadOnlyList<AnneeScolaireApiDto>>(
    [
        new AnneeScolaireApiDto(_banc.IdAnnee, "2026-2027", new DateTime(2026, 9, 1), new DateTime(2027, 7, 15)),
        new AnneeScolaireApiDto(_banc.IdAnneePassee, "2025-2026", new DateTime(2025, 9, 1), new DateTime(2026, 7, 15)),
        .. _banc.AvecAnneePreparee
            ? new[] { new AnneeScolaireApiDto(_banc.IdAnneePreparee, "2027-2028", new DateTime(2027, 9, 1), new DateTime(2028, 7, 15), "EnPreparation") }
            : Array.Empty<AnneeScolaireApiDto>(),
    ]);

    public Task<Guid> CreerAnneeScolaireAsync(CreerAnneeScolaireApiRequest requete, CancellationToken ct) => throw new NotSupportedException();
    public Task ModifierAnneeScolaireAsync(Guid anneeScolaireId, ModifierAnneeScolaireApiRequest requete, CancellationToken ct) => throw new NotSupportedException();
    public Task ArchiverAnneeScolaireAsync(Guid anneeScolaireId, CancellationToken ct) => throw new NotSupportedException();
}

/// <summary>Faux des choix sur les notes (RAPPORT.md §120) : neutraliser une note ou annuler une évaluation modifie les listes du banc, comme le ferait
/// la base locale, et consigne chaque appel. Une panne posée ici est levée par chaque appel.</summary>
internal sealed class FauxChoixNotes(BancNotes banc) : IChoixNotesRepository
{
    public List<(Guid NoteId, string Motif)> Neutralisations { get; } = [];
    public List<Guid> NotesRetablies { get; } = [];
    public List<(Guid EvaluationId, string Motif)> Annulations { get; } = [];
    public List<Guid> EvaluationsRetablies { get; } = [];
    /// <summary>Mot de passe reçu par chaque geste (null = non demandé), dans l'ordre.</summary>
    public List<string?> MotsDePasse { get; } = [];
    public Exception? Panne { get; set; }

    public Task NeutraliserNoteAsync(Guid noteId, string motif, CancellationToken ct, string? motDePasse = null)
    {
        MotsDePasse.Add(motDePasse);
        if (Panne is not null) return Task.FromException(Panne);
        Neutralisations.Add((noteId, motif));
        var i = banc.Notes.Liste.FindIndex(n => n.Id == noteId);
        banc.Notes.Liste[i] = banc.Notes.Liste[i] with { Neutralisee = true, MotifNeutralisation = motif };
        return Task.CompletedTask;
    }

    public Task RetablirNoteAsync(Guid noteId, CancellationToken ct, string? motDePasse = null)
    {
        MotsDePasse.Add(motDePasse);
        if (Panne is not null) return Task.FromException(Panne);
        NotesRetablies.Add(noteId);
        var i = banc.Notes.Liste.FindIndex(n => n.Id == noteId);
        banc.Notes.Liste[i] = banc.Notes.Liste[i] with { Neutralisee = false, MotifNeutralisation = null };
        return Task.CompletedTask;
    }

    public Task AnnulerEvaluationAsync(Guid evaluationId, string motif, CancellationToken ct, string? motDePasse = null)
    {
        MotsDePasse.Add(motDePasse);
        if (Panne is not null) return Task.FromException(Panne);
        Annulations.Add((evaluationId, motif));
        var i = banc.Evaluations.Liste.FindIndex(e => e.Id == evaluationId);
        banc.Evaluations.Liste[i] = banc.Evaluations.Liste[i] with { Annulee = true, MotifAnnulation = motif };
        return Task.CompletedTask;
    }

    public Task RetablirEvaluationAsync(Guid evaluationId, CancellationToken ct, string? motDePasse = null)
    {
        MotsDePasse.Add(motDePasse);
        if (Panne is not null) return Task.FromException(Panne);
        EvaluationsRetablies.Add(evaluationId);
        var i = banc.Evaluations.Liste.FindIndex(e => e.Id == evaluationId);
        banc.Evaluations.Liste[i] = banc.Evaluations.Liste[i] with { Annulee = false, MotifAnnulation = null };
        return Task.CompletedTask;
    }
}
