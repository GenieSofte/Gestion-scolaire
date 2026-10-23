namespace GenieSoft.Domain.Bulletins;

/// <summary>Un modèle de bulletin tel que le choix le voit : une version d'une famille (RAPPORT.md §114.6.1), avec sa définition
/// déjà lue (null si elle est absente ou illisible).</summary>
public sealed record ModeleCandidat(
    Guid Id, Guid Famille, int Version, bool Systeme, Guid? EtablissementId, bool ParDefaut, bool Archive, DefinitionModeleBulletin? Definition);

/// <summary>Le modèle retenu pour un niveau : sa version (<see cref="GabaritId"/> est ce que le bulletin enregistre), sa définition
/// et d'où il vient.</summary>
public sealed record ModeleResolu(Guid? GabaritId, int Version, DefinitionModeleBulletin Definition, OrigineModeleBulletin Origine);

public enum OrigineModeleBulletin
{
    /// <summary>Le modèle affecté au niveau de la classe.</summary>
    Niveau = 0,

    /// <summary>Le modèle par défaut de l'établissement.</summary>
    EtablissementParDefaut = 1,

    /// <summary>Le modèle par défaut fourni par GénieSchool.</summary>
    SystemeParDefaut = 2,

    /// <summary>Aucun modèle lisible sur ce poste : le modèle « Collège / lycée » intégré au programme.</summary>
    Integre = 3,
}

/// <summary>Quel modèle de bulletin s'applique à un niveau (RAPPORT.md §114.6.1) : le même choix sur le serveur et sur le poste.
/// Ordre : le modèle affecté au niveau (sa dernière version non archivée), sinon le modèle par défaut de l'établissement, sinon
/// celui de GénieSchool, sinon le modèle intégré. Un modèle sans définition lisible est sauté, jamais bloquant : on ne perd pas un
/// bulletin parce qu'un modèle est abîmé.</summary>
public static class ChoixModeleBulletin
{
    public static ModeleResolu Resoudre(Guid? familleDuNiveau, Guid? etablissementId, IEnumerable<ModeleCandidat> modeles)
    {
        var utilisables = modeles
            .Where(m => !m.Archive && m.Definition is not null)
            .Where(m => m.EtablissementId is null || m.EtablissementId == etablissementId)
            .ToList();

        if (familleDuNiveau is { } famille
            && utilisables.Where(m => m.Famille == famille).OrderByDescending(m => m.Version).FirstOrDefault() is { } duNiveau)
        {
            return Resolu(duNiveau, OrigineModeleBulletin.Niveau);
        }

        var parDefaut = utilisables
            .Where(m => m.ParDefaut)
            .OrderBy(m => m.Systeme) // celui de l'établissement avant celui de GénieSchool
            .ThenByDescending(m => m.Version)
            .FirstOrDefault();
        if (parDefaut is not null)
        {
            return Resolu(parDefaut, parDefaut.Systeme ? OrigineModeleBulletin.SystemeParDefaut : OrigineModeleBulletin.EtablissementParDefaut);
        }

        return new ModeleResolu(null, 1, ModelesBulletinPrets.CollegeLycee, OrigineModeleBulletin.Integre);
    }

    private static ModeleResolu Resolu(ModeleCandidat modele, OrigineModeleBulletin origine) =>
        new(modele.Id, modele.Version, modele.Definition!, origine);
}
