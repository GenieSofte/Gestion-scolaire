using GenieSoft.Domain.Enums;
using GenieSoft.Domain.Regles;

namespace GenieSoft.Domain.Common;

/// <summary>Travail 23 : les combinaisons qu'aucun écran ne doit proposer et que le poste hors ligne comme le serveur refusent
/// à la création. Une seule règle par lien, partagée ; chaque fonction rend le message à montrer, ou null si tout va bien.
/// Les données déjà enregistrées ne repassent pas par ici : seules les nouvelles saisies sont contrôlées.</summary>
public static class CoherenceLiens
{
    /// <summary>Classe → matière → enseignant : l'enseignant a la matière dans sa fiche, et la classe est de l'année de l'affectation.</summary>
    public static string? Affectation(Guid anneeClasse, Guid anneeAffectation, string classe, bool enseigneLaMatiere, string enseignant, string matiere) =>
        anneeClasse != anneeAffectation
            ? $"La classe « {classe} » n'appartient pas à l'année scolaire choisie."
            : enseigneLaMatiere
                ? null
                : $"{enseignant} n'enseigne pas « {matiere} ». Ajoutez la matière dans sa fiche enseignant, ou choisissez un autre enseignant.";

    /// <summary>Créneau : la matière et l'enseignant sont affectés à cette classe. <paramref name="classe"/> : « la classe « 6e A » » ou « cette classe ».</summary>
    public static string? Creneau(bool affecte, string classe, string matiere, string enseignant) =>
        affecte ? null : $"{enseignant} n'est pas affecté à « {matiere} » dans {classe}. Faites d'abord l'affectation dans la fiche de la classe.";

    /// <summary>Évaluation : la période est de l'année de la classe, et la matière est enseignée dans la classe.</summary>
    public static string? Evaluation(Guid anneeClasse, Guid anneePeriode, string classe, bool matiereEnseignee, string matiere) =>
        anneeClasse != anneePeriode
            ? $"Cette période ne fait pas partie de l'année scolaire de la classe « {classe} »."
            : matiereEnseignee
                ? null
                : $"« {matiere} » n'est pas enseignée en {classe}. Affectez d'abord la matière à la classe.";

    /// <summary>Inscription : la classe est de l'année de l'inscription.</summary>
    public static string? Inscription(Guid anneeClasse, Guid anneeInscription, string classe) =>
        anneeClasse == anneeInscription ? null : $"La classe « {classe} » n'appartient pas à l'année scolaire de l'inscription.";

    /// <summary>Classe : elle est dans le cycle de son niveau (un niveau « 3e » du collège ne fait pas une classe du primaire).</summary>
    public static string? Classe(Cycle cycleClasse, Cycle cycleNiveau, string niveau) =>
        cycleClasse == cycleNiveau
            ? null
            : $"Le niveau « {niveau} » appartient au cycle {ReglesNiveauClasse.LibelleCycle(cycleNiveau)} : la classe doit être dans ce cycle, pas dans le cycle {ReglesNiveauClasse.LibelleCycle(cycleClasse)}.";
}
