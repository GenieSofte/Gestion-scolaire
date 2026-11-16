using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using GenieSoft.Client.ViewModels.Documents;

namespace GenieSoft.Client.Services;

/// <summary>Les pages A4 d'une classe pour une période, une par élève, dans l'ordre de la liste « Bulletins de la classe »
/// (nom puis prénom). <paramref name="ElevesNonRecalcules"/> : élèves qui ont un bulletin mais ne figurent plus dans le
/// calcul de la classe (désinscrits) ; leur page ne peut pas être refaite.</summary>
public sealed record PagesBulletinsClasse(
    string Classe, string Periode, IReadOnlyList<DocumentBulletin> Pages, IReadOnlyList<string> ElevesNonRecalcules,
    IReadOnlyList<string>? ElevesBloquesImpaye = null);

/// <summary>Prépare les pages A4 des bulletins d'une classe entière, pour l'export PDF ou Word (RAPPORT.md §117).</summary>
public interface IServiceDocumentsBulletin
{
    /// <exception cref="ApercuBulletinImpossibleException">Aucun bulletin généré pour la classe et la période, ou calcul
    /// impossible (coefficient manquant…) ; le message est rédigé pour l'utilisateur.</exception>
    Task<PagesBulletinsClasse> ConstruireClasseAsync(Guid classeId, Guid periodeId, CancellationToken ct);
}

/// <summary>
/// Les pages de toute une classe (RAPPORT.md §117) : un seul calcul du moteur pour la classe (<see cref="IServiceApercuBulletin"/>),
/// puis la page de chaque élève mise en forme par <see cref="ConstructeurDocumentBulletin"/>, exactement comme l'écran
/// « Bulletin » la montre. Tout est lu sur le poste : l'export marche hors ligne.
/// </summary>
public sealed class ServiceDocumentsBulletin : IServiceDocumentsBulletin
{
    private readonly IBulletinRepository _bulletins;
    private readonly IEleveRepository _eleves;
    private readonly IClasseRepository _classes;
    private readonly IPeriodeNotationRepository _periodes;
    private readonly IAnneeScolaireRepository _annees;
    private readonly IEtablissementRepository _etablissement;
    private readonly IAffectationEnseignantRepository _affectations;
    private readonly IEnseignantRepository _enseignants;
    private readonly IServiceApercuBulletin _apercu;
    private readonly IServiceImpayesBulletin? _impayes;

    public ServiceDocumentsBulletin(
        IBulletinRepository bulletins, IEleveRepository eleves, IClasseRepository classes, IPeriodeNotationRepository periodes,
        IAnneeScolaireRepository annees, IEtablissementRepository etablissement, IAffectationEnseignantRepository affectations,
        IEnseignantRepository enseignants, IServiceApercuBulletin apercu, IServiceImpayesBulletin? impayes = null)
    {
        _impayes = impayes;
        _bulletins = bulletins;
        _eleves = eleves;
        _classes = classes;
        _periodes = periodes;
        _annees = annees;
        _etablissement = etablissement;
        _affectations = affectations;
        _enseignants = enseignants;
        _apercu = apercu;
    }

    public async Task<PagesBulletinsClasse> ConstruireClasseAsync(Guid classeId, Guid periodeId, CancellationToken ct)
    {
        var tacheBulletins = _bulletins.ObtenirBulletinsAsync(classeId, periodeId, null, ct);
        var tacheEleves = _eleves.ObtenirElevesAsync(ct);
        var tacheClasses = _classes.ObtenirClassesAsync(ct);
        var tachePeriodes = _periodes.ObtenirPeriodesNotationAsync(ct);
        var tacheAnnees = _annees.ObtenirAnneesScolairesAsync(ct);
        var tacheEtablissement = _etablissement.ObtenirEtablissementAsync(ct);
        var tacheAffectations = _affectations.ObtenirAffectationsEnseignantsAsync(ct);
        var tacheEnseignants = _enseignants.ObtenirEnseignantsAsync(ct);
        await Task.WhenAll(tacheBulletins, tacheEleves, tacheClasses, tachePeriodes, tacheAnnees, tacheEtablissement,
            tacheAffectations, tacheEnseignants);

        var elevesParId = tacheEleves.Result.ToDictionary(e => e.Id);
        var bulletins = DernieresVersions(
            tacheBulletins.Result.Where(b => b.ClasseId == classeId && b.PeriodeId == periodeId), elevesParId);
        if (bulletins.Count == 0)
        {
            throw new ApercuBulletinImpossibleException(
                "Aucun bulletin n'a encore été généré pour cette classe sur cette période : générez-les d'abord "
                + "(Notes & bulletins, onglet « Bulletins »), puis relancez l'export.");
        }

        var apercu = await _apercu.CalculerAsync(classeId, periodeId, ct);
        if (!apercu.Resultat.EstCalculable)
        {
            throw new ApercuBulletinImpossibleException(MessageCoefficientsManquants(
                apercu.Resultat.MatieresSansCoefficient, "Les bulletins de cette classe ne peuvent pas être calculés", "puis relancez l'export"));
        }

        var classe = tacheClasses.Result.FirstOrDefault(c => c.Id == classeId);
        var periode = tachePeriodes.Result.FirstOrDefault(p => p.Id == periodeId);
        var annee = periode is null ? null : tacheAnnees.Result.FirstOrDefault(a => a.Id == periode.AnneeScolaireId);
        // Seuls les impayés de l'année du bulletin bloquent (RAPPORT.md §153).
        var bloquesParEleve = _impayes is null ? new Dictionary<Guid, decimal>() : await _impayes.ElevesBloquesAsync(periode?.AnneeScolaireId, ct);
        var professeur = TrouverProfesseurPrincipal(classeId, tacheAffectations.Result, tacheEnseignants.Result);
        var aujourdhui = DateTime.Today;

        var visuels = await ViewModels.Documents.VisuelsDocuments.ChargerAsync(tacheEtablissement.Result.SignatureNumeriqueCarte, ct);
        var pages = new List<DocumentBulletin>();
        var nonRecalcules = new List<string>();
        var bloques = new List<string>();
        foreach (var bulletin in bulletins)
        {
            var eleve = elevesParId[bulletin.EleveId];
            if (bloquesParEleve.TryGetValue(bulletin.EleveId, out var du))
            {
                // Blocage du bulletin en cas d'impayé (RAPPORT.md §137) : la page n'est pas remise, l'élève est nommé dans le message.
                bloques.Add($"{eleve.Prenom} {eleve.Nom} ({ServiceImpayesBulletin.Montant(du)})");
                continue;
            }

            if (apercu.Resultat.Eleve(bulletin.EleveId) is null)
            {
                nonRecalcules.Add($"{eleve.Prenom} {eleve.Nom}");
                continue;
            }

            pages.Add(ConstructeurDocumentBulletin.Construire(new EntreeDocumentBulletin(
                apercu, bulletin.EleveId, eleve, classe, periode, annee, tacheEtablissement.Result, professeur, bulletin.Version,
                bulletin.Synthese?.CommentaireDirection, bulletin.Synthese?.Decision, aujourdhui, visuels)));
        }

        if (pages.Count == 0 && bloques.Count > 0)
        {
            throw new ApercuBulletinImpossibleException(
                $"Aucun bulletin ne peut être exporté ni imprimé : tous les élèves concernés ont des échéances échues à régler ({string.Join(", ", bloques)}). "
                + "Enregistrez les paiements dans Finances, ou désactivez ce blocage dans Paramètres › Académique › Règles.");
        }

        if (pages.Count == 0)
        {
            throw new ApercuBulletinImpossibleException(
                "Aucun élève de ces bulletins n'est encore inscrit dans la classe : leurs bulletins ne peuvent pas être recalculés.");
        }

        return new PagesBulletinsClasse(classe?.Nom ?? "classe", periode?.Nom ?? string.Empty, pages, nonRecalcules, bloques);
    }

    /// <summary>La dernière version du bulletin de chaque élève (une régénération ajoute une version, elle ne remplace pas
    /// l'ancienne), triée par nom puis prénom : l'ordre de la liste « Bulletins de la classe », de « précédent / suivant »
    /// et des pages d'un export.</summary>
    public static IReadOnlyList<BulletinApiDto> DernieresVersions(
        IEnumerable<BulletinApiDto> bulletins, IReadOnlyDictionary<Guid, EleveApiDto> elevesParId) =>
        bulletins
            .GroupBy(b => b.EleveId)
            .Select(g => g.OrderByDescending(b => b.Version).First())
            .Where(b => elevesParId.ContainsKey(b.EleveId))
            .OrderBy(b => elevesParId[b.EleveId].Nom, StringComparer.CurrentCultureIgnoreCase)
            .ThenBy(b => elevesParId[b.EleveId].Prenom, StringComparer.CurrentCultureIgnoreCase)
            .ToList();

    /// <summary>« … : le coefficient de « Français » n'est pas défini pour le niveau de cette classe. Renseignez-le dans
    /// Paramètres › Matières (coefficients), puis … » ; au pluriel quand plusieurs matières manquent.</summary>
    public static string MessageCoefficientsManquants(IReadOnlyList<string> matieres, string constat, string suite)
    {
        var noms = string.Join(", ", matieres.Select(m => $"« {m} »"));
        return matieres.Count == 1
            ? $"{constat} : le coefficient de {noms} n'est pas défini pour le niveau de cette classe. "
              + $"Renseignez-le dans Paramètres › Matières (coefficients), {suite}."
            : $"{constat} : les coefficients de {noms} ne sont pas définis pour le niveau de cette classe. "
              + $"Renseignez-les dans Paramètres › Matières (coefficients), {suite}.";
    }

    /// <summary>L'enseignant marqué « professeur principal » sur une affectation de la classe ; null s'il n'y en a pas.</summary>
    public static EnseignantApiDto? TrouverProfesseurPrincipal(
        Guid classeId, IReadOnlyList<AffectationEnseignantApiDto> affectations, IReadOnlyList<EnseignantApiDto> enseignants)
    {
        var affectation = affectations.FirstOrDefault(a => a.ClasseId == classeId && a.ProfesseurPrincipal);
        return affectation is null ? null : enseignants.FirstOrDefault(e => e.Id == affectation.EnseignantId);
    }
}
