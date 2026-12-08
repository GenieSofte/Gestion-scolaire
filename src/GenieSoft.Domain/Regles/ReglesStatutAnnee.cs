using GenieSoft.Domain.Entities;
using GenieSoft.Domain.Enums;

namespace GenieSoft.Domain.Regles;

/// <summary>Travail 24d : ce que permet le statut d'une année, la même règle sur le serveur (synchronisation) et sur le poste (avant
/// d'écrire). Clôturée : rien ne change, sauf l'encaissement du reste dû (Travail 12a). En préparation : on prépare (classes, tarifs,
/// emploi du temps, préinscriptions), mais on ne crée ni paiement, ni évaluation, ni note, ni présence. Une ligne déjà là est tolérée.</summary>
public static class ReglesStatutAnnee
{
    public const string MessageEnPreparation =
        "Cette année est en préparation : les paiements, les notes et les présences ouvriront quand elle sera en cours.";

    /// <summary>Travail 12a : encaisser le reste dû d'une année passée reste possible.</summary>
    public static readonly IReadOnlySet<string> TablesHorsVerrouCloture =
        new HashSet<string> { "paiement", "recu", "remboursement", "echeancier", "crediteleve" };

    public static readonly IReadOnlySet<string> TablesFermeesEnPreparation =
        new HashSet<string> { "paiement", "evaluation", "note", "presence" };

    /// <summary>Lien vers l'année, direct ou par la ligne parente : propriété → table de la ligne parente (null = l'année elle-même).</summary>
    public static readonly (string Propriete, string? TableParente)[] LiensAnnee =
    [
        ("AnneeScolaireId", null), ("ClasseId", "classe"), ("PeriodeId", "periodenotation"),
        ("InscriptionId", "inscription"), ("EvaluationId", "evaluation"), ("EcheancierId", "echeancier"),
    ];

    /// <param name="autreAnneeEnCours">Une autre année de l'école est en cours. Sans elle, l'année « en préparation » est la seule de
    /// l'école (école neuve, année jamais ouverte) : on ne bloque pas, sinon une école neuve ne pourrait rien saisir hors ligne.</param>
    /// <returns>Le message du refus, ou null si l'écriture est permise.</returns>
    public static string? Refus(StatutAnneeScolaire statut, string nomTable, bool creation, bool autreAnneeEnCours = true) => statut switch
    {
        StatutAnneeScolaire.Cloturee when !TablesHorsVerrouCloture.Contains(nomTable) => AnneeScolaire.MessageAnneeCloturee,
        StatutAnneeScolaire.EnPreparation when creation && autreAnneeEnCours && TablesFermeesEnPreparation.Contains(nomTable) => MessageEnPreparation,
        _ => null,
    };
}
