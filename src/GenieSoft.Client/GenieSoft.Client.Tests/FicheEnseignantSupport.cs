using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using GenieSoft.Client.Services;
using GenieSoft.Client.ViewModels.Enseignants;

namespace GenieSoft.Client.Tests;

/// <summary>Doublures partagées par les tests de la Fiche Enseignant et de son tableau de bord (RAPPORT.md §108). Chaque lecture de <see cref="FauxServiceFicheEnseignant"/> peut être remplacée
/// ou mise en échec, ce qui permet de prouver qu'une section en panne n'entraîne aucune autre et qu'aucun détail technique n'atteint l'utilisateur.</summary>
internal sealed class FauxServiceFicheEnseignant : IServiceFicheEnseignant
{
    public IdentiteEnseignant? Identite { get; set; }
    public List<MatiereEnseignee> Matieres { get; set; } = [];
    public List<AnneeFiche> Annees { get; set; } = [];
    public List<AffectationFiche> Affectations { get; set; } = [];
    public List<CreneauFiche> Creneaux { get; set; } = [];
    public SignauxEnseignant Signaux { get; set; } = new(0, 0, 0, []);
    public ContexteEtablissementEnseignant Etablissement { get; set; } = new("Complexe Scolaire Le Sahel", 5);

    /// <summary>Noms des lectures à mettre en échec (« Classes », « Signaux »…).</summary>
    public HashSet<string> Pannes { get; } = [];

    /// <summary>Nombre d'appels par lecture.</summary>
    public Dictionary<string, int> Appels { get; } = [];

    public Guid? DerniereAnneeAffectations { get; private set; }
    public Guid? DerniereAnneeCreneaux { get; private set; }
    public IReadOnlyCollection<Guid>? DernieresAnneesSignaux { get; private set; }

    private T Lire<T>(string nom, T valeur)
    {
        Appels[nom] = Appels.GetValueOrDefault(nom) + 1;
        if (Pannes.Contains(nom))
        {
            throw new InvalidOperationException($"Panne simulée : {nom} (détail technique qui ne doit JAMAIS atteindre l'utilisateur)");
        }

        return valeur;
    }

    public Task<IdentiteEnseignant?> ObtenirIdentiteAsync(Guid enseignantId, CancellationToken ct) => Task.FromResult(Lire("Identite", Identite));
    public Task<IReadOnlyList<MatiereEnseignee>> ObtenirMatieresEnseigneesAsync(Guid enseignantId, CancellationToken ct) => Task.FromResult<IReadOnlyList<MatiereEnseignee>>(Lire("Matieres", Matieres));
    public Task<IReadOnlyList<AnneeFiche>> ObtenirAnneesAsync(CancellationToken ct) => Task.FromResult<IReadOnlyList<AnneeFiche>>(Lire("Annees", Annees));

    public Task<IReadOnlyList<AffectationFiche>> ObtenirAffectationsAsync(Guid enseignantId, Guid? anneeId, CancellationToken ct)
    {
        DerniereAnneeAffectations = anneeId;
        return Task.FromResult<IReadOnlyList<AffectationFiche>>(Lire("Affectations", Affectations.Where(a => anneeId is null || a.AnneeId == anneeId).ToList()));
    }

    public Task<IReadOnlyList<CreneauFiche>> ObtenirCreneauxAsync(Guid enseignantId, Guid? anneeId, CancellationToken ct)
    {
        DerniereAnneeCreneaux = anneeId;
        return Task.FromResult<IReadOnlyList<CreneauFiche>>(Lire("Creneaux", Creneaux));
    }

    public Task<SignauxEnseignant> ObtenirSignauxAsync(Guid enseignantId, IReadOnlyCollection<Guid> anneeIds, DateTime aujourdHui, CancellationToken ct)
    {
        DernieresAnneesSignaux = anneeIds;
        return Task.FromResult(Lire("Signaux", Signaux));
    }

    public Task<ContexteEtablissementEnseignant> ObtenirEtablissementAsync(CancellationToken ct) => Task.FromResult(Lire("Etablissement", Etablissement));
}

internal sealed class FauxEnseignantRepositoryFiche : IEnseignantRepository
{
    public List<(Guid EnseignantId, bool Actif)> ChangementsStatut { get; } = [];
    public List<(Guid EnseignantId, ModifierEnseignantApiRequest Requete)> Modifications { get; } = [];
    public Exception? EchecChangementStatut { get; set; }
    public Exception? EchecModification { get; set; }

    /// <summary>Appelé après chaque changement de statut réussi (permet au fake de service de refléter le nouvel état).</summary>
    public Action<Guid, bool>? ApresChangementStatut { get; set; }

    /// <summary>Appelé après chaque modification réussie (permet au fake de service de refléter le nouvel état).</summary>
    public Action<Guid, ModifierEnseignantApiRequest>? ApresModification { get; set; }

    public Task<IReadOnlyList<EnseignantApiDto>> ObtenirEnseignantsAsync(CancellationToken ct) => Task.FromResult<IReadOnlyList<EnseignantApiDto>>([]);
    public Task<Guid> CreerEnseignantAsync(CreerEnseignantApiRequest requete, CancellationToken ct) => throw new NotSupportedException();

    public Task ModifierEnseignantAsync(Guid enseignantId, ModifierEnseignantApiRequest requete, CancellationToken ct)
    {
        if (EchecModification is not null) throw EchecModification;
        Modifications.Add((enseignantId, requete));
        ApresModification?.Invoke(enseignantId, requete);
        return Task.CompletedTask;
    }

    public Task ChangerStatutActifEnseignantAsync(Guid enseignantId, bool actif, CancellationToken ct)
    {
        if (EchecChangementStatut is not null) throw EchecChangementStatut;
        ChangementsStatut.Add((enseignantId, actif));
        ApresChangementStatut?.Invoke(enseignantId, actif);
        return Task.CompletedTask;
    }
}

internal sealed class FauxStatutEnseignantRepositoryFiche(params StatutEnseignantApiDto[] statuts) : IStatutEnseignantRepository
{
    public bool EnPanne { get; set; }

    public Task<IReadOnlyList<StatutEnseignantApiDto>> ObtenirStatutsEnseignantsAsync(CancellationToken ct) =>
        EnPanne ? throw new InvalidOperationException("Panne simulée") : Task.FromResult<IReadOnlyList<StatutEnseignantApiDto>>(statuts);

    public Task<Guid> CreerStatutEnseignantAsync(CreerStatutEnseignantApiRequest requete, CancellationToken ct) => throw new NotSupportedException();
}

internal sealed class FausseMatiereRepositoryFiche(params MatiereApiDto[] matieres) : IMatiereRepository
{
    public bool EnPanne { get; set; }

    public Task<IReadOnlyList<MatiereApiDto>> ObtenirMatieresAsync(CancellationToken ct) =>
        EnPanne ? throw new InvalidOperationException("Panne simulée") : Task.FromResult<IReadOnlyList<MatiereApiDto>>(matieres);

    public Task<Guid> CreerMatiereAsync(CreerMatiereApiRequest requete, CancellationToken ct) => throw new NotSupportedException();
    public Task ModifierMatiereAsync(Guid matiereId, ModifierMatiereApiRequest requete, CancellationToken ct) => throw new NotSupportedException();
    public Task ArchiverMatiereAsync(Guid matiereId, CancellationToken ct) => throw new NotSupportedException();
    public Task ReactiverMatiereAsync(Guid matiereId, CancellationToken ct) => throw new NotSupportedException();
}

internal sealed class FausseClasseRepositoryFiche(params ClasseApiDto[] classes) : IClasseRepository
{
    public bool EnPanne { get; set; }

    public Task<IReadOnlyList<ClasseApiDto>> ObtenirClassesAsync(CancellationToken ct) =>
        EnPanne ? throw new InvalidOperationException("Panne simulée") : Task.FromResult<IReadOnlyList<ClasseApiDto>>(classes);

    public Task<Guid> CreerClasseAsync(CreerClasseApiRequest requete, CancellationToken ct) => throw new NotSupportedException();
    public Task ModifierClasseAsync(Guid classeId, ModifierClasseApiRequest requete, CancellationToken ct) => throw new NotSupportedException();
    public Task ArchiverClasseAsync(Guid classeId, CancellationToken ct) => throw new NotSupportedException("Non utilisé par ce test.");
    public Task ReactiverClasseAsync(Guid classeId, CancellationToken ct) => throw new NotSupportedException("Non utilisé par ce test.");
}

internal sealed class FauxDocumentEnseignantRepositoryFiche : IDocumentEnseignantRepository
{
    public List<DocumentEnseignantApiDto> Documents { get; } = [];
    public Exception? EchecLecture { get; set; }
    public Exception? EchecDepot { get; set; }
    public Exception? EchecTelechargement { get; set; }
    public List<(Guid EnseignantId, string Type, string NomFichier, string TypeContenu, int Taille)> Depots { get; } = [];
    public (string NomFichier, string TypeContenu, byte[] Contenu) Contenu { get; set; } = ("diplome.pdf", "application/pdf", [1, 2, 3]);

    public Task<IReadOnlyList<DocumentEnseignantApiDto>> ObtenirDocumentsAsync(Guid enseignantId, CancellationToken ct) =>
        EchecLecture is not null ? throw EchecLecture : Task.FromResult<IReadOnlyList<DocumentEnseignantApiDto>>(Documents.ToList());

    public Task<Guid> DeposerDocumentAsync(Guid enseignantId, string type, string nomFichier, string typeContenu, byte[] contenu, CancellationToken ct)
    {
        if (EchecDepot is not null) throw EchecDepot;
        Depots.Add((enseignantId, type, nomFichier, typeContenu, contenu.Length));
        var id = Guid.NewGuid();
        Documents.RemoveAll(d => d.Type == type);
        Documents.Add(new DocumentEnseignantApiDto(id, type, nomFichier, typeContenu, contenu.Length, DateTime.UtcNow));
        return Task.FromResult(id);
    }

    public Task<(string NomFichier, string TypeContenu, byte[] Contenu)> TelechargerDocumentAsync(Guid enseignantId, Guid documentId, CancellationToken ct) =>
        EchecTelechargement is not null ? throw EchecTelechargement : Task.FromResult(Contenu);
}

internal static class FicheEnseignantFabrique
{
    /// <summary>Mardi 13 octobre 2026, 10 h 30 : une année scolaire 2026-2027 est en cours.</summary>
    public static readonly DateTime Maintenant = new(2026, 10, 13, 10, 30, 0);

    public static readonly AnneeFiche AnneeEnCours = new(Guid.Parse("11111111-1111-1111-1111-111111111111"), "2026-2027", new DateTime(2026, 9, 1), new DateTime(2027, 7, 15));
    public static readonly AnneeFiche AnneePrecedente = new(Guid.Parse("22222222-2222-2222-2222-222222222222"), "2025-2026", new DateTime(2025, 9, 1), new DateTime(2026, 7, 15));

    public static IdentiteEnseignant Identite(Guid? id = null, bool actif = true, string? telephone = "+227 90 11 22 33", string? email = "zeinabou@ecole.ne") =>
        new(id ?? Guid.NewGuid(), "Zeinabou", "Moussa", Guid.NewGuid(), "Permanent", actif, "ENS-0042", "Féminin", telephone,
            "Licence en mathématiques", "Mathématiques", email, [], new DateTime(2026, 9, 5, 8, 0, 0, DateTimeKind.Utc));

    public static EnseignantLigne Ligne(IdentiteEnseignant i) =>
        new(i.Id, i.Prenom, i.Nom, i.StatutEnseignantId, i.Actif, i.CodeEnseignant, i.Sexe, i.Telephone, i.Qualification, i.Specialite, i.Email, i.MatiereIds);

    public static AffectationFiche Affectation(string classe, string matiere, AnneeFiche annee, bool titulaire = false, decimal? heures = 4m, int effectif = 30, string? salle = "12", Guid? classeId = null) =>
        new(Guid.NewGuid(), classeId ?? Guid.NewGuid(), classe, salle, Guid.NewGuid(), matiere, annee.Id, annee.Libelle, annee.Debut, titulaire, heures, effectif);

    public static CreneauFiche Creneau(string classe, string matiere, int jour, string debut, string fin, string? salle = "12") =>
        new(Guid.NewGuid(), Guid.NewGuid(), classe, matiere, jour, TimeSpan.Parse(debut), TimeSpan.Parse(fin), salle);

    public static StatutEnseignantApiDto Statut(string libelle = "Permanent") => new(Guid.NewGuid(), libelle.ToUpperInvariant(), libelle, true);

    /// <summary>Construit une fiche prête : session ouverte, enseignant transmis, lecture initiale terminée.</summary>
    public static async Task<(EnseignantsFicheViewModel Vm, FauxServiceFicheEnseignant Service, FauxEnseignantRepositoryFiche Enseignants, FauxDocumentEnseignantRepositoryFiche Documents, IdentiteEnseignant Identite)> CreerAsync(
        Action<FauxServiceFicheEnseignant>? preparer = null, bool actif = true, string[]? permissions = null, StatutEnseignantApiDto[]? statuts = null, Action<FauxDocumentEnseignantRepositoryFiche>? preparerDocuments = null,
        ISalairesRepository? salaires = null)
    {
        SessionUtilisateur.Fermer();
        SessionUtilisateur.Ouvrir("jeton-test", Guid.NewGuid(), "Test", permissions ?? []);
        var identite = Identite(actif: actif);
        var service = new FauxServiceFicheEnseignant { Identite = identite, Annees = [AnneeEnCours, AnneePrecedente] };
        preparer?.Invoke(service);
        var enseignants = new FauxEnseignantRepositoryFiche();
        var documents = new FauxDocumentEnseignantRepositoryFiche();
        preparerDocuments?.Invoke(documents);
        ContexteFicheEnseignant.Prochain = Ligne(identite);
        var vm = new EnseignantsFicheViewModel(
            service, enseignants, new FauxStatutEnseignantRepositoryFiche(statuts ?? [new StatutEnseignantApiDto(identite.StatutEnseignantId, "PERMANENT", "Permanent", true)]), new FausseMatiereRepositoryFiche(), documents, () => Maintenant, salaires);
        await vm.ChargementInitial;
        return (vm, service, enseignants, documents, identite);
    }

    public static void Nettoyer()
    {
        ContexteFicheEnseignant.Prochain = null;
        ContexteTableauDeBordEnseignant.Prochain = null;
        SessionUtilisateur.Fermer();
    }

    /// <summary>Contenu minimal d'un vrai PDF (la signature « %PDF- » suffit au contrôle).</summary>
    public static byte[] Pdf(int taille = 64)
    {
        var contenu = new byte[taille];
        "%PDF-1.4"u8.CopyTo(contenu);
        return contenu;
    }

    public static byte[] Png(int taille = 64)
    {
        var contenu = new byte[taille];
        new byte[] { 0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A }.CopyTo(contenu, 0);
        return contenu;
    }
}
