using System;
using System.Collections.Generic;
using System.Linq;

namespace GenieSoft.Client.Services;

/// <summary>La seule règle de comptage des effectifs, partagée par Tableau de bord, Statistiques et Classes : avant elle,
/// chaque écran comptait à sa façon (élèves archivés, classes supprimées, toutes années confondues) et les chiffres divergeaient.
/// Un élève compte s'il est actif et inscrit dans une classe non supprimée ; deux inscriptions la même année n'en font qu'un.</summary>
public static class ReglesEffectif
{
    /// <summary>L'année qui contient aujourd'hui ; à défaut la dernière commencée ; à défaut la plus proche à venir.
    /// Jamais « la plus récente créée » : une année préparée à l'avance afficherait un effectif vide.</summary>
    public static AnneeScolaireApiDto? AnneeEnCours(IEnumerable<AnneeScolaireApiDto> annees, DateTime aujourdHui)
    {
        var liste = annees.ToList();
        var jour = aujourdHui.Date;
        return liste.FirstOrDefault(a => a.DateDebut.Date <= jour && jour <= a.DateFin.Date)
            ?? liste.Where(a => a.DateDebut.Date <= jour).OrderByDescending(a => a.DateDebut).FirstOrDefault()
            ?? liste.OrderBy(a => a.DateDebut).FirstOrDefault();
    }

    /// <summary>Les élèves comptés pour une année, chacun une seule fois, avec sa classe (la plus récente inscription l'emporte).</summary>
    public static IReadOnlyList<(EleveApiDto Eleve, ClasseApiDto Classe)> Inscrits(
        IEnumerable<EleveApiDto> eleves, IEnumerable<ClasseApiDto> classes, IEnumerable<InscriptionApiDto> inscriptions, Guid anneeId)
    {
        var elevesActifs = eleves.Where(e => e.Actif).ToDictionary(e => e.Id);
        var classesOuvertes = classes.Where(c => !c.EstSupprime).ToDictionary(c => c.Id);
        return inscriptions
            .Where(i => i.AnneeScolaireId == anneeId)
            .OrderByDescending(i => i.DateCreation ?? DateTime.MinValue)
            .DistinctBy(i => i.EleveId)
            .Where(i => elevesActifs.ContainsKey(i.EleveId) && classesOuvertes.ContainsKey(i.ClasseId))
            .Select(i => (elevesActifs[i.EleveId], classesOuvertes[i.ClasseId]))
            .ToList();
    }

    /// <summary>Effectif de chaque classe, toutes années (une classe n'appartient qu'à une année), même règle que <see cref="Inscrits"/>.</summary>
    public static Dictionary<Guid, int> ParClasse(
        IEnumerable<EleveApiDto> eleves, IEnumerable<ClasseApiDto> classes, IEnumerable<InscriptionApiDto> inscriptions)
    {
        var listeEleves = eleves.ToList();
        var listeClasses = classes.ToList();
        var listeInscriptions = inscriptions.ToList();
        return listeInscriptions.Select(i => i.AnneeScolaireId).Distinct()
            .SelectMany(annee => Inscrits(listeEleves, listeClasses, listeInscriptions, annee))
            .GroupBy(l => l.Classe.Id)
            .ToDictionary(g => g.Key, g => g.Count());
    }
}
