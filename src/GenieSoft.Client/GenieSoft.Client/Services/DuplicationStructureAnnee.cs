using System;
using System.Collections.Generic;
using System.Linq;
using GenieSoft.Domain.Enums;
using GenieSoft.Domain.Regles;
using System.Threading;
using System.Threading.Tasks;

namespace GenieSoft.Client.Services;

/// <summary>Bilan d'une duplication de structure d'une année scolaire vers la suivante.</summary>
/// <param name="ClassesCopiees">Classes créées dans l'année cible.</param>
/// <param name="ClassesDejaPresentes">Classes ignorées parce qu'une classe du même nom existe déjà dans l'année cible.</param>
/// <param name="AffectationsCopiees">Couples matière / enseignant recréés sur les classes copiées.</param>
/// <param name="AffectationsNonReprises">Affectations laissées de côté : matière archivée ou enseignant inactif.</param>
/// <param name="Echecs">Une phrase par classe ou affectation qui n'a pas pu être créée, sans détail technique.</param>
/// <param name="ClassesCreees">Travail 24e : les classes créées, pour « Annuler cette duplication ».</param>
public sealed record ResultatDuplicationAnnee(
    int ClassesCopiees, int ClassesDejaPresentes, int AffectationsCopiees, int AffectationsNonReprises, IReadOnlyList<string> Echecs,
    IReadOnlyList<Guid>? ClassesCreees = null);

/// <summary>
/// Choisit les deux années de « Dupliquer {année} » (Point 7.4 de l'audit,
/// PLAN/RECOMMANDATIONS.md) : la <b>source</b> est l'année en cours, la <b>cible</b> la
/// première année qui commence après elle. Le libellé du bouton vient de la source : il ne
/// peut plus rester figé sur « 2025-2026 ».
/// </summary>
public static class AnneesDeDuplication
{
    /// <summary>RAPPORT §219 : mêmes statuts calculés que partout (ReglesStatutAnnee). Source = l'année en cours,
    /// cible = l'année en préparation. Pendant les vacances, l'année en cours n'a pas encore commencé :
    /// on reconduit alors l'année qui vient de finir vers elle.</summary>
    public static (AnneeScolaireApiDto? Source, AnneeScolaireApiDto? Cible) Determiner(
        IReadOnlyList<AnneeScolaireApiDto> annees, DateTime aujourdHui)
    {
        var datees = annees.Select(a => new AnneeDatee(a.Id, a.DateDebut, a.DateFin, a.Rouverte)).ToList();
        StatutAnneeScolaire Statut(AnneeScolaireApiDto a) => ReglesStatutAnnee.Calculer(a.Id, datees, aujourdHui);
        var triees = annees.OrderBy(a => a.DateDebut).ToList();
        var courante = triees.FirstOrDefault(a => !a.Rouverte && Statut(a) == StatutAnneeScolaire.EnCours);
        if (courante is null) return (null, null);

        var preparation = triees.FirstOrDefault(a => Statut(a) == StatutAnneeScolaire.EnPreparation);
        if (preparation is not null) return (courante, preparation);

        var precedente = triees.LastOrDefault(a => a.DateDebut < courante.DateDebut);
        return courante.DateDebut.Date > aujourdHui.Date && precedente is not null ? (precedente, courante) : (courante, null);
    }
}

/// <summary>
/// Copie la structure d'une année scolaire vers la suivante (Point 7.4) : les classes
/// <b>actives</b> (mêmes niveau, cycle, type d'enseignement, filière, capacité, salle) avec leurs
/// matières et leurs enseignants, y compris le titulaire. Les élèves ne sont jamais copiés : les
/// inscriptions de l'année suivante restent à faire.
///
/// Passe par les mêmes dépôts que « Nouvelle classe » et « Modifier » : droits, audit et
/// synchronisation sont donc ceux de la création d'une classe, sans chemin parallèle. Une
/// classe qui existe déjà dans l'année cible (même nom, sans tenir compte de la casse ni des
/// espaces, archivée ou non) est ignorée plutôt que doublée : relancer la duplication ne crée
/// donc jamais de doublon. Une erreur sur une classe ou une affectation est consignée et
/// n'empêche pas les suivantes.
/// </summary>
public sealed class DuplicationStructureAnnee(IClasseRepository classes, IAffectationEnseignantRepository affectations)
{
    /// <summary>Travail 24e : l'aperçu, avant d'écrire quoi que ce soit, avec les mêmes règles que <see cref="DupliquerAsync"/>.</summary>
    public static ResultatDuplicationAnnee Apercu(
        AnneeScolaireApiDto source, AnneeScolaireApiDto cible, IReadOnlyList<ClasseApiDto> toutesLesClasses,
        IReadOnlyList<AffectationEnseignantApiDto> toutesLesAffectations, IReadOnlyList<EnseignantApiDto> enseignants, IReadOnlyList<MatiereApiDto> matieres)
    {
        var noms = toutesLesClasses.Where(c => c.AnneeScolaireId == cible.Id).Select(c => Normaliser(c.Nom)).ToHashSet();
        var enseignantsActifs = enseignants.Where(e => e.Actif).Select(e => e.Id).ToHashSet();
        var matieresUtilisables = matieres.Where(m => !m.EstSupprime).Select(m => m.Id).ToHashSet();
        int copiees = 0, deja = 0, aff = 0, nonReprises = 0;
        foreach (var classe in toutesLesClasses.Where(c => c.AnneeScolaireId == source.Id && !c.EstSupprime))
        {
            if (!noms.Add(Normaliser(classe.Nom))) { deja++; continue; }
            copiees++;
            foreach (var a in toutesLesAffectations.Where(a => a.ClasseId == classe.Id))
                if (enseignantsActifs.Contains(a.EnseignantId) && matieresUtilisables.Contains(a.MatiereId)) aff++; else nonReprises++;
        }
        return new ResultatDuplicationAnnee(copiees, deja, aff, nonReprises, []);
    }

    public async Task<ResultatDuplicationAnnee> DupliquerAsync(
        AnneeScolaireApiDto source,
        AnneeScolaireApiDto cible,
        IReadOnlyList<ClasseApiDto> toutesLesClasses,
        IReadOnlyList<AffectationEnseignantApiDto> toutesLesAffectations,
        IReadOnlyList<EnseignantApiDto> enseignants,
        IReadOnlyList<MatiereApiDto> matieres,
        CancellationToken ct)
    {
        var nomsDejaPresents = toutesLesClasses
            .Where(c => c.AnneeScolaireId == cible.Id)
            .Select(c => Normaliser(c.Nom))
            .ToHashSet();
        var enseignantsActifs = enseignants.Where(e => e.Actif).Select(e => e.Id).ToHashSet();
        var nomsMatieres = matieres.ToDictionary(m => m.Id, m => m.Nom);
        var matieresUtilisables = matieres.Where(m => !m.EstSupprime).Select(m => m.Id).ToHashSet();

        var copiees = 0;
        var dejaPresentes = 0;
        var affectationsCopiees = 0;
        var affectationsNonReprises = 0;
        var echecs = new List<string>();
        var creees = new List<Guid>();

        var aDupliquer = toutesLesClasses
            .Where(c => c.AnneeScolaireId == source.Id && !c.EstSupprime)
            .OrderBy(c => c.Nom, StringComparer.OrdinalIgnoreCase);

        foreach (var classe in aDupliquer)
        {
            ct.ThrowIfCancellationRequested();

            if (!nomsDejaPresents.Add(Normaliser(classe.Nom)))
            {
                dejaPresentes++;
                continue;
            }

            Guid nouvelleClasseId;
            try
            {
                nouvelleClasseId = await classes.CreerClasseAsync(
                    new CreerClasseApiRequest(
                        classe.Nom, classe.NiveauClasseId, cible.Id, classe.Cycle, classe.TypeEnseignement,
                        classe.FiliereId, classe.Capacite, classe.Salle),
                    ct);
            }
            catch (Exception ex) when (ErreursOperation.EstAttendue(ex, ct))
            {
                echecs.Add($"{classe.Nom} : {ErreursOperation.MessagePourUtilisateur(ex)}");
                continue;
            }

            copiees++;
            creees.Add(nouvelleClasseId);

            foreach (var affectation in toutesLesAffectations.Where(a => a.ClasseId == classe.Id))
            {
                if (!enseignantsActifs.Contains(affectation.EnseignantId) || !matieresUtilisables.Contains(affectation.MatiereId))
                {
                    affectationsNonReprises++;
                    continue;
                }

                try
                {
                    await affectations.CreerAffectationEnseignantAsync(
                        new CreerAffectationEnseignantApiRequest(
                            affectation.EnseignantId, nouvelleClasseId, affectation.MatiereId, cible.Id,
                            affectation.Coefficient, affectation.HeuresParSemaine, affectation.ProfesseurPrincipal),
                        ct);
                    affectationsCopiees++;
                }
                catch (Exception ex) when (ErreursOperation.EstAttendue(ex, ct))
                {
                    var matiere = nomsMatieres.GetValueOrDefault(affectation.MatiereId, "matière");
                    echecs.Add($"{classe.Nom} ({matiere}) : {ErreursOperation.MessagePourUtilisateur(ex)}");
                }
            }
        }

        return new ResultatDuplicationAnnee(copiees, dejaPresentes, affectationsCopiees, affectationsNonReprises, echecs, creees);
    }

    // Même clé que la règle d'unicité (RAPPORT.md §237) : « 3e A » et « 3ème A » sont la même classe, donc « déjà présente ».
    private static string Normaliser(string nom) => ReglesNomClasse.Cle(nom);
}
