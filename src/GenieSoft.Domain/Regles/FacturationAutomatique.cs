using GenieSoft.Domain.Entities;
using GenieSoft.Domain.Enums;

namespace GenieSoft.Domain.Regles;

/// <summary>Le seul moteur de facturation automatique (Finances, Travail 2a) : quels frais obligatoires un élève doit dans sa classe et
/// qu'il n'a pas encore pour l'année. Le niveau est la seule source de vérité : un tarif posé sur un niveau vaut pour toutes ses classes,
/// sauf une classe exclue. Un niveau sans tarif n'a aucune ligne, il n'est donc jamais facturé. Un frais déjà présent (même annulé ou
/// exonéré, même assigné à la main avant la réforme) est reconnu par sa clé métier et n'est jamais refacturé ; un frais neuf reçoit
/// l'identifiant tiré de sa clé, pour que deux postes hors ligne fabriquent la même ligne. Les frais facultatifs ne sont jamais appliqués
/// d'office. Le poste l'applique à l'inscription, au changement de classe et à l'ajout d'un tarif ; l'aperçu passe par la même fonction.</summary>
public static class FacturationAutomatique
{
    public static IReadOnlyList<Echeancier> FraisManquants(
        Guid etablissementId, Guid eleveId, Classe classe, Secteur secteur, Guid anneeScolaireId,
        IEnumerable<TypeFrais> types, IEnumerable<GrilleTarifaire> grilles, IEnumerable<ClasseExclueFrais> exclusions,
        IEnumerable<EcheanceFrais> echeances, IEnumerable<Echeancier> existantsEleve, Guid? typeChoisi = null)
    {
        var existants = existantsEleve.ToList();
        var exclus = exclusions.Where(x => !x.EstSupprime && x.ClasseId == classe.Id).Select(x => x.TypeFraisId).ToHashSet();
        var dates = echeances.Where(e => !e.EstSupprime && e.AnneeScolaireId == anneeScolaireId).ToList();
        var tarifs = grilles.Where(g => TarifApplicable(g, classe, secteur)).ToList();
        var resultat = new List<Echeancier>();

        // Sans type choisi : les obligatoires (inscription, rattrapage). Avec : ce seul type, facultatif compris (Travail 3c).
        foreach (var type in types.Where(t => (typeChoisi is null ? t.Obligatoire : t.Id == typeChoisi) && !t.EstSupprime && !exclus.Contains(t.Id))
                     .OrderBy(t => t.Id))
        {
            var typeAnnuel = !type.Recurrent;
            // Tri par période : deux postes choisissent la même période pour un frais payé une fois par an.
            var duType = tarifs.Where(g => g.TypeFraisId == type.Id).OrderBy(g => g.PeriodeFraisId).ToList();
            if (typeAnnuel) duType = duType.Take(1).ToList();

            foreach (var grille in duType)
            {
                if (Echeancier.MotifDoublon(existants, eleveId, type.Id, grille.PeriodeFraisId, anneeScolaireId, typeAnnuel) is not null)
                    continue;
                var dateLimite = dates.FirstOrDefault(d => d.TypeFraisId == type.Id && d.PeriodeFraisId == grille.PeriodeFraisId)?.DateLimite;
                var frais = new Echeancier(
                    etablissementId, eleveId, type.Id, grille.PeriodeFraisId, anneeScolaireId, grille.Montant, dateLimite,
                    id: Echeancier.IdentifiantLibre(existants, etablissementId, eleveId, type.Id, grille.PeriodeFraisId, anneeScolaireId, typeAnnuel));
                existants.Add(frais);
                resultat.Add(frais);
            }
        }

        return resultat;
    }

    /// <summary>Travail 23 : la classe est-elle concernée par ce frais ? Elle a un tarif (même règle que <see cref="FraisManquants"/>) et n'en est pas exclue.</summary>
    public static bool ClasseConcernee(Classe classe, Secteur secteur, Guid typeId, IEnumerable<GrilleTarifaire> grilles, IEnumerable<ClasseExclueFrais> exclusions) =>
        !exclusions.Any(x => !x.EstSupprime && x.ClasseId == classe.Id && x.TypeFraisId == typeId)
        && grilles.Any(g => g.TypeFraisId == typeId && TarifApplicable(g, classe, secteur));

    private static bool TarifApplicable(GrilleTarifaire g, Classe classe, Secteur secteur) =>
        !g.EstSupprime && g.NiveauClasseId == classe.NiveauClasseId && g.Secteur == secteur && g.TypeEnseignement == classe.TypeEnseignement
        // shortcut: un ancien tarif avec centimes n'est pas facturé (la reprise du Travail 6 le signale).
        && g.Montant == decimal.Truncate(g.Montant);

    /// <summary>Un frais obligatoire garde au moins un tarif (Travail 2, §3.1) : sinon il ne s'appliquerait à personne sans que personne
    /// ne le voie. Renvoie le motif du refus, ou null.</summary>
    public static string? MotifObligatoireSansTarif(TypeFrais type, IEnumerable<GrilleTarifaire> tarifsRestants) =>
        type.Obligatoire && !type.EstSupprime && !tarifsRestants.Any(g => !g.EstSupprime && g.TypeFraisId == type.Id && g.NiveauClasseId is not null)
            ? "Ce frais obligatoire n'a aucun tarif : ajoutez au moins un niveau."
            : null;

    /// <summary>Total d'un lot, le même pour l'aperçu et l'application.</summary>
    public static decimal Total(IEnumerable<Echeancier> frais) => frais.Sum(f => f.MontantTotal);
}
