using System;
using System.Collections.Generic;
using System.Linq;
using GenieSoft.Client.Services;

namespace GenieSoft.Client.ViewModels.Documents;

/// <summary>Retrouve la classe et l'année scolaire d'un élève pour un document officiel (certificat de scolarité : RAPPORT.md §124). Fonction pure.</summary>
public static class InscriptionDocument
{
    /// <summary>L'inscription la plus récente de l'élève : celle de l'année scolaire qui commence le plus tard (à défaut d'année connue, la dernière
    /// créée). Sa classe et son année ; (null, null) quand l'élève n'a aucune inscription — le document ne peut pas dire qu'il est inscrit.</summary>
    public static (ClasseApiDto? Classe, AnneeScolaireApiDto? Annee) Recente(
        Guid eleveId,
        IEnumerable<InscriptionApiDto> inscriptions,
        IEnumerable<ClasseApiDto> classes,
        IEnumerable<AnneeScolaireApiDto> annees)
    {
        var anneesParId = annees.GroupBy(a => a.Id).ToDictionary(g => g.Key, g => g.First());
        var inscription = InscriptionRecente(eleveId, inscriptions, anneesParId.Values);
        if (inscription is null) return (null, null);

        return (classes.FirstOrDefault(c => c.Id == inscription.ClasseId), anneesParId.GetValueOrDefault(inscription.AnneeScolaireId));
    }

    /// <summary>L'inscription elle-même, dans le même ordre que <see cref="Recente"/> : la carte scolaire (RAPPORT.md §127.6-D) la désigne par
    /// son identifiant. Null quand l'élève n'a aucune inscription.</summary>
    public static InscriptionApiDto? InscriptionRecente(
        Guid eleveId, IEnumerable<InscriptionApiDto> inscriptions, IEnumerable<AnneeScolaireApiDto> annees)
    {
        var debuts = annees.GroupBy(a => a.Id).ToDictionary(g => g.Key, g => g.First().DateDebut);
        return inscriptions
            .Where(i => i.EleveId == eleveId)
            .OrderByDescending(i => debuts.TryGetValue(i.AnneeScolaireId, out var debut) ? debut : DateTime.MinValue)
            .ThenByDescending(i => i.DateCreation ?? DateTime.MinValue)
            .FirstOrDefault();
    }
}
