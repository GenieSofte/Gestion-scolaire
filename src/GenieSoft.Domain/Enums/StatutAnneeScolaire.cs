namespace GenieSoft.Domain.Enums;

/// <summary>Travail 12a : cycle de vie d'une année scolaire. Une année clôturée est en lecture seule (le serveur refuse ses changements).
/// Stocké en texte : les valeurs numériques ne comptent qu'en mémoire.</summary>
public enum StatutAnneeScolaire
{
    /// <summary>Préparée à l'avance, pas encore ouverte. Valeur 0 : une année créée par un poste et reçue par synchronisation
    /// (statut décidé par le serveur, jamais repris du poste) naît en préparation, jamais « en cours » par accident.</summary>
    EnPreparation = 0,

    /// <summary>L'année de travail (les années d'avant le Travail 12 le sont, par défaut de migration "EnCours").</summary>
    EnCours = 1,

    /// <summary>Terminée et figée : consultable, plus modifiable.</summary>
    Cloturee = 2,
}
